export type ThemeName = "dark" | "light";

export type PeriodInput = {
  start: string;
  end: string;
  reason: string | null;
};

export type HolidayInput = {
  date: string;
  name: string;
};

export type FormState = {
  startDate: string;
  endDate: string;
  location: string;
  dailyHours: string;
  weekdays: string;
  overtimeHours: string;
  overtimePeriodicity: string;
  productivityPercent: string;
  primaryActivityPercent: string;
  vacationDaysPerYear: string;
  includeOptionalHolidays: boolean;
  vacationPeriods: string;
  leavePeriods: string;
  additionalHolidays: string;
  rankingN: string;
  rankingP: string;
  xpPerHour: string;
};

export type CalculateHoursPayload = {
  startDate: string | null;
  endDate: string | null;
  location: string | null;
  dailyHours: number | null;
  weekdays: string | null;
  overtimeHours: number | null;
  overtimePeriodicity: string | null;
  productivityPercent: number | null;
  primaryActivityPercent: number | null;
  vacationDaysPerYear: number | null;
  includeOptionalHolidays: boolean;
  vacationPeriods: PeriodInput[];
  leavePeriods: PeriodInput[];
  additionalHolidays: HolidayInput[];
  rankingN: number | null;
  rankingP: number | null;
  xpPerHour: number | null;
};

export type MissingVariable = {
  name: string;
  description: string;
  impact?: string;
  parameterizedFormula?: string;
};

export type CalculationStep = {
  number: number;
  title: string;
  description: string;
  value: number | null;
  unit?: string;
  details?: string[];
};

export type HolidayRow = {
  date: string;
  name: string;
  scope: string;
  fellOnWorkday: boolean;
  optional: boolean;
};

export type RankingTableRow = {
  ranking: string;
  title?: string;
  index: number;
  minimumHours: number;
  minimumXp: number;
  achievedAt?: string | null;
};

export type RankingResult = {
  title: string;
  index: number;
  playedHours?: number;
  hours?: number;
  hoursUsedFrom: string;
  totalXp: number;
  hmax: number;
  progressInRanking: number;
  progressToImmortal: number;
  currentRankingXp: number;
  nextRankingXp: number | null;
  remainingXp: number;
  remainingHours: number;
  nextTitle: string | null;
  excessXp: number;
  isImmortal: boolean;
  table?: RankingTableRow[];
};

export type CalculationResult = {
  missingVariables?: MissingVariable[];
  warnings?: string[];
  steps?: CalculationStep[];
  holidays?: HolidayRow[];
  totals: {
    totalPossibleWorkdays: number;
    totalDaysActuallyWorked: number;
    totalRegularHours: number | null;
    totalOvertimeHours: number | null;
    totalGrossHours: number | null;
    totalProductiveHours: number | null;
    totalPrimaryActivityHours: number | null;
  };
  ranking?: RankingResult | null;
  report?: string;
};

export function todayIso(): string {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

export function defaultForm(): FormState {
  const today = todayIso();
  return {
    startDate: today,
    endDate: today,
    location: "Belo Horizonte, MS, Brasil",
    dailyHours: "8",
    weekdays: "seg, ter, qua, qui, sex",
    overtimeHours: "",
    overtimePeriodicity: "",
    productivityPercent: "70",
    primaryActivityPercent: "80",
    vacationDaysPerYear: "30",
    includeOptionalHolidays: true,
    vacationPeriods: "",
    leavePeriods: "",
    additionalHolidays: "",
    rankingN: "10",
    rankingP: "2",
    xpPerHour: "100"
  };
}

export const exampleForm: FormState = {
  ...defaultForm(),
  startDate: "2020-01-15",
  endDate: "2024-12-31",
  location: "São Paulo, SP, Brasil",
  overtimeHours: "2",
  overtimePeriodicity: "week"
};
