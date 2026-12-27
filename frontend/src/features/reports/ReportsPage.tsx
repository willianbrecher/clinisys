import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useSearchParams } from "react-router-dom";
import { getClinicSettings } from "@/api/clinicSettings";
import { getDoctors } from "@/api/doctors";
import { getAppointmentReport } from "@/api/reports";
import { useAuth } from "@/auth/AuthContext";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { addDays, dateInTimeZone } from "@/lib/date";
import type { AppointmentReportModel, DoctorModel } from "@/api/types";
import { ReportByDoctor, ReportTotals } from "./ReportFigures";
import { UnresolvedAppointments } from "./UnresolvedAppointments";
import { isPreset, isValidPeriod, presetPeriod, PRESETS, type Preset } from "./reportPeriod";

const UUID = /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
const DATE = /^\d{4}-\d{2}-\d{2}$/;

export function ReportsPage() {
  const { t, i18n } = useTranslation();
  const { role } = useAuth();
  const [params, setParams] = useSearchParams();
  const [today, setToday] = useState<string | null>(null);
  const [settingsFailed, setSettingsFailed] = useState(false);
  const [doctors, setDoctors] = useState<Pick<DoctorModel, "id" | "fullName">[]>([]);
  const [attempt, setAttempt] = useState(0);
  // Tied to the request it answers, so the figures of an earlier choice are never shown.
  const [result, setResult] = useState<{ key: string; report: AppointmentReportModel | null } | null>(null);

  const read = (name: string, pattern: RegExp) => {
    const value = params.get(name) ?? "";
    return pattern.test(value) ? value : "";
  };
  const presetParam = params.get("period");
  const preset: Preset = isPreset(presetParam) ? presetParam : "last30";
  const doctorId = role === "Doctor" ? "" : read("doctor", UUID);
  const period = preset === "custom" || !today
    ? { from: read("from", DATE), to: read("to", DATE) }
    : presetPeriod(preset, today);
  const { from, to } = period;
  const valid = !!today && isValidPeriod(period, today);

  const key = [from, to, doctorId, attempt].join("|");
  const current = result?.key === key ? result : null;
  const report = current?.report;
  const failed = today ? current !== null && !report : settingsFailed;

  useEffect(() => {
    let active = true;
    getClinicSettings()
      .then((settings) => { if (active) setToday(dateInTimeZone(settings.timeZoneId)); })
      .catch(() => { if (active) setSettingsFailed(true); });
    return () => { active = false; };
  }, [attempt]);

  useEffect(() => {
    if (role === "Doctor") return;
    getDoctors({ pageSize: 100 }).then((r) => setDoctors(r.items)).catch(() => {});
  }, [role]);

  useEffect(() => {
    if (!valid) return;
    let active = true;
    getAppointmentReport({ from, to, doctorId: doctorId || undefined })
      .then((loaded) => { if (active) setResult({ key, report: loaded }); })
      .catch(() => { if (active) setResult({ key, report: null }); });
    return () => { active = false; };
  }, [valid, from, to, doctorId, key]);

  const update = (changes: Record<string, string>) =>
    setParams((previous) => {
      const next = new URLSearchParams(previous);
      for (const [name, value] of Object.entries(changes)) {
        if (value) next.set(name, value);
        else next.delete(name);
      }
      return next;
    }, { replace: true });

  const choosePreset = (value: Preset) =>
    update(value === "custom" ? { period: value, from, to } : { period: value, from: "", to: "" });

  const retry = () => {
    setSettingsFailed(false);
    setAttempt((n) => n + 1);
  };

  // The list leaves out inactive doctors and stops at 100.
  const doctorOptions = !doctorId || doctors.some((d) => d.id === doctorId)
    ? doctors
    : [...doctors, { id: doctorId, fullName: report?.doctors[0]?.doctorName ?? "…" }];

  const yesterday = today ? addDays(today, -1) : undefined;
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium" });
  const selectClass = "w-full rounded border bg-background px-3 py-2 text-sm";

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-semibold">{t("reports.title")}</h1>

      <div className="flex flex-wrap items-end gap-3">
        <div className="w-full space-y-1.5 sm:w-52">
          <Label htmlFor="report-period">{t("reports.period")}</Label>
          <select id="report-period" className={selectClass} value={preset}
            onChange={(e) => choosePreset(e.target.value as Preset)}>
            {PRESETS.map((p) => <option key={p} value={p}>{t(`reports.period_${p}`)}</option>)}
          </select>
        </div>
        {preset === "custom" && (["from", "to"] as const).map((name) => (
          <div key={name} className="w-full space-y-1.5 sm:w-44">
            <Label htmlFor={`report-${name}`}>{t(`reports.${name}`)}</Label>
            <Input id={`report-${name}`} type="date" max={yesterday} value={period[name]}
              onChange={(e) => update({ [name]: e.target.value })} />
          </div>
        ))}
        {role !== "Doctor" && (
          <div className="w-full space-y-1.5 sm:w-64">
            <Label htmlFor="report-doctor">{t("appointments.doctor")}</Label>
            <select id="report-doctor" className={selectClass} value={doctorId}
              onChange={(e) => update({ doctor: e.target.value })}>
              <option value="">{t("availability.allDoctors")}</option>
              {doctorOptions.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
            </select>
          </div>
        )}
      </div>

      {today && !valid && <p className="text-sm text-muted-foreground">{t("reports.invalidPeriod")}</p>}
      {(valid || !today) && !current && !failed && <p className="text-sm text-muted-foreground">{t("common.loading")}</p>}
      {failed && (
        <div role="alert" className="flex flex-wrap items-center gap-3 rounded-md border border-destructive p-3 text-sm">
          <p>{t("reports.loadFailed")}</p>
          <Button size="sm" variant="outline" onClick={retry}>{t("reports.tryAgain")}</Button>
        </div>
      )}

      {valid && report && (
        <>
          <p className="text-sm text-muted-foreground">
            {[report.from, report.to].map((d) => date.format(new Date(`${d}T00:00:00`))).join(" – ")}
          </p>
          <ReportTotals figures={report.totals} />
          <p className="text-xs text-muted-foreground">{t("reports.occupancyNote")}</p>
          {role !== "Doctor" && !doctorId && report.doctors.length > 0 && <ReportByDoctor doctors={report.doctors} />}
          {report.totals.unresolved > 0 && (
            <UnresolvedAppointments appointments={report.unresolved} total={report.totals.unresolved} />
          )}
        </>
      )}
    </div>
  );
}
