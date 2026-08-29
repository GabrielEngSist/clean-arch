import type { CalculationResult } from "../types";

function fmt(value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return "não calculado";
  }
  return Number(value).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 4 });
}

export function ResultPanel({ data }: { data: CalculationResult }) {
  const totals = [
    ["Dias úteis possíveis", data.totals.totalPossibleWorkdays],
    ["Dias efetivamente trabalhados", data.totals.totalDaysActuallyWorked],
    ["Horas normais", fmt(data.totals.totalRegularHours)],
    ["Horas extras", fmt(data.totals.totalOvertimeHours)],
    ["Horas brutas", fmt(data.totals.totalGrossHours)],
    ["Horas produtivas", fmt(data.totals.totalProductiveHours)],
    ["Horas da atividade principal", fmt(data.totals.totalPrimaryActivityHours)]
  ];

  const holidays = (data.holidays ?? []).filter((holiday) => holiday.fellOnWorkday);

  return (
    <div>
      {data.ranking && (
        <>
          <div className="rank-title">
            <span>Título</span>
            <strong>{data.ranking.title}</strong>
            <p>
              {fmt(data.ranking.progressInRanking)}% neste ranking · {fmt(data.ranking.progressToImmortal)}% até Imortal
            </p>
            <p>
              Próximo: {data.ranking.nextTitle || "Nenhum"} · faltam {fmt(data.ranking.remainingHours)} h ({fmt(data.ranking.remainingXp)} XP)
            </p>
            {data.ranking.isImmortal && <p>XP excedente: {fmt(data.ranking.excessXp)}</p>}
            <p className="hint">
              Horas jogadas: {fmt(data.ranking.playedHours || data.ranking.hours)} ({data.ranking.hoursUsedFrom}) · XP total: {fmt(data.ranking.totalXp)} · Hmax: {fmt(data.ranking.hmax)}
            </p>
          </div>
          <div className="totals">
            <div className="total"><span>XP atual do ranking</span><strong>{fmt(data.ranking.currentRankingXp)}</strong></div>
            <div className="total"><span>XP do próximo ranking</span><strong>{fmt(data.ranking.nextRankingXp)}</strong></div>
            <div className="total"><span>XP restante</span><strong>{fmt(data.ranking.remainingXp)}</strong></div>
            <div className="total"><span>Horas restantes</span><strong>{fmt(data.ranking.remainingHours)}</strong></div>
          </div>
          {data.ranking.table && (
            <>
              <h2>Tabela de limites</h2>
              <div className="table-wrap">
              <table className="thresholds">
                <thead>
                  <tr>
                    <th>Ranking</th>
                    <th>Índice</th>
                    <th>Horas mínimas</th>
                    <th>XP mínimo</th>
                  </tr>
                </thead>
                <tbody>
                  {data.ranking.table.map((row) => (
                    <tr key={row.index} className={row.index === data.ranking?.index ? "current" : ""}>
                      <td>{row.ranking || row.title}</td>
                      <td>{row.index}</td>
                      <td>{fmt(row.minimumHours)}</td>
                      <td>{fmt(row.minimumXp)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
              </div>
            </>
          )}
        </>
      )}

      <h2>Totais</h2>
      <div className="totals">
        {totals.map(([label, value]) => (
          <div className="total" key={label}>
            <span>{label}</span>
            <strong>{value}</strong>
          </div>
        ))}
      </div>

      {(data.missingVariables?.length ?? 0) > 0 && (
        <>
          <h2>Variáveis não informadas</h2>
          <ul className="warnings">
            {data.missingVariables?.map((variable) => (
              <li className="warning" key={variable.name}>
                <strong>{variable.name}</strong>
                <div>{variable.description}</div>
                {variable.parameterizedFormula && <div className="hint">{variable.parameterizedFormula}</div>}
              </li>
            ))}
          </ul>
        </>
      )}

      {(data.warnings?.length ?? 0) > 0 && (
        <>
          <h2>Avisos</h2>
          <ul className="warnings">
            {data.warnings?.map((warning) => (
              <li className="warning" key={warning}>{warning}</li>
            ))}
          </ul>
        </>
      )}

      <h2>Etapas</h2>
      <ol className="steps">
        {data.steps?.map((step) => (
          <li key={step.number}>
            <div>
              <span className="num">{step.number}.</span>
              <strong>{step.title}</strong> — <span className="value">{fmt(step.value)} {step.unit || ""}</span>
            </div>
            <p>{step.description}</p>
            <ul>
              {step.details?.map((detail) => <li key={detail}>{detail}</li>)}
            </ul>
          </li>
        ))}
      </ol>

      {holidays.length > 0 && (
        <>
          <h2>Feriados em dia da jornada</h2>
          <ul className="holidays">
            {holidays.map((holiday) => (
              <li className="holiday" key={`${holiday.date}-${holiday.name}`}>
                {holiday.date} — {holiday.name} ({holiday.scope}{holiday.optional ? ", facultativo" : ""})
              </li>
            ))}
          </ul>
        </>
      )}

      <h2>Relatório completo</h2>
      <pre className="report">{data.report || ""}</pre>
    </div>
  );
}
