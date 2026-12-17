"use client";

import {
  DndContext,
  DragOverlay,
  KeyboardSensor,
  MouseSensor,
  TouchSensor,
  closestCorners,
  useSensor,
  useSensors,
  type Announcements,
  type DragEndEvent,
  type DragOverEvent,
  type DragStartEvent,
} from "@dnd-kit/core";
import { sortableKeyboardCoordinates } from "@dnd-kit/sortable";
import { AnimatePresence } from "motion/react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";
import { AppHeader } from "@/components/app-header";
import { useToast } from "@/components/ui/toast";
import { useRequireSession } from "@/features/auth/use-auth";
import { CardEditor, EMPTY_CARD, type CardValues } from "@/features/cards/card-editor";
import { CardFace } from "@/features/cards/card-face";
import { ApiError, api } from "@/lib/api";
import {
  applyCardMoved,
  findCard,
  findColumnIdOfCard,
  locateCard,
  placeCard,
  positionBetween,
  removeCard,
  upsertCard,
} from "@/lib/board-state";
import { useBoardRealtime, type RealtimeStatus } from "@/lib/realtime/use-board-realtime";
import type { Board, Card } from "@/lib/types";
import { BoardColumn, BoardSkeleton } from "./board-column";
import { InviteDialog } from "./invite-dialog";

type EditorState =
  | { mode: "create"; columnId: string }
  /** `version` is the one the card had when the editor opened: saving after someone else changed it gives a 409. */
  | { mode: "edit"; cardId: string; version: number };

const toBody = (values: CardValues) => ({
  title: values.title,
  description: values.description.trim() || null,
  dueDate: values.dueDate || null,
  priority: values.priority,
});

