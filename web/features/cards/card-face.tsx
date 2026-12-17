import { formatDue, isOverdue } from "@/lib/board-state";
import type { Card, Priority } from "@/lib/types";

export const PRIORITY: Record<Priority, { label: string; border: string; badge: string }> = {
  High: { label: "Alta", border: "border-l-red-500", badge: "bg-red-50 text-red-700" },
  Medium: { label: "Media", border: "border-l-amber-400", badge: "bg-amber-50 text-amber-800" },
  Low: { label: "Baja", border: "border-l-emerald-500", badge: "bg-emerald-50 text-emerald-700" },
};

/** What a card looks like, without drag-and-drop behaviour. */
export function CardFace({ card, overlay = false }: { card: Card; overlay?: boolean }) {
  const priority = PRIORITY[card.priority];
  const overdue = isOverdue(card.dueDate);

  return (
    <div
      className={`rounded-xl border-l-4 bg-white p-3 text-left shadow-sm ring-1 ring-slate-200 ${priority.border} ${
        overlay ? "rotate-2 cursor-grabbing shadow-xl ring-indigo-300" : ""
      }`}
    >
      <p className="break-words text-sm font-medium text-slate-900">{card.title}</p>
      {card.description && <p className="mt-1 line-clamp-2 text-xs text-slate-500">{card.description}</p>}
      <div className="mt-2.5 flex flex-wrap items-center gap-2 text-xs">
        <span className={`rounded-md px-1.5 py-0.5 font-medium ${priority.badge}`}>{priority.label}</span>
        {card.dueDate && (
          <span
            data-testid="due-date"
            data-overdue={overdue}
            className={overdue ? "rounded-md bg-red-600 px-1.5 py-0.5 font-semibold text-white" : "text-slate-500"}
          >
            {overdue ? "Vencida · " : ""}
            {formatDue(card.dueDate)}
          </span>
        )}
      </div>
    </div>
  );
}
