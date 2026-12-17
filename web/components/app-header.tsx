"use client";

import Link from "next/link";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { Logo } from "@/components/logo";
import { useAuthActions } from "@/features/auth/use-auth";
import { useSession } from "@/lib/session";

export function AppHeader({ children }: { children?: ReactNode }) {
  const session = useSession();
  const { logout } = useAuthActions();

  return (
    <header className="sticky top-0 z-30 border-b border-slate-200 bg-white/90 backdrop-blur">
      <div className="flex min-h-14 items-center gap-3 px-4">
        <Link href="/boards" aria-label="Ir a mis tableros" className="shrink-0">
          <Logo compact />
        </Link>
        <div className="flex min-w-0 flex-1 items-center gap-3">{children}</div>
        {session && (
          <span className="hidden max-w-40 truncate text-sm text-slate-600 sm:inline" title={session.user.email}>
            {session.user.name}
          </span>
        )}
        <Button variant="ghost" onClick={logout} className="shrink-0 px-3">
          Cerrar sesión
        </Button>
      </div>
    </header>
  );
}
