"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useState, type FormEvent } from "react";
import { AppHeader } from "@/components/app-header";
import { Button, Spinner } from "@/components/ui/button";
import { useToast } from "@/components/ui/toast";
import { useRequireSession } from "@/features/auth/use-auth";
import { ApiError, api } from "@/lib/api";
import type { Board, BoardList, BoardSummary } from "@/lib/types";

export default function BoardsPage() {
  const session = useRequireSession();
  const router = useRouter();
  const toast = useToast();
  const [boards, setBoards] = useState<BoardList | null>(null);
  const [name, setName] = useState("");
  const [creating, setCreating] = useState(false);

  const load = useCallback(
    () =>
      api<BoardList>("/boards").then(setBoards, (e: unknown) =>
        toast(e instanceof ApiError ? e.message : "No se pudieron cargar los tableros.", "error"),
      ),
    [toast],
  );

  useEffect(() => {
    if (session) void load();
  }, [session, load]);

  async function onCreate(event: FormEvent) {
    event.preventDefault();
    const trimmed = name.trim();
    if (!trimmed) return;
    setCreating(true);
    try {
      const board = await api<Board>("/boards", { method: "POST", body: { name: trimmed, id: crypto.randomUUID() } });
      router.push(`/boards/${board.id}`);
    } catch (e) {
      toast(e instanceof ApiError ? e.message : "No se pudo crear el tablero.", "error");
      setCreating(false);
    }
  }

  return (
    <>
      <AppHeader />
      <main className="mx-auto w-full max-w-5xl flex-1 px-4 py-8">
        <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <h1 className="text-2xl font-semibold tracking-tight text-slate-900">Mis tableros</h1>
            <p className="mt-1 text-sm text-slate-600">Ábrelos en varios dispositivos y mira los cambios en vivo.</p>
          </div>
          <form onSubmit={onCreate} className="flex w-full gap-2 sm:w-auto">
            <label htmlFor="board-name" className="sr-only">
              Nombre del tablero
            </label>
            <input
              id="board-name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              maxLength={80}
              placeholder="Nombre del nuevo tablero"
              className="min-h-11 min-w-0 flex-1 rounded-xl border border-slate-300 bg-white px-3 text-base shadow-sm outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 sm:w-64 sm:text-sm"
            />
            <Button type="submit" disabled={creating || !name.trim()}>
              {creating ? <Spinner /> : null}
              Crear
            </Button>
          </form>
        </div>

        <BoardSection title="Propios" boards={boards?.owned} empty="Aún no tienes tableros. Crea el primero arriba." />
        <BoardSection title="Compartidos conmigo" boards={boards?.shared} empty="Nadie te ha compartido tableros todavía." />
      </main>
    </>
  );
}

function BoardSection({ title, boards, empty }: { title: string; boards?: BoardSummary[]; empty: string }) {
  return (
    <section className="mt-10" aria-busy={!boards}>
      <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-500">{title}</h2>
      <ul className="mt-3 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {!boards &&
          Array.from({ length: 3 }, (_, i) => (
            <li key={i} className="h-24 animate-pulse rounded-2xl bg-slate-200/80" aria-hidden />
          ))}
        {boards?.map((board) => (
          <li key={board.id}>
            <Link
              href={`/boards/${board.id}`}
              className="flex h-24 flex-col justify-between rounded-2xl bg-white p-4 shadow-sm ring-1 ring-slate-200 transition hover:-translate-y-0.5 hover:shadow-md hover:ring-indigo-300"
            >
              <span className="line-clamp-2 font-semibold text-slate-900">{board.name}</span>
              <span className="text-xs text-slate-500">{board.role === "Owner" ? "Propietario" : "Miembro"}</span>
            </Link>
          </li>
        ))}
      </ul>
      {boards?.length === 0 && <p className="mt-3 text-sm text-slate-500">{empty}</p>}
    </section>
  );
}
