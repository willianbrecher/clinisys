import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Plus, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { replaceWorkingPeriods } from "@/api/doctorAvailability";
import type { WorkingPeriodModel } from "@/api/types";
import { getApiErrorMessage } from "@/lib/apiError";
import { findDayProblem } from "./availability.schema";

const WEEKDAYS = [1, 2, 3, 4, 5, 6, 0];

type Period = WorkingPeriodModel & { key: number };

export function WeeklyScheduleForm({ doctorId, initialPeriods }: {
  doctorId: string; initialPeriods: WorkingPeriodModel[];
}) {
  const { t } = useTranslation();
  const [periods, setPeriods] = useState<Period[]>(() => initialPeriods.map((p, key) => ({ ...p, key })));
  const [showErrors, setShowErrors] = useState(false);
  const [saving, setSaving] = useState(false);
  const nextKey = useRef(initialPeriods.length);

  const ofDay = (day: number) => periods.filter((p) => p.dayOfWeek === day);

  const add = (day: number) => {
    const key = nextKey.current++;
    const times = ofDay(day).length === 0
      ? { startTime: "08:00", endTime: "12:00" }
      : { startTime: "", endTime: "" };
    setPeriods((prev) => [...prev, { key, dayOfWeek: day, ...times }]);
  };

  const change = (key: number, patch: Partial<WorkingPeriodModel>) =>
    setPeriods((prev) => prev.map((p) => (p.key === key ? { ...p, ...patch } : p)));

  const remove = (key: number) => setPeriods((prev) => prev.filter((p) => p.key !== key));

  const onSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setShowErrors(true);
    if (WEEKDAYS.some((day) => findDayProblem(ofDay(day)))) return;

    setSaving(true);
    try {
      await replaceWorkingPeriods(doctorId, periods.map(({ dayOfWeek, startTime, endTime }) =>
        ({ dayOfWeek, startTime, endTime })));
      setShowErrors(false);
      toast.success("Schedule saved.");
    } catch (err) {
      toast.error(getApiErrorMessage(err, "Failed to save schedule."));
    } finally {
      setSaving(false);
    }
  };

  return (
    <form onSubmit={onSubmit} noValidate className="space-y-3">
      <h2 className="font-medium">{t("availability.weeklySchedule")}</h2>
      {periods.length === 0 && (
        <p className="text-sm text-muted-foreground">{t("availability.followsClinicHours")}</p>
      )}

      <div className="divide-y rounded-md border">
        {WEEKDAYS.map((day) => {
          const dayPeriods = ofDay(day);
          const dayLabel = t(`settings.day_${day}`);
          const problem = showErrors ? findDayProblem(dayPeriods) : null;
          return (
            <div key={day} className="flex flex-col gap-2 p-3 sm:flex-row sm:items-start">
              <span className="text-sm sm:w-32 sm:pt-2">{dayLabel}</span>
              <div className="flex-1 space-y-2">
                {dayPeriods.length === 0 && periods.length > 0 && (
                  <p className="text-sm text-muted-foreground sm:pt-2">{t("availability.dayOff")}</p>
                )}
                {dayPeriods.map((p) => (
                  <div key={p.key} className="flex items-center gap-2">
                    <Input type="time" className="min-w-0 flex-1 sm:w-32 sm:flex-none" aria-label={`${dayLabel}: ${t("availability.start")}`}
                      value={p.startTime} onChange={(e) => change(p.key, { startTime: e.target.value })} />
                    <span className="text-muted-foreground">–</span>
                    <Input type="time" className="min-w-0 flex-1 sm:w-32 sm:flex-none" aria-label={`${dayLabel}: ${t("availability.end")}`}
                      value={p.endTime} onChange={(e) => change(p.key, { endTime: e.target.value })} />
                    <Button type="button" variant="ghost" size="icon" aria-label={`${dayLabel}: ${t("common.remove")}`}
                      onClick={() => remove(p.key)}>
                      <X className="h-4 w-4" />
                    </Button>
                  </div>
                ))}
                {problem && <p className="text-xs text-destructive">{t(problem)}</p>}
              </div>
              <Button type="button" variant="outline" size="sm" className="self-start"
                aria-label={`${dayLabel}: ${t("availability.addPeriod")}`} onClick={() => add(day)}>
                <Plus className="mr-1 h-4 w-4" />{t("availability.addPeriod")}
              </Button>
            </div>
          );
        })}
      </div>

      <Button type="submit" disabled={saving}>{t("availability.saveSchedule")}</Button>
    </form>
  );
}
