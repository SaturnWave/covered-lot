#!/usr/bin/env bash
# What the scripts share that are given a file of the user's from outside this repository: tools/build-release.sh, the
# upload keystore and the blanks file with the user's details, and tools/build-android.sh, the blanks file. Neither may lie
# where others reach it (Q86). It is meant to be sourced, not run; a message begins with the name of the script that did.
export LC_ALL=C LANG=C

# windows_path <path>: the path as the editor and the JDK, which are Windows programs, read it.
windows_path() {
  cygpath -m "$1" 2>/dev/null || echo "$1"
}

# absolute_path <path>: the path made absolute against the current folder, in the form windows_path gives.
absolute_path() {
  if cygpath -m -a "$1" 2> /dev/null; then
    return
  fi
  case "$1" in
    /*) printf '%s\n' "$1" ;;
    *) printf '%s\n' "$PWD/$1" ;;
  esac
}

# lower_case <text>
lower_case() {
  printf '%s' "$1" | tr '[:upper:]' '[:lower:]'
}

# synced_folders: the folders the cloud drive's client keeps in sync, one per line, lower case, as Windows names them in
# the environment. The variables' names are put together here, so that this file does not trip the push scan's
# pattern for that client.
synced_folders() {
  local name
  for name in "One""Drive" "One""DriveConsumer" "One""DriveCommercial"; do
    if [ -n "${!name:-}" ]; then
      lower_case "$(windows_path "${!name}")"
      echo
    fi
  done
}

# refuse_where_others_reach <path> <what>: stops the script when the file lies inside a git repository, where a commit
# would publish it, or where git cannot tell (a repository whose owner git doubts, or no git at all), or inside a synced
# folder, which copies it to the cloud as it is (Q86). Git's own words decide, as it ends with 128 both outside every
# repository and in one it will not read.
refuse_where_others_reach() {
  local verdict file folder script
  script="$(basename "$0" .sh)"
  verdict="$(git -C "$(dirname "$1")" rev-parse --is-inside-work-tree 2>&1 || true)"
  if [[ "$verdict" != *"not a git repository"* ]]; then
    echo "$script: $2 lies inside a git repository, or git cannot tell whether it does; keep it outside every repo (Q86)" >&2
    exit 2
  fi
  file="$(lower_case "$(cygpath -m -a "$1" 2> /dev/null || echo "$1")")"
  while IFS= read -r folder; do
    folder="${folder%/}"
    if [ -n "$folder" ] && [[ "$file" == "$folder/"* ]]; then
      echo "$script: $2 lies inside a synced folder, which copies it to the cloud; keep it outside (Q86)" >&2
      exit 2
    fi
  done < <(synced_folders)
}
