import type { CalculateHoursPayload, CalculationResult } from "./types";

async function readError(response: Response): Promise<string> {
  try {
    const body = await response.json() as { error?: string };
    return body.error || "Não foi possível completar a solicitação.";
  } catch {
    return "Não foi possível completar a solicitação.";
  }
}

export async function calculateHours(payload: CalculateHoursPayload): Promise<CalculationResult> {
  const response = await fetch("/api/calculate-hours", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload)
  });

  const data = await response.json() as CalculationResult & { error?: string };
  if (!response.ok) {
    throw new Error(data.error || "Não foi possível calcular.");
  }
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
