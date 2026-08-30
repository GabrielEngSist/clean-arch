import { defaultForm, type CalculateHoursPayload, type FormState, type HolidayInput, type PeriodInput, type ThemeName } from "./types";

export const WEEKDAY_OPTIONS = [
  { token: "dom", label: "Dom" },
  { token: "seg", label: "Seg" },
  { token: "ter", label: "Ter" },
  { token: "qua", label: "Qua" },
  { token: "qui", label: "Qui" },
  { token: "sex", label: "Sex" },
  { token: "sab", label: "Sáb" }
] as const;

const WEEKDAY_ALIASES: Record<string, string> = {
  dom: "dom", domingo: "dom", sunday: "dom", sun: "dom", "0": "dom",
  seg: "seg", segunda: "seg", "segunda-feira": "seg", monday: "seg", mon: "seg", "1": "seg",
  ter: "ter", terca: "ter", "terca-feira": "ter", tuesday: "ter", tue: "ter", "2": "ter",
  qua: "qua", quarta: "qua", "quarta-feira": "qua", wednesday: "qua", wed: "qua", "3": "qua",
  qui: "qui", quinta: "qui", "quinta-feira": "qui", thursday: "qui", thu: "qui", "4": "qui",
  sex: "sex", sexta: "sex", "sexta-feira": "sex", friday: "sex", fri: "sex", "5": "sex",
  sab: "sab", sabado: "sab", saturday: "sab", sat: "sab", "6": "sab"
};

const WEEKDAY_ORDER: string[] = WEEKDAY_OPTIONS.map((option) => option.token);

export function parseWeekdayTokens(value: string): string[] {
  const prepared = value
    .normalize("NFD")
    .replace(/\p{M}/gu, "")
    .toLowerCase()
    .trim();

  if (!prepared || prepared === "uteis" || prepared === "dias uteis" || prepared === "weekdays") {
    return ["seg", "ter", "qua", "qui", "sex"];
  }

  const selected = new Set<string>();
  for (const part of prepared.split(/[,;/|\s]+/).filter(Boolean)) {
    if (part.includes("-") && !part.startsWith("-")) {
      const [from, to] = part.split("-");
      const start = WEEKDAY_ALIASES[from];
      const end = WEEKDAY_ALIASES[to];
      if (start && end) {
        const startIndex = WEEKDAY_ORDER.indexOf(start);
        const endIndex = WEEKDAY_ORDER.indexOf(end);
        for (let index = startIndex; index !== endIndex; index = (index + 1) % 7) {
          selected.add(WEEKDAY_ORDER[index]);
        }
        selected.add(end);
      }
      continue;
    }

    const token = WEEKDAY_ALIASES[part];
    if (token) {
      selected.add(token);
    }
  }

  return WEEKDAY_ORDER.filter((token) => selected.has(token));
}

export function formatWeekdayTokens(tokens: string[]): string {
  return WEEKDAY_ORDER.filter((token) => tokens.includes(token)).join(", ");
}

const KEYS: (keyof FormState)[] = [
  "startDate",
  "endDate",
  "location",
  "dailyHours",
  "weekdays",
  "overtimeHours",
  "overtimePeriodicity",
  "productivityPercent",
  "primaryActivityPercent",
  "vacationDaysPerYear",
  "includeOptionalHolidays",
  "vacationPeriods",
  "leavePeriods",
  "additionalHolidays",
  "rankingN",
  "rankingP",
  "xpPerHour"
];

export function parsePeriods(text: string): PeriodInput[] {
  return text
    .split(/\n|;/)
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => {
      const [start, end, reason] = line.split(":").map((part) => part.trim());
      return { start, end, reason: reason || null };
    });
}

export function parseHolidays(text: string): HolidayInput[] {
  return text
    .split(/\n|;/)
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => {
      const [date, ...remainder] = line.split(":");
      return { date: date.trim(), name: remainder.join(":").trim() || "Feriado informado" };
    });
}

export function formatPeriods(periods?: PeriodInput[] | null): string {
  return (periods ?? [])
    .map((period) => [period.start, period.end, period.reason].filter(Boolean).join(":"))
    .join("\n");
}

