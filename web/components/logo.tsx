export function Logo({ className = "", compact = false }: { className?: string; compact?: boolean }) {
  return (
    <span className={`inline-flex items-center gap-2 font-semibold tracking-tight text-slate-900 ${className}`}>
      <span aria-hidden className="grid size-8 grid-cols-3 gap-0.5 rounded-lg bg-indigo-600 p-1.5">
        <span className="rounded-sm bg-white/90" />
        <span className="rounded-sm bg-white/60" />
        <span className="rounded-sm bg-white/30" />
        <span className="rounded-sm bg-white/90" />
        <span className="rounded-sm bg-white/60" />
        <span />
        <span className="rounded-sm bg-white/90" />
        <span />
        <span />
      </span>
      <span className={compact ? "hidden sm:inline" : undefined}>FlowBoard</span>
    </span>
  );
}
