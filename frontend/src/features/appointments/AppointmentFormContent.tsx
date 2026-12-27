import { useEffect, useMemo, useState } from "react";
import { useParams, useLocation, useOutletContext } from "react-router-dom";
import { useForm, type Resolver } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { getDoctors } from "@/api/doctors";
import { getAppointmentTypes } from "@/api/appointmentTypes";
import { getClinicSettings } from "@/api/clinicSettings";
import { getDoctorAvailability } from "@/api/doctorAvailability";
import { createAppointment, rescheduleAppointment, undoAppointmentStatus, updateAppointmentStatus } from "@/api/appointments";
import { PatientSearch } from "./PatientSearch";
import { buildAppointmentSchema, statusSchema, type AppointmentFormData, type StatusFormData } from "./appointment.schema";
import { ReminderResult } from "./ReminderResult";
import { VisitTimes } from "./VisitTimes";
import { allowedStatuses, canUndo } from "./appointmentStatus";
import { findAvailabilityProblem, periodsOn } from "./doctorAvailability";
import type {
  AppointmentModel, DoctorModel, AppointmentStatus, ClinicSettingsModel, DoctorAvailabilityModel,
  AppointmentTypeModel,
} from "@/api/types";
import { useAuth } from "@/auth/AuthContext";
import type { ModalContext } from "@/types/modal";
import { getApiErrorMessage } from "@/lib/apiError";
import { addDays, dateInTimeZone } from "@/lib/date";

