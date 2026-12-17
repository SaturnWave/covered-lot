#!/usr/bin/env bash
# What tools/validate-records.sh and tools/daily-pool.sh share: the engine's command-line tool at the engine commit the
# game is synced to (Assets/Generated/engine-sync.txt), built as tools/sync-engine.sh builds the engine, out of a
# `git archive` of that commit, once per commit, in artifacts/local/engine-cli. The engine checkout is only read, so
# another session may share it. Both scripts source this file from the repository root, after they define refuse
# <message>, which reports the message and exits. It is meant to be sourced, not run.
export LC_ALL=C LANG=C

readonly ENGINE_SYNC_RECORD=Assets/Generated/engine-sync.txt
readonly ENGINE_CLI_WORK=artifacts/local/engine-cli
readonly ENGINE_CLI_DLL=src/PuzzleCore.Cli/bin/Release/net10.0/PuzzleCore.Cli.dll

# build_engine_cli <engine-dir>: sets engine_archive, the folder the synced commit is unpacked in, and engine_cli, the
# tool's DLL in it, both relative to the repository root, building the tool unless an earlier run built it.
build_engine_cli() {
  local engine="$1" commit_arg commit
  [ -f "$ENGINE_SYNC_RECORD" ] || refuse "no $ENGINE_SYNC_RECORD: sync the engine first (tools/sync-engine.sh)"
  commit_arg="$(sed -n 's/^engine-commit //p' "$ENGINE_SYNC_RECORD")"
  [ -n "$commit_arg" ] || refuse "$ENGINE_SYNC_RECORD names no engine commit"
  commit="$(git -C "$engine" rev-parse --verify --quiet "$commit_arg^{commit}")" ||
    refuse "$commit_arg is not a commit of the engine repository in $engine"
  engine_archive="$ENGINE_CLI_WORK/engine-$commit"
  engine_cli="$engine_archive/$ENGINE_CLI_DLL"
  mkdir -p "$ENGINE_CLI_WORK"
  if [ -f "$engine_archive.built" ] && [ -f "$engine_cli" ]; then
    return 0
  fi
  rm -rf "$engine_archive" "$engine_archive.built"
  mkdir -p "$engine_archive"
  # The archive is read from stdin: GNU tar would take a "D:" file name for a remote host.
  if ! git -C "$engine" archive "$commit" | (cd "$engine_archive" && tar -x -f -); then
    refuse "the engine commit $commit could not be unpacked"
  fi
  if ! (cd "$engine_archive" && dotnet build src/PuzzleCore.Cli/PuzzleCore.Cli.csproj -c Release -nologo) \
      > "$ENGINE_CLI_WORK/engine-build.log" 2>&1; then
    tail -n 40 "$ENGINE_CLI_WORK/engine-build.log" >&2
    refuse "the engine's CLI did not build"
  fi
  touch "$engine_archive.built"
}
