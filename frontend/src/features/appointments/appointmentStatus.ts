import type { AppointmentModel, AppointmentStatus, Role } from "@/api/types";

export const STATUS_COLORS: Record<AppointmentStatus, string> = {
  Scheduled: "#3b82f6",
  Confirmed: "#10b981",
  Arrived: "#7c3aed",
  InProgress: "#0e7490",
  Completed: "#6b7280",
  Cancelled: "#ef4444",
  NoShow: "#f59e0b",
};

const ALLOWED_CHANGES: Record<AppointmentStatus, AppointmentStatus[]> = {
  Scheduled: ["Confirmed", "Arrived", "InProgress", "Completed", "Cancelled", "NoShow"],
  Confirmed: ["Arrived", "InProgress", "Completed", "Cancelled", "NoShow"],
  Arrived: ["InProgress", "Completed", "Cancelled"],
  InProgress: ["Completed"],
  Completed: [],
  Cancelled: [],
  NoShow: [],
};

/** The statuses an appointment can change to, given the clinic's current date ("YYYY-MM-DD"). */
export function allowedStatuses(appointment: AppointmentModel, clinicDate: string | undefined): AppointmentStatus[] {
  const isToday = appointment.startsAt.slice(0, 10) === clinicDate;
  return ALLOWED_CHANGES[appointment.status].filter((s) => isToday || (s !== "Arrived" && s !== "InProgress"));
}

export function canUndo(status: AppointmentStatus, role: Role): boolean {
  return status === "InProgress" || (status === "Arrived" && role !== "Doctor");
}
