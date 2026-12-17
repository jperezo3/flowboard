"use client";

import { useSyncExternalStore } from "react";
import type { AuthResponse } from "./types";

const KEY = "flowboard.session";

export type Session = AuthResponse;

type Listener = () => void;
const listeners = new Set<Listener>();
let cached: Session | null | undefined;

function read(): Session | null {
  try {
    const raw = window.localStorage.getItem(KEY);
    if (!raw) return null;
    const session = JSON.parse(raw) as Session;
    if (!session.token || new Date(session.expiresAt).getTime() <= Date.now()) {
      window.localStorage.removeItem(KEY);
      return null;
    }
    return session;
  } catch {
    return null;
  }
}

function notify() {
  for (const listener of listeners) listener();
}

/** Session kept in localStorage so a reload keeps the user signed in (HU-02). */
export const sessionStore = {
  subscribe(listener: Listener) {
    listeners.add(listener);
    const onStorage = (event: StorageEvent) => {
      if (event.key === KEY) {
        cached = undefined;
        listener();
      }
    };
    window.addEventListener("storage", onStorage);
    return () => {
      listeners.delete(listener);
      window.removeEventListener("storage", onStorage);
    };
  },
  getSnapshot(): Session | null {
    if (cached === undefined) cached = read();
    return cached;
  },
  /** On the server and during hydration the session is unknown. */
  getServerSnapshot(): Session | null | undefined {
    return undefined;
  },
  set(session: Session | null) {
    cached = session;
    if (session) window.localStorage.setItem(KEY, JSON.stringify(session));
    else window.localStorage.removeItem(KEY);
    notify();
  },
};

/** `undefined` while loading, `null` when signed out. */
export function useSession(): Session | null | undefined {
  return useSyncExternalStore<Session | null | undefined>(
    sessionStore.subscribe,
    sessionStore.getSnapshot,
    sessionStore.getServerSnapshot,
  );
}

export function currentToken(): string | undefined {
  if (typeof window === "undefined") return undefined;
  return sessionStore.getSnapshot()?.token;
}
