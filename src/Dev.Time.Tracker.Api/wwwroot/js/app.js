const form = document.getElementById("form");
const result = document.getElementById("result");
const error = document.getElementById("error");

document.getElementById("example").addEventListener("click", () => {
  form.startDate.value = "2020-01-15";
  form.endDate.value = "2024-12-31";
  form.location.value = "São Paulo, SP, Brasil";
  form.dailyHours.value = "8";
  form.weekdays.value = "seg, ter, qua, qui, sex";
  form.overtimeHours.value = "2";
  form.overtimePeriodicity.value = "week";
  form.productivityPercent.value = "70";
  form.primaryActivityPercent.value = "80";
  form.vacationDaysPerYear.value = "30";
  form.includeOptionalHolidays.checked = true;
  form.vacationPeriods.value = "";
  form.leavePeriods.value = "";
  form.additionalHolidays.value = "";
  form.rankingN.value = "10";
  form.rankingP.value = "2";
  form.xpPerHour.value = "100";
});

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  error.hidden = true;
  result.hidden = true;

  const body = buildPayload();

  try {
    const response = await fetch("/api/calculate-hours", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body)
    });

    const data = await response.json();
    if (!response.ok) {
      throw new Error(data.error || "Não foi possível calcular.");
    }

    result.innerHTML = render(data);
    result.hidden = false;
    result.scrollIntoView({ behavior: "smooth", block: "start" });
  } catch (ex) {
    error.textContent = ex.message;
    error.hidden = false;
  }
});

function buildPayload() {
  const emptyToNull = (value) => (value === "" ? null : value);
  const toNumber = (value) => (value === "" ? null : Number(value));

  return {
    startDate: form.startDate.value,
    endDate: form.endDate.value,
    location: emptyToNull(form.location.value),
    dailyHours: toNumber(form.dailyHours.value),
    weekdays: emptyToNull(form.weekdays.value),
    productivityPercent: toNumber(form.productivityPercent.value),
    primaryActivityPercent: toNumber(form.primaryActivityPercent.value),
    overtimeHours: toNumber(form.overtimeHours.value),
    overtimePeriodicity: emptyToNull(form.overtimePeriodicity.value),
    vacationDaysPerYear: toNumber(form.vacationDaysPerYear.value),
    includeOptionalHolidays: form.includeOptionalHolidays.checked,
    vacationPeriods: parsePeriods(form.vacationPeriods.value),
    leavePeriods: parsePeriods(form.leavePeriods.value),
    additionalHolidays: parseHolidays(form.additionalHolidays.value),
    rankingN: toNumber(form.rankingN.value),
    rankingP: toNumber(form.rankingP.value),
    xpPerHour: toNumber(form.xpPerHour.value)
  };
}

function parsePeriods(text) {
  return text
    .split(/\n|;/)
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => {
      const [start, end, reason] = line.split(":").map((x) => x.trim());
      return { start, end, reason: reason || null };
    });
}

function parseHolidays(text) {
  return text
    .split(/\n|;/)
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => {
      const [date, ...remainder] = line.split(":");
      return { date: date.trim(), name: remainder.join(":").trim() || "Feriado informado" };
    });
}

function fmt(value) {
  if (value === null || value === undefined) {
    return "não calculado";
  }
  return Number(value).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 4 });
}

