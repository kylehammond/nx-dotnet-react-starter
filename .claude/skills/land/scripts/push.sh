#!/bin/sh
# push.sh "<subject>" "<body>": commits what's staged, pushes it to main and waits for CI.
cd "$(git rev-parse --show-toplevel)" || exit 1
fail() { echo "STOPPED: $1"; exit 1; }

[ -n "$1" ] || fail "give a commit subject"
git diff --cached --quiet && fail "nothing is staged"

# The commit must use a no-reply address.
case "$(git config user.email)" in *@users.noreply.github.com) ;; *) fail "git user.email isn't a GitHub no-reply address" ;; esac

# Personal details come from this machine's settings, so none are written here.
found=$(
  { git diff --cached --unified=0 | grep '^+' | grep -v '^+++ '; git diff --cached --name-only; printf '%s\n' "$1" "$2"; } | {
    lines=$(cat)
    for private in "$(git config --global user.email)" "$(git config --global user.name)" "$HOME"; do
      [ -n "$private" ] && printf '%s\n' "$lines" | grep -iF -- "$private"
    done
    # Any other real-looking email address, then common kinds of secret.
    printf '%s\n' "$lines" | grep -E '[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+\.[A-Za-z]{2,}' |
      grep -vE '@(users\.noreply\.github\.com|example\.(com|org)|anthropic\.com)'
    printf '%s\n' "$lines" | grep -E 'gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|sk-[A-Za-z0-9_-]{20,}|AKIA[0-9A-Z]{16}|BEGIN [A-Z ]*PRIVATE KEY'
  }
)
[ -z "$found" ] || { printf '%s\n' "$found" | sort -u; fail "that looks like personal info or a secret"; }

git fetch -q origin main || fail "couldn't reach GitHub"
git merge-base --is-ancestor origin/main HEAD || fail "main has moved on: commit, rebase on origin/main and check again"

if [ -n "$2" ]; then git commit -q -m "$1" -m "$2"; else git commit -q -m "$1"; fi || fail "commit failed"
git push -q origin HEAD:main || fail "push failed; the commit is still here"
sha=$(git rev-parse HEAD)
echo "pushed  $(git log -1 --format='%h %s')"

# Finish on main, without the merged branch.
branch=$(git branch --show-current)
if [ -n "$branch" ] && [ "$branch" != main ]; then
  git switch -q main && git merge -q --ff-only "$sha" && git branch -q -d "$branch"
fi

repo=$(git remote get-url origin | sed -E 's#^.*github\.com[:/]##; s#\.git$##')
tries=0
while [ $tries -lt 32 ]; do
  sleep 15; tries=$((tries + 1))
  run=$(gh api "repos/$repo/actions/runs?head_sha=$sha" --jq '[.workflow_runs[]|select(.name=="CI")][0]|select(.)|"\(.status) \(.conclusion) \(.html_url)"' 2>/dev/null)
  case "$run" in
    "completed success "*) echo "ok      CI"; exit 0 ;;
    completed*) fail "CI: $run" ;;
  esac
done
fail "CI hasn't finished after 8 minutes: ${run:-no run found}"
