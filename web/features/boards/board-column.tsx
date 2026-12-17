"use client";

import { useDroppable } from "@dnd-kit/core";
import { SortableContext, verticalListSortingStrategy } from "@dnd-kit/sortable";
import { SortableCard } from "@/features/cards/sortable-card";
import type { Card, Column } from "@/lib/types";

export function BoardColumn({
  column,
  onOpenCard,
  onAddCard,
}: {
  column: Column;
  onOpenCard: (card: Card) => void;
  onAddCard: (columnId: string) => void;
}) {
  const { setNodeRef, isOver } = useDroppable({ id: column.id, data: { type: "column" } });

  return (
    <section
      aria-label={column.name}
      className="flex max-h-full w-[85vw] max-w-sm shrink-0 snap-center flex-col rounded-2xl bg-slate-200/70 md:w-80"
    >
      <header className="flex items-center justify-between px-4 pb-2 pt-3">
        <h2 className="text-sm font-semibold text-slate-800">{column.name}</h2>
        <span className="rounded-full bg-white/80 px-2 py-0.5 text-xs font-medium text-slate-600">
          {column.cards.length}
        </span>
      </header>

      <SortableContext id={column.id} items={column.cards.map((c) => c.id)} strategy={verticalListSortingStrategy}>
        <ul
          ref={setNodeRef}
          className={`flex min-h-20 flex-1 flex-col gap-2 overflow-y-auto px-2 pb-2 transition-colors ${
            isOver ? "rounded-xl bg-indigo-100/60" : ""
          }`}
        >
          {column.cards.map((card) => (
            <SortableCard key={card.id} card={card} onOpen={onOpenCard} />
          ))}
        </ul>
      </SortableContext>

      <button
        type="button"
        onClick={() => onAddCard(column.id)}
        className="m-2 mt-0 flex min-h-11 items-center gap-2 rounded-xl px-3 text-sm font-medium text-slate-600 transition hover:bg-white/70 hover:text-slate-900 focus-visible:outline-2 focus-visible:outline-indigo-600"
      >
        <span aria-hidden className="text-lg leading-none">+</span>
        Agregar tarjeta
      </button>
    </section>
  );
}

export function BoardSkeleton() {
  return (
    <div className="flex gap-3 overflow-hidden px-4 py-4" aria-busy aria-label="Cargando tablero">
      {Array.from({ length: 3 }, (_, column) => (
        <div key={column} className="w-[85vw] max-w-sm shrink-0 rounded-2xl bg-slate-200/70 p-3 md:w-80">
          <div className="mb-3 h-4 w-24 animate-pulse rounded bg-slate-300" />
          {Array.from({ length: 3 - (column % 2) }, (_, card) => (
            <div key={card} className="mb-2 h-20 animate-pulse rounded-xl bg-white/80" />
          ))}
        </div>
      ))}
    </div>
  );
}
