import * as yup from "yup";

export const settingsSchema = yup.object({
  openTime: yup.string().required("Open time is required"),
  closeTime: yup.string().required("Close time is required"),
  openDays: yup.string().required(),
  logoBase64: yup.string().optional(),
  name: yup.string().max(200).defined(),
  address: yup.string().max(300).defined(),
  phone: yup.string().max(30).defined(),
  reminderHoursBefore: yup.number()
    .typeError("Must be a whole number from 1 to 168")
    .integer("Must be a whole number from 1 to 168")
    .min(1, "Must be a whole number from 1 to 168")
    .max(168, "Must be a whole number from 1 to 168")
    .required(),
  reminderLanguage: yup.string().oneOf(["en-US", "pt-BR", "es-ES"] as const).required(),
});

export type SettingsFormData = yup.InferType<typeof settingsSchema>;
