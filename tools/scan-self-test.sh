#!/usr/bin/env bash
# Proves that tools/scan-before-push.sh catches what it must. It builds two throwaway
# repositories under artifacts/local (ignored): one with a planted hit per commit, one
# with a single clean commit. The planted values are put together at run time, so this
# file itself holds none of them and stays clean when HEAD is scanned.
#
# Usage: tools/scan-self-test.sh       Exit code 0 when every expectation holds.
export LC_ALL=C LANG=C
set -euo pipefail

repo_root="$(git rev-parse --show-toplevel)"
scan="$repo_root/tools/scan-before-push.sh"
base="$repo_root/artifacts/local/scan-self-test"
rm -rf "$base"
mkdir -p "$base"
trap 'rm -rf "$base"' EXIT

noreply_email="$(printf '%s+%s@%s' 1 tester users.noreply.github.com)"
outside_email="$(printf '%s@%s' someone example.com)"

new_repo() {
  git init -q "$1"
  git -C "$1" config user.name tester
  git -C "$1" config user.email "$noreply_email"
  git -C "$1" config core.autocrlf false
}

# plant <repo> <file> <content> [<author email>]: one commit holding one planted file.
plant() {
  local repo="$1" file="$2" content="$3" email="${4:-$noreply_email}"
  mkdir -p "$(dirname "$repo/$file")"
  printf '%s\n' "$content" > "$repo/$file"
  git -C "$repo" add "$file"
  git -C "$repo" -c user.email="$email" commit -q -m "plant $file"
  git -C "$repo" rev-parse --short HEAD
}

failures=0
expect_hit() {
  # expect_hit <scan output> <commit> <pattern>
  if grep -F -q -e "HIT  $2  " <<< "$1" && grep -F -q -e "$3" <<< "$(grep -F -e "HIT  $2  " <<< "$1")"; then
    echo "ok    $3 reported for commit $2"
  else
    echo "FAIL  $3 not reported for commit $2"
    failures=$((failures + 1))
  fi
}

dirty="$base/dirty"
new_repo "$dirty"
c_key="$(plant "$dirty" key.txt "$(printf -- '-----BEGIN %s PRIVATE KEY-----' RSA)")"
c_token="$(plant "$dirty" token.txt "token = $(printf '%s%s' gh p_)$(printf 'a%.0s' $(seq 1 36))")"
c_path="$(plant "$dirty" path.txt "$(printf '%s%s%s' C ':' '\Users\someone\notes')")"
user_name="${USERNAME:-${USER:-}}"
c_user=""
if [ -n "$user_name" ]; then
  c_user="$(plant "$dirty" user.txt "written by $user_name")"
fi
home="${USERPROFILE:-${HOME:-}}"
c_home=""
if [ -n "$home" ]; then
  # In lower case, so that only a search that ignores case finds it.
  c_home="$(plant "$dirty" home.txt "$(printf '%s' "$home" | tr '[:upper:]' '[:lower:]')")"
fi
c_email="$(plant "$dirty" plain.txt "nothing to see" "$outside_email")"
c_name="$(plant "$dirty" "server.$(printf '%s' pem)" "nothing secret inside")"
c_filled="$(plant "$dirty" Assets/CoveredLot/Core/PlayDataCopy.Filled.cs "// nothing filled inside")"
c_filled_meta="$(plant "$dirty" Assets/CoveredLot/Core/PlayDataCopy.Filled.cs.meta "guid: 0")"
# The pools' secrets (Q99): a pool run's pack id, the Daily Lot's and the duels', a board file, and a board's text, raw,
# indented in a raw string and escaped in a string, outside the places where the game or the engine keeps its own boards,
# and a board in a place that only looks like the engine's. The header is put together here, as the pack ids are.
board_header="$(printf '%s%s' pc- lot)"
board_text="$(printf '%s\nr=1\nsize=8x8' "$board_header")"
c_pool_pack="$(plant "$dirty" run.txt "made under $(printf 'dailypool-%s' "$(printf '0123456789abcdef%.0s' 1 2)")")"
c_duel_pack="$(plant "$dirty" duels.txt "made under $(printf 'duelpool-%s' "$(printf 'fedcba9876543210%.0s' 1 2)")")"
c_board_file="$(plant "$dirty" "boards/day.$board_header" "nothing inside")"
c_board_raw="$(plant "$dirty" notes/day.txt "$board_text")"
c_board_indented="$(plant "$dirty" dotnet/Daily/PoolTests.cs "$(printf '        """\n        %s\n        r=1\n        """' "$board_header")")"
c_board_escaped="$(plant "$dirty" dotnet/Daily/Pool.json "{\"text\":\"$board_header\\nr=1\\nsize=8x8\"}")"
c_board_near="$(plant "$dirty" "packs/jam/golden/day.$board_header" "$board_text")"

