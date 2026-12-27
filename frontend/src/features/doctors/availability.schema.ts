import * as yup from "yup";
import type { WorkingPeriodModel } from "@/api/types";
import { addDays } from "@/lib/date";

export const MAX_RANGE_DAYS = 366;

const DAY_MS = 24 * 60 * 60 * 1000;

/** Turns the form's values into the range the API expects, whose end is exclusive. */
export function toTimeOffRange({ allDay, start, end }: { allDay: boolean; start: string; end: string }) {
  return allDay
    ? { startsAt: `${start}T00:00:00`, endsAt: `${addDays(end, 1)}T00:00:00` }
    : { startsAt: `${start}:00`, endsAt: `${end}:00` };
}

// Messages are translation keys.
export const timeOffSchema = yup.object({
  allDay: yup.boolean().required(),
  start: yup.string().required("availability.required"),
  end: yup.string().required("availability.required")
    .test("range", "availability.invalidRange", function (end) {
      const { allDay, start } = this.parent;
      if (!start || !end) return true;
      const range = toTimeOffRange({ allDay, start, end });
      // Compared as UTC so a daylight saving change doesn't alter the length.
      const length = Date.parse(`${range.endsAt}Z`) - Date.parse(`${range.startsAt}Z`);
      return length > 0 && length <= MAX_RANGE_DAYS * DAY_MS;
    }),
  reason: yup.string().max(200, "availability.reasonTooLong").default(""),
});

export type TimeOffFormData = yup.InferType<typeof timeOffSchema>;

/** Returns the translation key of the first problem in a day's periods, if any. */
export function findDayProblem(periods: WorkingPeriodModel[]): string | null {
  if (periods.some((p) => !p.startTime || !p.endTime || p.startTime >= p.endTime)) {
    return "availability.invalidPeriod";
  }
  const ordered = [...periods].sort((a, b) => a.startTime.localeCompare(b.startTime));
  return ordered.some((p, i) => i > 0 && p.startTime <= ordered[i - 1].endTime)
    ? "availability.overlappingPeriods"
    : null;
}
