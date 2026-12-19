#!/usr/bin/env bash
# Scans what a push would publish. This repository is public, so a branch push publishes
# as much as a push to master: run this before every push.
#
# It checks every commit that the remote does not have yet:
#   - the author and committer emails must be GitHub noreply addresses;
#   - the commit message, the names of added or changed files and their bytes (text and
#     binary alike) must hold no secret and no personal data;
#   - none may publish a Daily Lot board before its day (Q99): no pack id of a pool run
#     (tools/daily-pool.sh), and no board file the engine's gen writes (*.pc-lot) or board's
#     text, raw or escaped in a string, outside the places where the game or the engine keeps
#     its own boards. The engine has no scan of its own and runs this one.
# Then it checks every file in HEAD the same way.
#
# A hit names the commit, the file and the pattern, never the matched text.
# Exit codes: 0 clean, 1 hits found, 2 usage error or a search that failed (so nothing was
# proved clean).
#
# Usage: tools/scan-before-push.sh [<remote>]      (default: origin)
#
# Some pattern strings below are split in two ("one""drive"), so that this file does not
# match its own patterns when HEAD is scanned. tools/scan-self-test.sh plants one of each
# kind of hit in a throwaway repository and checks that this script reports it.
export LC_ALL=C LANG=C
set -euo pipefail

if [ "$#" -gt 1 ]; then
  echo "usage: tools/scan-before-push.sh [<remote>]" >&2
  exit 2
fi
remote="${1:-origin}"

repo_root="$(git rev-parse --show-toplevel)"
cd "$repo_root"

work_dir="$(mktemp -d)"
trap 'rm -rf "$work_dir"' EXIT

# name | i (ignore case) or s (case-sensitive) | extended regular expression
content_patterns=(
  'private-key|s|-----BEGIN ([A-Z]+ )*PRIVATE KEY-----'
  'github-token|s|(gh[opusr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,})'
  'aws-access-key|s|AKIA[0-9A-Z]{16}'
  'google-api-key|s|AIza[0-9A-Za-z_-]{35}'
  'slack-token|s|xox[abposr]-[A-Za-z0-9-]{10,}'
  'stripe-live-key|s|sk_live_[0-9A-Za-z]{16,}'
  "password-assignment|i|(password|passwd|storepass(word)?|keypass(word)?|keystorepass|keyaliaspass)[\"']?[[:space:]]*[:=][[:space:]]*[\"']?[^\"'[:space:],;}]"
  'keystore-file|i|[A-Za-z0-9_-]\.(keystore|jks)([^A-Za-z0-9]|$)'
  'drive-letter-path|s|(^|[^A-Za-z0-9])[A-Za-z]:[\\/][A-Za-z0-9._$ -]'
  "users-folder|s|/User""s/"
  "one-drive-folder|i|one""drive"
  "app-data-folder|i|app""data"
  'daily-pool-pack|s|dailypool-[0-9a-f]{32}'
  'duel-pool-pack|s|duelpool-[0-9a-f]{32}'
)

# Personal data of whoever runs the scan, read from the environment at run time and never
# written into this file.
escape_regex() {
  printf '%s' "$1" | sed 's/[][\.*^$+?(){}|/]/\\&/g'
}
user_name="${USERNAME:-${USER:-}}"
if [ -n "$user_name" ]; then
  content_patterns+=("user-name|i|(^|[^A-Za-z0-9])$(escape_regex "$user_name")([^A-Za-z0-9]|$)")