set +e
output="$(cd "$dirty" && "$scan" 2>&1)"
status=$?
set -e

if [ "$status" -eq 1 ]; then
  echo "ok    the scan exits 1 on the planted repository"
else
  echo "FAIL  the scan exited $status on the planted repository"
  failures=$((failures + 1))
fi
expect_hit "$output" "$c_key" "private-key"
expect_hit "$output" "$c_token" "github-token"
expect_hit "$output" "$c_path" "drive-letter-path"
if [ -n "$c_user" ]; then
  expect_hit "$output" "$c_user" "user-name"
else
  echo "skip  no USERNAME or USER in the environment, so the user-name case is not planted"
fi
if [ -n "$c_home" ]; then
  expect_hit "$output" "$c_home" "home-folder"
else
  echo "skip  no USERPROFILE or HOME in the environment, so the home-folder case is not planted"
fi
expect_hit "$output" "$c_email" "author-or-committer-email"
expect_hit "$output" "$c_name" "secret-file-name"
expect_hit "$output" "$c_filled" "secret-file-name"
expect_hit "$output" "$c_filled_meta" "secret-file-name"
expect_hit "$output" "$c_pool_pack" "daily-pool-pack"
expect_hit "$output" "$c_duel_pack" "duel-pool-pack"
expect_hit "$output" "$c_board_file" "board-file"
expect_hit "$output" "$c_board_raw" "board-text"
expect_hit "$output" "$c_board_indented" "board-text"
expect_hit "$output" "$c_board_escaped" "board-text"
expect_hit "$output" "$c_board_near" "board-file"
expect_hit "$output" "$c_board_near" "board-text"
if grep -F -q -e "$outside_email" <<< "$output"; then
  echo "FAIL  the scan printed a matched value"
  failures=$((failures + 1))
else
  echo "ok    the scan names patterns, never matched values"
fi

clean="$base/clean"
new_repo "$clean"
plant "$clean" readme.txt "A clean file." > /dev/null
plant "$clean" Assets/Generated/Resources/Levels/form/level.txt "$board_text" > /dev/null
plant "$clean" "packs/jam/golden/six-by-six.$board_header" "$board_text" > /dev/null
plant "$clean" tests/PuzzleCore.Tests/Jam/LotTextTests.cs "const string Text = \"$board_header\\nr=1\\n\";" > /dev/null
set +e
clean_output="$(cd "$clean" && "$scan" 2>&1)"
clean_status=$?
set -e
if [ "$clean_status" -eq 0 ]; then
  echo "ok    the scan exits 0 on a clean repository, with boards where the game and the engine keep their own"
else
  echo "FAIL  the scan exited $clean_status on a clean repository:"
  printf '%s\n' "$clean_output"
  failures=$((failures + 1))
fi

# A search that fails must stop the scan with 2, not pass for one that found nothing: a grep
# that aborts, as this Git Bash's grep 3.0 does on -F with -i, stands first on the PATH. Its
# folder is named as the shell names it: git names it from its drive letter, whose colon would
# split the PATH.
mkdir -p "$base/broken-grep"
broken="$(cd "$base/broken-grep" && pwd)"
printf '#!/usr/bin/env bash\nexit 134\n' > "$broken/grep"
chmod +x "$broken/grep"
set +e
(cd "$clean" && PATH="$broken:$PATH" "$scan" > /dev/null 2>&1)
broken_status=$?
set -e
if [ "$broken_status" -eq 2 ]; then
  echo "ok    the scan exits 2 when a search fails"
else
  echo "FAIL  the scan exited $broken_status when a search failed"
  failures=$((failures + 1))
fi

if [ "$failures" -gt 0 ]; then
  echo "scan self-test: $failures failure(s)" >&2
  exit 1
fi
echo "scan self-test: all expectations hold"
