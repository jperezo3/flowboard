import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ToastProvider } from "@/components/ui/toast";
import { InviteDialog } from "./invite-dialog";

/** Stubs the network: the dialog goes through the real api() client and the /api proxy path. */
function respondWith(status: number, body: unknown) {
  const fetchMock = vi.fn(async () => new Response(JSON.stringify(body), { status }));
  vi.stubGlobal("fetch", fetchMock);
  return fetchMock;
}

function renderDialog() {
  const onClose = vi.fn();
  render(
    <ToastProvider>
      <InviteDialog boardId="b1" onClose={onClose} />
    </ToastProvider>,
  );
  return onClose;
}

function invite(email: string) {
  fireEvent.change(screen.getByLabelText("Email"), { target: { value: email } });
  fireEvent.click(screen.getByRole("button", { name: "Invitar" }));
}

describe("InviteDialog (HU-06)", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("invites by email and closes", async () => {
    const fetchMock = respondWith(201, { userId: "u2", name: "Luis", email: "luis@x.dev", role: "Member" });
    const onClose = renderDialog();

    invite(" luis@x.dev ");

    expect(await screen.findByText("Luis ahora es miembro del tablero.")).toBeInTheDocument();
    expect(onClose).toHaveBeenCalled();
    expect(fetchMock).toHaveBeenCalledWith(
      "/api/boards/b1/members",
      expect.objectContaining({ method: "POST", body: JSON.stringify({ email: "luis@x.dev" }) }),
    );
  });

  it("shows a notice when the email has no account", async () => {
    respondWith(404, { status: 404, title: "No hay ninguna cuenta con ese email. Pídele que se registre primero." });
    const onClose = renderDialog();

    invite("nadie@x.dev");

    expect(await screen.findByText(/Pídele que se registre primero/)).toBeInTheDocument();
    expect(onClose).not.toHaveBeenCalled();
  });
});
