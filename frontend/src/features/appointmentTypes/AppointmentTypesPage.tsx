import { useCallback, useEffect, useState } from "react";
import { Outlet, useNavigate, useOutlet } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Plus } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { getAppointmentTypes } from "@/api/appointmentTypes";
import type { AppointmentTypeModel } from "@/api/types";
import { AppointmentTypeLabel } from "./AppointmentTypeLabel";

export function AppointmentTypesPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const outlet = useOutlet();
  const [types, setTypes] = useState<AppointmentTypeModel[] | null>(null);

  const load = useCallback(() => {
    getAppointmentTypes(true).then(setTypes).catch(() => toast.error("Failed to load appointment types."));
  }, []);

  useEffect(() => { load(); }, [load]);

  const close = () => navigate("/appointment-types");

  const statusBadge = (type: AppointmentTypeModel) => (
    <Badge variant={type.isActive ? "default" : "secondary"}>
      {t(type.isActive ? "appointmentTypes.active" : "appointmentTypes.inactive")}
    </Badge>
  );

  const editButton = (type: AppointmentTypeModel) => (
    <Button size="sm" variant="outline" onClick={() => navigate(`/appointment-types/${type.id}/edit`)}>
      {t("common.edit")}
    </Button>
  );

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-semibold">{t("appointmentTypes.title")}</h1>
        <Button onClick={() => navigate("/appointment-types/new")} size="sm">
          <Plus className="mr-1 h-4 w-4" />{t("appointmentTypes.new")}
        </Button>
      </div>

      <div className="hidden md:block rounded-md border overflow-hidden">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>{t("appointmentTypes.name")}</TableHead>
              <TableHead>{t("appointmentTypes.defaultDuration")}</TableHead>
              <TableHead>{t("common.status")}</TableHead>
              <TableHead>{t("common.actions")}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {types?.map((type) => (
              <TableRow key={type.id}>
                <TableCell className="font-medium"><AppointmentTypeLabel {...type} /></TableCell>
                <TableCell>{type.defaultDurationMinutes}</TableCell>
                <TableCell>{statusBadge(type)}</TableCell>
                <TableCell>{editButton(type)}</TableCell>
              </TableRow>
            ))}
            {types?.length === 0 && (
              <TableRow><TableCell colSpan={4} className="text-center text-muted-foreground py-8">{t("common.noResults")}</TableCell></TableRow>
            )}
          </TableBody>
        </Table>
      </div>

      <div className="flex flex-col gap-2 md:hidden">
        {types?.map((type) => (
          <div key={type.id} className="rounded-md border p-3 space-y-2">
            <div className="flex items-start justify-between gap-2">
              <span className="min-w-0 font-medium"><AppointmentTypeLabel {...type} /></span>
              {statusBadge(type)}
            </div>
            <p className="text-sm text-muted-foreground">
              {t("appointmentTypes.defaultDuration")}: {type.defaultDurationMinutes}
            </p>
            {editButton(type)}
          </div>
        ))}
        {types?.length === 0 && <p className="text-center text-muted-foreground py-8">{t("common.noResults")}</p>}
      </div>

      <Dialog open={!!outlet} onOpenChange={(open) => { if (!open) close(); }}>
        <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
          <Outlet context={{ onClose: close, onSaved: load }} />
        </DialogContent>
      </Dialog>
    </div>
  );
}
