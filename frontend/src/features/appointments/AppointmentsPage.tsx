import { useEffect, useRef, useState, useCallback } from "react";
import { useNavigate, useOutlet, Outlet } from "react-router-dom";
import { useTranslation } from "react-i18next";
import FullCalendar from "@fullcalendar/react";
import type { EventSourceFuncArg, EventInput, EventMountArg } from "@fullcalendar/core";
import dayGridPlugin from "@fullcalendar/daygrid";
import timeGridPlugin from "@fullcalendar/timegrid";
import interactionPlugin from "@fullcalendar/interaction";
import esLocale from "@fullcalendar/core/locales/es";
import ptBrLocale from "@fullcalendar/core/locales/pt-br";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import { Plus, List, CalendarDays } from "lucide-react";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { getAppointments } from "@/api/appointments";
import { getClinicSettings } from "@/api/clinicSettings";
import { getDoctorAvailability } from "@/api/doctorAvailability";
import { getDoctors } from "@/api/doctors";
import { getAppointmentTypes } from "@/api/appointmentTypes";
import { AppointmentTypeLabel } from "@/features/appointmentTypes/AppointmentTypeLabel";
import { deriveOpenDays, isWithinOpenHours } from "./clinicHours";
import { coversWholeDays, findAvailabilityProblem, isUnavailableAllDay } from "./doctorAvailability";
import type {
  AppointmentModel, AppointmentTypeModel, ClinicSettingsModel, DoctorAvailabilityModel, DoctorModel, TimeOffModel,
} from "@/api/types";
import { useAuth } from "@/auth/AuthContext";
import { toLocalDateString } from "@/lib/date";

type Tab = "list" | "calendar";

const STATUS_COLORS: Record<string, string> = {
  Scheduled: "#3b82f6",
  Confirmed: "#10b981",
  Completed: "#6b7280",
  Cancelled: "#ef4444",
  NoShow: "#f59e0b",
};

const TIME_OFF_COLOR = "#64748b";

function toBackgroundEvent(timeOff: TimeOffModel, fallbackTitle: string): EventInput {
  // Month view only shades background events that are marked as all-day.
  const allDay = coversWholeDays(timeOff);
  return {
    id: timeOff.id,
    title: timeOff.reason || fallbackTitle,
    start: allDay ? timeOff.startsAt.slice(0, 10) : timeOff.startsAt,
    end: allDay ? timeOff.endsAt.slice(0, 10) : timeOff.endsAt,
    allDay,
    display: "background",
    backgroundColor: TIME_OFF_COLOR,
  };
}

function drawTypeStripe({ event, el }: EventMountArg) {
  const color = (event.extendedProps.appointment as AppointmentModel | undefined)?.appointmentTypeColor;
  if (!color) return;
  el.style.borderLeft = `6px solid ${color}`;
  el.style.paddingLeft = "3px";
  // Narrow events cut the text off before the type's name.
  el.title = event.title;
  // A background image, because FullCalendar sets the background color and the shadow itself.
  el.style.backgroundImage = "linear-gradient(to right, rgba(255, 255, 255, 0.9) 1px, transparent 1px)";
}

