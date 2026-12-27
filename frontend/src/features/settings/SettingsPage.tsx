import { useEffect, useMemo, useRef, useState } from "react";
import { useForm, type Resolver } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Checkbox } from "@/components/ui/checkbox";
import { getClinicSettings, updateClinicSettings } from "@/api/clinicSettings";
import { getApiErrorMessage } from "@/lib/apiError";
import { settingsSchema, type SettingsFormData } from "./settings.schema";

const DAYS = [
  { value: 1, labelKey: "settings.day_1" },
  { value: 2, labelKey: "settings.day_2" },
  { value: 3, labelKey: "settings.day_3" },
  { value: 4, labelKey: "settings.day_4" },
  { value: 5, labelKey: "settings.day_5" },
  { value: 6, labelKey: "settings.day_6" },
  { value: 0, labelKey: "settings.day_0" },
];

const MAX_LOGO_BYTES = 512 * 1024;

export function SettingsPage() {
  const { t } = useTranslation();
  const [openDays, setOpenDays] = useState<number[]>([1, 2, 3, 4, 5]);
  const [logoPreview, setLogoPreview] = useState<string | null>(null);
  const [logoBase64, setLogoBase64] = useState<string | undefined>();
  const [timeZoneId, setTimeZoneId] = useState<string | undefined>();
  const [remindersEnabled, setRemindersEnabled] = useState(false);
  const [loaded, setLoaded] = useState(false);
  const fileRef = useRef<HTMLInputElement>(null);

  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<SettingsFormData>({
    resolver: yupResolver(settingsSchema) as unknown as Resolver<SettingsFormData>,
    defaultValues: {
      openTime: "08:00", closeTime: "18:00", openDays: "1,2,3,4,5",
      name: "", address: "", phone: "", reminderHoursBefore: 24, reminderLanguage: "pt-BR",
    },
  });

  useEffect(() => {
    getClinicSettings().then((s) => {
      reset({
        openTime: s.openTime, closeTime: s.closeTime, openDays: s.openDays,
        name: s.name, address: s.address, phone: s.phone,
        reminderHoursBefore: s.reminderHoursBefore, reminderLanguage: s.reminderLanguage,
      });
      setOpenDays(s.openDays.split(",").map(Number));
      setLogoPreview(s.logoBase64 ?? null);
      setLogoBase64(s.logoBase64 ?? undefined);
      setTimeZoneId(s.timeZoneId);
      setRemindersEnabled(s.remindersEnabled);
      setLoaded(true);
    }).catch(() => toast.error("Failed to load settings."));
  }, [reset]);

  // Browsers may leave UTC, or a zone saved from another browser, out of the supported list.
  const timeZones = useMemo(
    () => [...new Set([...Intl.supportedValuesOf("timeZone"), "UTC", ...(timeZoneId ? [timeZoneId] : [])])].sort(),
    [timeZoneId],
  );

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (file.size > MAX_LOGO_BYTES) { toast.error("Logo must be under 512 KB."); return; }
    const reader = new FileReader();
    reader.onload = () => {
      const result = reader.result as string;
      setLogoPreview(result);
      setLogoBase64(result);
    };
    reader.readAsDataURL(file);
  };

  const toggleDay = (day: number) => {
    setOpenDays((prev) => prev.includes(day) ? prev.filter((d) => d !== day) : [...prev, day].sort());
  };

  const onSubmit = async (_data: SettingsFormData) => {
    try {
      await updateClinicSettings({
        openTime: _data.openTime,
        closeTime: _data.closeTime,
        openDays: openDays.join(","),
        logoBase64: logoBase64 ?? null,
        timeZoneId,
        name: _data.name,
        address: _data.address,
        phone: _data.phone,
        remindersEnabled,
        reminderHoursBefore: _data.reminderHoursBefore,
        reminderLanguage: _data.reminderLanguage,
      });
      toast.success("Settings saved.");
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to save settings."));
    }
  };

  return (
    <div className="max-w-lg space-y-6">
      <h1 className="text-2xl font-semibold">{t("settings.title")}</h1>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-5">
        <div className="flex flex-col gap-2">
          <Label>{t("settings.logo")}</Label>
          <div className="flex items-center gap-4">
            {logoPreview
              ? <img src={logoPreview} alt="logo preview" className="h-16 w-16 object-contain rounded border" />
              : <div className="h-16 w-16 rounded border flex items-center justify-center text-muted-foreground text-xs">{t("settings.noLogo")}</div>}
            <div className="flex flex-col gap-1">
              <Button type="button" variant="outline" size="sm" onClick={() => fileRef.current?.click()}>
                {t("settings.uploadLogo")}
              </Button>
              {logoPreview && (
                <Button type="button" variant="ghost" size="sm" className="text-destructive"
                  onClick={() => { setLogoPreview(null); setLogoBase64(undefined); }}>
                  {t("settings.removeLogo")}
                </Button>
              )}
              <input ref={fileRef} type="file" accept="image/*" className="hidden" onChange={handleFileChange} />
            </div>
          </div>
        </div>

        <div className="flex flex-col gap-1.5">
          <Label htmlFor="name">{t("settings.name")}</Label>
          <Input id="name" maxLength={200} {...register("name")} />
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="address">{t("settings.address")}</Label>
          <Input id="address" maxLength={300} {...register("address")} />
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="phone">{t("settings.phone")}</Label>
          <Input id="phone" type="tel" maxLength={30} {...register("phone")} />
        </div>

        <div className="grid grid-cols-2 gap-4">
          <div className="flex flex-col gap-1.5">
            <Label>{t("settings.openTime")}</Label>
            <Input type="time" {...register("openTime")} />
            {errors.openTime && <p className="text-xs text-destructive">{errors.openTime.message}</p>}
          </div>
          <div className="flex flex-col gap-1.5">
            <Label>{t("settings.closeTime")}</Label>
            <Input type="time" {...register("closeTime")} />
            {errors.closeTime && <p className="text-xs text-destructive">{errors.closeTime.message}</p>}
          </div>
        </div>

        <div className="flex flex-col gap-1.5">
          <Label htmlFor="timeZoneId">{t("settings.timeZone")}</Label>
          <select
            id="timeZoneId"
            className="border rounded px-3 py-2 text-sm bg-background"
            value={timeZoneId ?? ""}
            onChange={(e) => setTimeZoneId(e.target.value)}
            disabled={!timeZoneId}
          >
            {!timeZoneId && <option value="" />}
            {timeZones.map((z) => <option key={z} value={z}>{z}</option>)}
          </select>
        </div>

        <div className="flex flex-col gap-2">
          <Label>{t("settings.openDays")}</Label>
          <div className="flex flex-wrap gap-3">
            {DAYS.map((d) => (
              <div key={d.value} className="flex items-center gap-1.5">
                <Checkbox
                  id={`day-${d.value}`}
                  checked={openDays.includes(d.value)}
                  onCheckedChange={() => toggleDay(d.value)}
                />
                <label htmlFor={`day-${d.value}`} className="text-sm cursor-pointer">{t(d.labelKey)}</label>
              </div>
            ))}
          </div>
        </div>

        <section className="space-y-4 border-t pt-5">
          <h2 className="text-lg font-medium">{t("settings.reminders")}</h2>

          <div className="flex items-start gap-2">
            <Checkbox
              id="remindersEnabled"
              className="mt-0.5"
              checked={remindersEnabled}
              onCheckedChange={(checked) => setRemindersEnabled(checked === true)}
              aria-describedby="remindersHint"
            />
            <div className="flex flex-col gap-1">
              <label htmlFor="remindersEnabled" className="text-sm cursor-pointer">{t("settings.remindersEnabled")}</label>
              <p id="remindersHint" className="text-xs text-muted-foreground">{t("settings.remindersHint")}</p>
            </div>
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div className="flex flex-col gap-1.5">
              <Label htmlFor="reminderHoursBefore">{t("settings.reminderHoursBefore")}</Label>
              <Input id="reminderHoursBefore" type="number" min={1} max={168} {...register("reminderHoursBefore")} />
              {errors.reminderHoursBefore && <p className="text-xs text-destructive">{errors.reminderHoursBefore.message}</p>}
            </div>
            <div className="flex flex-col gap-1.5">
              <Label htmlFor="reminderLanguage">{t("settings.reminderLanguage")}</Label>
              <select id="reminderLanguage" className="border rounded px-3 py-2 text-sm bg-background" {...register("reminderLanguage")}>
                <option value="en-US">{t("language.en-US")}</option>
                <option value="pt-BR">{t("language.pt-BR")}</option>
                <option value="es-ES">{t("language.es-ES")}</option>
              </select>
            </div>
          </div>
        </section>

        <Button type="submit" disabled={isSubmitting || !loaded}>{t("common.save")}</Button>
      </form>
    </div>
  );
}
