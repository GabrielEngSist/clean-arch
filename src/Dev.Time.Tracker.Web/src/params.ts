import { emptyForm, type CalculateHoursPayload, type FormState, type HolidayInput, type PeriodInput, type ThemeName } from "./types";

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
  if (!payload) {
    return { ...emptyForm };
  }

  return {
    startDate: payload.startDate ?? "",
    endDate: payload.endDate ?? "",
    location: payload.location ?? "",
    dailyHours: payload.dailyHours?.toString() ?? "",
    weekdays: payload.weekdays ?? "",
    overtimeHours: payload.overtimeHours?.toString() ?? "",
    overtimePeriodicity: payload.overtimePeriodicity ?? "",
    productivityPercent: payload.productivityPercent?.toString() ?? "",
    primaryActivityPercent: payload.primaryActivityPercent?.toString() ?? "",
    vacationDaysPerYear: payload.vacationDaysPerYear?.toString() ?? "",
    includeOptionalHolidays: payload.includeOptionalHolidays ?? true,
    vacationPeriods: formatPeriods(payload.vacationPeriods),
    leavePeriods: formatPeriods(payload.leavePeriods),
    additionalHolidays: formatHolidays(payload.additionalHolidays),
    rankingN: payload.rankingN?.toString() ?? "10",
    rankingP: payload.rankingP?.toString() ?? "2",
    xpPerHour: payload.xpPerHour?.toString() ?? "100"
  };
}

export function formFromSearch(search: string): FormState {
  const params = new URLSearchParams(search);
  const next = { ...emptyForm };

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
