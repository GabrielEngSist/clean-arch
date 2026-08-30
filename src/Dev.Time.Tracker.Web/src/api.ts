import type { CalculateHoursPayload, CalculationResult } from "./types";

const CALC_CACHE_KEY = "dtt-calc-cache";

function cacheKey(payload: CalculateHoursPayload): string {
  return JSON.stringify(payload);
}

function rememberCalculation(payload: CalculateHoursPayload, result: CalculationResult): void {
  try {
    window.localStorage.setItem(CALC_CACHE_KEY, JSON.stringify({ key: cacheKey(payload), result }));
  } catch {
    // Ignore storage failures; the service worker may still have a cached response.
  }
}

function recallCalculation(payload: CalculateHoursPayload): CalculationResult | null {
  try {
    const raw = window.localStorage.getItem(CALC_CACHE_KEY);
    if (!raw) {
      return null;
    }
    const parsed = JSON.parse(raw) as { key?: string; result?: CalculationResult };
    return parsed.key === cacheKey(payload) ? parsed.result ?? null : null;
  } catch {
    return null;
  }
}

async function readError(response: Response): Promise<string> {
  try {
    const body = await response.json() as { error?: string };
    return body.error || "Não foi possível completar a solicitação.";
  } catch {
    return "Não foi possível completar a solicitação.";
  }
}

export async function calculateHours(payload: CalculateHoursPayload): Promise<CalculationResult> {
  let response: Response;
  try {
    response = await fetch("/api/calculate-hours", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });
  } catch (error) {
    const cached = recallCalculation(payload);
    if (cached) {
      return cached;
    }
    throw error;
  }

  const data = await response.json() as CalculationResult & { error?: string };
  if (!response.ok) {
    throw new Error(data.error || "Não foi possível calcular.");
  }
  rememberCalculation(payload, data);
  return data;
}

export async function createShare(payload: CalculateHoursPayload): Promise<{ id: string; path: string }> {
  const response = await fetch("/api/shares", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload)
  });

  if (!response.ok) {
    throw new Error(await readError(response));
  }

  return await response.json() as { id: string; path: string };
}

export async function getShare(id: string): Promise<CalculateHoursPayload> {
  const response = await fetch(`/api/shares/${encodeURIComponent(id)}`);
  if (response.status === 404) {
    throw new Error("Este link curto não foi encontrado.");
  }
  if (!response.ok) {
    throw new Error(await readError(response));
  }
  return await response.json() as CalculateHoursPayload;
}
