export function shieldSrc(index: number): string {
  const safe = Math.min(13, Math.max(0, index));
  return `/shields/${String(safe).padStart(2, "0")}.png`;
}
