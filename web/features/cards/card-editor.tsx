"use client";

import { motion } from "motion/react";
import { useEffect, useState, type FormEvent } from "react";
import { Button } from "@/components/ui/button";
import type { Priority } from "@/lib/types";
import { PRIORITY } from "./card-face";

export interface CardValues {
  title: string;
  description: string;
  dueDate: string;
  priority: Priority;
}

export const EMPTY_CARD: CardValues = { title: "", description: "", dueDate: "", priority: "Medium" };

const TITLE_MAX = 120;

/** Side panel on desktop, bottom sheet on phones (HU-10). */
export function CardEditor({
  heading,
  initial,
  onClose,
  onSubmit,
  onDelete,
}: {
  heading: string;
  initial: CardValues;
  onClose: () => void;
  onSubmit: (values: CardValues) => void;
  onDelete?: () => void;
}) {
  const [values, setValues] = useState(initial);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [touched, setTouched] = useState(false);

  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  const titleError = !values.title.trim()
    ? "El título es obligatorio."
    : values.title.length > TITLE_MAX
      ? `Máximo ${TITLE_MAX} caracteres.`
      : null;

  function submit(event: FormEvent) {
    event.preventDefault();
    setTouched(true);
    if (titleError) return;
    onSubmit({ ...values, title: values.title.trim() });
  }

  const set = <K extends keyof CardValues>(key: K, value: CardValues[K]) => setValues((v) => ({ ...v, [key]: value }));

  return (
    <>
      <motion.div
        className="fixed inset-0 z-40 bg-slate-900/30"
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        exit={{ opacity: 0 }}
        onClick={onClose}
        aria-hidden
      />
      <motion.div
        role="dialog"
        aria-modal="true"
        aria-labelledby="card-editor-heading"
        className="fixed inset-x-0 bottom-0 z-50 max-h-[90dvh] overflow-y-auto rounded-t-3xl bg-white p-5 pb-8 shadow-2xl md:inset-y-0 md:left-auto md:right-0 md:max-h-none md:w-[420px] md:rounded-none md:p-6"
        initial={{ opacity: 0, y: 40 }}
        animate={{ opacity: 1, y: 0 }}
        exit={{ opacity: 0, y: 40 }}
        transition={{ type: "spring", stiffness: 420, damping: 38 }}
      >
        <div aria-hidden className="mx-auto mb-4 h-1.5 w-10 rounded-full bg-slate-300 md:hidden" />
        <div className="flex items-start justify-between gap-4">
          <h2 id="card-editor-heading" className="text-lg font-semibold text-slate-900">
            {heading}
          </h2>
          <Button variant="ghost" onClick={onClose} aria-label="Cerrar" className="-mr-2 -mt-1 size-11 px-0 text-xl">
            ×
          </Button>
        </div>

        <form onSubmit={submit} className="mt-4 space-y-4" noValidate>
          <div>
            <label htmlFor="card-title" className="mb-1.5 block text-sm font-medium text-slate-700">
              Título
            </label>
            <input
              id="card-title"
              autoFocus
              value={values.title}
              maxLength={TITLE_MAX + 20}
              onChange={(e) => set("title", e.target.value)}
              aria-invalid={touched && titleError ? true : undefined}
              className="block min-h-11 w-full rounded-xl border border-slate-300 px-3 text-base outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 aria-invalid:border-red-500 sm:text-sm"
            />
            <div className="mt-1 flex justify-between text-xs">
              <span className="text-red-600">{touched ? titleError : null}</span>
              <span className={values.title.length > TITLE_MAX ? "text-red-600" : "text-slate-400"}>
                {values.title.length}/{TITLE_MAX}
              </span>
            </div>
          </div>

          <div>
            <label htmlFor="card-description" className="mb-1.5 block text-sm font-medium text-slate-700">
              Descripción
            </label>
            <textarea
              id="card-description"
              rows={4}
              value={values.description}
              onChange={(e) => set("description", e.target.value)}
              className="block w-full rounded-xl border border-slate-300 px-3 py-2 text-base outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 sm:text-sm"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label htmlFor="card-due" className="mb-1.5 block text-sm font-medium text-slate-700">
                Fecha límite
              </label>
              <input
                id="card-due"
                type="date"
                value={values.dueDate}
                onChange={(e) => set("dueDate", e.target.value)}
                className="block min-h-11 w-full rounded-xl border border-slate-300 px-3 text-base outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 sm:text-sm"
              />
            </div>
            <fieldset>
              <legend className="mb-1.5 block text-sm font-medium text-slate-700">Prioridad</legend>
              <div className="flex gap-1">
                {(Object.keys(PRIORITY) as Priority[]).map((p) => (
                  <label
                    key={p}
                    className={`flex min-h-11 flex-1 cursor-pointer items-center justify-center rounded-xl text-xs font-semibold ring-1 transition has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-indigo-500 ${
                      values.priority === p ? `${PRIORITY[p].badge} ring-current` : "text-slate-500 ring-slate-300"
                    }`}
                  >
                    <input
                      type="radio"
                      name="priority"
                      value={p}
                      checked={values.priority === p}
                      onChange={() => set("priority", p)}
                      className="sr-only"
                    />
                    {PRIORITY[p].label}
                  </label>
                ))}
              </div>
            </fieldset>
          </div>

          <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-between">
            {onDelete ? (
              confirmDelete ? (
                <div className="flex gap-2">
                  <Button variant="danger" onClick={onDelete} className="flex-1">
                    Sí, eliminar
                  </Button>
                  <Button variant="secondary" onClick={() => setConfirmDelete(false)} className="flex-1">
                    Cancelar
                  </Button>
                </div>
              ) : (
                <Button variant="ghost" onClick={() => setConfirmDelete(true)} className="text-red-600 hover:bg-red-50">
                  Eliminar
                </Button>
              )
            ) : (
              <span />
            )}
            <Button type="submit">Guardar</Button>
          </div>
        </form>
      </motion.div>
    </>
  );
}
