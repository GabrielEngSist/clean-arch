import type { CalculationResult } from "../types";
import { RankingPath } from "./RankingPath";

function fmt(value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return "não calculado";
  }
  return Number(value).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 4 });
}

export function ResultPanel({ data, fromShare = false }: { data: CalculationResult; fromShare?: boolean }) {
  const totals = [
    ["Dias úteis possíveis", data.totals.totalPossibleWorkdays],
    ["Dias efetivamente trabalhados", data.totals.totalDaysActuallyWorked],
    ["Horas normais", fmt(data.totals.totalRegularHours)],
    ["Horas extras", fmt(data.totals.totalOvertimeHours)],
    ["Horas brutas", fmt(data.totals.totalGrossHours)],
    ["Horas produtivas", fmt(data.totals.totalProductiveHours)],
    ["Horas da atividade principal", fmt(data.totals.totalPrimaryActivityHours)]
  ];

  const workedDays = data.totals.totalDaysActuallyWorked;
  const workedHours = data.totals.totalPrimaryActivityHours
    ?? data.totals.totalProductiveHours
    ?? data.totals.totalGrossHours;
  const hoursPerDay = workedDays > 0 && workedHours && workedHours > 0
    ? workedHours / workedDays
    : 8;

  return (
    <div>
      {data.ranking && <RankingPath ranking={data.ranking} hoursPerDay={hoursPerDay} />}

      <h2>Totais</h2>
      <div className="totals">
        {totals.map(([label, value]) => (
          <div className="total" key={label}>
            <span>{label}</span>
            <strong>{value}</strong>
          </div>
        ))}
      </div>

      {!fromShare && (data.missingVariables?.length ?? 0) > 0 && (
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

      {!fromShare && (data.warnings?.length ?? 0) > 0 && (
        <>
          <h2>Avisos</h2>
          <ul className="warnings">
            {data.warnings?.map((warning) => (
              <li className="warning" key={warning}>{warning}</li>
            ))}
          </ul>
        </>
      )}
    </div>
  );
}
