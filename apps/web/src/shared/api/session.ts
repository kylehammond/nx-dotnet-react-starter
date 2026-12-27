import { useSyncExternalStore } from 'react';

// Kept in memory only, so refreshing the page signs you out.
let token: string | null = null;
const listeners = new Set<() => void>();

export const getToken = () => token;

export function setToken(next: string | null) {
  if (next === token) return;
  token = next;
  listeners.forEach((listener) => listener());
}

export function subscribeToSession(listener: () => void) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export const useIsSignedIn = () => useSyncExternalStore(subscribeToSession, getToken) !== null;
