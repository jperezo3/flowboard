"use client";

import Link from "next/link";
import { useState, type FormEvent } from "react";
import { Button, Spinner } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { AuthLayout } from "@/features/auth/auth-layout";
import { useAuthActions, useRedirectIfSignedIn } from "@/features/auth/use-auth";
import { ApiError } from "@/lib/api";

export default function LoginPage() {
  useRedirectIfSignedIn();
  const { login, demo } = useAuthActions();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [pending, setPending] = useState<"demo" | "login" | null>(null);
  const [error, setError] = useState<string | null>(null);

  async function run(kind: "demo" | "login", action: () => Promise<void>) {
    setPending(kind);
    setError(null);
    try {
      await action();
      // Next.js keeps this page mounted after navigating away, so clear it for the next sign-in.
      setEmail("");
      setPassword("");
    } catch (e) {
      setError(e instanceof ApiError ? e.message : "Algo salió mal. Intenta de nuevo.");
    } finally {
      setPending(null);
    }
  }

  function onSubmit(event: FormEvent) {
    event.preventDefault();
    void run("login", () => login(email, password));
  }

  return (
    <AuthLayout title="Bienvenido" subtitle="Tablero Kanban colaborativo: lo que mueves aparece al instante en todos los dispositivos.">
      <Button className="h-14 w-full text-base" disabled={pending !== null} onClick={() => void run("demo", demo)}>
        {pending === "demo" ? <Spinner /> : null}
        Probar demo
      </Button>
      <p className="mt-2 text-center text-xs text-slate-500">Entra sin registrarte a un tablero de ejemplo.</p>

      <div className="my-8 flex items-center gap-3 text-xs text-slate-400">
        <span className="h-px flex-1 bg-slate-300" />o con tu cuenta
        <span className="h-px flex-1 bg-slate-300" />
      </div>

      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <Field
          id="email"
          label="Email"
          type="email"
          autoComplete="email"
          required
          value={email}
          onChange={(e) => setEmail(e.target.value)}
        />
        <Field
          id="password"
          label="Contraseña"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        {error && (
          <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
            {error}
          </p>
        )}
        <Button type="submit" variant="secondary" className="w-full" disabled={pending !== null || !email || !password}>
          {pending === "login" ? <Spinner /> : null}
          Iniciar sesión
        </Button>
      </form>

      <p className="mt-6 text-center text-sm text-slate-600">
        ¿No tienes cuenta?{" "}
        <Link href="/register" className="font-semibold text-indigo-600 hover:underline">
          Crear cuenta
        </Link>
      </p>
    </AuthLayout>
  );
}
