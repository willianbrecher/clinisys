import { useTranslation } from "react-i18next";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import type { DoctorReportModel, ReportFiguresModel } from "@/api/types";

const COUNTS = ["completed", "noShow", "cancelled", "unresolved"] as const;
const RATES = ["noShowRate", "cancellationRate", "occupancy"] as const;

function useFormats() {
  const { i18n } = useTranslation();
  const percent = new Intl.NumberFormat(i18n.language, { style: "percent", maximumFractionDigits: 1 });
  const number = new Intl.NumberFormat(i18n.language, { maximumFractionDigits: 1 });
  return {
    rate: (value: number | null) => value === null ? "—" : percent.format(value),
    count: (value: number) => number.format(value),
    hours: (minutes: number) => `${number.format(minutes / 60)} h`,
  };
}

export function ReportTotals({ figures }: { figures: ReportFiguresModel }) {
  const { t } = useTranslation();
  const { rate, count, hours } = useFormats();
  const { completed, noShow, cancelled, bookedMinutes, availableMinutes } = figures;

  const parts = {
    noShowRate: { part: count(noShow), whole: count(completed + noShow) },
    cancellationRate: { part: count(cancelled), whole: count(completed + noShow + cancelled) },
    occupancy: { part: hours(bookedMinutes), whole: hours(availableMinutes) },
  };

  return (
    <div className="space-y-4">
      <div className="grid gap-4 md:grid-cols-3">
        {RATES.map((key) => (
          <section key={key} className="space-y-1 rounded-md border p-4">
            <h2 className="text-sm font-medium">{t(`reports.${key}`)}</h2>
            <p className="text-3xl font-semibold">{rate(figures[key])}</p>
            <p className="text-sm">
              {figures[key] === null ? t(`reports.${key}_empty`) : t("reports.partOfWhole", parts[key])}
            </p>
            <p className="text-xs text-muted-foreground">{t(`reports.${key}_definition`)}</p>
          </section>
        ))}
      </div>
      <dl className="grid grid-cols-2 gap-4 md:grid-cols-4">
        {COUNTS.map((key) => (
          <div key={key} className="rounded-md border p-4">
            <dt className="text-sm text-muted-foreground">{t(`reports.${key}`)}</dt>
            <dd className="text-xl font-semibold">{count(figures[key])}</dd>
          </div>
        ))}
      </dl>
    </div>
  );
}

export function ReportByDoctor({ doctors }: { doctors: DoctorReportModel[] }) {
  const { t } = useTranslation();
  const { rate, count } = useFormats();

  return (
    <section className="space-y-3">
      <h2 className="text-lg font-medium">{t("reports.byDoctor")}</h2>
      <div className="hidden overflow-hidden rounded-md border md:block">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>{t("appointments.doctor")}</TableHead>
              {[...COUNTS, ...RATES].map((key) => <TableHead key={key} className="text-right">{t(`reports.${key}`)}</TableHead>)}
            </TableRow>
          </TableHeader>
          <TableBody>
            {doctors.map(({ doctorId, doctorName, figures }) => (
              <TableRow key={doctorId}>
                <TableCell>{doctorName}</TableCell>
                {COUNTS.map((key) => <TableCell key={key} className="text-right">{count(figures[key])}</TableCell>)}
                {RATES.map((key) => <TableCell key={key} className="text-right">{rate(figures[key])}</TableCell>)}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
      <div className="flex flex-col gap-2 md:hidden">
        {doctors.map(({ doctorId, doctorName, figures }) => (
          <div key={doctorId} className="space-y-2 rounded-md border p-3 text-sm">
            <p className="font-medium">{doctorName}</p>
            <dl className="grid grid-cols-[1fr_auto] gap-x-4 gap-y-1">
              {COUNTS.map((key) => (
                <div key={key} className="contents">
                  <dt className="text-muted-foreground">{t(`reports.${key}`)}</dt>
                  <dd className="text-right">{count(figures[key])}</dd>
                </div>
              ))}
              {RATES.map((key) => (
                <div key={key} className="contents">
                  <dt className="text-muted-foreground">{t(`reports.${key}`)}</dt>
                  <dd className="text-right">{rate(figures[key])}</dd>
                </div>
              ))}
            </dl>
          </div>
        ))}
      </div>
    </section>
  );
}
