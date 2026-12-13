import type { Cooldown } from "@/shared/api/schemas.ts";

export function pausedUntil(cooldown: Cooldown | null, now: number): string | null {
  const until = cooldown?.until ?? null;
  return until !== null && Date.parse(until) > now ? until : null;
}
