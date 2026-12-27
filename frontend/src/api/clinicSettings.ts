import client from "./client";
import type { ClinicSettingsModel, ReminderLanguage } from "./types";

export const getClinicSettings = () =>
  client.get<ClinicSettingsModel>("/api/clinic-settings").then((r) => r.data);

export const updateClinicSettings = (data: {
  openTime: string; closeTime: string; openDays: string; logoBase64?: string | null; timeZoneId?: string;
  name: string; address: string; phone: string;
  remindersEnabled: boolean; reminderHoursBefore: number; reminderLanguage: ReminderLanguage;
}) => client.put("/api/clinic-settings", data);
