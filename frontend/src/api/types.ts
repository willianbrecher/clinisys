export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export type Role = "Admin" | "Staff" | "Doctor";
export type ThemePreference = "Light" | "Dark" | "System";
export type AppointmentStatus =
  | "Scheduled" | "Confirmed" | "Arrived" | "InProgress" | "Completed" | "Cancelled" | "NoShow";

export type ReminderStatus = "Sending" | "Retrying" | "Sent" | "Failed" | "Skipped";
export type ReminderLanguage = "en-US" | "pt-BR" | "es-ES";

export interface PatientModel {
  id: string;
  fullName: string;
  dateOfBirth: string;
  phone: string;
  email?: string;
  notes?: string;
  isActive: boolean;
  healthPlanId?: string;
  healthPlanName?: string;
  healthPlanNumber?: string;
  receivesReminders: boolean;
}

export interface HealthPlanModel {
  id: string;
  name: string;
  notes?: string;
  isActive: boolean;
}

export interface AppointmentTypeModel {
  id: string;
  name: string;
  defaultDurationMinutes: number;
  color: string;
  isActive: boolean;
}

export interface DoctorModel {
  id: string;
  userId: string;
  fullName: string;
  email?: string;
  specialty: string;
  isActive: boolean;
}

export interface AppointmentModel {
  id: string;
  patientId: string;
  patientName: string;
  doctorId: string;
  doctorName: string;
  startsAt: string;
  durationMinutes: number;
  status: AppointmentStatus;
  notes?: string;
  createdAt: string;
  appointmentTypeId?: string;
  appointmentTypeName?: string;
  appointmentTypeColor?: string;
  reminderStatus?: ReminderStatus | null;
  reminderReason?: string | null;
  reminderUpdatedAt?: string | null;
  arrivedAt?: string | null;
  visitStartedAt?: string | null;
  visitEndedAt?: string | null;
}

export interface WaitingRoomItemModel {
  appointment: AppointmentModel;
  minutes: number;
}

export interface WaitingRoomModel {
  date: string;
  items: WaitingRoomItemModel[];
}

export interface UserModel {
  id: string;
  email?: string;
  fullName: string;
  role: Role;
  themePreference: ThemePreference;
  languagePreference: string;
  isActive: boolean;
}

export interface ClinicSettingsModel {
  id: string;
  openTime: string;
  closeTime: string;
  openDays: string;
  logoBase64?: string;
  timeZoneId: string;
  name: string;
  address: string;
  phone: string;
  remindersEnabled: boolean;
  reminderHoursBefore: number;
  reminderLanguage: ReminderLanguage;
}

export interface WorkingPeriodModel {
  dayOfWeek: number;
  startTime: string;
  endTime: string;
}

export interface TimeOffModel {
  id: string;
  startsAt: string;
  endsAt: string;
  reason?: string;
}

export interface DoctorAvailabilityModel {
  workingPeriods: WorkingPeriodModel[];
  timeOff: TimeOffModel[];
}

export interface AffectedAppointmentModel {
  id: string;
  patientName: string;
  startsAt: string;
  durationMinutes: number;
}

export interface ReportFiguresModel {
  completed: number;
  noShow: number;
  cancelled: number;
  unresolved: number;
  bookedMinutes: number;
  availableMinutes: number;
  /** Rates go from 0 to 1 and are null when there is nothing to divide by. */
  noShowRate: number | null;
  cancellationRate: number | null;
  occupancy: number | null;
}

export interface DoctorReportModel {
  doctorId: string;
  doctorName: string;
  figures: ReportFiguresModel;
}

export interface AppointmentReportModel {
  from: string;
  to: string;
  totals: ReportFiguresModel;
  doctors: DoctorReportModel[];
  unresolved: AppointmentModel[];
}
