// pnpm dev [--telemetry] [--no-open]: starts the database, API and web app, and opens the browser. Ctrl+C stops them all.
import { spawn, spawnSync } from 'node:child_process';
import { setTimeout as sleep } from 'node:timers/promises';

process.chdir(new URL('..', import.meta.url).pathname);
const web = 'http://localhost:5173';
const api = 'http://localhost:5031';
const viewer = 'http://localhost:18888';

const args = process.argv.slice(2);
if (args.some((a) => !['--telemetry', '--no-open'].includes(a))) fail('Usage: pnpm dev [--telemetry] [--no-open]');
const telemetry = args.includes('--telemetry');

function fail(message) {
  console.error(message);
  process.exit(1);
}
const run = (command, ...rest) => spawnSync(command, rest, { stdio: 'inherit' }).status === 0;
const compose = ['compose', '--profile', 'telemetry'];

const get = (url) => fetch(url, { signal: AbortSignal.timeout(2000) }).catch(() => null);
// Asks the API first: the web app logs an error when it can't pass a call on yet.
const isReady = async () => (await get(`${api}/api/health`))?.ok && (await get(`${web}/api/health`))?.ok;

function show(url) {
  console.log(`Ready: ${url}`);
  if (args.includes('--no-open')) return;
  const opener = process.platform === 'darwin' ? 'open' : 'xdg-open';
  spawn(opener, [url], { stdio: 'ignore' }).on('error', () => {});
}

if (await isReady()) {
  console.log("It's already running.");
  show(web);
} else {
  await start();
}

async function start() {
  for (const url of [api, web]) if (await get(url)) fail(`Something else is using ${url}. Stop it and try again.`);
  if (spawnSync('docker', ['info'], { stdio: 'ignore' }).status !== 0)
    fail("Docker isn't running. Start Docker Desktop and try again.");
  if (!run('pnpm', 'install', '--frozen-lockfile')) process.exit(1);

  // Containers that were already running are left running afterwards.
  const services = telemetry ? ['postgres', 'telemetry'] : ['postgres'];
  const running = spawnSync('docker', [...compose, 'ps', '--services', '--status', 'running'], { encoding: 'utf8' }).stdout.split('\n');
  const started = services.filter((s) => !running.includes(s));

  let apps;
  let stopping = false;
  const stop = () => {
    if (stopping) return;
    stopping = true;
    if (apps) process.kill(-apps.pid, 'SIGTERM');
    else finish();
  };
  const finish = (code = 0) => {
    if (started.length) run('docker', ...compose, 'stop', ...started);
    process.exit(stopping ? 0 : code);
  };
  for (const signal of ['SIGINT', 'SIGTERM', 'SIGHUP']) process.on(signal, stop);

  if (!run('docker', ...compose, 'up', '-d', '--wait', ...services)) finish(1);
  if (!run('sh', 'scripts/db.sh', 'migrate')) finish(1);

  // In a group of their own, so that Ctrl+C reaches only this script, which then stops them all together.
  // Their input stays open but unused, because Vite stops when its input ends.
  apps = spawn('node_modules/.bin/nx', ['run-many', '-t', 'serve', '-p', 'api', 'web', '--output-style=stream'], {
    detached: true,
    stdio: ['pipe', 'inherit', 'inherit'],
    env: { ...process.env, NX_TUI: 'false', ...(telemetry && { OTEL_EXPORTER_OTLP_ENDPOINT: 'http://localhost:4317' }) },
  });
  apps.on('exit', (code) => finish(code ?? 1));
  apps.on('error', (error) => {
    console.error(error.message);
    finish(1);
  });

  while (!stopping && !(await isReady())) await sleep(1000);
  if (stopping) return;
  show(web);
  if (telemetry) show(viewer);
}
