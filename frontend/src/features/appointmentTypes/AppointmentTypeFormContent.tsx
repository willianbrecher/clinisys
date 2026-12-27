import { useEffect, useState } from "react";
import { useOutletContext, useParams } from "react-router-dom";
import { useForm, type Resolver } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { createAppointmentType, getAppointmentTypes, updateAppointmentType } from "@/api/appointmentTypes";
import { getApiErrorMessage } from "@/lib/apiError";
import type { ModalContext } from "@/types/modal";
import { appointmentTypeSchema, type AppointmentTypeFormData } from "./appointmentType.schema";
import { TYPE_COLORS } from "./colors";

export function AppointmentTypeFormContent() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const { onClose, onSaved } = useOutletContext<ModalContext>();
  const [savedColor, setSavedColor] = useState<string | null>(null);
  const [ready, setReady] = useState(!id);

  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<AppointmentTypeFormData>({
    resolver: yupResolver(appointmentTypeSchema) as unknown as Resolver<AppointmentTypeFormData>,
    defaultValues: { name: "", defaultDurationMinutes: 30, color: TYPE_COLORS[0].value, isActive: true },
  });

  useEffect(() => {
    if (!id) return;
    getAppointmentTypes(true).then((types) => {
      const type = types.find((x) => x.id === id);
      if (!type) throw new Error("Appointment type not found.");
      const color = type.color.toLowerCase();
      setSavedColor(color);
      reset({ name: type.name, defaultDurationMinutes: type.defaultDurationMinutes, color, isActive: type.isActive });
      setReady(true);
    }).catch(() => toast.error("Failed to load appointment type."));
  }, [id, reset]);

  const colors = savedColor && !TYPE_COLORS.some((c) => c.value === savedColor)
    ? [...TYPE_COLORS, { value: savedColor, nameKey: "appointmentTypes.color_current" }]
    : TYPE_COLORS;

  const onSubmit = async ({ isActive, ...data }: AppointmentTypeFormData) => {
    try {
      if (id) {
        await updateAppointmentType(id, { ...data, isActive });
        toast.success("Appointment type updated.");
      } else {
        await createAppointmentType(data);
        toast.success("Appointment type created.");
      }
      onSaved();
      onClose();
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to save appointment type."));
    }
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle>{t(id ? "appointmentTypes.edit" : "appointmentTypes.new")}</DialogTitle>
      </DialogHeader>

      <form onSubmit={handleSubmit(onSubmit)} className="flex flex-col gap-4">
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="type-name">{t("appointmentTypes.name")}</Label>
          <Input id="type-name" {...register("name")} />
          {errors.name && <p className="text-xs text-destructive">{t(errors.name.message!)}</p>}
        </div>

        <div className="flex flex-col gap-1.5">
          <Label htmlFor="type-duration">{t("appointmentTypes.defaultDuration")}</Label>
          <Input id="type-duration" type="number" step="any" {...register("defaultDurationMinutes")} />
          {errors.defaultDurationMinutes && (
            <p className="text-xs text-destructive">{t(errors.defaultDurationMinutes.message!)}</p>
          )}
        </div>

        <fieldset className="flex flex-col gap-1.5">
          <legend className="mb-1.5 text-sm font-medium leading-none">{t("appointmentTypes.color")}</legend>
          <div className="flex flex-wrap gap-3">
            {colors.map(({ value, nameKey }) => (
              <label key={value} title={t(nameKey)} className="cursor-pointer">
                <input type="radio" value={value} aria-label={t(nameKey)} className="peer sr-only" {...register("color")} />
                <span
                  aria-hidden
                  className="block h-8 w-8 rounded-full border ring-offset-2 ring-offset-background peer-checked:ring-2 peer-checked:ring-foreground peer-focus-visible:outline peer-focus-visible:outline-2 peer-focus-visible:outline-offset-4 peer-focus-visible:outline-ring"
                  style={{ background: value }}
                />
              </label>
            ))}
          </div>
          {errors.color && <p className="text-xs text-destructive">{t(errors.color.message!)}</p>}
        </fieldset>

        {id && (
          <div className="flex flex-col gap-1">
            <label className="flex items-center gap-2 text-sm font-medium">
              <input type="checkbox" className="h-4 w-4" {...register("isActive")} />
              {t("appointmentTypes.active")}
            </label>
            <p className="text-xs text-muted-foreground">{t("appointmentTypes.activeHint")}</p>
          </div>
        )}

        <div className="flex gap-2">
          <Button type="submit" disabled={isSubmitting || !ready}>
            {isSubmitting ? t("common.loading") : t("common.save")}
          </Button>
          <Button type="button" variant="outline" onClick={onClose}>{t("common.cancel")}</Button>
        </div>
      </form>
    </>
  );
}