export function BoardView() {
  const { id } = useParams<{ id: string }>();
  const session = useRequireSession();
  const toast = useToast();

  const [board, setBoard] = useState<Board | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [activeId, setActiveId] = useState<string | null>(null);
  const [editor, setEditor] = useState<EditorState | null>(null);
  const [inviting, setInviting] = useState(false);
  const dragSnapshot = useRef<Board | null>(null);
  const lastDragEnd = useRef(0);

  const load = useCallback(
    () =>
      api<Board>(`/boards/${id}`).then(
        (loaded) => {
          setBoard(loaded);
          setLoadError(null);
        },
        (e: unknown) => {
          if (e instanceof ApiError && (e.status === 403 || e.status === 404)) {
            setLoadError(e.status === 403 ? "No eres miembro de este tablero." : "Este tablero no existe.");
          } else if (!(e instanceof ApiError && e.status === 401)) {
            toast(e instanceof ApiError ? e.message : "No se pudo cargar el tablero.", "error");
          }
        },
      ),
    [id, toast],
  );

  useEffect(() => {
    if (session) void load();
  }, [session, load]);

  const status = useBoardRealtime(id, Boolean(session) && !loadError, {
    onCardCreated: (card) => setBoard((b) => b && upsertCard(b, card)),
    onCardUpdated: (card) => setBoard((b) => b && upsertCard(b, card)),
    onCardMoved: (event) => setBoard((b) => b && applyCardMoved(b, event)),
    onCardDeleted: (cardId) => {
      setBoard((b) => b && removeCard(b, cardId));
      setEditor((current) => (current?.mode === "edit" && current.cardId === cardId ? null : current));
    },
    onResync: () => void load(),
  });

  /** 409 means someone else changed the card first: reload and tell the user (RNF-04). */
  const handleFailure = useCallback(
    async (error: unknown, fallback: string) => {
      if (error instanceof ApiError && error.status === 409) {
        toast("Otra persona cambió esta tarjeta. Se recargó el tablero.");
        await load();
        return;
      }
      if (error instanceof ApiError && error.status === 401) return;
      toast(error instanceof ApiError && error.status !== 500 ? error.message || fallback : fallback, "error");
    },
    [load, toast],
  );

  // ---- Drag and drop (HU-11) -------------------------------------------------------------

  const sensors = useSensors(
    useSensor(MouseSensor, { activationConstraint: { distance: 5 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 180, tolerance: 8 } }),
    useSensor(KeyboardSensor, {
      coordinateGetter: sortableKeyboardCoordinates,
      keyboardCodes: { start: ["Space"], cancel: ["Escape"], end: ["Space", "Enter"] },
    }),
  );

  const isColumn = (b: Board, itemId: string) => b.columns.some((c) => c.id === itemId);

  function onDragStart(event: DragStartEvent) {
    dragSnapshot.current = board;
    setActiveId(String(event.active.id));
  }

  function onDragOver({ active, over }: DragOverEvent) {
    if (!over || !board) return;
    const cardId = String(active.id);
    const overId = String(over.id);
    const from = findColumnIdOfCard(board, cardId);
    const to = isColumn(board, overId) ? overId : findColumnIdOfCard(board, overId);
    if (!from || !to || from === to) return;
    setBoard(placeCard(board, cardId, to, isColumn(board, overId) ? undefined : overId));
  }

  function onDragCancel() {
    if (dragSnapshot.current) setBoard(dragSnapshot.current);
    dragSnapshot.current = null;
    setActiveId(null);
  }

  function onDragEnd({ active, over }: DragEndEvent) {
    setActiveId(null);
    lastDragEnd.current = Date.now();
    const before = dragSnapshot.current;
    dragSnapshot.current = null;
    if (!board || !before) return;

    const cardId = String(active.id);
    let next = board;
    if (over) {
      const overId = String(over.id);
      const to = isColumn(board, overId) ? overId : findColumnIdOfCard(board, overId);
      if (to && overId !== cardId) next = placeCard(board, cardId, to, isColumn(board, overId) ? undefined : overId);
    }

    const now = locateCard(next, cardId);
    const was = locateCard(before, cardId);
    const original = findCard(before, cardId);
    if (!now || !was || !original || (now.columnId === was.columnId && now.index === was.index)) {
      setBoard(before);
      return;
    }

    // Optimistic: the card stays where it was dropped, with a provisional position.
    const position = positionBetween(now.before?.position, now.after?.position);
    const moved = findCard(next, cardId)!;
    setBoard(upsertCard(next, { ...moved, columnId: now.columnId, position }));

    api<Card>(`/cards/${cardId}/position`, {
      method: "PUT",
      body: {
        targetColumnId: now.columnId,
        beforeCardId: now.before?.id ?? null,
        afterCardId: now.after?.id ?? null,
        version: original.version,
      },
    })
      .then((saved) => {
        setBoard((b) => b && upsertCard(b, saved));
        // The server renumbered the column (neighbours too close): fetch the new positions.
        if (Math.abs(saved.position - position) > 1e-9) void load();
      })
      .catch((error: unknown) => {
        setBoard(before); // The server rejected the move: the card goes back (HU-11).
        void handleFailure(error, "No se pudo mover la tarjeta. Volvió a su lugar.");
      });
  }

  const announcements: Announcements = {
    onDragStart: ({ active }) => `Tomaste la tarjeta ${titleOf(active.id)}.`,
    onDragOver: ({ active, over }) =>
      over ? `La tarjeta ${titleOf(active.id)} está sobre ${titleOf(over.id)}.` : `La tarjeta ${titleOf(active.id)} no está sobre una columna.`,
    onDragEnd: ({ active, over }) =>
      over ? `Soltaste la tarjeta ${titleOf(active.id)} en ${titleOf(over.id)}.` : `Soltaste la tarjeta ${titleOf(active.id)}.`,
    onDragCancel: ({ active }) => `Cancelaste el movimiento de ${titleOf(active.id)}.`,
  };

  function titleOf(itemId: string | number) {
    if (!board) return "";
    const key = String(itemId);
    return findCard(board, key)?.title ?? board.columns.find((c) => c.id === key)?.name ?? "";
  }

  // ---- Create, edit, delete (HU-09, HU-10) -------------------------------------------------

  function openCard(card: Card) {
    if (Date.now() - lastDragEnd.current < 250) return; // a drop is not a click
    setEditor({ mode: "edit", cardId: card.id, version: card.version });
  }

  async function createCard(columnId: string, values: CardValues) {
    const column = board?.columns.find((c) => c.id === columnId);
    if (!column) return;
    const cardId = crypto.randomUUID(); // generated here so the optimistic card keeps its final id
    const optimistic: Card = {
      id: cardId,
      columnId,
      ...toBody(values),
      position: positionBetween(column.cards.at(-1)?.position),
      version: 0,
      updatedAt: new Date().toISOString(),
    };
    setBoard((b) => b && upsertCard(b, optimistic));
    setEditor(null);
    try {
      const saved = await api<Card>(`/columns/${columnId}/cards`, {
        method: "POST",
        body: { id: cardId, ...toBody(values) },
      });
      setBoard((b) => b && upsertCard(b, saved));
    } catch (error) {
      setBoard((b) => b && removeCard(b, cardId));
      await handleFailure(error, "No se pudo crear la tarjeta.");
    }
  }

  async function updateCard(card: Card, values: CardValues, baseVersion: number) {
    setBoard((b) => b && upsertCard(b, { ...card, ...toBody(values) }));
    setEditor(null);
    try {
      const saved = await api<Card>(`/cards/${card.id}`, {
        method: "PATCH",
        body: { ...toBody(values), version: baseVersion },
      });
      setBoard((b) => b && upsertCard(b, saved));
    } catch (error) {
      setBoard((b) => b && upsertCard(b, card));
      await handleFailure(error, "No se pudieron guardar los cambios.");
    }
  }

  async function deleteCard(card: Card) {
    setBoard((b) => b && removeCard(b, card.id));
    setEditor(null);
    try {
      await api<void>(`/cards/${card.id}`, { method: "DELETE" });
    } catch (error) {
      setBoard((b) => b && upsertCard(b, card));
      await handleFailure(error, "No se pudo eliminar la tarjeta.");
    }
  }

  // ---- Render ------------------------------------------------------------------------------

  const activeCard = activeId && board ? findCard(board, activeId) : undefined;
  const editingCard = editor?.mode === "edit" && board ? findCard(board, editor.cardId) : undefined;
  const editingVersion = editor?.mode === "edit" ? editor.version : 0;
  const closeEditor = useCallback(() => setEditor(null), []);
  const closeInvite = useCallback(() => setInviting(false), []);

  return (
    <div className="flex h-dvh flex-col">
      <AppHeader>
        <Link
          href="/boards"
          className="hidden min-h-11 items-center rounded-lg px-2 text-sm text-slate-500 hover:text-slate-900 sm:inline-flex"
        >
          Tableros /
        </Link>
        <h1 className="min-w-0 truncate text-base font-semibold text-slate-900">{board?.name ?? " "}</h1>
        <StatusPill status={status} />
        {board?.role === "Owner" && (
          <button
            type="button"
            onClick={() => setInviting(true)}
            aria-label="Invitar"
            className="ml-auto inline-flex min-h-11 min-w-11 shrink-0 items-center justify-center gap-1.5 rounded-xl px-3 text-sm font-semibold text-indigo-700 ring-1 ring-indigo-200 hover:bg-indigo-50"
          >
            <span aria-hidden>+</span>
            <span className="hidden sm:inline">Invitar</span>
          </button>
        )}
      </AppHeader>

      <main className="min-h-0 flex-1">
        {loadError ? (
          <div className="grid h-full place-items-center px-4 text-center">
            <div>
              <p className="text-slate-700">{loadError}</p>
              <Link href="/boards" className="mt-4 inline-block font-semibold text-indigo-600 hover:underline">
                Volver a mis tableros
              </Link>
            </div>
          </div>
        ) : !board ? (
          <BoardSkeleton />
        ) : (
          <DndContext
            sensors={sensors}
            collisionDetection={closestCorners}
            onDragStart={onDragStart}
            onDragOver={onDragOver}
            onDragEnd={onDragEnd}
            onDragCancel={onDragCancel}
            accessibility={{
              announcements,
              screenReaderInstructions: {
                draggable:
                  "Para mover una tarjeta, presiona Espacio. Usa las flechas para moverla y Espacio o Enter para soltarla. Escape cancela.",
              },
            }}
          >
            <div className="board-scroll flex h-full snap-x snap-mandatory items-start gap-3 overflow-x-auto px-4 py-4 md:snap-none">
              {board.columns.map((column) => (
                <BoardColumn
                  key={column.id}
                  column={column}
                  onOpenCard={openCard}
                  onAddCard={(columnId) => setEditor({ mode: "create", columnId })}
                />
              ))}
            </div>
            <DragOverlay dropAnimation={{ duration: 180, easing: "ease-out" }}>
              {activeCard ? <CardFace card={activeCard} overlay /> : null}
            </DragOverlay>
          </DndContext>
        )}
      </main>

      <AnimatePresence>
        {inviting && board && <InviteDialog key="invite" boardId={board.id} onClose={closeInvite} />}
      </AnimatePresence>

      <AnimatePresence>
        {editor?.mode === "create" && (
          <CardEditor
            key="create"
            heading="Nueva tarjeta"
            initial={EMPTY_CARD}
            onClose={closeEditor}
            onSubmit={(values) => void createCard(editor.columnId, values)}
          />
        )}
        {editingCard && (
          <CardEditor
            key={editingCard.id}
            heading="Editar tarjeta"
            initial={{
              title: editingCard.title,
              description: editingCard.description ?? "",
              dueDate: editingCard.dueDate ?? "",
              priority: editingCard.priority,
            }}
            onClose={closeEditor}
            onSubmit={(values) => void updateCard(editingCard, values, editingVersion)}
            onDelete={() => void deleteCard(editingCard)}
          />
        )}
      </AnimatePresence>
    </div>
  );
}

const STATUS: Record<RealtimeStatus, { label: string; dot: string }> = {
  connecting: { label: "Conectando…", dot: "bg-slate-400" },
  connected: { label: "En vivo", dot: "bg-emerald-500" },
  reconnecting: { label: "Reconectando…", dot: "bg-amber-500 animate-pulse" },
  disconnected: { label: "Sin conexión", dot: "bg-red-500" },
};

function StatusPill({ status }: { status: RealtimeStatus }) {
  const { label, dot } = STATUS[status];
  return (
    <span
      role="status"
      className="ml-1 inline-flex shrink-0 items-center gap-1.5 rounded-full bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-700"
    >
      <span aria-hidden className={`size-2 rounded-full ${dot}`} />
      <span className="hidden sm:inline">{label}</span>
      <span className="sr-only sm:hidden">{label}</span>
    </span>
  );
}
