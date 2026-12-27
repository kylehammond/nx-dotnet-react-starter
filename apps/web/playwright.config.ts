import { defineConfig, devices, type PlaywrightTestConfig } from '@playwright/test';

// Its own ports and database, so a running dev stack is never touched.
const API_URL = 'http://localhost:5032';
const WEB_URL = 'http://localhost:5174';
const GITHUB_URL = 'http://localhost:5033';

// Set by e2e/container.sh, which tests the production container instead of the dev servers.
const containerUrl = process.env.E2E_BASE_URL;

const fakeGitHub = { command: 'node e2e/fake-github.mjs', url: `${GITHUB_URL}/health`, env: { PORT: '5033' } };
const devServers: Extract<PlaywrightTestConfig['webServer'], unknown[]> = [
  {
    command: 'docker compose up -d --wait postgres && dotnet run --project apps/api/src --no-launch-profile',
    cwd: '../..',
    url: `${API_URL}/health`,
    timeout: 180_000,
    env: {
      ASPNETCORE_ENVIRONMENT: 'Development',
      ASPNETCORE_URLS: API_URL,
      Connectors__Postgres__ConnectionString: 'Host=localhost;Port=5432;Database=app_e2e;Username=app;Password=app',
      Connectors__GitHub__ClientId: 'e2e-client',
      Connectors__GitHub__ClientSecret: 'e2e-secret',
      Connectors__GitHub__AuthorizationEndpoint: `${GITHUB_URL}/login/oauth/authorize`,
      Connectors__GitHub__TokenEndpoint: `${GITHUB_URL}/login/oauth/access_token`,
      Connectors__GitHub__UserInformationEndpoint: `${GITHUB_URL}/user`,
    },
  },
  { command: 'pnpm exec vite --port 5174 --strictPort', url: WEB_URL, env: { API_URL } },
];

export default defineConfig({
  testDir: './e2e',
  use: { baseURL: containerUrl ?? WEB_URL },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: containerUrl ? [fakeGitHub] : [fakeGitHub, ...devServers],
});
