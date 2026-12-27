import * as yup from "yup";

// Messages are translation keys.
export const appointmentTypeSchema = yup.object({
  name: yup.string().trim().required("appointmentTypes.nameRequired").max(100, "appointmentTypes.nameTooLong"),
  defaultDurationMinutes: yup.number()
    .typeError("appointmentTypes.invalidDuration")
    .required("appointmentTypes.invalidDuration")
    .integer("appointmentTypes.invalidDuration")
    .min(5, "appointmentTypes.invalidDuration")
    .max(480, "appointmentTypes.invalidDuration"),
  color: yup.string().required("appointmentTypes.colorRequired"),
  isActive: yup.boolean().required(),
});

export type AppointmentTypeFormData = yup.InferType<typeof appointmentTypeSchema>;