export function AppointmentFormContent() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const { pathname, state } = useLocation();
  const { role, doctorId } = useAuth();
  const { onClose, onSaved } = useOutletContext<ModalContext>();

  const isDetail = pathname.endsWith("/detail");
  const appointment: AppointmentModel | undefined = state?.appointment;
  const defaultStartsAt: string | undefined = state?.defaultStartsAt;
  const defaultDoctorId: string | undefined = state?.defaultDoctorId;
  const isEdit = !!id;

  const [doctors, setDoctors] = useState<DoctorModel[]>([]);
  const [types, setTypes] = useState<AppointmentTypeModel[]>([]);
  const [optionsLoaded, setOptionsLoaded] = useState(false);
  const [clinicSettings, setClinicSettings] = useState<ClinicSettingsModel | null>(null);

  const [undoing, setUndoing] = useState(false);
  const [availability, setAvailability] = useState<DoctorAvailabilityModel | null>(null);

  const appointmentSchema = useMemo(
    () => buildAppointmentSchema(clinicSettings, availability), [clinicSettings, availability]);

  const { register, control, handleSubmit, reset, watch, getValues, setValue, trigger, getFieldState, formState: { errors, isSubmitting } } = useForm<AppointmentFormData>({
    resolver: yupResolver(appointmentSchema) as unknown as Resolver<AppointmentFormData>,
  });

  const pad = (n: number) => String(n).padStart(2, "0");
  const now = new Date();
  const minStartsAt = `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}T${pad(now.getHours())}:${pad(now.getMinutes())}`;
  const startsAtDate = watch("startsAt")?.slice(0, 10);
  const maxStartsAt = startsAtDate && clinicSettings ? `${startsAtDate}T${clinicSettings.closeTime}` : undefined;

  const checkedDoctorId = appointment?.doctorId ?? watch("doctorId");
  const availabilityProblem = findAvailabilityProblem(watch("startsAt"), Number(watch("durationMinutes")), availability);
  const dayPeriods = availability && startsAtDate
    ? periodsOn(availability.workingPeriods, new Date(`${startsAtDate}T00:00:00`).getDay())
    : [];

  // The list leaves out inactive doctors and stops at 100.
  const doctorOptions: Pick<DoctorModel, "id" | "fullName">[] = appointment
    ? [{ id: appointment.doctorId, fullName: appointment.doctorName }]
    : doctors.filter((d) => role !== "Doctor" || d.id === doctorId);

  const clinicDate = clinicSettings ? dateInTimeZone(clinicSettings.timeZoneId) : undefined;
  const statusOptions = appointment ? [appointment.status, ...allowedStatuses(appointment, clinicDate)] : [];

  const currentTypeId = appointment?.appointmentTypeId;
  const typeOptions: Pick<AppointmentTypeModel, "id" | "name">[] =
    currentTypeId && !types.some((type) => type.id === currentTypeId)
      ? [...types, { id: currentTypeId, name: appointment.appointmentTypeName ?? "" }]
      : types;

  const fillDuration = (typeId: string) => {
    const type = types.find((x) => x.id === typeId);
    if (!type) return;
    setValue("durationMinutes", type.defaultDurationMinutes);
    trigger((["durationMinutes", "startsAt"] as const).filter((field) => getFieldState(field).invalid));
  };

  const { register: registerStatus, handleSubmit: handleStatusSubmit, formState: { isSubmitting: isStatusSubmitting } } = useForm<StatusFormData>({
    resolver: yupResolver(statusSchema),
    defaultValues: { status: appointment?.status },
  });

  useEffect(() => {
    const requests = [getAppointmentTypes().then(setTypes).catch(() => {})];
    if (!appointment) {
      requests.push(getDoctors({ pageSize: 100 }).then((r) => setDoctors(r.items)).catch(() => {}));
    }
    Promise.all(requests).finally(() => setOptionsLoaded(true));
  }, [appointment]);

  useEffect(() => {
    getClinicSettings().then(setClinicSettings).catch(() => {});
  }, []);

  useEffect(() => {
    if (!optionsLoaded) return;
    if (appointment) {
      reset({
        patientId: appointment.patientId,
        doctorId: appointment.doctorId,
        startsAt: appointment.startsAt.slice(0, 16),
        durationMinutes: appointment.durationMinutes,
        notes: appointment.notes ?? "",
        appointmentTypeId: appointment.appointmentTypeId ?? "",
      });
    } else {
      reset({ patientId: getValues("patientId") ?? "", doctorId: defaultDoctorId ?? "", startsAt: defaultStartsAt?.slice(0, 16) ?? "", durationMinutes: 30, appointmentTypeId: "" });
    }
  }, [optionsLoaded, appointment, defaultStartsAt, defaultDoctorId, reset, getValues]);

  useEffect(() => {
    if (isDetail || !checkedDoctorId || !startsAtDate) return;
    let active = true;
    getDoctorAvailability(checkedDoctorId, `${startsAtDate}T00:00:00`, `${addDays(startsAtDate, 1)}T00:00:00`)
      .then((a) => { if (active) setAvailability(a); })
      .catch(() => {});
    return () => { active = false; setAvailability(null); };
  }, [isDetail, checkedDoctorId, startsAtDate]);

  useEffect(() => {
    // Revalidating only when it matters keeps past appointments from opening with a "must be in the future" error.
    if (availabilityProblem || getFieldState("startsAt").invalid) trigger("startsAt");
  }, [availabilityProblem, getFieldState, trigger]);

  const onSubmit = async (data: AppointmentFormData) => {
    const appointmentTypeId = data.appointmentTypeId || null;
    try {
      if (isEdit) {
        await rescheduleAppointment(appointment!.id, {
          startsAt: data.startsAt,
          durationMinutes: data.durationMinutes,
          notes: data.notes,
          appointmentTypeId,
        });
        toast.success("Appointment rescheduled.");
      } else {
        await createAppointment({ ...data, appointmentTypeId });
        toast.success("Appointment created.");
      }
      onSaved();
      onClose();
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to save appointment."));
    }
  };

  const onStatusSubmit = async (data: StatusFormData) => {
    try {
      await updateAppointmentStatus(appointment!.id, data.status as AppointmentStatus);
      toast.success("Status updated.");
      onSaved();
      onClose();
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to update status."));
    }
  };

  const onUndoStatus = async () => {
    setUndoing(true);
    try {
      await undoAppointmentStatus(appointment!.id, appointment!.status);
      toast.success("Status updated.");
      onSaved();
      onClose();
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to update status."));
      setUndoing(false);
    }
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle>
          {isDetail
            ? t("appointments.title")
            : isEdit
              ? t("appointments.reschedule")
              : t("appointments.new")}
        </DialogTitle>
      </DialogHeader>

      <form onSubmit={handleSubmit(onSubmit)} className="flex flex-col gap-3">
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="appointment-patient">{t("appointments.patient")}</Label>
          {isEdit
            ? <Input id="appointment-patient" value={appointment?.patientName ?? ""} disabled />
            : <PatientSearch id="appointment-patient" control={control} />}
          {errors.patientId && <p className="text-xs text-destructive">{errors.patientId.message}</p>}
        </div>

        <div className="flex flex-col gap-1.5">
          <Label>{t("appointments.doctor")}</Label>
          <select
            className="border rounded px-3 py-2 text-sm bg-background"
            {...register("doctorId")}
            disabled={isEdit || isDetail || role === "Doctor"}
          >
            <option value="">{t("common.select")}</option>
            {doctorOptions.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
          </select>
          {errors.doctorId && <p className="text-xs text-destructive">{errors.doctorId.message}</p>}
        </div>

        {typeOptions.length > 0 && (
          <div className="flex flex-col gap-1.5">
            <Label htmlFor="appointment-type">{t("appointments.type")}</Label>
            <select
              id="appointment-type"
              className="border rounded px-3 py-2 text-sm bg-background"
              {...register("appointmentTypeId", { onChange: (e) => fillDuration(e.target.value) })}
              disabled={isDetail}
            >
              <option value="">{t("appointments.noType")}</option>
              {typeOptions.map((type) => <option key={type.id} value={type.id}>{type.name}</option>)}
            </select>
          </div>
        )}

        <div className="flex flex-col gap-1.5">
          <Label>{t("appointments.startsAt")}</Label>
          <Input type="datetime-local" min={minStartsAt} max={maxStartsAt} {...register("startsAt")} disabled={isDetail} readOnly={isDetail} />
          {!!availability?.workingPeriods.length && startsAtDate && (
            <p className="text-xs text-muted-foreground">
              {dayPeriods.length > 0
                ? `${t("availability.workingHours")}: ${dayPeriods.map((p) => `${p.startTime}–${p.endTime}`).join(", ")}`
                : t("availability.notWorkingThatDay")}
            </p>
          )}
          {errors.startsAt && <p className="text-xs text-destructive">{errors.startsAt.message}</p>}
        </div>

        <div className="flex flex-col gap-1.5">
          <Label>{t("appointments.durationMinutes")}</Label>
          <Input type="number" min={5} max={480} step={5} {...register("durationMinutes")} disabled={isDetail} readOnly={isDetail} />
          {errors.durationMinutes && <p className="text-xs text-destructive">{errors.durationMinutes.message}</p>}
        </div>

        <div className="flex flex-col gap-1.5">
          <Label>{t("appointments.notes")}</Label>
          <Textarea rows={2} {...register("notes")} disabled={isDetail} readOnly={isDetail} />
        </div>

        {appointment && <ReminderResult appointment={appointment} timeZoneId={clinicSettings?.timeZoneId} />}
        {appointment && <VisitTimes appointment={appointment} timeZoneId={clinicSettings?.timeZoneId} />}

        <div className="flex gap-2">
          {!isDetail && (
            <Button type="submit" disabled={isSubmitting}>{t("common.save")}</Button>
          )}
          <Button type="button" variant="outline" onClick={onClose}>{t("common.cancel")}</Button>
        </div>
      </form>

      {isEdit && !isDetail && (
        <>
          <hr className="my-2" />
          <form onSubmit={handleStatusSubmit(onStatusSubmit)} className="flex flex-wrap gap-2 items-end">
            <div className="flex flex-col gap-1.5 flex-1">
              <Label>{t("appointments.status")}</Label>
              <select className="border rounded px-3 py-2 text-sm bg-background" {...registerStatus("status")}>
                {statusOptions.map((s) => <option key={s} value={s}>{t(`appointments.status_${s}`)}</option>)}
              </select>
            </div>
            <Button type="submit" variant="outline" disabled={isStatusSubmitting || undoing || statusOptions.length < 2}>
              {t("appointments.updateStatus")}
            </Button>
            {appointment && canUndo(appointment.status, role) && (
              <Button type="button" variant="outline" disabled={isStatusSubmitting || undoing} onClick={onUndoStatus}>
                {t(`appointments.undo_${appointment.status}`)}
              </Button>
            )}
          </form>
        </>
      )}
    </>
  );
}
