export type Priority = "Low" | "Medium" | "High";
export type BoardRole = "Owner" | "Member";

export interface User {
  id: string;
  name: string;
  email: string;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: User;
}

export interface Card {
  id: string;
  columnId: string;
  title: string;
  description: string | null;
  /** ISO date, YYYY-MM-DD. */
  dueDate: string | null;
  priority: Priority;
  position: number;
  version: number;
  updatedAt: string;
}

export interface Column {
  id: string;
  name: string;
  position: number;
  version: number;
  cards: Card[];
}

export interface Board {
  id: string;
  name: string;
  role: BoardRole;
  columns: Column[];
}

export interface BoardSummary {
  id: string;
  name: string;
  role: BoardRole;
  createdAt: string;
}

export interface BoardList {
  owned: BoardSummary[];
  shared: BoardSummary[];
}

export interface CardMovedEvent {
  cardId: string;
  columnId: string;
  position: number;
  version: number;
}

/** RFC 9457 ProblemDetails as returned by the API. */
export interface Member {
  userId: string;
  name: string;
  email: string;
  role: BoardRole;
}

export interface Problem {
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}
