"use client";

import { currentToken, sessionStore } from "./session";
import type { Problem } from "./types";

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly problem?: Problem,
  ) {
    super(problem?.title ?? `Error ${status}`);
  }

  /** First validation message for a field, e.g. fieldError("Password"). */
  fieldError(field: string): string | undefined {
    return this.problem?.errors?.[field]?.[0];
  }
}

let realtimeConnectionId: string | null = null;

/**
 * The API excludes this SignalR connection when it broadcasts the change,
 * so the tab that made a change does not get its own event back.
 */
export function setRealtimeConnectionId(id: string | null) {
  realtimeConnectionId = id;
}

interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: unknown;
}

/** Calls the .NET API through the Next.js proxy at /api. */
export async function api<T>(path: string, { method = "GET", body }: RequestOptions = {}): Promise<T> {
  const token = currentToken();
  const headers: Record<string, string> = { accept: "application/json" };
  if (token) headers.authorization = `Bearer ${token}`;
  if (body !== undefined) headers["content-type"] = "application/json";
  if (realtimeConnectionId) headers["x-signalr-connection-id"] = realtimeConnectionId;

  let response: Response;
  try {
    response = await fetch(`/api${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      cache: "no-store",
    });
  } catch {
    throw new ApiError(0, { title: "Sin conexión. Revisa tu red e intenta de nuevo." });
  }

  if (response.status === 401 && token) {
    // Expired or invalid token: sign out so the UI sends the user to /login.
    sessionStore.set(null);
  }

  if (!response.ok) {
    let problem: Problem | undefined;
    try {
      problem = (await response.json()) as Problem;
    } catch {
      problem = undefined;
    }
    throw new ApiError(response.status, problem);
  }

  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}
