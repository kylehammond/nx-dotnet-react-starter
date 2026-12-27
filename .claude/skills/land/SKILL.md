---
name: land
description: Check, commit and push finished work in this repo straight to main, wait for CI, and update its board card. Use when a task is finished, or when asked to land, ship or push work here.
argument-hint: "[issue number]"
---

Land the current work. The issue number is `$ARGUMENTS`; if it's empty, use the one this work belongs to, or none.

Run the scripts from the repo root, in this order. Stop at the first failure, fix the cause and start again from step 2.

1. **Look at the change.** Read `git status` and `git diff`. Leave out anything that isn't part of this work, and ask if you're unsure whose it is. Update `README.md` and `CLAUDE.md` if the change makes them wrong.
2. **Check it:** `sh .claude/skills/land/scripts/check.sh`. It takes a few minutes and needs Docker, so allow a 10-minute timeout. Skip it only when the change touches nothing but docs or `.claude/`.
3. **Stage it:** `git add` the files that belong to this work.
4. **Push it:** `sh .claude/skills/land/scripts/push.sh "<subject>" "<body>"`. It looks for personal info and secrets, commits, pushes to `main` and waits for CI. The body says why, in a sentence or two, and ends with any attribution lines you were told to use.
5. **Update the card:** `sh .claude/skills/land/scripts/board.sh <issue> Done`, which also closes the issue. Use `"In Progress"` instead if someone still needs to try it.

Then say what landed, whether CI passed, and anything left to do.

- Never get past a failed check by weakening it, and never force-push.
- If the personal info check is wrong about something, show the line and ask.