// The backend stores/compares appointment times as naive wall-clock values (matching the
// datetime-local inputs used to create them), so calendar range queries must use the same
// naive shape — a UTC-offset-qualified string here would get converted against the server's
// timezone instead, shifting which appointments fall inside the queried range.
function toNaiveLocalIso(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T`
    + `${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}`;
}

export function AppointmentsPage() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const outlet = useOutlet();
  const { role, doctorId } = useAuth();
  const [tab, setTab] = useState<Tab>("calendar");
  const [data, setData] = useState<AppointmentModel[]>([]);
  const [listPage, setListPage] = useState(1);
  const [listTotal, setListTotal] = useState(0);
  const [settings, setSettings] = useState<ClinicSettingsModel | null>(null);
  const [calendarKey, setCalendarKey] = useState(0);
  const [doctors, setDoctors] = useState<DoctorModel[]>([]);
  const [doctorFilter, setDoctorFilter] = useState("");
  const [types, setTypes] = useState<AppointmentTypeModel[]>([]);
  const [typeFilter, setTypeFilter] = useState("");
  const [loadedAvailability, setLoadedAvailability] =
    useState<{ doctorId: string; data: DoctorAvailabilityModel } | null>(null);
  const latestListRequest = useRef(0);
  const latestCalendarRequest = useRef(0);

  const canCreate = role === "Admin" || role === "Staff";
  const viewedDoctorId = role === "Doctor" ? doctorId : doctorFilter || undefined;
  const availability = loadedAvailability?.doctorId === viewedDoctorId ? loadedAvailability?.data ?? null : null;
  const timeOffTitle = t("availability.timeOff");

  useEffect(() => {
    getClinicSettings().then(setSettings).catch(() => {});
    getAppointmentTypes(true).then(setTypes).catch(() => {});
  }, []);

  useEffect(() => {
    if (role === "Doctor") return;
    getDoctors({ pageSize: 100 }).then((r) => setDoctors(r.items)).catch(() => {});
  }, [role]);

  const loadList = useCallback(() => {
    const request = ++latestListRequest.current;
    getAppointments({
      doctorId: viewedDoctorId, appointmentTypeId: typeFilter || undefined, page: listPage, pageSize: 20,
    }).then((r) => {
      if (request !== latestListRequest.current) return;
      setData(r.items);
      setListTotal(r.totalPages);
    }).catch(() => {});
  }, [viewedDoctorId, typeFilter, listPage]);

  const loadCalendar = useCallback((start: string, end: string) => {
    return getAppointments({
      doctorId: viewedDoctorId,
      startDate: start, endDate: end, pageSize: 200,
    }).then((r) => r.items).catch(() => [] as AppointmentModel[]);
  }, [viewedDoctorId]);

  const handleCalendarEvents = useCallback(
    (info: EventSourceFuncArg, successCb: (events: EventInput[]) => void) => {
      const start = toNaiveLocalIso(info.start);
      const end = toNaiveLocalIso(info.end);
      const request = ++latestCalendarRequest.current;
      Promise.all([
        loadCalendar(start, end),
        viewedDoctorId ? getDoctorAvailability(viewedDoctorId, start, end).catch(() => null) : null,
      ]).then(([items, loaded]) => {
        if (request === latestCalendarRequest.current) {
          setLoadedAvailability(viewedDoctorId && loaded ? { doctorId: viewedDoctorId, data: loaded } : null);
        }
        const timeOff = (loaded?.timeOff ?? []).map((o) => toBackgroundEvent(o, timeOffTitle));
        successCb([...timeOff, ...items.map((a) => ({
          id: a.id,
          title: `${a.patientName} (${a.doctorName})${a.appointmentTypeName ? ` · ${a.appointmentTypeName}` : ""}`,
          start: a.startsAt,
          end: new Date(new Date(a.startsAt).getTime() + a.durationMinutes * 60000).toISOString(),
          backgroundColor: STATUS_COLORS[a.status],
          borderColor: STATUS_COLORS[a.status],
          extendedProps: { appointment: a },
        }))]);
      });
    },
    [loadCalendar, viewedDoctorId, timeOffTitle],
  );

  useEffect(() => { if (tab === "list") loadList(); }, [tab, loadList]);

  const close = () => navigate("/appointments");

  const onSaved = () => {
    if (tab === "list") loadList();
    else setCalendarKey((k) => k + 1);
  };

  const openAppointment = (a: AppointmentModel) => {
    if (role === "Doctor") navigate(`/appointments/${a.id}/detail`, { state: { appointment: a } });
    else navigate(`/appointments/${a.id}/edit`, { state: { appointment: a } });
  };

  const usesTypes = types.length > 0;
  // Only in the list, because hiding appointments in the calendar would make booked times look free.
  const showTypeFilter = usesTypes && tab === "list";
  const openDays = deriveOpenDays(settings);

  const FC_LOCALE_MAP: Record<string, string> = { "pt-BR": "pt-br", "es-ES": "es" };
  const fcLocale = FC_LOCALE_MAP[i18n.language] ?? "en";

  const slotMinTime = settings ? settings.openTime : "08:00:00";
  const slotMaxTime = settings ? settings.closeTime : "18:00:00";

  const businessHours = availability?.workingPeriods.length
    ? availability.workingPeriods.map((p) => ({ daysOfWeek: [p.dayOfWeek], startTime: p.startTime, endTime: p.endTime }))
    : { daysOfWeek: openDays, startTime: slotMinTime, endTime: slotMaxTime };

  const todayStr = toLocalDateString(new Date());

  const isPastClick = (date: Date, allDay: boolean) => {
    if (allDay) {
      const today = new Date();
      today.setHours(0, 0, 0, 0);
      return date < today;
    }
    return date < new Date();
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between flex-wrap gap-2">
        <h1 className="text-2xl font-semibold">{t("appointments.title")}</h1>
        <div className="flex gap-2 flex-wrap">
          <Button variant={tab === "list" ? "default" : "outline"} size="sm" onClick={() => setTab("list")}>
            <List className="mr-1 h-4 w-4" />{t("appointments.listView")}
          </Button>
          <Button variant={tab === "calendar" ? "default" : "outline"} size="sm" onClick={() => setTab("calendar")}>
            <CalendarDays className="mr-1 h-4 w-4" />{t("appointments.calendarView")}
          </Button>
          {canCreate && (
            <Button size="sm" onClick={() => navigate("/appointments/new", { state: { defaultDoctorId: viewedDoctorId } })}>
              <Plus className="mr-1 h-4 w-4" />{t("appointments.new")}
            </Button>
          )}
        </div>
      </div>

      {(role !== "Doctor" || showTypeFilter) && (
        <div className="flex flex-wrap gap-2">
          {role !== "Doctor" && (
            <select
              aria-label={t("appointments.doctor")}
              className="w-full rounded border bg-background px-3 py-2 text-sm sm:w-64"
              value={doctorFilter}
              onChange={(e) => { setDoctorFilter(e.target.value); setListPage(1); }}
            >
              <option value="">{t("availability.allDoctors")}</option>
              {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
            </select>
          )}
          {showTypeFilter && (
            <select
              aria-label={t("appointments.type")}
              className="w-full rounded border bg-background px-3 py-2 text-sm sm:w-64"
              value={typeFilter}
              onChange={(e) => { setTypeFilter(e.target.value); setListPage(1); }}
            >
              <option value="">{t("appointments.allTypes")}</option>
              {types.map((type) => <option key={type.id} value={type.id}>{type.name}</option>)}
            </select>
          )}
        </div>
      )}

      {tab === "list" && (
        <>
          <div className="hidden md:block rounded-md border overflow-hidden">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("appointments.patient")}</TableHead>
                  <TableHead>{t("appointments.doctor")}</TableHead>
                  {usesTypes && <TableHead>{t("appointments.type")}</TableHead>}
                  <TableHead>{t("appointments.startsAt")}</TableHead>
                  <TableHead>{t("appointments.status")}</TableHead>
                  <TableHead>{t("common.actions")}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {data.map((a) => (
                  <TableRow key={a.id}>
                    <TableCell>{a.patientName}</TableCell>
                    <TableCell>{a.doctorName}</TableCell>
                    {usesTypes && (
                      <TableCell>
                        {a.appointmentTypeName && <AppointmentTypeLabel name={a.appointmentTypeName} color={a.appointmentTypeColor} />}
                      </TableCell>
                    )}
                    <TableCell>{new Intl.DateTimeFormat(i18n.language, { dateStyle: "short", timeStyle: "short" }).format(new Date(a.startsAt))}</TableCell>
                    <TableCell>
                      <span className="px-2 py-0.5 rounded-full text-xs text-white" style={{ background: STATUS_COLORS[a.status] }}>
                        {a.status}
                      </span>
                    </TableCell>
                    <TableCell>
                      <Button size="sm" variant="outline" onClick={() => openAppointment(a)}>
                        {role === "Doctor" ? t("common.view") : t("common.edit")}
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
                {data.length === 0 && (
                  <TableRow><TableCell colSpan={usesTypes ? 6 : 5} className="text-center text-muted-foreground py-8">{t("common.noResults")}</TableCell></TableRow>
                )}
              </TableBody>
            </Table>
          </div>

          <div className="flex flex-col gap-2 md:hidden">
            {data.map((a) => (
              <div key={a.id} className="rounded-md border p-3 space-y-1">
                <div className="flex justify-between">
                  <p className="font-medium">{a.patientName}</p>
                  <span className="px-2 py-0.5 rounded-full text-xs text-white" style={{ background: STATUS_COLORS[a.status] }}>{a.status}</span>
                </div>
                <p className="text-sm text-muted-foreground">{a.doctorName}</p>
                {a.appointmentTypeName && (
                  <p className="text-sm"><AppointmentTypeLabel name={a.appointmentTypeName} color={a.appointmentTypeColor} /></p>
                )}
                <p className="text-sm">{new Intl.DateTimeFormat(i18n.language, { dateStyle: "short", timeStyle: "short" }).format(new Date(a.startsAt))}</p>
                <Button size="sm" variant="outline" className="w-full" onClick={() => openAppointment(a)}>
                  {role === "Doctor" ? t("common.view") : t("common.edit")}
                </Button>
              </div>
            ))}
            {data.length === 0 && <p className="text-center text-muted-foreground py-8">{t("common.noResults")}</p>}
          </div>

          {listTotal > 1 && (
            <div className="flex items-center justify-center gap-2">
              <Button variant="outline" size="sm" disabled={listPage === 1} onClick={() => setListPage(p => p - 1)}>{t("common.previous")}</Button>
              <span className="text-sm">{t("common.page")} {listPage} {t("common.of")} {listTotal}</span>
              <Button variant="outline" size="sm" disabled={listPage === listTotal} onClick={() => setListPage(p => p + 1)}>{t("common.next")}</Button>
            </div>
          )}
        </>
      )}

      {tab === "calendar" && (
        <div className="[--fc-bg-event-opacity:0.6] [&_.fc-bg-event_.fc-event-title]:opacity-100 [&_.fc]:text-sm">
          <FullCalendar
            key={calendarKey}
            // eslint-disable-next-line @typescript-eslint/no-explicit-any
            plugins={[dayGridPlugin, timeGridPlugin, interactionPlugin] as any[]}
            initialView="timeGridWeek"
            headerToolbar={{
              left: "prev,next today",
              center: "title",
              right: "dayGridMonth,timeGridWeek,timeGridDay",
            }}
            locales={[esLocale, ptBrLocale]}
            locale={fcLocale}
            validRange={{ start: todayStr }}
            businessHours={businessHours}
            slotMinTime={slotMinTime}
            slotMaxTime={slotMaxTime}
            hiddenDays={[0, 1, 2, 3, 4, 5, 6].filter((d) => !openDays.includes(d))}
            selectable={canCreate}
            selectConstraint={{ daysOfWeek: openDays, startTime: slotMinTime, endTime: slotMaxTime }}
            dateClick={(info: { dateStr: string; date: Date; allDay: boolean }) => {
              if (!canCreate || isPastClick(info.date, info.allDay)) return;
              if (info.allDay) {
                if (!openDays.includes(info.date.getDay())) return;
                if (isUnavailableAllDay(info.dateStr, availability)) return;
              } else if (!isWithinOpenHours(info.dateStr.slice(0, 16), 0, settings)
                  // At least a minute long, so the slot starting exactly when a period ends is blocked.
                  || findAvailabilityProblem(info.dateStr.slice(0, 16), 1, availability)) {
                return;
              }
              navigate("/appointments/new", {
                state: { defaultStartsAt: info.dateStr, defaultDoctorId: viewedDoctorId },
              });
            }}
            eventClick={(info) => {
              const appt = info.event.extendedProps.appointment as AppointmentModel | undefined;
              if (appt) openAppointment(appt);
            }}
            eventDidMount={drawTypeStripe}
            events={handleCalendarEvents}
            height="auto"
          />
        </div>
      )}

      <Dialog open={!!outlet} onOpenChange={(open) => { if (!open) close(); }}>
        <DialogContent className="max-w-lg max-h-[90vh] overflow-y-auto">
          <Outlet context={{ onClose: close, onSaved }} />
        </DialogContent>
      </Dialog>
    </div>
  );
}
