import { useState } from "react";
import { flushSync } from "react-dom";
import { useForm, type Resolver } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { createTimeOff, deleteTimeOff, getAffectedAppointments } from "@/api/doctorAvailability";
import type { AffectedAppointmentModel, TimeOffModel } from "@/api/types";
import { coversWholeDays } from "@/features/appointments/doctorAvailability";
import { getApiErrorMessage } from "@/lib/apiError";
import { addDays } from "@/lib/date";
import { timeOffSchema, toTimeOffRange, type TimeOffFormData } from "./availability.schema";

const EMPTY_FORM: TimeOffFormData = { allDay: true, start: "", end: "", reason: "" };

interface PendingTimeOff {
  data: { startsAt: string; endsAt: string; reason?: string };
  affected: AffectedAppointmentModel[];
}

export function TimeOffSection({ doctorId, timeOff, onChanged }: {
  doctorId: string; timeOff: TimeOffModel[]; onChanged: () => Promise<void>;
}) {
  const { t, i18n } = useTranslation();
  const [pending, setPending] = useState<PendingTimeOff | null>(null);
  const [saving, setSaving] = useState(false);

  const { register, handleSubmit, reset, watch, setValue, getValues, clearErrors, formState: { errors, isSubmitting } } =
    useForm<TimeOffFormData>({
      resolver: yupResolver(timeOffSchema) as unknown as Resolver<TimeOffFormData>,
      defaultValues: EMPTY_FORM,
    });
  const allDay = watch("allDay");

  const formatDate = (date: string) =>
    new Intl.DateTimeFormat(i18n.language, { dateStyle: "short" }).format(new Date(`${date}T00:00:00`));
  const formatDateTime = (value: string) =>
    new Intl.DateTimeFormat(i18n.language, { dateStyle: "short", timeStyle: "short" }).format(new Date(value));

  const formatRange = (entry: TimeOffModel) => {
    if (!coversWholeDays(entry)) return `${formatDateTime(entry.startsAt)} – ${formatDateTime(entry.endsAt)}`;
    const firstDay = entry.startsAt.slice(0, 10);
    const lastDay = addDays(entry.endsAt.slice(0, 10), -1);
    return firstDay === lastDay ? formatDate(firstDay) : `${formatDate(firstDay)} – ${formatDate(lastDay)}`;
  };

  const toggleAllDay = (checked: boolean) => {
    const { start, end } = getValues();
    // The inputs must change type first, because a date input discards a value that has a time.
    flushSync(() => setValue("allDay", checked));
    setValue("start", checked ? start.slice(0, 10) : start && `${start}T08:00`);
    setValue("end", checked ? end.slice(0, 10) : end && `${end}T18:00`);
    clearErrors();
  };

  const reload = () => onChanged().catch(() => toast.error("Failed to load availability."));

  const save = async (data: PendingTimeOff["data"]) => {
    setSaving(true);
    try {
      await createTimeOff(doctorId, data);
      toast.success("Time off added.");
      setPending(null);
      reset(EMPTY_FORM);
      await reload();
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to add time off."));
    } finally {
      setSaving(false);
    }
  };

  const onSubmit = async (form: TimeOffFormData) => {
    const range = toTimeOffRange(form);
    const data = { ...range, reason: form.reason.trim() || undefined };
    try {
      const affected = await getAffectedAppointments(doctorId, range.startsAt, range.endsAt);
      if (affected.length > 0) {
        setPending({ data, affected });
        return;
      }
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to check existing appointments."));
      return;
    }
    await save(data);
  };

  const remove = async (id: string) => {
    setSaving(true);
    try {
      await deleteTimeOff(doctorId, id);
      toast.success("Time off deleted.");
      await reload();
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to delete time off."));
    } finally {
      setSaving(false);
    }
  };

  const inputType = allDay ? "date" : "datetime-local";

  return (
    <section className="space-y-3">
      <h2 className="font-medium">{t("availability.timeOff")}</h2>

      {timeOff.length === 0
        ? <p className="text-sm text-muted-foreground">{t("availability.noTimeOff")}</p>
        : (
          <ul className="divide-y rounded-md border">
            {timeOff.map((entry) => (
              <li key={entry.id} className="flex items-center justify-between gap-2 p-3">
                <div className="min-w-0">
                  <p className="text-sm">{formatRange(entry)}</p>
                  {entry.reason && <p className="break-words text-sm text-muted-foreground">{entry.reason}</p>}
                </div>
                <Button type="button" variant="outline" size="sm" disabled={saving}
                  aria-label={`${t("common.delete")}: ${formatRange(entry)}`} onClick={() => remove(entry.id)}>
                  {t("common.delete")}
                </Button>
              </li>
            ))}
          </ul>
        )}

      <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-3">
        <div className="flex items-center gap-1.5">
          <Checkbox id="allDay" checked={allDay} onCheckedChange={(checked) => toggleAllDay(checked === true)} />
          <label htmlFor="allDay" className="cursor-pointer text-sm">{t("availability.allDay")}</label>
        </div>
        <div className="grid gap-3 sm:grid-cols-2">
          <div className="flex flex-col gap-1.5">
            <Label htmlFor="timeOffStart">{t(allDay ? "availability.firstDay" : "availability.start")}</Label>
            <Input id="timeOffStart" type={inputType} {...register("start")} />
            {errors.start?.message && <p className="text-xs text-destructive">{t(errors.start.message)}</p>}
          </div>
          <div className="flex flex-col gap-1.5">
            <Label htmlFor="timeOffEnd">{t(allDay ? "availability.lastDay" : "availability.end")}</Label>
            <Input id="timeOffEnd" type={inputType} {...register("end")} />
            {errors.end?.message && <p className="text-xs text-destructive">{t(errors.end.message)}</p>}
          </div>
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="timeOffReason">{t("availability.reason")}</Label>
          <Input id="timeOffReason" maxLength={200} {...register("reason")} />
          {errors.reason?.message && <p className="text-xs text-destructive">{t(errors.reason.message)}</p>}
        </div>
        <Button type="submit" disabled={isSubmitting || saving}>{t("availability.addTimeOff")}</Button>
      </form>

      <Dialog open={!!pending} onOpenChange={(open) => { if (!open && !saving) setPending(null); }}>
        <DialogContent className="max-h-[90vh] max-w-md overflow-y-auto">
          <DialogHeader>
            <DialogTitle>{t("availability.affectedTitle")}</DialogTitle>
            <DialogDescription>{t("availability.affectedDescription")}</DialogDescription>
          </DialogHeader>
          <ul className="space-y-1 text-sm">
            {pending?.affected.map((a) => (
              <li key={a.id}>{formatDateTime(a.startsAt)} – {a.patientName}</li>
            ))}
          </ul>
          <div className="flex gap-2">
            <Button type="button" disabled={saving} onClick={() => save(pending!.data)}>
              {t("availability.addAnyway")}
            </Button>
            <Button type="button" variant="outline" disabled={saving} onClick={() => setPending(null)}>
              {t("common.cancel")}
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </section>
  );
}
