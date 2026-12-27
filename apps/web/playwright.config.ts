import { defineConfig, devices } from '@playwright/test';

// Its own ports and database, so a running dev stack is never touched.
const API_URL = 'http://localhost:5032';
const WEB_URL = 'http://localhost:5174';

export default defineConfig({
  testDir: './e2e',
  use: { baseURL: WEB_URL },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      command: 'docker compose up -d --wait postgres && dotnet run --project apps/api --no-launch-profile',
      cwd: '../..',
      url: `${API_URL}/health`,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: API_URL,
        ConnectionStrings__Default: 'Host=localhost;Port=5432;Database=app_e2e;Username=app;Password=app',
      },
    },
    {
      command: 'pnpm exec vite --port 5174 --strictPort',
      url: WEB_URL,
      env: { API_URL },
    },
  ],
});
