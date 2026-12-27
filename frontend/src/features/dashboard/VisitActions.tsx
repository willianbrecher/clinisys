import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import { canUndo } from "@/features/appointments/appointmentStatus";
import type { AppointmentModel, Role } from "@/api/types";

export type VisitAction = "Arrived" | "InProgress" | "Completed" | "undo";

interface VisitActionsProps {
  appointment: AppointmentModel;
  role: Role;
  busy: boolean;
  onAction: (appointment: AppointmentModel, action: VisitAction) => void;
}

function nextStep({ status }: AppointmentModel, role: Role): Exclude<VisitAction, "undo"> | null {
  switch (status) {
    case "Scheduled":
    case "Confirmed": return role === "Doctor" ? "InProgress" : "Arrived";
    case "Arrived": return "InProgress";
    case "InProgress": return "Completed";
    default: return null;
  }
}

export function VisitActions({ appointment, role, busy, onAction }: VisitActionsProps) {
  const { t } = useTranslation();
  const next = nextStep(appointment, role);

  const button = (action: VisitAction, variant: "default" | "outline") => {
    const label = t(`dashboard.action_${action}`);
    return (
      <Button size="sm" variant={variant} disabled={busy} aria-label={`${label}: ${appointment.patientName}`}
        onClick={() => onAction(appointment, action)}>
        {label}
      </Button>
    );
  };

  return (
    <div className="flex gap-2">
      {canUndo(appointment.status, role) && button("undo", "outline")}
      {next && button(next, "default")}
    </div>
  );
}
