"use client";

import { useRouter } from "next/navigation";
import { useCallback, useEffect } from "react";
import { api } from "@/lib/api";
import { sessionStore, useSession, type Session } from "@/lib/session";
import type { AuthResponse } from "@/lib/types";

/** Redirects to /login when there is no session. Returns undefined while loading. */
export function useRequireSession(): Session | null | undefined {
  const session = useSession();
  const router = useRouter();

  useEffect(() => {
    if (session === null) router.replace("/login");
  }, [session, router]);

  return session;
}

/** Redirects to /boards when the user is already signed in. */
export function useRedirectIfSignedIn() {
  const session = useSession();
  const router = useRouter();

  useEffect(() => {
    if (session) router.replace("/boards");
  }, [session, router]);

  return session;
}

export function useAuthActions() {
  const router = useRouter();

  const signIn = useCallback(
    async (request: Promise<AuthResponse>) => {
      const response = await request;
      sessionStore.set(response);
      router.replace("/boards");
    },
    [router],
  );

  return {
    login: (email: string, password: string) =>
      signIn(api<AuthResponse>("/auth/login", { method: "POST", body: { email, password } })),
    register: (name: string, email: string, password: string) =>
      signIn(api<AuthResponse>("/auth/register", { method: "POST", body: { name, email, password } })),
    demo: () => signIn(api<AuthResponse>("/auth/demo", { method: "POST" })),
    logout: () => {
      sessionStore.set(null);
      router.replace("/login");
    },
  };
}
