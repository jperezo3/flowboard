import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { todayIso } from "@/lib/board-state";
import type { Card } from "@/lib/types";
import { CardFace } from "./card-face";

const base: Card = {
  id: "1",
  columnId: "c",
  title: "Grabar video de la demo",
  description: "Plan B sin internet",
  dueDate: null,
  priority: "High",
  position: 1000,
  version: 1,
  updatedAt: "2026-12-16T00:00:00Z",
};

const daysFromToday = (days: number) => {
  const d = new Date();
  d.setDate(d.getDate() + days);
  return todayIso(d);
};

describe("CardFace", () => {
  it("shows title, description and priority", () => {
    render(<CardFace card={base} />);
    expect(screen.getByText("Grabar video de la demo")).toBeInTheDocument();
    expect(screen.getByText("Plan B sin internet")).toBeInTheDocument();
    expect(screen.getByText("Alta")).toBeInTheDocument();
  });

  it("highlights an overdue date in red (HU-09)", () => {
    render(<CardFace card={{ ...base, dueDate: daysFromToday(-1) }} />);
    const due = screen.getByTestId("due-date");
    expect(due).toHaveAttribute("data-overdue", "true");
    expect(due).toHaveClass("bg-red-600");
    expect(due).toHaveTextContent("Vencida");
  });

  it("does not highlight a future date", () => {
    render(<CardFace card={{ ...base, dueDate: daysFromToday(2) }} />);
    const due = screen.getByTestId("due-date");
    expect(due).toHaveAttribute("data-overdue", "false");
    expect(due).not.toHaveTextContent("Vencida");
  });
});
