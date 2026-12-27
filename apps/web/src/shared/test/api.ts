/** Replaces the network with canned replies, keyed like `POST /auth/login`. Unlisted calls get an empty 500. */
export function stubApi(replies: Record<string, { status?: number; body?: unknown }>) {
  vi.stubGlobal('fetch', async (request: Request) => {
    const key = `${request.method} ${new URL(request.url).pathname.replace(/^\/api/, '')}`;
    const { status = 200, body } = replies[key] ?? { status: 500 };
    return body === undefined ? new Response(null, { status }) : Response.json(body, { status });
  });
}
