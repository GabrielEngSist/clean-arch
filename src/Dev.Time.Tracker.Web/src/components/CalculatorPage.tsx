import { useEffect, useRef, useState, type ChangeEvent, type FormEvent, type MouseEvent } from "react";
import { useLocation, useNavigate, useParams } from "react-router-dom";
import { calculateHours, createShare, getShare } from "../api";
import { recordHoursXp } from "../rpgApi";
import { formatWeekdayTokens, formFromPayload, formFromSearch, formHasRequiredDates, parseWeekdayTokens, searchFromForm, toPayload, WEEKDAY_OPTIONS } from "../params";
import { recallSession, rememberSession } from "../session";
import { useTheme } from "../theme";
import { defaultForm, exampleForm, type CalculationResult, type FormState } from "../types";
import { ResultPanel } from "./ResultPanel";

export function CalculatorPage() {
  const { shareId } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const { theme } = useTheme();
  const [form, setForm] = useState<FormState>(() => formFromSearch(location.search));
  const [result, setResult] = useState<CalculationResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [shareUrl, setShareUrl] = useState<string | null>(null);
  const [xpNote, setXpNote] = useState<string | null>(null);
  const [showForm, setShowForm] = useState(true);
  const skipUrlWrite = useRef(Boolean(shareId) || location.search.length > 0);
  const loadedShare = useRef<string | null>(null);
  const edited = useRef(false);

  useEffect(() => {
    if (shareId && !edited.current) {
      return;
    }
    if (skipUrlWrite.current) {
      skipUrlWrite.current = false;
      return;
    }
    const next = `/${searchFromForm(form, theme)}`;
    if (`${location.pathname}${location.search}` !== next) {
      navigate(next, { replace: true });
    }
  }, [form, theme, location.pathname, location.search, navigate, shareId]);

  useEffect(() => {
    if (!shareId || loadedShare.current === shareId) {
      return;
    }

    loadedShare.current = shareId;
    setBusy(true);
    setError(null);
    void getShare(shareId)
      .then(async (payload) => {
        const next = formFromPayload(payload);
        setForm(next);
        if (formHasRequiredDates(next)) {
          const data = await calculateHours(toPayload(next));
          setResult(data);
          setShowForm(false);
          rememberSession(next, data);
        }
      })
      .catch((ex: unknown) => {
        const last = recallSession();
        if (last) {
          setForm(last.form);
          setResult(last.result);
          setShowForm(false);
          return;
        }
        setError(ex instanceof Error ? ex.message : "Não foi possível abrir o link.");
      })
      .finally(() => setBusy(false));
  }, [shareId]);

  useEffect(() => {
    if (shareId || !formHasRequiredDates(form) || result) {
      return;
    }
    if (new URLSearchParams(location.search).size === 0) {
      return;
    }

    setBusy(true);
    void calculateHours(toPayload(form))
      .then((data) => {
        setResult(data);
        setShowForm(false);
        rememberSession(form, data);
      })
      .catch((ex: unknown) => {
        const last = recallSession();
        if (last) {
          setForm(last.form);
          setResult(last.result);
          setShowForm(false);
          return;
        }
        setError(ex instanceof Error ? ex.message : "Não foi possível calcular.");
      })
      .finally(() => setBusy(false));
    // Initial deep-link calculation only.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (shareId || result || new URLSearchParams(location.search).size > 0) {
      return;
    }
    if (navigator.onLine) {
      return;
    }
    const last = recallSession();
    if (last) {
      setForm(last.form);
      setResult(last.result);
      setShowForm(false);
    }
    // Restore the last offline session once, on first paint.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  function update<K extends keyof FormState>(key: K, value: FormState[K]) {
    edited.current = true;
    setForm((current) => ({ ...current, [key]: value }));
    setShareUrl(null);
  }

  function onText(event: ChangeEvent<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>) {
    const { name, value } = event.target;
    update(name as keyof FormState, value);
  }

  function toggleWeekday(token: string, checked: boolean) {
    const selected = new Set(parseWeekdayTokens(form.weekdays));
    if (checked) {
      selected.add(token);
    } else {
      selected.delete(token);
    }
    update("weekdays", formatWeekdayTokens([...selected]));
  }

  function onDateClick(event: MouseEvent<HTMLInputElement>) {
    try {
      event.currentTarget.showPicker?.();
    } catch {
      // Browser may already have the picker open.
    }
  }

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const data = await calculateHours(toPayload(form));
      setResult(data);
      setShowForm(false);
      rememberSession(form, data);
    } catch (ex) {
      setResult(null);
      setError(ex instanceof Error ? ex.message : "Não foi possível calcular.");
    } finally {
      setBusy(false);
    }
  }

  async function onShare() {
    setBusy(true);
    setError(null);
    try {
      const created = await createShare(toPayload(form));
      const url = `${window.location.origin}${created.path}`;
      setShareUrl(url);
      edited.current = false;
      await navigator.clipboard.writeText(url);
      navigate(created.path, { replace: true });
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : "Não foi possível encurtar o link.");
    } finally {
      setBusy(false);
    }
  }

  async function onApplyHeroXp() {
    if (!result) {
      return;
    }
    const hours = result.ranking?.playedHours
      ?? result.ranking?.hours
      ?? result.totals.totalPrimaryActivityHours
      ?? result.totals.totalProductiveHours
      ?? result.totals.totalGrossHours;
    if (hours == null) {
      setError("Não há horas calculadas para aplicar XP.");
      return;
    }
    setBusy(true);
    setError(null);
    setXpNote(null);
    try {
      const award = await recordHoursXp({
        start: form.startDate,
        end: form.endDate,
        hours: Number(hours),
        xpPerHour: form.xpPerHour ? Number(form.xpPerHour) : undefined
      });
      setXpNote(award.duplicate
        ? `Período já aplicado (${award.title}).`
        : `${award.totalXp.toLocaleString("pt-BR")} XP aplicados · ${award.title}`);
    } catch (ex) {
      setError(ex instanceof Error ? ex.message : "Não foi possível aplicar XP.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="app">
      <header className="masthead">
        <div>
          {showForm || !result ? (
            <>
              <p className="kicker">Calendário real</p>
              <h1>Dev.Time.Tracker</h1>
              <p className="lede">
                Horas de experiência no calendário brasileiro e um título a partir delas.
              </p>
            </>
          ) : shareId ? null : (
            <button type="button" className="back" onClick={() => setShowForm(true)} aria-label="Voltar ao formulário">
              <span aria-hidden>←</span>
              Formulário
            </button>
          )}
        </div>
      </header>

      {showForm && (
      <form className="ledger" onSubmit={onSubmit}>
        <section>
          <h2>Período e local</h2>
          <div className="grid">
            <label>Data inicial
              <input type="date" name="startDate" required value={form.startDate} onChange={onText} onClick={onDateClick} />
            </label>
            <label>Data final
              <input type="date" name="endDate" required value={form.endDate} onChange={onText} onClick={onDateClick} />
            </label>
            <label className="wide">Local de trabalho
              <input type="text" name="location" placeholder="Belo Horizonte, MS, Brasil" value={form.location} onChange={onText} />
            </label>
          </div>
        </section>

        <section>
          <h2>Jornada</h2>
          <div className="grid">
            <label>Horas diárias
              <input type="number" name="dailyHours" min={0} max={24} step={0.25} placeholder="8" value={form.dailyHours} onChange={onText} />
            </label>
            <fieldset className="weekdays">
              <legend>Dias da semana</legend>
              <div className="weekday-list">
                {WEEKDAY_OPTIONS.map((day) => (
                  <label key={day.token} className="check weekday">
                    <input
                      type="checkbox"
                      checked={parseWeekdayTokens(form.weekdays).includes(day.token)}
                      onChange={(event) => toggleWeekday(day.token, event.target.checked)}
                    />
                    {day.label}
                  </label>
                ))}
              </div>
            </fieldset>
            <label>Horas extras
              <input type="number" name="overtimeHours" min={0} step={0.25} placeholder="deixe vazio se não houver" value={form.overtimeHours} onChange={onText} />
            </label>
            <label>Periodicidade das extras
              <select name="overtimePeriodicity" value={form.overtimePeriodicity} onChange={onText}>
                <option value="">não informado</option>
                <option value="day">por dia</option>
                <option value="week">por semana</option>
                <option value="month">por mês</option>
              </select>
            </label>
          </div>
        </section>

        <section>
          <h2>Produtividade e férias</h2>
          <div className="grid">
            <label>Tempo produtivo (%)
              <input type="number" name="productivityPercent" min={0} max={100} step={0.1} placeholder="70" value={form.productivityPercent} onChange={onText} />
            </label>
            <label>Atividade principal (%)
              <input type="number" name="primaryActivityPercent" min={0} max={100} step={0.1} placeholder="80" value={form.primaryActivityPercent} onChange={onText} />
            </label>
            <label>Dias de férias por ano
              <input type="number" name="vacationDaysPerYear" min={0} max={365} step={1} placeholder="30" value={form.vacationDaysPerYear} onChange={onText} />
            </label>
            <label className="check">
              <input
                type="checkbox"
                name="includeOptionalHolidays"
                checked={form.includeOptionalHolidays}
                onChange={(event) => update("includeOptionalHolidays", event.target.checked)}
              />
              Incluir pontos facultativos brasileiros (Carnaval e Corpus Christi)
            </label>
          </div>
        </section>

        <section>
          <h2>Períodos explícitos (opcional)</h2>
          <label>Férias gozadas
            <textarea name="vacationPeriods" rows={2} placeholder="2023-01-02:2023-01-31:férias anuais" value={form.vacationPeriods} onChange={onText} />
          </label>
          <label>Afastamentos ou ausências
            <textarea name="leavePeriods" rows={2} placeholder="2022-03-01:2022-03-15:licença médica" value={form.leavePeriods} onChange={onText} />
          </label>
          <label>Feriados municipais extras (cidade fora do catálogo)
            <textarea name="additionalHolidays" rows={2} placeholder="2024-08-15:Padroeira da cidade" value={form.additionalHolidays} onChange={onText} />
          </label>
          <p className="hint">Use uma linha por intervalo no formato <code>AAAA-MM-DD:AAAA-MM-DD:motivo</code>. Feriados extras: <code>AAAA-MM-DD:Nome</code>.</p>
        </section>

        <section>
          <h2>Ranking (título com base nas horas)</h2>
          <div className="grid">
            <label>N (Hmax = N × 10³)
              <input type="number" name="rankingN" min={1} step={1} inputMode="numeric" value={form.rankingN} onChange={onText} />
            </label>
            <label>p (curvatura)
              <input type="number" name="rankingP" min={0.01} step="any" inputMode="decimal" value={form.rankingP} onChange={onText} />
            </label>
            <label>XP por hora
              <input type="number" name="xpPerHour" min={1} step={1} inputMode="numeric" value={form.xpPerHour} onChange={onText} />
            </label>
          </div>
          <p className="hint">O título usa as horas da atividade principal (ou produtivas/brutas, se as anteriores não existirem). Padrão: N=10, p=2, XP/h=100.</p>
        </section>

        <div className="actions">
          <button type="submit" disabled={busy}>Calcular</button>
          <button type="button" className="ghost" onClick={() => setForm(exampleForm)}>Exemplo</button>
          <button type="button" className="ghost" onClick={() => { setForm(defaultForm()); setResult(null); setShareUrl(null); setShowForm(true); }}>Limpar</button>
          <button type="button" className="ghost" onClick={() => void onShare()} disabled={busy}>Copiar link curto</button>
        </div>
      </form>
      )}

      {showForm && shareUrl && (
        <p className="share-box hint">Link curto copiado: <a href={shareUrl}>{shareUrl}</a></p>
      )}
      {error && <div className="error">{error}</div>}
      {xpNote && <p className="hint">{xpNote}</p>}
      {!showForm && result && (
        <>
          <div className="actions">
            <button type="button" onClick={() => void onApplyHeroXp()} disabled={busy}>Aplicar XP ao herói</button>
          </div>
          <ResultPanel data={result} fromShare={Boolean(shareId)} />
        </>
      )}
    </div>
  );
}
