import { defineConfig, devices, type PlaywrightTestConfig } from '@playwright/test';

// Its own ports and database, so a running dev stack is never touched.
const API_URL = 'http://localhost:5032';
const WEB_URL = 'http://localhost:5174';
const STAND_INS_URL = 'http://localhost:5033';

// Set by e2e/container.sh, which tests the production container instead of the dev servers.
const containerUrl = process.env.E2E_BASE_URL;

const standIns = { command: 'node e2e/stand-ins.mjs', url: `${STAND_INS_URL}/health`, env: { PORT: '5033' } };
const devServers: Extract<PlaywrightTestConfig['webServer'], unknown[]> = [
  {
    command: 'DATABASE=app_e2e sh scripts/db.sh migrate && dotnet run --project apps/api/src --no-launch-profile',
    cwd: '../..',
    url: `${API_URL}/health`,
    timeout: 180_000,
    env: {
      ASPNETCORE_ENVIRONMENT: 'Development',
      ASPNETCORE_URLS: API_URL,
      Connectors__Postgres__ConnectionString: 'Host=localhost;Port=5432;Database=app_e2e;Username=app;Password=app',
      Connectors__GitHub__ClientId: 'e2e-client',
      Connectors__GitHub__ClientSecret: 'e2e-secret',
      Connectors__GitHub__AuthorizationEndpoint: `${STAND_INS_URL}/login/oauth/authorize`,
      Connectors__GitHub__TokenEndpoint: `${STAND_INS_URL}/login/oauth/access_token`,
      Connectors__GitHub__UserInformationEndpoint: `${STAND_INS_URL}/user`,
      Connectors__OpenMeteo__SearchUrl: `${STAND_INS_URL}/v1/search`,
      Connectors__OpenMeteo__ForecastUrl: `${STAND_INS_URL}/v1/forecast`,
    },
  },
  { command: 'pnpm exec vite --port 5174 --strictPort', url: WEB_URL, env: { API_URL } },
];

export default defineConfig({
  testDir: './e2e',
  use: { baseURL: containerUrl ?? WEB_URL },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: containerUrl ? [standIns] : [standIns, ...devServers],
});
