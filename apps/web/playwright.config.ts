import { defineConfig, devices } from '@playwright/test';

// Its own ports and database, so a running dev stack is never touched.
const API_URL = 'http://localhost:5032';
const WEB_URL = 'http://localhost:5174';
const GITHUB_URL = 'http://localhost:5033';

export default defineConfig({
  testDir: './e2e',
  use: { baseURL: WEB_URL },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    { command: 'node e2e/fake-github.mjs', url: `${GITHUB_URL}/health`, env: { PORT: '5033' } },
    {
      command: 'docker compose up -d --wait postgres && dotnet run --project apps/api --no-launch-profile',
      cwd: '../..',
      url: `${API_URL}/health`,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: API_URL,
        ConnectionStrings__Default: 'Host=localhost;Port=5432;Database=app_e2e;Username=app;Password=app',
        Auth__GitHub__ClientId: 'e2e-client',
        Auth__GitHub__ClientSecret: 'e2e-secret',
        Auth__GitHub__AuthorizationEndpoint: `${GITHUB_URL}/login/oauth/authorize`,
        Auth__GitHub__TokenEndpoint: `${GITHUB_URL}/login/oauth/access_token`,
        Auth__GitHub__UserInformationEndpoint: `${GITHUB_URL}/user`,
      },
    },
    {
      command: 'pnpm exec vite --port 5174 --strictPort',
      url: WEB_URL,
      env: { API_URL },
    },
  ],
});
