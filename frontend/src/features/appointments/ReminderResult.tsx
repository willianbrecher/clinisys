import { useTranslation } from "react-i18next";
import type { AppointmentModel } from "@/api/types";

interface ReminderResultProps {
  appointment: AppointmentModel;
  timeZoneId?: string;
}

export function ReminderResult({ appointment, timeZoneId }: ReminderResultProps) {
  const { t, i18n } = useTranslation();
  const { reminderStatus: status, reminderReason: reason, reminderUpdatedAt: updatedAt } = appointment;

  const describe = () => {
    if (!status) return null;
    if (status === "Sending" || status === "Retrying") return t("appointments.reminder_sending");
    if (status !== "Sent") return t([`appointments.reminder_${reason}`, "appointments.reminder_notSent"]);
    // Without the clinic's time zone, the browser's would be shown for a moment.
    if (!updatedAt || !timeZoneId) return null;
    const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "short", timeStyle: "short", timeZone: timeZoneId })
      .format(new Date(updatedAt));
    return t("appointments.reminder_sent", { date });
  };

  const text = describe();
  return text && <p className="text-xs text-muted-foreground">{text}</p>;
}
