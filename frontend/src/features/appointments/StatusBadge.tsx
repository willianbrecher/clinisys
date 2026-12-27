import { useTranslation } from "react-i18next";
import type { AppointmentStatus } from "@/api/types";
import { STATUS_COLORS } from "./appointmentStatus";

export function StatusBadge({ status }: { status: AppointmentStatus }) {
  const { t } = useTranslation();
  return (
    <span className="shrink-0 whitespace-nowrap rounded-full px-2 py-0.5 text-xs text-white" style={{ background: STATUS_COLORS[status] }}>
      {t(`appointments.status_${status}`)}
    </span>
  );
}