function render(data) {
  const totals = [
    ["Dias úteis possíveis", data.totals.totalPossibleWorkdays],
    ["Dias efetivamente trabalhados", data.totals.totalDaysActuallyWorked],
    ["Horas normais", fmt(data.totals.totalRegularHours)],
    ["Horas extras", fmt(data.totals.totalOvertimeHours)],
    ["Horas brutas", fmt(data.totals.totalGrossHours)],
    ["Horas produtivas", fmt(data.totals.totalProductiveHours)],
    ["Horas da atividade principal", fmt(data.totals.totalPrimaryActivityHours)]
  ];

  const missing = (data.missingVariables || [])
    .map((v) => `<li class="warning"><strong>${escapeHtml(v.name)}</strong><div>${escapeHtml(v.description)}</div>${v.parameterizedFormula ? `<div class="hint">${escapeHtml(v.parameterizedFormula)}</div>` : ""}</li>`)
    .join("");

  const warnings = (data.warnings || []).map((a) => `<li class="warning">${escapeHtml(a)}</li>`).join("");

  const steps = (data.steps || [])
    .map((e) => `
      <li>
        <div><span class="num">${e.number}.</span><strong>${escapeHtml(e.title)}</strong> — <span class="value">${fmt(e.value)} ${escapeHtml(e.unit || "")}</span></div>
        <p>${escapeHtml(e.description)}</p>
        <ul>${(e.details || []).map((d) => `<li>${escapeHtml(d)}</li>`).join("")}</ul>
      </li>`)
    .join("");

  const holidays = (data.holidays || [])
    .filter((f) => f.fellOnWorkday)
    .map((f) => `<li class="holiday">${escapeHtml(f.date)} — ${escapeHtml(f.name)} (${escapeHtml(f.scope)}${f.optional ? ", facultativo" : ""})</li>`)
    .join("");

  const ranking = data.ranking
    ? `
      <div class="rank-title">
        <span>Título</span>
        <strong>${escapeHtml(data.ranking.title)}</strong>
        <p>${fmt(data.ranking.progressInRanking)}% neste ranking · ${fmt(data.ranking.progressToImmortal)}% até Imortal</p>
        <p>Próximo: ${escapeHtml(data.ranking.nextTitle || "Nenhum")} · faltam ${fmt(data.ranking.remainingHours)} h (${fmt(data.ranking.remainingXp)} XP)</p>
        ${data.ranking.isImmortal ? `<p>XP excedente: ${fmt(data.ranking.excessXp)}</p>` : ""}
        <p class="hint">Horas jogadas: ${fmt(data.ranking.playedHours || data.ranking.hours)} (${escapeHtml(data.ranking.hoursUsedFrom)}) · XP total: ${fmt(data.ranking.totalXp)} · Hmax: ${fmt(data.ranking.hmax)}</p>
      </div>
      <div class="totals">
        <div class="total"><span>XP atual do ranking</span><strong>${fmt(data.ranking.currentRankingXp)}</strong></div>
        <div class="total"><span>XP do próximo ranking</span><strong>${fmt(data.ranking.nextRankingXp)}</strong></div>
        <div class="total"><span>XP restante</span><strong>${fmt(data.ranking.remainingXp)}</strong></div>
        <div class="total"><span>Horas restantes</span><strong>${fmt(data.ranking.remainingHours)}</strong></div>
      </div>
      ${data.ranking.table ? `
        <h2>Tabela de limites</h2>
        <table class="thresholds">
          <thead><tr><th>Ranking</th><th>Índice</th><th>Horas mínimas</th><th>XP mínimo</th></tr></thead>
          <tbody>
            ${data.ranking.table.map((l) => `<tr class="${l.index === data.ranking.index ? "current" : ""}"><td>${escapeHtml(l.ranking || l.title)}</td><td>${l.index}</td><td>${fmt(l.minimumHours)}</td><td>${fmt(l.minimumXp)}</td></tr>`).join("")}
          </tbody>
        </table>` : ""}`
    : "";

  return `
    ${ranking}
    <h2>Totais</h2>
    <div class="totals">
      ${totals.map(([label, value]) => `<div class="total"><span>${label}</span><strong>${value}</strong></div>`).join("")}
    </div>
    ${missing ? `<h2>Variáveis não informadas</h2><ul class="warnings">${missing}</ul>` : ""}
    ${warnings ? `<h2>Avisos</h2><ul class="warnings">${warnings}</ul>` : ""}
    <h2>Etapas</h2>
    <ol class="steps">${steps}</ol>
    ${holidays ? `<h2>Feriados em dia da jornada</h2><ul class="holidays">${holidays}</ul>` : ""}
    <h2>Relatório completo</h2>
    <pre class="report">${escapeHtml(data.report || "")}</pre>
  `;
}

function escapeHtml(text) {
  return String(text ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}
