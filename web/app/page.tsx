"use client";

import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { Spinner } from "@/components/ui/button";
import { useSession } from "@/lib/session";

export default function Home() {
  const session = useSession();
  const router = useRouter();

  useEffect(() => {
    if (session !== undefined) router.replace(session ? "/boards" : "/login");
  }, [session, router]);

  return (
    <main className="grid flex-1 place-items-center text-slate-500">
      <Spinner className="size-6" />
    </main>
  );
}