export function formatHolidays(holidays?: HolidayInput[] | null): string {
  return (holidays ?? [])
    .map((holiday) => [holiday.date, holiday.name].filter(Boolean).join(":"))
    .join("\n");
}

function emptyToNull(value: string): string | null {
  return value.trim() === "" ? null : value;
}

function toNumber(value: string): number | null {
  if (value.trim() === "") {
    return null;
  }
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : null;
}

export function toPayload(form: FormState): CalculateHoursPayload {
  return {
    startDate: emptyToNull(form.startDate),
    endDate: emptyToNull(form.endDate),
    location: emptyToNull(form.location),
    dailyHours: toNumber(form.dailyHours),
    weekdays: emptyToNull(form.weekdays),
    overtimeHours: toNumber(form.overtimeHours),
    overtimePeriodicity: emptyToNull(form.overtimePeriodicity),
    productivityPercent: toNumber(form.productivityPercent),
    primaryActivityPercent: toNumber(form.primaryActivityPercent),
    vacationDaysPerYear: toNumber(form.vacationDaysPerYear),
    includeOptionalHolidays: form.includeOptionalHolidays,
    vacationPeriods: parsePeriods(form.vacationPeriods),
    leavePeriods: parsePeriods(form.leavePeriods),
    additionalHolidays: parseHolidays(form.additionalHolidays),
    rankingN: toNumber(form.rankingN),
    rankingP: toNumber(form.rankingP),
    xpPerHour: toNumber(form.xpPerHour)
  };
}

export function formFromPayload(payload: Partial<CalculateHoursPayload> | null | undefined): FormState {
  const defaults = defaultForm();
  if (!payload) {
    return defaults;
  }

  return {
    startDate: payload.startDate ?? defaults.startDate,
    endDate: payload.endDate ?? defaults.endDate,
    location: payload.location ?? defaults.location,
    dailyHours: payload.dailyHours?.toString() ?? defaults.dailyHours,
    weekdays: payload.weekdays ?? defaults.weekdays,
    overtimeHours: payload.overtimeHours?.toString() ?? "",
    overtimePeriodicity: payload.overtimePeriodicity ?? "",
    productivityPercent: payload.productivityPercent?.toString() ?? defaults.productivityPercent,
    primaryActivityPercent: payload.primaryActivityPercent?.toString() ?? defaults.primaryActivityPercent,
    vacationDaysPerYear: payload.vacationDaysPerYear?.toString() ?? defaults.vacationDaysPerYear,
    includeOptionalHolidays: payload.includeOptionalHolidays ?? true,
    vacationPeriods: formatPeriods(payload.vacationPeriods),
    leavePeriods: formatPeriods(payload.leavePeriods),
    additionalHolidays: formatHolidays(payload.additionalHolidays),
    rankingN: payload.rankingN?.toString() ?? defaults.rankingN,
    rankingP: payload.rankingP?.toString() ?? defaults.rankingP,
    xpPerHour: payload.xpPerHour?.toString() ?? defaults.xpPerHour
  };
}

export function formFromSearch(search: string): FormState {
  const params = new URLSearchParams(search);
  const next = defaultForm();

  for (const key of KEYS) {
    if (!params.has(key)) {
      continue;
    }
    const value = params.get(key) ?? "";
    if (key === "includeOptionalHolidays") {
      next.includeOptionalHolidays = value !== "0" && value !== "false";
    } else {
      next[key] = value;
    }
  }

  return next;
}

export function searchFromForm(form: FormState, theme?: ThemeName): string {
  const params = new URLSearchParams();

  for (const key of KEYS) {
    const value = form[key];
    if (key === "includeOptionalHolidays") {
      params.set(key, form.includeOptionalHolidays ? "1" : "0");
      continue;
    }
    if (typeof value === "string" && value.trim() !== "") {
      params.set(key, value);
    }
  }

  if (theme) {
    params.set("theme", theme);
  }

  const query = params.toString();
  return query ? `?${query}` : "";
}

export function themeFromSearch(search: string): ThemeName | null {
  const theme = new URLSearchParams(search).get("theme");
  return theme === "dark" || theme === "light" ? theme : null;
}

export function formHasRequiredDates(form: FormState): boolean {
  return form.startDate !== "" && form.endDate !== "";
}
