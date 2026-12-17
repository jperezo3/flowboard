"use client";

import Link from "next/link";
import { useState, type FormEvent } from "react";
import { Button, Spinner } from "@/components/ui/button";
import { Field } from "@/components/ui/field";
import { AuthLayout } from "@/features/auth/auth-layout";
import { useAuthActions, useRedirectIfSignedIn } from "@/features/auth/use-auth";
import { ApiError } from "@/lib/api";

export default function RegisterPage() {
  useRedirectIfSignedIn();
  const { register } = useAuthActions();
  const [form, setForm] = useState({ name: "", email: "", password: "" });
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);

  const update = (field: keyof typeof form) => (e: { target: { value: string } }) =>
    setForm((f) => ({ ...f, [field]: e.target.value }));

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    setPending(true);
    setError(null);
    try {
      await register(form.name, form.email, form.password);
      // Next.js keeps this page mounted after navigating away, so clear it.
      setForm({ name: "", email: "", password: "" });
    } catch (e) {
      setError(e instanceof ApiError ? e : new ApiError(0, { title: "Algo salió mal. Intenta de nuevo." }));
    } finally {
      setPending(false);
    }
  }

  const hasFieldErrors = Boolean(error?.problem?.errors);

  return (
    <AuthLayout title="Crea tu cuenta" subtitle="Tus tableros, compartidos con tu equipo en tiempo real.">
      <form onSubmit={onSubmit} className="space-y-4" noValidate>
        <Field
          id="name"
          label="Nombre"
          autoComplete="name"
          maxLength={80}
          required
          value={form.name}
          onChange={update("name")}
          error={error?.fieldError("Name")}
        />
        <Field
          id="email"
          label="Email"
          type="email"
          autoComplete="email"
          required
          value={form.email}
          onChange={update("email")}
          error={error?.fieldError("Email")}
        />
        <Field
          id="password"
          label="Contraseña"
          type="password"
          autoComplete="new-password"
          required
          value={form.password}
          onChange={update("password")}
          error={error?.problem?.errors?.Password?.join(" ")}
        />
        <p className="-mt-2 text-xs text-slate-500">Mínimo 8 caracteres y al menos un número.</p>
        {error && !hasFieldErrors && (
          <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
            {error.message}
          </p>
        )}
        <Button type="submit" className="w-full" disabled={pending}>
          {pending ? <Spinner /> : null}
          Crear cuenta
        </Button>
      </form>
      <p className="mt-6 text-center text-sm text-slate-600">
        ¿Ya tienes cuenta?{" "}
        <Link href="/login" className="font-semibold text-indigo-600 hover:underline">
          Inicia sesión
        </Link>
      </p>
    </AuthLayout>
  );
}
