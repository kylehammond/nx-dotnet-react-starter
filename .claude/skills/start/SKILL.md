---
name: start
description: Start this repo's app (database, API and web app) and open it in the browser. Use when asked to start, run, launch or open the app, or to see a change working in it.
argument-hint: "[--telemetry]"
---

1. Run `pnpm dev $ARGUMENTS` from the repo root, in the background, because it runs until it's stopped. `--telemetry` also starts the viewer for logs and traces.
2. Wait for the line that starts with `Ready:`. If the command ends without it, show why. If Docker isn't running, ask before starting it.
3. Say the app is open at http://localhost:5173, that it's running in the background, and how to stop it.

To stop it, stop that background task. If it said "It's already running", someone else started it: leave it alone.

For a check without a person, use the browser tests instead (`pnpm nx run web:e2e`). They have their own ports and database.
