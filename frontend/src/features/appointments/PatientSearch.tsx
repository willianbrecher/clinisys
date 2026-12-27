import { useEffect, useId, useRef, useState } from "react";
import { useController, type Control } from "react-hook-form";
import { useTranslation } from "react-i18next";
import * as Popover from "@radix-ui/react-popover";
import { Input } from "@/components/ui/input";
import { getPatients } from "@/api/patients";
import type { PagedResult, PatientModel } from "@/api/types";
import { cn } from "@/lib/utils";
import type { AppointmentFormData } from "./appointment.schema";

const PAGE_SIZE = 20;
const SEARCH_DELAY_MS = 250;

export function PatientSearch({ id, control }: { id: string; control: Control<AppointmentFormData> }) {
  const { t, i18n } = useTranslation();
  const { field } = useController({ name: "patientId", control });
  const listId = useId();
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [text, setText] = useState("");
  const [open, setOpen] = useState(false);
  const [result, setResult] = useState<PagedResult<PatientModel> | null>(null);
  const [failed, setFailed] = useState(false);
  const [active, setActive] = useState(0);

  const search = field.value ? "" : text.trim();
  const patients = result?.items ?? [];
  const dateFormat = new Intl.DateTimeFormat(i18n.language, {
    day: "2-digit", month: "2-digit", year: "numeric", timeZone: "UTC",
  });
  const optionId = (index: number) => `${listId}-${index}`;

  useEffect(() => {
    if (!open) return;
    let current = true;
    const timer = setTimeout(() => {
      getPatients({ search: search || undefined, pageSize: PAGE_SIZE })
        .then((r) => { if (current) { setResult(r); setActive(0); } })
        .catch(() => { if (current) setFailed(true); });
    }, search ? SEARCH_DELAY_MS : 0);
    return () => {
      current = false;
      clearTimeout(timer);
      setResult(null);
      setFailed(false);
    };
  }, [open, search]);

  useEffect(() => {
    if (open) document.getElementById(`${listId}-${active}`)?.scrollIntoView({ block: "nearest" });
  }, [open, active, listId]);

  const pick = (patient: PatientModel) => {
    field.onChange(patient.id);
    setText(patient.fullName);
    setOpen(false);
  };

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      if (!open) setOpen(true);
      else if (patients.length) {
        setActive((active + (e.key === "ArrowDown" ? 1 : -1) + patients.length) % patients.length);
      }
    } else if (e.key === "Enter" && open) {
      e.preventDefault();
      if (patients[active]) pick(patients[active]);
    }
  };

  const message = failed
    ? t("appointments.patientSearchFailed")
    : !result
      ? t("common.loading")
      : patients.length === 0
        ? t("common.noResults")
        : result.totalCount > patients.length
          ? t("appointments.morePatients")
          : null;

  return (
    <Popover.Root open={open} onOpenChange={setOpen}>
      <Popover.Anchor asChild>
        <Input
          id={id}
          ref={(el) => { inputRef.current = el; field.ref(el); }}
          role="combobox"
          aria-expanded={open}
          aria-controls={listId}
          aria-autocomplete="list"
          aria-activedescendant={open && patients[active] ? optionId(active) : undefined}
          autoComplete="off"
          placeholder={t("appointments.searchPatient")}
          value={text}
          onChange={(e) => {
            setText(e.target.value);
            if (field.value) field.onChange("");
            setOpen(true);
          }}
          onClick={() => setOpen(true)}
          onKeyDown={onKeyDown}
          onBlur={() => {
            setOpen(false);
            // A typed name that was never picked would look like a chosen patient.
            if (!field.value) setText("");
            field.onBlur();
          }}
        />
      </Popover.Anchor>
      {/* No portal: the dialog blocks scrolling of anything rendered outside it. */}
      <Popover.Content
        role="presentation"
        align="start"
        sideOffset={4}
        className="z-50 w-[var(--radix-popover-trigger-width)] rounded-md border bg-popover text-sm text-popover-foreground shadow-md"
        onOpenAutoFocus={(e) => e.preventDefault()}
        onCloseAutoFocus={(e) => e.preventDefault()}
        onInteractOutside={(e) => { if (e.target === inputRef.current) e.preventDefault(); }}
        onMouseDown={(e) => e.preventDefault()}
      >
        <ul id={listId} role="listbox" aria-label={t("appointments.patient")} className="max-h-60 overflow-y-auto p-1 empty:hidden">
          {patients.map((p, index) => (
            <li
              key={p.id}
              id={optionId(index)}
              role="option"
              aria-selected={index === active}
              className={cn(
                "flex cursor-pointer justify-between gap-3 rounded-sm px-2 py-1.5",
                index === active && "bg-accent text-accent-foreground",
              )}
              onMouseMove={() => setActive(index)}
              onClick={() => pick(p)}
            >
              <span>{p.fullName}</span>
              <span className="shrink-0 text-muted-foreground">
                {dateFormat.format(new Date(p.dateOfBirth))}
              </span>
            </li>
          ))}
        </ul>
        {message && <p role="status" className="px-3 py-2 text-xs text-muted-foreground">{message}</p>}
      </Popover.Content>
    </Popover.Root>
  );
}
