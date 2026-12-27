import { useTranslation } from "react-i18next";
import { useLocation, useNavigate } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/auth/AuthContext";
import { StatusBadge } from "@/features/appointments/StatusBadge";
import type { AppointmentModel } from "@/api/types";

interface UnresolvedAppointmentsProps {
  appointments: AppointmentModel[];
  total: number;
}

export function UnresolvedAppointments({ appointments, total }: UnresolvedAppointmentsProps) {
  const { t, i18n } = useTranslation();
  const { role } = useAuth();
  const navigate = useNavigate();
  const { pathname, search } = useLocation();
  const format = new Intl.DateTimeFormat(i18n.language, { dateStyle: "short", timeStyle: "short" });
  const readOnly = role === "Doctor";

  const open = (appointment: AppointmentModel) =>
    navigate(`/appointments/${appointment.id}/${readOnly ? "detail" : "edit"}`, {
      state: { appointment, returnTo: pathname + search },
    });

  return (
    <section className="space-y-3">
      <div className="space-y-1">
        <h2 className="text-lg font-medium">{t("reports.unresolved")}</h2>
        <p className="text-sm text-muted-foreground">
          {t(readOnly ? "reports.unresolvedHintDoctor" : "reports.unresolvedHint")}
          {total > appointments.length && ` ${t("reports.unresolvedShown", { shown: appointments.length, total })}`}
        </p>
      </div>
      <div className="grid gap-2">
        {appointments.map((a) => (
          <div key={a.id} className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 rounded-md border p-3 text-sm">
            <div>
              <p className="font-medium">{a.patientName}</p>
              <p className="text-muted-foreground">{format.format(new Date(a.startsAt))} · {a.doctorName}</p>
            </div>
            <div className="flex items-center gap-3">
              <StatusBadge status={a.status} />
              <Button size="sm" variant="outline" onClick={() => open(a)}
                aria-label={`${t(readOnly ? "common.view" : "common.edit")}: ${a.patientName}`}>
                {t(readOnly ? "common.view" : "common.edit")}
              </Button>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}
