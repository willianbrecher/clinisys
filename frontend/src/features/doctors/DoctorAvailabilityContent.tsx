import { useCallback, useEffect, useState } from "react";
import { useOutletContext, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { getDoctorById } from "@/api/doctors";
import { getDoctorAvailability } from "@/api/doctorAvailability";
import type { DoctorAvailabilityModel } from "@/api/types";
import type { ModalContext } from "@/types/modal";
import { getApiErrorMessage } from "@/lib/apiError";
import { addDays, toLocalDateString } from "@/lib/date";
import { MAX_RANGE_DAYS } from "./availability.schema";
import { TimeOffSection } from "./TimeOffSection";
import { WeeklyScheduleForm } from "./WeeklyScheduleForm";

function loadUpcoming(doctorId: string): Promise<DoctorAvailabilityModel> {
  const today = toLocalDateString(new Date());
  return getDoctorAvailability(doctorId, `${today}T00:00:00`, `${addDays(today, MAX_RANGE_DAYS)}T00:00:00`);
}

export function DoctorAvailabilityContent() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const { onClose } = useOutletContext<ModalContext>();
  const [doctorName, setDoctorName] = useState("");
  const [availability, setAvailability] = useState<DoctorAvailabilityModel | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    if (!id) return;
    let active = true;
    Promise.all([getDoctorById(id), loadUpcoming(id)])
      .then(([doctor, loaded]) => {
        if (!active) return;
        setDoctorName(doctor.fullName);
        setAvailability(loaded);
      })
      .catch((err) => {
        if (!active) return;
        setFailed(true);
        toast.error(getApiErrorMessage(err, "Failed to load availability."));
      });
    return () => { active = false; };
  }, [id]);

  const reloadTimeOff = useCallback(async () => {
    const { timeOff } = await loadUpcoming(id!);
    setAvailability((prev) => prev && { ...prev, timeOff });
  }, [id]);

  return (
    <>
      <DialogHeader>
        <DialogTitle>{t("availability.title")}</DialogTitle>
        <DialogDescription>{doctorName}</DialogDescription>
      </DialogHeader>

      {availability ? (
        <div className="space-y-6">
          <WeeklyScheduleForm doctorId={id!} initialPeriods={availability.workingPeriods} />
          <hr />
          <TimeOffSection doctorId={id!} timeOff={availability.timeOff} onChanged={reloadTimeOff} />
        </div>
      ) : (
        <p className="text-sm text-muted-foreground">
          {failed ? t("availability.loadFailed") : t("common.loading")}
        </p>
      )}

      <div>
        <Button type="button" variant="outline" onClick={onClose}>{t("availability.close")}</Button>
      </div>
    </>
  );
}
