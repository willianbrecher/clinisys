import client from "./client";
import type { AffectedAppointmentModel, DoctorAvailabilityModel, WorkingPeriodModel } from "./types";

const base = (doctorId: string) => `/api/doctors/${doctorId}/availability`;

export const getDoctorAvailability = (doctorId: string, from: string, to: string) =>
  client.get<DoctorAvailabilityModel>(base(doctorId), { params: { from, to } }).then((r) => r.data);

export const replaceWorkingPeriods = (doctorId: string, periods: WorkingPeriodModel[]) =>
  client.put(`${base(doctorId)}/working-periods`, { periods });

export const getAffectedAppointments = (doctorId: string, startsAt: string, endsAt: string) =>
  client.get<AffectedAppointmentModel[]>(`${base(doctorId)}/time-off/affected`, { params: { startsAt, endsAt } })
    .then((r) => r.data);

export const createTimeOff = (doctorId: string, data: { startsAt: string; endsAt: string; reason?: string }) =>
  client.post<{ id: string }>(`${base(doctorId)}/time-off`, data).then((r) => r.data.id);

export const deleteTimeOff = (doctorId: string, id: string) =>
  client.delete(`${base(doctorId)}/time-off/${id}`);
