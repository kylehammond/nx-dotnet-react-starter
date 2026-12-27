import { api } from './client';
import { isApiError } from './errors';

const reported = new Set<string>();

/** Sends a browser error to our own logs. The API already logs its own errors, so those are skipped. */
export function reportError(error: unknown) {
  if (isApiError(error)) return;
  const { message, stack } = error instanceof Error ? error : new Error(String(error));
  // A broken page can fail over and over.
  if (reported.has(message) || reported.size >= 5) return;
  reported.add(message);

  const body = {
    message: message.slice(0, 500) || 'Unknown error',
    stack: stack?.slice(0, 5000),
    page: window.location.pathname.slice(0, 200),
  };
  api.POST('/browser-errors', { body }).catch(() => {});
}

export function reportUncaughtErrors() {
  window.addEventListener('error', (e) => reportError(e.error ?? e.message));
  window.addEventListener('unhandledrejection', (e) => reportError(e.reason));
}
