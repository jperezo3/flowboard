"use client";

import { motion } from "motion/react";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { Button, Spinner } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { useToast } from "@/components/ui/toast";
import { ApiError, api } from "@/lib/api";
import type { Member } from "@/lib/types";

/** HU-06: the owner invites a registered user to the board by email. */
export function InviteDialog({ boardId, onClose }: { boardId: string; onClose: () => void }) {
  const toast = useToast();
  const [email, setEmail] = useState("");
  const [error, setError] = useState<string>();
  const [sending, setSending] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    inputRef.current?.focus();
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!email.trim()) {
      setError("Escribe el email de la persona que quieres invitar.");
      return;
    }
    setSending(true);
    setError(undefined);
    try {
      const member = await api<Member>(`/boards/${boardId}/members`, { method: "POST", body: { email: email.trim() } });
      toast(`${member.name} ahora es miembro del tablero.`);
      onClose();
    } catch (err) {
      if (err instanceof ApiError && [400, 403, 404, 409].includes(err.status)) {
        setError(err.fieldError("Email") ?? err.problem?.title ?? err.problem?.detail ?? "No se pudo invitar.");
      } else {
        setError("No se pudo invitar. Inténtalo de nuevo.");
      }
    } finally {
      setSending(false);
    }
  }

  return (
    <div className="fixed inset-0 z-50 flex items-end justify-center sm:items-center">
      <motion.div
        className="absolute inset-0 bg-slate-900/40"
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        exit={{ opacity: 0 }}
        onClick={onClose}
      />
      <motion.div
        role="dialog"
        aria-modal="true"
        aria-labelledby="invite-title"
        className="relative w-full rounded-t-2xl bg-white p-5 shadow-xl sm:max-w-md sm:rounded-2xl"
        initial={{ opacity: 0, y: 24 }}
        animate={{ opacity: 1, y: 0 }}
        exit={{ opacity: 0, y: 24 }}
        transition={{ type: "spring", damping: 28, stiffness: 320 }}
      >
        <h2 id="invite-title" className="text-lg font-semibold text-slate-900">
          Invitar al tablero
        </h2>
        <p className="mt-1 text-sm text-slate-600">
          La persona debe tener una cuenta en FlowBoard. Verá el tablero en su lista y los cambios en tiempo real.
        </p>
        <form onSubmit={submit} noValidate className="mt-4 space-y-4">
          <Field
            ref={inputRef}
            id="invite-email"
            label="Email"
            type="email"
            autoComplete="off"
            placeholder="nombre@ejemplo.com"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            error={error}
          />
          <div className="flex justify-end gap-2">
            <Button variant="ghost" onClick={onClose}>
              Cancelar
            </Button>
            <Button type="submit" disabled={sending}>
              {sending && <Spinner />}
              Invitar
            </Button>
          </div>
        </form>
      </motion.div>
    </div>
  );
}
