import { describe, expect, it } from "vitest";
import {
  applyCardMoved,
  isOverdue,
  locateCard,
  placeCard,
  positionBetween,
  removeCard,
  upsertCard,
} from "./board-state";
import type { Board, Card } from "./types";

const card = (id: string, columnId: string, position: number, version = 1): Card => ({
  id,
  columnId,
  title: id,
  description: null,
  dueDate: null,
  priority: "Medium",
  position,
  version,
  updatedAt: "2026-12-16T00:00:00Z",
});

const board = (): Board => ({
  id: "b",
  name: "Demo",
  role: "Owner",
  columns: [
    { id: "todo", name: "Por hacer", position: 1000, version: 1, cards: [card("a", "todo", 1000), card("b", "todo", 2000), card("c", "todo", 3000)] },
    { id: "done", name: "Hecho", position: 2000, version: 1, cards: [card("x", "done", 1000)] },
  ],
});

const ids = (b: Board, columnId: string) => b.columns.find((c) => c.id === columnId)!.cards.map((c) => c.id);

describe("positionBetween", () => {
  it("uses the midpoint between neighbours, like the API", () => {
    expect(positionBetween(1000, 2000)).toBe(1500);
    expect(positionBetween(undefined, undefined)).toBe(1000);
    expect(positionBetween(3000, undefined)).toBe(4000);
    expect(positionBetween(undefined, 1000)).toBe(0);
  });
});

describe("placeCard", () => {
  it("reorders inside a column like arrayMove", () => {
    expect(ids(placeCard(board(), "a", "todo", "c"), "todo")).toEqual(["b", "c", "a"]);
    expect(ids(placeCard(board(), "c", "todo", "a"), "todo")).toEqual(["c", "a", "b"]);
  });

  it("moves to another column before the card it is over", () => {
    const next = placeCard(board(), "b", "done", "x");
    expect(ids(next, "todo")).toEqual(["a", "c"]);
    expect(ids(next, "done")).toEqual(["b", "x"]);
    expect(locateCard(next, "b")).toMatchObject({ columnId: "done", index: 0, after: { id: "x" } });
  });

  it("appends when dropped on the column itself", () => {
    expect(ids(placeCard(board(), "a", "done"), "done")).toEqual(["x", "a"]);
  });
});

describe("realtime events", () => {
  it("CardMoved moves the card and keeps the column sorted by position", () => {
    const next = applyCardMoved(board(), { cardId: "a", columnId: "done", position: 500, version: 9 });
    expect(ids(next, "todo")).toEqual(["b", "c"]);
    expect(ids(next, "done")).toEqual(["a", "x"]);
    expect(next.columns[1].cards[0].version).toBe(9);
  });

  it("CardMoved for an unknown card is ignored", () => {
    const b = board();
    expect(applyCardMoved(b, { cardId: "zzz", columnId: "done", position: 1, version: 1 })).toBe(b);
  });

  it("CardCreated is idempotent and CardDeleted removes the card", () => {
    const created = card("n", "todo", 2500);
    const once = upsertCard(board(), created);
    const twice = upsertCard(once, created);
    expect(ids(twice, "todo")).toEqual(["a", "b", "n", "c"]);
    expect(ids(removeCard(twice, "n"), "todo")).toEqual(["a", "b", "c"]);
  });
});

describe("isOverdue", () => {
  it("is true only for dates before today", () => {
    expect(isOverdue("2026-12-15", "2026-12-16")).toBe(true);
    expect(isOverdue("2026-12-16", "2026-12-16")).toBe(false);
    expect(isOverdue(null, "2026-12-16")).toBe(false);
  });
});
