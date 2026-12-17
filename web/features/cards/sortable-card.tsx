"use client";

import { useSortable } from "@dnd-kit/sortable";
import { CSS } from "@dnd-kit/utilities";
import { motion } from "motion/react";
import type { Card } from "@/lib/types";
import { CardFace } from "./card-face";

/**
 * A draggable card. Motion's `layout` makes the card glide to its new place when a CardMoved
 * event arrives from another device; it is switched off while a drag is in progress so it does
 * not fight dnd-kit's own transforms.
 */
export function SortableCard({ card, onOpen }: { card: Card; onOpen: (card: Card) => void }) {
  const { attributes, listeners, setNodeRef, transform, transition, isDragging, isSorting } = useSortable({
    id: card.id,
    data: { type: "card" },
  });

  return (
    <motion.li layout={isSorting ? false : "position"} transition={{ type: "spring", stiffness: 500, damping: 40 }}>
      <div
        ref={setNodeRef}
        style={{ transform: CSS.Translate.toString(transform), transition }}
        className={`touch-manipulation rounded-xl outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 ${
          isDragging ? "opacity-40" : "cursor-grab"
        }`}
        {...attributes}
        {...listeners}
        aria-roledescription="tarjeta arrastrable"
        aria-label={`${card.title}. Espacio para mover, Enter para editar.`}
        onClick={() => onOpen(card)}
        onKeyDown={(event) => {
          listeners?.onKeyDown?.(event);
          if (event.key === "Enter" && !event.defaultPrevented) onOpen(card);
        }}
      >
        <CardFace card={card} />
      </div>
    </motion.li>
  );
}
