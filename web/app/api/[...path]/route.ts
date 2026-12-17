import type { NextRequest } from "next/server";

/**
 * REST proxy: the browser calls /api/* on Vercel and this handler forwards the request to the .NET API.
 * The browser never needs CORS for REST. SignalR does not go through here: it connects straight to the API.
 */
const API_URL = (process.env.API_URL ?? "http://localhost:8080").replace(/\/$/, "");

const FORWARDED_REQUEST_HEADERS = ["authorization", "content-type", "accept", "x-signalr-connection-id"];

async function proxy(request: NextRequest, ctx: RouteContext<"/api/[...path]">) {
  const { path } = await ctx.params;
  const target = `${API_URL}/api/${path.map(encodeURIComponent).join("/")}${request.nextUrl.search}`;

  const headers = new Headers();
  for (const name of FORWARDED_REQUEST_HEADERS) {
    const value = request.headers.get(name);
    if (value) headers.set(name, value);
  }

  const hasBody = request.method !== "GET" && request.method !== "HEAD";

  let upstream: Response;
  try {
    upstream = await fetch(target, {
      method: request.method,
      headers,
      body: hasBody ? await request.arrayBuffer() : undefined,
      cache: "no-store",
      redirect: "manual",
    });
  } catch {
    return Response.json(
      { title: "No se pudo contactar la API. Si está en Render, puede estar despertando: intenta de nuevo.", status: 502 },
      { status: 502, headers: { "content-type": "application/problem+json" } },
    );
  }

  const responseHeaders = new Headers();
  const contentType = upstream.headers.get("content-type");
  if (contentType) responseHeaders.set("content-type", contentType);

  const body = upstream.status === 204 || upstream.status === 304 ? null : await upstream.arrayBuffer();
  return new Response(body, { status: upstream.status, headers: responseHeaders });
}

export { proxy as DELETE, proxy as GET, proxy as PATCH, proxy as POST, proxy as PUT };
