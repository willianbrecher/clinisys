import type { DoctorAvailabilityModel, TimeOffModel, WorkingPeriodModel } from "@/api/types";
import { addDays, toLocalDateString } from "@/lib/date";

export type AvailabilityProblem = "not-working" | "time-off";

/** Mirrors the backend's DoctorAvailabilityPolicy. Returns null while availability is unknown. */
export function findAvailabilityProblem(
  startsAt: string, durationMinutes: number, availability: DoctorAvailabilityModel | null,
): AvailabilityProblem | null {
  const start = new Date(startsAt);
  if (!availability || Number.isNaN(start.getTime())) return null;
  const end = new Date(start.getTime() + durationMinutes * 60000);
  const date = toLocalDateString(start);

  const { workingPeriods, timeOff } = availability;
  const works = workingPeriods.length === 0 || periodsOn(workingPeriods, start.getDay()).some((p) =>
    start >= new Date(`${date}T${p.startTime}`) && end <= new Date(`${date}T${p.endTime}`));
  if (!works) return "not-working";

  return timeOff.some((o) => start < new Date(o.endsAt) && end > new Date(o.startsAt)) ? "time-off" : null;
}

/** True if the doctor can't be booked at any time on a "YYYY-MM-DD" date. */
export function isUnavailableAllDay(date: string, availability: DoctorAvailabilityModel | null): boolean {
  if (!availability) return false;
  const { workingPeriods, timeOff } = availability;
  const day = new Date(`${date}T00:00:00`).getDay();
  if (workingPeriods.length > 0 && periodsOn(workingPeriods, day).length === 0) return true;

  const dayStart = `${date}T00:00:00`;
  const dayEnd = `${addDays(date, 1)}T00:00:00`;
  return timeOff.some((o) => o.startsAt <= dayStart && o.endsAt >= dayEnd);
}

export function periodsOn(periods: WorkingPeriodModel[], dayOfWeek: number): WorkingPeriodModel[] {
  return periods.filter((p) => p.dayOfWeek === dayOfWeek);
}

/** True if time off starts and ends at midnight, so it covers whole days. */
export function coversWholeDays(timeOff: Pick<TimeOffModel, "startsAt" | "endsAt">): boolean {
  return timeOff.startsAt.endsWith("T00:00:00") && timeOff.endsAt.endsWith("T00:00:00");
}
