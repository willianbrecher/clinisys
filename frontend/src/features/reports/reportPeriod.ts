import { addDays } from "@/lib/date";

export const PRESETS = ["last7", "last30", "lastMonth", "custom"] as const;
export type Preset = (typeof PRESETS)[number];

/** Dates as "YYYY-MM-DD", both included. */
export interface Period {
  from: string;
  to: string;
}

const MAX_DAYS = 366;

export function isPreset(value: string | null): value is Preset {
  return PRESETS.includes(value as Preset);
}

export function presetPeriod(preset: Exclude<Preset, "custom">, today: string): Period {
  if (preset === "lastMonth") {
    const to = addDays(`${today.slice(0, 7)}-01`, -1);
    return { from: `${to.slice(0, 7)}-01`, to };
  }
  return { from: addDays(today, preset === "last7" ? -7 : -30), to: addDays(today, -1) };
}

/** Mirrors the backend's rules, so that a date still being typed isn't requested. */
export function isValidPeriod({ from, to }: Period, today: string): boolean {
  const [start, end] = [from, to].map((date) => Date.parse(`${date}T00:00:00Z`));
  return start <= end && end - start < MAX_DAYS * 86_400_000 && to < today;
}
