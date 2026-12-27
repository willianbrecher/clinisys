import client from "./client";
import type { AppointmentTypeModel } from "./types";

export type AppointmentTypeData = Omit<AppointmentTypeModel, "id" | "isActive">;

export const getAppointmentTypes = (includeInactive = false) =>
  client.get<AppointmentTypeModel[]>("/api/appointment-types", { params: { includeInactive } }).then((r) => r.data);

export const createAppointmentType = (data: AppointmentTypeData) =>
  client.post<{ id: string }>("/api/appointment-types", data).then((r) => r.data.id);

export const updateAppointmentType = (id: string, data: AppointmentTypeData & { isActive: boolean }) =>
  client.put(`/api/appointment-types/${id}`, data);