fi
# The home folders as extended regular expressions, matched ignoring case: grep -F with -i
# would be plainer, but this Git Bash's grep 3.0 aborts on that pair.
home_folder_res=()
for folder in "${USERPROFILE:-}" "${HOME:-}"; do
  if [ -n "$folder" ]; then
    home_folder_res+=("$(escape_regex "$folder")" "$(escape_regex "${folder//\\//}")")
  fi
done

email_re='[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}'
allowed_email_re='(^([0-9]+\+)?[A-Za-z0-9-]+@users\.noreply\.github\.com$)|(^noreply@(anthropic|github)\.com$)'
commit_email_re='^([0-9]+\+)?[A-Za-z0-9-]+@users\.noreply\.github\.com$'
# Signing and environment files, and the C# file of the user's details that a release build writes, with its .meta.
secret_file_re='(\.(keystore|jks|p12|p8|pfx|pem|mobileprovision)$)|((^|/)\.env$)|((^|/)PlayDataCopy\.Filled\.cs(\.meta)?$)'
# A board: a file the engine's gen writes, or a board's text, its header alone on a line (indented or not) or followed by
# an escaped line break in a string. The header is split in two so that this file does not match. A board may only be
# where one of the two repositories keeps its own, which are public: the engine has no scan of its own and runs this one.
board_file_re='\.pc-lot$'
board_text_re='(^[[:space:]]*pc-''lot[[:space:]]*$)|(pc-''lot\\[nr])'
board_places=(
  # The game's: the level texts that the engine sync writes, the fail-timing positions, and two test fixtures of broken
  # and sized texts.
  'Assets/Generated/Resources/Levels/.+'
  'Assets/CoveredLot/Resources/FailTiming/fail-positions\.json'
  'dotnet/CoveredLot\.Core\.Tests/Support/(BrokenTexts|LotsOfEverySize)\.cs'
  # The engine's: its golden board, its playtest's levels, the pack format's example, and three tests.
  'packs/jam/golden/six-by-six\.pc-lot'
  'clients/Playtest/Game/PlaytestLevels\.cs'
  'src/PuzzleCore/Packs/PackJson\.cs'
  'tests/PuzzleCore\.Tests/Jam/(LotCluesTests|LotPackLoaderTests|LotTextTests)\.cs'
)
board_places_re="^($(IFS='|'; printf '%s' "${board_places[*]}"))\$"

hits=0
report() {
  # report <where> <file> <pattern>; never the matched text.
  printf 'HIT  %s  %s  %s\n' "$1" "$2" "$3"
  hits=$((hits + 1))
}

# search <list file> <grep arguments>: grep's output into the list file. grep exits 1 when
# it finds nothing; a status of 2 or more (an error, or a crash such as this Git Bash's
# grep 3.0 aborting on -F with -i) stops the scan, as an empty list would read as no hit.
search() {
  local list="$1" status=0
  shift
  grep "$@" > "$list" || status=$?
  if [ "$status" -gt 1 ]; then
    echo "scan: a search failed (grep's status $status); push nothing until the scan runs whole." >&2
    exit 2
  fi
}

# Splits one content_patterns entry into the globals pattern_name, pattern_regex and
# pattern_case (an array: empty, or -i).
split_pattern() {
  pattern_name="${1%%|*}"
  pattern_regex="${1#*|*|}"
  local flag="${1#*|}"
  flag="${flag%%|*}"
  pattern_case=()
  if [ "$flag" = i ]; then
    pattern_case=(-i)
  fi
}

# scan_tree <where> <dir>: every file under <dir>, by its name and by its bytes.
scan_tree() {
  local where="$1" dir="$2" entry file relative
  local list="$work_dir/list.txt"
  # File names: one grep per pattern over the list of names, because starting a process
  # per file and pattern is slow on Windows.
  local names="$work_dir/names.txt"
  (cd "$dir" && find . -type f) | sed 's#^\./##' > "$names"
  search "$list" -E -i -e "$secret_file_re" "$names"
  while IFS= read -r relative; do
    report "$where" "$relative" "secret-file-name"
  done < "$list"
  for entry in "${content_patterns[@]}"; do
    split_pattern "$entry"
    search "$list" -E "${pattern_case[@]+"${pattern_case[@]}"}" -e "$pattern_regex" "$names"
    while IFS= read -r relative; do
      report "$where" "$relative" "$pattern_name (in the file name)"
    done < "$list"
  done

  for entry in "${content_patterns[@]}"; do
    split_pattern "$entry"
    search "$list" -r -l -Z -a -E "${pattern_case[@]+"${pattern_case[@]}"}" -e "$pattern_regex" "$dir"
    while IFS= read -r -d '' file; do
      report "$where" "${file#"$dir"/}" "$pattern_name"
    done < "$list"
  done

  # Boards, by their names and by their bytes. The places are matched by the shell itself, since a process per file is
  # slow on Windows.
  search "$list" -E -i -e "$board_file_re" "$names"
  while IFS= read -r relative; do
    if ! [[ "$relative" =~ $board_places_re ]]; then
      report "$where" "$relative" "board-file"
    fi
  done < "$list"
  search "$list" -r -l -Z -a -E -e "$board_text_re" "$dir"
  while IFS= read -r -d '' file; do
    relative="${file#"$dir"/}"
    if ! [[ "$relative" =~ $board_places_re ]]; then
      report "$where" "$relative" "board-text"
    fi
  done < "$list"

  local folder_re
  for folder_re in "${home_folder_res[@]+"${home_folder_res[@]}"}"; do
    search "$list" -r -l -Z -a -E -i -e "$folder_re" "$dir"
    while IFS= read -r -d '' file; do
      report "$where" "${file#"$dir"/}" "home-folder"
    done < "$list"
  done

  # The addresses go to files in the work folder, never printed: only whether a
  # non-noreply address is left counts.
  local addresses="$work_dir/addresses.txt" outside="$work_dir/outside.txt"
  search "$list" -r -l -Z -a -E -e "$email_re" "$dir"
  while IFS= read -r -d '' file; do
    search "$addresses" -o -a -E -e "$email_re" "$file"
    search "$outside" -v -E -e "$allowed_email_re" "$addresses"
    if [ -s "$outside" ]; then
      report "$where" "${file#"$dir"/}" "email-address"
    fi
  done < "$list"
}

commits=()
while IFS= read -r commit; do
  commits+=("$commit")
done < <(git rev-list --reverse HEAD --not --remotes="$remote")

for commit in "${commits[@]+"${commits[@]}"}"; do
  short="$(git rev-parse --short "$commit")"
  for email in "$(git log -1 --format=%ae "$commit")" "$(git log -1 --format=%ce "$commit")"; do
    if ! grep -E -q -e "$commit_email_re" <<< "$email"; then
      report "$short" "(commit metadata)" "author-or-committer-email"
    fi
  done

  commit_dir="$work_dir/$short"
  mkdir -p "$commit_dir/files" "$commit_dir/message"
  git log -1 --format=%B "$commit" > "$commit_dir/message/commit-message"
  scan_tree "$short" "$commit_dir/message"

  while IFS= read -r -d '' path; do
    mkdir -p "$commit_dir/files/$(dirname "$path")"
    git cat-file blob "$commit:$path" > "$commit_dir/files/$path"
  done < <(git diff-tree -r --root --no-commit-id --diff-filter=ACMRT --name-only -z "$commit")
  scan_tree "$short" "$commit_dir/files"
  rm -rf "$commit_dir"
done

head_dir="$work_dir/HEAD"
mkdir -p "$head_dir"
git archive HEAD | tar -x -C "$head_dir"
scan_tree "HEAD" "$head_dir"

if [ "$hits" -gt 0 ]; then
  echo "scan: $hits hit(s) in ${#commits[@]} new commit(s) and HEAD; push nothing until they are gone." >&2
  exit 1
fi
echo "scan: clean (${#commits[@]} new commit(s) and HEAD)"
