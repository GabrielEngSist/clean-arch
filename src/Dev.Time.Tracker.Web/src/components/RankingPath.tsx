import { useState, type CSSProperties } from "react";
import { shieldSrc } from "../ranks";
import type { RankingResult, RankingTableRow } from "../types";

function crestStyle(index: number, extra?: CSSProperties): CSSProperties {
  const safe = Math.min(13, Math.max(0, index));
  return {
    ...extra,
    WebkitMaskImage: `url("${shieldSrc(safe)}")`,
    maskImage: `url("${shieldSrc(safe)}")`,
    background: `var(--crest-${safe})`
  };
}

const WORKDAYS_PER_MONTH = 22;
const MONTHS_PER_YEAR = 12;

function fmtNumber(value: number, digits = 2): string {
  return value.toLocaleString("pt-BR", { minimumFractionDigits: 0, maximumFractionDigits: digits });
}

function fmtXp(value: number | null | undefined): string {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return "não calculado";
  }
  return fmtNumber(value, 0);
}

function durationFromHours(hours: number, hoursPerDay: number): { years: number; months: number; days: number } {
  const dayLength = hoursPerDay > 0 ? hoursPerDay : 8;
  const totalDays = Math.max(0, hours) / dayLength;
  const daysPerYear = WORKDAYS_PER_MONTH * MONTHS_PER_YEAR;
  const years = Math.floor(totalDays / daysPerYear);
  const afterYears = totalDays - years * daysPerYear;
  const months = Math.floor(afterYears / WORKDAYS_PER_MONTH);
  const days = afterYears - months * WORKDAYS_PER_MONTH;
  return { years, months, days };
}

function formatDuration(hours: number, hoursPerDay: number): string {
  const { years, months, days } = durationFromHours(hours, hoursPerDay);
  const parts: string[] = [];
  if (years > 0) {
    parts.push(`${years} ${years === 1 ? "ano" : "anos"}`);
  }
  if (months > 0) {
    parts.push(`${months} ${months === 1 ? "mês" : "meses"}`);
  }
  const roundedDays = Math.round(days * 10) / 10;
  if (roundedDays > 0 || parts.length === 0) {
    parts.push(`${fmtNumber(roundedDays, 1)} ${roundedDays === 1 ? "dia" : "dias"}`);
  }
  if (parts.length === 1) {
    return parts[0];
  }
  return `${parts.slice(0, -1).join(", ")} e ${parts[parts.length - 1]}`;
}

function Crest({ index, className }: { index: number; className?: string }) {
  return (
    <span className={className ? `crest ${className}` : "crest"} style={crestStyle(index)} aria-hidden />
  );
}

function rowTitle(row: RankingTableRow): string {
  return row.ranking || row.title || "";
}

function RankTip({ lines }: { lines: string[] }) {
  return (
    <div className="path-tip" role="tooltip">
      {lines.map((line) => (
        <p key={line}>{line}</p>
      ))}
    </div>
  );
}

export function RankingPath({
  ranking,
  hoursPerDay = 8
}: {
  ranking: RankingResult;
  hoursPerDay?: number;
}) {
  const table = [...(ranking.table ?? [])].sort((a, b) => b.index - a.index);
  const lockedCount = table.filter((row) => row.index > ranking.index).length;
  const lockedPct = table.length === 0 ? 0 : ((lockedCount + 0.5) / table.length) * 100;
  const current = table.find((row) => row.index === ranking.index);
  const currentXp = current?.minimumXp ?? ranking.currentRankingXp;
  const playedHours = ranking.playedHours ?? ranking.hours ?? 0;
  const [openTip, setOpenTip] = useState<number | "now" | null>(null);
  const currentTip = [
    `${fmtXp(ranking.totalXp)} XP atuais`,
    `${fmtNumber(playedHours)} horas trabalhadas`,
    formatDuration(playedHours, hoursPerDay)
  ];

  function showTip(id: number | "now") {
    setOpenTip(id);
  }

  function hideTip(id: number | "now") {
    setOpenTip((current) => (current === id ? null : current));
  }

  return (
    <div className="ranking-path">
      <div
        className="rank-now"
        style={{ "--crest-glow": `var(--crest-${ranking.index})` } as CSSProperties}
        onMouseEnter={() => showTip("now")}
        onMouseLeave={() => hideTip("now")}
        onClick={() => setOpenTip((current) => (current === "now" ? null : "now"))}
      >
        <span className="rank-band" aria-hidden />
        <Crest index={ranking.index} className="crest-hero" />
        <strong>{ranking.title}</strong>
        <span>{fmtXp(currentXp)} XP</span>
        {openTip === "now" && <RankTip lines={currentTip} />}
      </div>

      <ol className="path-list" style={{ "--locked-pct": `${lockedPct}%` } as CSSProperties}>
        <span className="path-rail" aria-hidden />
        {table.map((row) => {
          const state = row.index < ranking.index ? "passed" : row.index === ranking.index ? "current" : "locked";
          const tip = state === "current"
            ? currentTip
            : [
                `${fmtNumber(row.minimumHours)} horas`,
                formatDuration(row.minimumHours, hoursPerDay)
              ];

          return (
            <li
              key={row.index}
              className={`path-item is-${state}`}
              style={{ "--crest-glow": `var(--crest-${row.index})` } as CSSProperties}
              onMouseEnter={() => showTip(row.index)}
              onMouseLeave={() => hideTip(row.index)}
              onClick={() => setOpenTip((current) => (current === row.index ? null : row.index))}
            >
              {state === "current" && <span className="rank-band" aria-hidden />}
              <div className="path-tip-slot">
                {openTip === row.index && <RankTip lines={tip} />}
              </div>
              <div className="crest-slot">
                <Crest index={row.index} />
              </div>
              <div>
                <strong>{rowTitle(row)}</strong>
                <span>{fmtXp(row.minimumXp)} XP</span>
              </div>
            </li>
          );
        })}
      </ol>
    </div>
  );
}
