import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  server: {
    // The browser only talks to the web server, so the API needs no CORS setup in development.
    proxy: {
      // The object form keeps the browser's host name, which the API needs to build the login callback URL.
      '/api': { target: process.env.API_URL ?? 'http://localhost:5031' },
    },
  },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./src/shared/test/setup.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
    coverage: { include: ['src/**'], reportsDirectory: '../../dist/coverage/web' },
  },
});
