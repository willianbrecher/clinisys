import client from "./client";
import type { AppointmentReportModel } from "./types";

export const getAppointmentReport = (params: { from: string; to: string; doctorId?: string }) =>
  client.get<AppointmentReportModel>("/api/reports/appointments", { params }).then((r) => r.data);
