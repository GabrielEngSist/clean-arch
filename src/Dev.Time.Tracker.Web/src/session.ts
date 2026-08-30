import type { CalculationResult, FormState } from "./types";

const LAST_SESSION_KEY = "dtt-last-session";

export type LastSession = {
  form: FormState;
  result: CalculationResult;
};

export function rememberSession(form: FormState, result: CalculationResult): void {
  try {
    window.localStorage.setItem(LAST_SESSION_KEY, JSON.stringify({ form, result }));
  } catch {
    // Quota or private mode — the service worker cache still keeps the app shell.
  }
}

export function recallSession(): LastSession | null {
  try {
    const raw = window.localStorage.getItem(LAST_SESSION_KEY);
    if (!raw) {
      return null;
    }
    const parsed = JSON.parse(raw) as LastSession;
    if (!parsed?.form || !parsed.result) {
      return null;
    }
    return parsed;
  } catch {
    return null;
  }
}
