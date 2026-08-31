import { useEffect, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import {
  answerChallenge,
  createForumThread,
  createGathering,
  createGatheringType,
  getDashboard,
  getMe,
  joinGathering,
  rateGathering,
  replyForum,
  reviewCertificate,
  sendSocial,
  settleGathering,
  solveForum,
  type Dashboard,
  type HeroSheet
} from "../rpgApi";

export function DashboardPage() {
  const [sheet, setSheet] = useState<HeroSheet | null>(null);
  const [dash, setDash] = useState<Dashboard | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [threadId, setThreadId] = useState<string | null>(null);

  async function reload() {
    const me = await getMe();
    setSheet(me);
    if (!me?.server) {
      setDash(null);
      return;
    }
    setDash(await getDashboard());
  }

  useEffect(() => {
    void reload().catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha ao carregar."));
  }, []);

  return (
    <div className="app app--wide">
      <header className="masthead">
        <div>
          <p className="kicker">Empresa</p>
          <h1>Dashboard</h1>
          <p className="lede">Quests, eventos, fórum e evolução — o dia a dia de uma org de tecnologia.</p>
        </div>
      </header>

      {error && <p className="error">{error}</p>}

      {!sheet && <p>Entre na <Link to="/hero">ficha do herói</Link> para ver o dashboard.</p>}
      {sheet && !sheet.server && (
        <p>Crie ou entre em um servidor na <Link to="/hero">ficha</Link> para desbloquear o mundo da empresa.</p>
      )}

      {sheet && dash && (
        <div className="dash">
          <section className="dash-hero">
            <h2>{sheet.hero.displayName}</h2>
            <p className="lede">{sheet.job.name} · {sheet.archetype.name} · {sheet.ranking.title} · {dash.serverName}</p>
            <div className="xp-bar" aria-label="Progresso no ranking">
              <span style={{ width: `${Math.min(100, sheet.ranking.progressInRanking)}%` }} />
            </div>
            <p>XP {sheet.totalXp.toLocaleString("pt-BR")} · {sheet.ranking.progressInRanking.toFixed(0)}% neste ranking</p>
            <dl className="attr-grid">
              <div><dt>Carisma</dt><dd>{sheet.hero.attributes.charisma}</dd></div>
              <div><dt>Força</dt><dd>{sheet.hero.attributes.strength}</dd></div>
              <div><dt>Agilidade</dt><dd>{sheet.hero.attributes.agility}</dd></div>
              <div><dt>Inteligência</dt><dd>{sheet.hero.attributes.intelligence}</dd></div>
              <div><dt>Stamina</dt><dd>{sheet.hero.attributes.stamina}</dd></div>
            </dl>
            <p className="dash-links">
              <Link to="/hero">Ficha</Link>
              <Link to="/party">Party</Link>
              {sheet.party ? <span>Squad {sheet.party.name}</span> : null}
            </p>
          </section>

          <section id="fila">
            <h2>Para concluir</h2>
            <ul className="todo-list">
              {dash.todos.map((todo, i) => (
                <li key={`${todo.kind}-${i}`}>
                  <a href={todo.href ?? "#"}>{todo.title}</a>
                  {todo.detail ? <span className="hint"> {todo.detail}</span> : null}
                </li>
              ))}
            </ul>
          </section>

          <section id="quests">
            <h2>Quests e tarefas compartilhadas</h2>
            <p className="hint">PRs, documentação e stories entram como quests. As da party aparecem para o time.</p>
            {dash.openQuests.length === 0 ? <p>Nenhuma quest aberta.</p> : (
              <ul>
                {dash.openQuests.map((q) => (
                  <li key={q.id}>{q.label}{q.shared ? " · compartilhada" : ""}</li>
                ))}
              </ul>
            )}
          </section>

          <section>
            <h2>Heróis da empresa</h2>
            <p className="hint">Dicas e feedback aumentam carisma dos dois lados. Presentes e pareceres são do RH.</p>
            <ul>
              {dash.roster.filter((h) => h.id !== sheet.hero.id).map((h) => (
                <li key={h.id}>{h.displayName}{h.jobName ? ` · ${h.jobName}` : ""}{h.isModerator ? " · RH" : ""}</li>
              ))}
            </ul>
            <SocialForm roster={dash.roster.filter((h) => h.id !== sheet.hero.id)} canModerate={dash.canModerate} onDone={reload} onError={setError} />
            <ul>
              {dash.social.map((s) => (
                <li key={s.id}>{s.from} → {s.to}: {s.kind} — {s.message}</li>
              ))}
            </ul>
          </section>

          <section id="eventos">
            <h2>Eventos</h2>
            <p className="hint">Obrigatórios (treino, palestra) e opcionais (workshop). XP fixa para quem foi; extra nos desafios; organizador escala com a avaliação.</p>
            {dash.gatherings.map((g) => (
              <article key={g.id} className="event-card">
                <h3>{g.title}</h3>
                <p>{g.typeName} · {g.kind === "Mandatory" ? "obrigatório" : "opcional"} · {g.status} · {g.enrolled} inscritos</p>
                {g.status === "Open" && (
                  <div className="actions">
                    <button type="button" onClick={() => void joinGathering(g.id).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"))}>Participar</button>
                    <label>Nota
                      <select defaultValue="5" onChange={(e) => void rateGathering(g.id, Number(e.target.value)).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"))}>
                        {[1, 2, 3, 4, 5].map((n) => <option key={n} value={n}>{n}</option>)}
                      </select>
                    </label>
                    <button type="button" className="ghost" onClick={() => void settleGathering(g.id).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"))}>Encerrar e pagar XP</button>
                  </div>
                )}
                {g.challenges.map((c) => (
                  <form key={c.id} onSubmit={(e) => {
                    e.preventDefault();
                    const body = String(new FormData(e.currentTarget).get("body") ?? "");
                    void answerChallenge(c.id, body).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"));
                  }}>
                    <label>{c.prompt} (+{c.extraXp} XP)
                      <textarea name="body" required rows={2} />
                    </label>
                    <button type="submit">Responder desafio</button>
                  </form>
                ))}
              </article>
            ))}
            <GatheringForm types={dash.gatheringTypes} onDone={reload} onError={setError} />
            {dash.canModerate && (
              <form onSubmit={(e) => {
                e.preventDefault();
                const data = new FormData(e.currentTarget);
                void createGatheringType({
                  slug: String(data.get("slug")),
                  name: String(data.get("name")),
                  kind: String(data.get("kind")),
                  attendanceXp: Number(data.get("attendanceXp") || 30),
                  organizerXp: Number(data.get("organizerXp") || 50)
                }).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"));
              }}>
                <h3>Tipo de evento (RH)</h3>
                <div className="grid">
                  <label>Slug<input name="slug" required placeholder="meetup" /></label>
                  <label>Nome<input name="name" required placeholder="Meetup" /></label>
                  <label>Kind
                    <select name="kind">
                      <option value="Mandatory">Obrigatório</option>
                      <option value="Optional">Opcional</option>
                    </select>
                  </label>
                  <label>XP ouvinte<input name="attendanceXp" type="number" defaultValue={30} /></label>
                  <label>XP organizador<input name="organizerXp" type="number" defaultValue={50} /></label>
                </div>
                <button type="submit">Cadastrar tipo</button>
              </form>
            )}
          </section>

          <section id="forum">
            <h2>Fórum, FAQ e desafios</h2>
            <p className="hint">Quests/demandas, FAQs e tarefas públicas. Quem discute ganha XP; quem resolve o desafio ganha mais.</p>
            <ul>
              {dash.threads.map((t) => (
                <li key={t.id}>
                  <button type="button" className="ghost" onClick={() => setThreadId(t.id)}>{t.title}</button>
                  {" "}({t.kind} · {t.status} · {t.posts} posts)
                  {t.status === "Open" && (
                    <button type="button" className="ghost" onClick={() => void solveForum(t.id).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"))}>Resolver</button>
                  )}
                </li>
              ))}
            </ul>
            {threadId && (
              <form onSubmit={(e) => {
                e.preventDefault();
                const body = String(new FormData(e.currentTarget).get("body") ?? "");
                void replyForum(threadId, body).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"));
              }}>
                <label>Responder tópico
                  <textarea name="body" required rows={3} />
                </label>
                <button type="submit">Comentar</button>
              </form>
            )}
            <form onSubmit={(e) => {
              e.preventDefault();
              const data = new FormData(e.currentTarget);
              void createForumThread({
                kind: String(data.get("kind")),
                title: String(data.get("title")),
                body: String(data.get("body"))
              }).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"));
            }}>
              <div className="grid">
                <label>Tipo
                  <select name="kind">
                    <option value="Quest">Quest / demanda</option>
                    <option value="Faq">FAQ</option>
                    <option value="Challenge">Desafio público</option>
                  </select>
                </label>
                <label>Título<input name="title" required /></label>
                <label className="wide">Contexto<textarea name="body" required rows={3} /></label>
              </div>
              <button type="submit">Abrir tópico</button>
            </form>
          </section>

          {(dash.canLead || dash.canModerate) && (
            <section id="rh">
              <h2>{dash.canModerate ? "Fila do RH" : "Fila dos líderes"}</h2>
              <p className="hint">Líder aceita o certificado; o RH (moderador) faz a revisão final.</p>
              {dash.certificates.length === 0 ? <p>Nada na fila.</p> : (
                <ul>
                  {dash.certificates.map((c) => (
                    <li key={c.id}>
                      {c.heroName}: {c.name} ({c.kind} · {c.reviewStatus})
                      <button type="button" onClick={() => void reviewCertificate(c.id, true).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"))}>Aceitar</button>
                      <button type="button" className="ghost" onClick={() => void reviewCertificate(c.id, false).then(reload).catch((ex: unknown) => setError(ex instanceof Error ? ex.message : "Falha"))}>Recusar</button>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          )}
        </div>
      )}
    </div>
  );
}

function SocialForm({
  roster,
  canModerate,
  onDone,
  onError
}: {
  roster: Dashboard["roster"];
  canModerate: boolean;
  onDone: () => Promise<void>;
  onError: (msg: string) => void;
}) {
  if (roster.length === 0) {
    return <p>Convide colegas para o servidor.</p>;
  }

  return (
    <form onSubmit={(e: FormEvent<HTMLFormElement>) => {
      e.preventDefault();
      const data = new FormData(e.currentTarget);
      void sendSocial(String(data.get("toHeroId")), String(data.get("kind")), String(data.get("message")))
        .then(onDone)
        .catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
    }}>
      <div className="grid">
        <label>Para
          <select name="toHeroId">{roster.map((h) => <option key={h.id} value={h.id}>{h.displayName}</option>)}</select>
        </label>
        <label>Tipo
          <select name="kind">
            <option value="Tip">Dica (carisma)</option>
            <option value="Feedback">Feedback</option>
            {canModerate && <option value="Opinion">Parecer RH</option>}
            {canModerate && <option value="Gift">Presente</option>}
          </select>
        </label>
        <label className="wide">Mensagem<textarea name="message" required rows={2} /></label>
      </div>
      <button type="submit">Enviar</button>
    </form>
  );
}

function GatheringForm({
  types,
  onDone,
  onError
}: {
  types: Dashboard["gatheringTypes"];
  onDone: () => Promise<void>;
  onError: (msg: string) => void;
}) {
  return (
    <form onSubmit={(e) => {
      e.preventDefault();
      const data = new FormData(e.currentTarget);
      const extra = String(data.get("challenges") ?? "")
        .split("\n")
        .map((x) => x.trim())
        .filter(Boolean);
      void createGathering({
        typeId: String(data.get("typeId")),
        title: String(data.get("title")),
        description: String(data.get("description") || "") || undefined,
        startsAt: new Date(String(data.get("startsAt"))).toISOString(),
        challenges: extra,
        extraXp: Number(data.get("extraXp") || 15)
      }).then(onDone).catch((ex: unknown) => onError(ex instanceof Error ? ex.message : "Falha"));
    }}>
      <h3>Novo evento</h3>
      <div className="grid">
        <label>Tipo
          <select name="typeId">
            {types.map((t) => <option key={t.id} value={t.id}>{t.name} ({t.kind === "Mandatory" ? "obrigatório" : "opcional"})</option>)}
          </select>
        </label>
        <label>Título<input name="title" required placeholder="Workshop de testes" /></label>
        <label>Quando<input name="startsAt" type="datetime-local" required /></label>
        <label>XP extra dos desafios<input name="extraXp" type="number" defaultValue={15} /></label>
        <label className="wide">Descrição<textarea name="description" rows={2} /></label>
        <label className="wide">Desafios / questionário (um por linha)<textarea name="challenges" rows={3} placeholder="O que você leva para o time?" /></label>
      </div>
      <button type="submit">Criar evento</button>
    </form>
  );
}
