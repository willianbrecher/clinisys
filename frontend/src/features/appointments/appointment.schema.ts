import * as yup from "yup";
import { isWithinOpenHours } from "./clinicHours";
import { findAvailabilityProblem } from "./doctorAvailability";
import type { ClinicSettingsModel, DoctorAvailabilityModel } from "@/api/types";

export function buildAppointmentSchema(
  clinicSettings: ClinicSettingsModel | null, availability: DoctorAvailabilityModel | null,
) {
  return yup.object({
    patientId: yup.string().required("Patient is required").uuid(),
    doctorId: yup.string().required("Doctor is required").uuid(),
    startsAt: yup.string().required("Start date/time is required")
      .test("future", "Start date/time must be in the future",
        (value) => !value || new Date(value) > new Date())
      .test("open-hours", "Selected time is outside clinic open hours", function (value) {
        if (!value) return true;
        return isWithinOpenHours(value, this.parent.durationMinutes ?? 0, clinicSettings);
      })
      .test("not-working", "The doctor does not work at that time", function (value) {
        return findAvailabilityProblem(value, this.parent.durationMinutes ?? 0, availability) !== "not-working";
      })
      .test("time-off", "The doctor is on time off at that time", function (value) {
        return findAvailabilityProblem(value, this.parent.durationMinutes ?? 0, availability) !== "time-off";
      }),
    durationMinutes: yup.number().min(5).max(480).required("Duration is required"),
    notes: yup.string().optional(),
    appointmentTypeId: yup.string().optional(),
  });
}

export const statusSchema = yup.object({
  status: yup.string().oneOf(["Scheduled","Confirmed","Arrived","InProgress","Completed","Cancelled","NoShow"]).required(),
});

export type AppointmentFormData = yup.InferType<ReturnType<typeof buildAppointmentSchema>>;
export type StatusFormData = yup.InferType<typeof statusSchema>;
