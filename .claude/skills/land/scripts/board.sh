#!/bin/sh
# board.sh <issue> <Todo|In Progress|Done>: moves the issue's card on the Work board. Done also closes the issue.
# The board's IDs are looked up once and kept in .claude/board.local, because GitHub limits board calls.
cd "$(git rev-parse --show-toplevel)" || exit 1
fail() { echo "STOPPED: $1"; exit 1; }
cache=.claude/board.local
repo=$(git remote get-url origin | sed -E 's#^.*github\.com[:/]##; s#\.git$##')

case "$1" in '' | *[!0-9]*) fail "give an issue number" ;; esac
case "$2" in Todo | "In Progress" | Done) ;; *) fail "status must be Todo, In Progress or Done" ;; esac

if [ ! -s "$cache" ]; then
  project=$(gh project view 1 --owner @me --format json --jq .id) || fail "couldn't read the board"
  fields=$(gh project field-list 1 --owner @me --format json \
    --jq '.fields[]|select(.name=="Status")|"field=\(.id)",(.options[]|"\(.name)=\(.id)")') || fail "couldn't read the board"
  printf 'project=%s\n%s\n' "$project" "$fields" >"$cache"
fi
id() { sed -n "s/^$1=//p" "$cache"; }

[ "$2" != Done ] || gh api -X PATCH "repos/$repo/issues/$1" -f state=closed --silent || fail "couldn't close the issue"
# Adding a card that's already there just returns it.
item=$(gh project item-add 1 --owner @me --url "https://github.com/$repo/issues/$1" --format json --jq .id) || fail "couldn't find the card"
gh project item-edit --id "$item" --project-id "$(id project)" --field-id "$(id field)" \
  --single-select-option-id "$(id "$2")" >/dev/null || fail "couldn't move the card; if the board changed, delete $cache"
echo "ok      #$1 $2"
