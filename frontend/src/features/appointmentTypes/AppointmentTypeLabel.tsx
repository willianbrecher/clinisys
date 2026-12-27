export function AppointmentTypeLabel({ name, color }: { name: string; color?: string }) {
  return (
    <span className="inline-flex min-w-0 items-center gap-2">
      <span aria-hidden className="h-3 w-3 shrink-0 rounded-full border" style={{ background: color }} />
      <span className="min-w-0 break-words">{name}</span>
    </span>
  );
}
