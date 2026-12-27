import { useCallback, useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { getAppointments, getWaitingRoom, undoAppointmentStatus, updateAppointmentStatus } from "@/api/appointments";
import { useAuth } from "@/auth/AuthContext";
import { StatusBadge } from "@/features/appointments/StatusBadge";
import { getApiErrorMessage } from "@/lib/apiError";
import type { AppointmentModel, WaitingRoomModel } from "@/api/types";
import { VisitActions, type VisitAction } from "./VisitActions";
import { WaitingRoom } from "./WaitingRoom";

const REFRESH_MS = 30_000;
const MAX_PAGE_SIZE = 500;

export function DashboardPage() {
  const { t, i18n } = useTranslation();
  const { role, doctorId } = useAuth();
  const [day, setDay] = useState<{ room: WaitingRoomModel; appointments: AppointmentModel[] } | null>(null);
  const [failed, setFailed] = useState(false);
  const [busyIds, setBusyIds] = useState<string[]>([]);
  const latestRequest = useRef(0);

  const load = useCallback(async () => {
    const request = ++latestRequest.current;
    try {
      const room = await getWaitingRoom();
      const { items } = await getAppointments({
        date: room.date, doctorId: role === "Doctor" ? doctorId : undefined, pageSize: MAX_PAGE_SIZE,
      });
      if (request !== latestRequest.current) return;
      setDay({ room, appointments: items });
      setFailed(false);
    } catch {
      if (request === latestRequest.current) setFailed(true);
    }
  }, [role, doctorId]);

  useEffect(() => {
    const refresh = () => { if (!document.hidden) load(); };
    load();
    const timer = setInterval(refresh, REFRESH_MS);
    document.addEventListener("visibilitychange", refresh);
    return () => {
      clearInterval(timer);
      document.removeEventListener("visibilitychange", refresh);
    };
  }, [load]);

  const act = async (appointment: AppointmentModel, action: VisitAction) => {
    setBusyIds((ids) => [...ids, appointment.id]);
    try {
      if (action === "undo") await undoAppointmentStatus(appointment.id, appointment.status);
      else await updateAppointmentStatus(appointment.id, action);
    } catch (err) {
      toast.error(getApiErrorMessage(err, t("dashboard.actionFailed")));
    }
    await load();
    setBusyIds((ids) => ids.filter((id) => id !== appointment.id));
  };

  const date = day ? new Date(`${day.room.date}T00:00:00`) : new Date();
  const time = new Intl.DateTimeFormat(i18n.language, { timeStyle: "short" });

  return (
    <div className="space-y-6">
      <div className="space-y-1">
        <h1 className="text-2xl font-semibold">{t("nav.dashboard")}</h1>
        <p className="text-muted-foreground">
          {new Intl.DateTimeFormat(i18n.language, { dateStyle: "full" }).format(date)}
        </p>
      </div>

      {failed && (
        <p role="alert" className="rounded-md border border-destructive p-3 text-sm">
          {t(day ? "dashboard.outOfDate" : "dashboard.loadFailed")}
        </p>
      )}

      {day && (
        <>
          <WaitingRoom items={day.room.items} role={role} busyIds={busyIds} onAction={act} />

          <section className="space-y-3">
            <h2 className="text-lg font-medium">{t("dashboard.todaysAppointments")}</h2>
            {day.appointments.length === 0 && (
              <p className="text-sm text-muted-foreground">{t("common.noResults")}</p>
            )}
            <div className="grid gap-2">
              {day.appointments.map((a) => (
                <div key={a.id} className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 rounded-md border p-3 text-sm">
                  <div>
                    <p className="font-medium">{a.patientName}</p>
                    <p className="text-muted-foreground">
                      {time.format(new Date(a.startsAt))} · {a.durationMinutes} min · {a.doctorName}
                    </p>
                  </div>
                  <div className="flex flex-wrap items-center gap-3">
                    <StatusBadge status={a.status} />
                    {(a.status === "Scheduled" || a.status === "Confirmed") && (
                      <VisitActions appointment={a} role={role} busy={busyIds.includes(a.id)} onAction={act} />
                    )}
                  </div>
                </div>
              ))}
            </div>
          </section>
        </>
      )}
    </div>
  );
}
