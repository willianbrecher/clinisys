import { useTranslation } from "react-i18next";
import type { AppointmentModel } from "@/api/types";

interface VisitTimesProps {
  appointment: AppointmentModel;
  timeZoneId?: string;
}

export function VisitTimes({ appointment, timeZoneId }: VisitTimesProps) {
  const { t, i18n } = useTranslation();
  // Without the clinic's time zone, the browser's would be shown for a moment.
  if (!timeZoneId) return null;

  const format = new Intl.DateTimeFormat(i18n.language, { timeStyle: "short", timeZone: timeZoneId });
  const times = ([
    ["arrivedAt", appointment.arrivedAt],
    ["visitStartedAt", appointment.visitStartedAt],
    ["visitEndedAt", appointment.visitEndedAt],
  ] as const).flatMap(([key, value]) => value ? [`${t(`appointments.${key}`)}: ${format.format(new Date(value))}`] : []);

  return times.length > 0 && <p className="text-xs text-muted-foreground">{times.join(" · ")}</p>;
}
