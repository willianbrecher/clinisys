import { useTranslation } from "react-i18next";
import type { AppointmentModel, Role, WaitingRoomItemModel } from "@/api/types";
import { VisitActions, type VisitAction } from "./VisitActions";

interface WaitingRoomProps {
  items: WaitingRoomItemModel[];
  role: Role;
  busyIds: string[];
  onAction: (appointment: AppointmentModel, action: VisitAction) => void;
}

function formatMinutes(minutes: number): string {
  return minutes < 60 ? `${minutes} min` : `${Math.floor(minutes / 60)} h ${minutes % 60} min`;
}

export function WaitingRoom({ items, role, busyIds, onAction }: WaitingRoomProps) {
  const { t, i18n } = useTranslation();
  const time = new Intl.DateTimeFormat(i18n.language, { timeStyle: "short" });

  return (
    <section className="space-y-3">
      <h2 className="text-lg font-medium">{t("dashboard.waitingRoom")}</h2>
      {items.length === 0 && <p className="text-sm text-muted-foreground">{t("dashboard.nobodyWaiting")}</p>}
      {(["InProgress", "Arrived"] as const).map((status) => {
        const group = items.filter((i) => i.appointment.status === status);
        return group.length > 0 && (
          <div key={status} className="space-y-2">
            <h3 className="text-sm text-muted-foreground">{t(`dashboard.group_${status}`)} ({group.length})</h3>
            {group.map(({ appointment: a, minutes }) => (
              <div key={a.id} className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 rounded-md border p-3 text-sm">
                <div>
                  <p className="font-medium">{a.patientName}</p>
                  <p className="text-muted-foreground">{time.format(new Date(a.startsAt))} · {a.doctorName}</p>
                </div>
                <div className="flex flex-wrap items-center gap-3">
                  <span className="font-medium">{formatMinutes(minutes)}</span>
                  <VisitActions appointment={a} role={role} busy={busyIds.includes(a.id)} onAction={onAction} />
                </div>
              </div>
            ))}
          </div>
        );
      })}
    </section>
  );
}
