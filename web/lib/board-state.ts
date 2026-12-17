import type { Board, Card, CardMovedEvent } from "./types";

export const POSITION_STEP = 1000;

/** Same rule as the API: midpoint between neighbours, one step past the edges. */
export function positionBetween(before?: number, after?: number): number {
  if (before === undefined && after === undefined) return POSITION_STEP;
  if (after === undefined) return before! + POSITION_STEP;
  if (before === undefined) return after - POSITION_STEP;
  return before + (after - before) / 2;
}

export function findCard(board: Board, cardId: string): Card | undefined {
  for (const column of board.columns) {
    const card = column.cards.find((c) => c.id === cardId);
    if (card) return card;
  }
  return undefined;
}

export function findColumnIdOfCard(board: Board, cardId: string): string | undefined {
  return board.columns.find((column) => column.cards.some((c) => c.id === cardId))?.id;
}

export function removeCard(board: Board, cardId: string): Board {
  return {
    ...board,
    columns: board.columns.map((column) =>
      column.cards.some((c) => c.id === cardId)
        ? { ...column, cards: column.cards.filter((c) => c.id !== cardId) }
        : column,
    ),
  };
}

/** Inserts or replaces a card, keeping each column sorted by position. */
export function upsertCard(board: Board, card: Card): Board {
  const without = removeCard(board, card.id);
  return {
    ...without,
    columns: without.columns.map((column) =>
      column.id === card.columnId
        ? { ...column, cards: [...column.cards, card].sort((a, b) => a.position - b.position) }
        : column,
    ),
  };
}

/**
 * Places a card while it is being dragged, without touching its position number yet.
 * Same column: the card takes the index of the card it is over (like arrayMove).
 * Other column: the card is inserted before the card it is over, or at the end when over the column itself.
 */
export function placeCard(board: Board, cardId: string, targetColumnId: string, overCardId?: string): Board {
  const sourceColumnId = findColumnIdOfCard(board, cardId);
  const card = findCard(board, cardId);
  if (!sourceColumnId || !card) return board;

  if (sourceColumnId === targetColumnId) {
    return {
      ...board,
      columns: board.columns.map((column) => {
        if (column.id !== targetColumnId) return column;
        const from = column.cards.findIndex((c) => c.id === cardId);
        const to = overCardId ? column.cards.findIndex((c) => c.id === overCardId) : column.cards.length - 1;
        if (to < 0 || from === to) return column;
        const cards = [...column.cards];
        cards.splice(to, 0, ...cards.splice(from, 1));
        return { ...column, cards };
      }),
    };
  }

  const moved: Card = { ...card, columnId: targetColumnId };
  return {
    ...board,
    columns: board.columns.map((column) => {
      if (column.id === sourceColumnId) return { ...column, cards: column.cards.filter((c) => c.id !== cardId) };
      if (column.id !== targetColumnId) return column;
      const index = overCardId ? column.cards.findIndex((c) => c.id === overCardId) : -1;
      const cards = [...column.cards];
      cards.splice(index >= 0 ? index : cards.length, 0, moved);
      return { ...column, cards };
    }),
  };
}

/** Where a card sits now: its column and its neighbours in display order. */
export function locateCard(board: Board, cardId: string) {
  for (const column of board.columns) {
    const index = column.cards.findIndex((c) => c.id === cardId);
    if (index >= 0) {
      return {
        columnId: column.id,
        index,
        before: column.cards[index - 1] as Card | undefined,
        after: column.cards[index + 1] as Card | undefined,
      };
    }
  }
  return undefined;
}

/** Applies a CardMoved event. Unknown cards are ignored (a resync will bring them). */
export function applyCardMoved(board: Board, event: CardMovedEvent): Board {
  const card = findCard(board, event.cardId);
  if (!card) return board;
  return upsertCard(board, { ...card, columnId: event.columnId, position: event.position, version: event.version });
}

/** Today's date in the user's time zone as YYYY-MM-DD. */
export function todayIso(now: Date = new Date()): string {
  const y = now.getFullYear();
  const m = String(now.getMonth() + 1).padStart(2, "0");
  const d = String(now.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

export function isOverdue(dueDate: string | null, today: string = todayIso()): boolean {
  return dueDate !== null && dueDate < today;
}

const dueFormatter = new Intl.DateTimeFormat("es-CO", { day: "numeric", month: "short", timeZone: "UTC" });

export function formatDue(dueDate: string): string {
  return dueFormatter.format(new Date(`${dueDate}T00:00:00Z`));
}
