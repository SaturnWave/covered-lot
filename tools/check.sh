#!/usr/bin/env bash
# Runs every check of the repository, Unity's included (design section 10.5), and reports each step's result:
#   1. tools/check-repo.sh: the ignore, attribute, script and .editorconfig rules;
#   2. tools/fill-blanks-self-test.sh: the release build's blanks step, tools/fill-blanks.sh, and the checks
#      tools/build-release.sh makes of the version, the blanks file and the keystore before it starts Unity;
#   3. tools/check-android-libraries.sh: the Android libraries that speak with Google Play and with Google's ads, compiled
#      and played without a phone;
#   4. tools/check-dotnet.sh: the .NET tests of the Unity-free Core and of the Online part, under tr-TR and under sv-SE;
#   5. the Unity tests, EditMode and PlayMode, each under tr-TR and under sv-SE, through `unity test`, which waits for
#      the editor and never passes -quit; the PlayMode runs name their test assembly, so the sign-in test, which makes a
#      player in production, stays out of them (Q171). Each run writes its NUnit report and editor log to
#      artifacts/local/unity/<mode>-<culture>.xml and .log. This script first deletes:
#      - the old reports and logs, so one of an earlier run can never stand in for a run that wrote none;
#      - Unity's build of the CoveredLot assemblies and of the shared client package's (Shared.Client and its tests,
#        which tools/sync-engine.sh stages): the DLLs and PDBs in Library/ScriptAssemblies, and Bee's own
#        copies of them in Library/Bee/artifacts, so the first run compiles every one of them from the current
#        sources and its log holds the compiler's output, which UnityChecks reads. If only the ScriptAssemblies copies
#        were deleted, Unity would copy Bee's earlier build back, each file with the time of the copy, and compile
#        nothing, so no log would show a compile. If neither were deleted, a source whose time changed but whose content
#        did not (a touch, a checkout) would keep a DLL older than itself, because Unity compiles by content, and
#        UnityChecks refuses such a DLL;
#      - any Assembly-CSharp DLL in Library/ScriptAssemblies, which Unity builds from scripts outside every asmdef
#        folder, so UnityChecks finds one only when these runs built it;
#   6. the repository after those runs: no *.meta file is untracked, and git status, the diff against HEAD and the
#      untracked files are as they were before the runs (a session that does not quit at once saves the upgrades that
#      packages make on load);
#   7. dotnet/CoveredLot.UnityChecks, under tr-TR and under sv-SE: the IL rules over Unity's build of the CoveredLot
#      assemblies and the shared client package's, the sources their PDBs record, and the reports and logs of the four
#      runs.
# It needs the Unity CLI (`unity`), the .NET SDK that dotnet/global.json pins and Google's libraries in Gradle's cache
# (step 3), and the Unity editor closed: it refuses to start while Temp/UnityLockfile exists, and while a release
# build's C# file of the user's details, Assets/CoveredLot/Core/PlayDataCopy.Filled.cs, or its .meta is left behind,
# which every Unity run would compile. Once the project is imported, a full run takes a little over an hour, most of it
# the four Unity runs; in a fresh clone the first run imports the whole project first, which can take half an hour on a
# loaded machine, so the first run's timeout is an hour and each other run's half an hour. It checks the repository it
# belongs to, from whatever folder it is started.
#
# Usage: tools/check.sh
# Exit codes: 0 when every step passed; 1 when any step failed; 2 when Temp/UnityLockfile, or that C# file or its .meta,
# exists at the start.
export LC_ALL=C LANG=C
set -euo pipefail

readonly MODES=(EditMode PlayMode)
readonly CULTURES=(tr-TR sv-SE)
# The first run of a fresh clone imports the whole project before its tests: 7 minutes on a quiet machine, but more than
# 30 while another Unity build ran (piece 4's review), so the first run gets an hour, as piece 9's first import did.
readonly UNITY_FIRST_RUN_TIMEOUT_SECONDS=3600
readonly UNITY_TIMEOUT_SECONDS=1800
readonly LOCK_FILE=Temp/UnityLockfile
# The C# file of the user's details, which tools/build-release.sh writes for a release build alone.
readonly GENERATED=Assets/CoveredLot/Core/PlayDataCopy.Filled.cs
readonly RUNS_DIR=artifacts/local/unity
readonly CHECKS_DIR=artifacts/local/unity-checks
readonly STATE_DIR=artifacts/local/check
readonly SCRIPT_ASSEMBLIES_DIR=Library/ScriptAssemblies
readonly BEE_ARTIFACTS_DIR=Library/Bee/artifacts
readonly TRX_NAME=CoveredLot.UnityChecks.trx

cd "$(dirname "${BASH_SOURCE[0]}")/.."

if [ -e "$LOCK_FILE" ]; then
  echo "check: $LOCK_FILE exists, so a Unity editor may have this project open; close it and run check.sh again." >&2
  echo "check: if no editor is running, an editor that was ended (a crash, a timeout, a run stopped at a compile" >&2
  echo "check: error) left the file behind: delete the Temp folder and run check.sh again." >&2
  exit 2
fi
for leftover in "$GENERATED" "$GENERATED.meta"; do
  if [ -e "$leftover" ]; then
    echo "check: a release build left $leftover behind: delete $GENERATED, which holds the user's details, and its .meta." >&2
    exit 2
  fi
done

# The editor wants absolute paths. Git Bash's pwd -W gives the Windows form; elsewhere pwd is the absolute path.
repo_root="$(pwd -W 2>/dev/null || pwd)"
# The state files hold git status and the whole diff against HEAD, so they stay on the repository's drive, in an ignored
# folder, rather than in the system temp folder.
mkdir -p "$STATE_DIR"
work_dir="$(mktemp -d "$STATE_DIR/run.XXXXXX")"
trap 'rm -rf "$work_dir"' EXIT

summary=()
failures=0
total_started=$SECONDS

# step <name> <command> [<argument>...]: runs one step, reports it and records its result and duration. A failed step
# never stops the script, so every step reports. errexit is off inside a command run as an if condition, so each step
# function checks its own commands' status.
step() {
  local name="$1" started=$SECONDS outcome=PASS
  shift
  echo "check: --- $name"
  if ! "$@"; then
    outcome=FAIL
    failures=$((failures + 1))
  fi
  summary+=("$outcome  $name ($((SECONDS - started)) s)")
  echo "check: $outcome  $name"
}

# unity_tests <mode> <culture> <timeout seconds>: one Unity test run. The CLI's own output goes to <run>.cli.txt next to
# the report; when the CLI stops an editor at the timeout, only that file says so, not the editor's log. A run that the
# CLI ended (exit code 6) can leave Temp/UnityLockfile behind; the editor of the next run starts all the same. A PlayMode
# run names its test assembly, CoveredLot.Tests.PlayMode, because the sign-in test is a PlayMode assembly too, which
# tools/cloud-play-test.sh alone runs, since it makes a player in production (Q171).
unity_tests() {
  local mode="$1" culture="$2" timeout_seconds="$3"
  local run="$mode-$culture" status=0 started=$SECONDS only=()
  if [ "$mode" = PlayMode ]; then
    only=(-assemblyNames CoveredLot.Tests.PlayMode)
  fi
  PUZZLE_TEST_CULTURE="$culture" unity test . --mode "$mode" --output "$repo_root/$RUNS_DIR/$run.xml" \
    --timeout "$timeout_seconds" --no-banner -- -logFile "$repo_root/$RUNS_DIR/$run.log" "${only[@]}" \
    > "$RUNS_DIR/$run.cli.txt" 2>&1 || status=$?
  case "$status" in
    0) echo "check: the $run run ended with exit code 0; UnityChecks reads its report" ;;
    8) echo "check: tests failed in the $run run; see $RUNS_DIR/$run.xml" >&2 ;;
    6)
      if [ $((SECONDS - started)) -ge "$timeout_seconds" ]; then
        echo "check: the $run run gave no verdict: it reached its timeout of $timeout_seconds s; see $RUNS_DIR/$run.cli.txt and $RUNS_DIR/$run.log" >&2
      else
        echo "check: the $run run gave no verdict (a compile error, the licence or a crash); see $RUNS_DIR/$run.log and $RUNS_DIR/$run.cli.txt" >&2
      fi
      ;;
    *) echo "check: the $run run ended with exit code $status; see $RUNS_DIR/$run.cli.txt" >&2 ;;
  esac
  return "$status"
}

# repository_state: what git sees of the working tree: every file's status, untracked files included, the diff
# against HEAD, and the content hashes of the untracked files, which the diff leaves out.
repository_state() {
  git status --porcelain=v1 --untracked-files=all || return 1
  echo "--- diff against HEAD"
  git diff HEAD --binary || return 1
  echo "--- untracked contents"
  git -c core.quotePath=false ls-files --others --exclude-standard | git hash-object --stdin-paths
}

# repository_unchanged <state before the runs>: fails when a .meta file is untracked or the runs changed what git sees.
repository_unchanged() {
  local before="$1" after="$work_dir/state-after.txt" status=0 untracked_metas
  repository_state > "$after" || return 1
  if ! cmp -s "$before" "$after"; then
    local status_before="$work_dir/status-before.txt" status_after="$work_dir/status-after.txt"
    sed '/^--- diff against HEAD$/q' "$before" > "$status_before"
    sed '/^--- diff against HEAD$/q' "$after" > "$status_after"
    if cmp -s "$status_before" "$status_after"; then
      echo "check: the Unity runs changed a file that already differed from HEAD, or an untracked file; one of these:" >&2
      git status --short --untracked-files=all >&2 || true
    else
      echo "check: the Unity runs changed git status (< before, > after):" >&2
      diff "$status_before" "$status_after" >&2 || true
    fi
    status=1
  fi
  untracked_metas="$(git ls-files --others --exclude-standard -- '*.meta')" || return 1
  if [ -n "$untracked_metas" ]; then
    echo "check: these .meta files are untracked; commit each with the file it describes:" >&2
    echo "$untracked_metas" >&2
    status=1
  fi
  return "$status"
}

# unity_checks <culture>: dotnet/CoveredLot.UnityChecks in Release; fails when it fails, runs no test or skips one.
unity_checks() {
  local culture="$1"
  local results="$CHECKS_DIR/$culture"
  rm -rf "$results" || return 1
  mkdir -p "$results" || return 1
  if ! (cd dotnet && PUZZLE_TEST_CULTURE="$culture" dotnet test CoveredLot.UnityChecks -c Release -nologo \
      --logger "trx;LogFileName=$TRX_NAME" --results-directory "../$results"); then
    echo "check: UnityChecks failed under $culture" >&2
    return 1
  fi

  local trx="$results/$TRX_NAME" counters total passed
  if [ ! -f "$trx" ]; then
    echo "check: UnityChecks wrote no TRX result under $culture" >&2
    return 1
  fi
  counters="$(grep -o '<Counters [^>]*' "$trx")" || counters=""
  total="$(sed -n 's/.* total="\([0-9]*\)".*/\1/p' <<< "$counters")"
  passed="$(sed -n 's/.* passed="\([0-9]*\)".*/\1/p' <<< "$counters")"
  if [ -z "$total" ] || [ "$total" -eq 0 ]; then
    echo "check: UnityChecks ran no test under $culture" >&2
    return 1
  fi
  if [ "$passed" != "$total" ]; then
    echo "check: ${passed:-no} of $total UnityChecks tests passed under $culture; a skipped test fails the check" >&2
    return 1
  fi
  echo "check: $total UnityChecks tests passed under $culture"
}

step "tools/check-repo.sh" tools/check-repo.sh
step "tools/fill-blanks-self-test.sh" tools/fill-blanks-self-test.sh
step "tools/check-android-libraries.sh" tools/check-android-libraries.sh
step "tools/check-dotnet.sh" tools/check-dotnet.sh

mkdir -p "$RUNS_DIR"
state_before="$work_dir/state-before.txt"
repository_state > "$state_before"
for mode in "${MODES[@]}"; do
  for culture in "${CULTURES[@]}"; do
    rm -f "$RUNS_DIR/$mode-$culture.xml" "$RUNS_DIR/$mode-$culture.log" "$RUNS_DIR/$mode-$culture.cli.txt"
  done
done
rm -f "$SCRIPT_ASSEMBLIES_DIR"/CoveredLot*.dll "$SCRIPT_ASSEMBLIES_DIR"/CoveredLot*.pdb \
  "$SCRIPT_ASSEMBLIES_DIR"/Shared.Client*.dll "$SCRIPT_ASSEMBLIES_DIR"/Shared.Client*.pdb \
  "$SCRIPT_ASSEMBLIES_DIR"/Assembly-CSharp*.dll "$SCRIPT_ASSEMBLIES_DIR"/Assembly-CSharp*.pdb \
  "$BEE_ARTIFACTS_DIR"/*.dag/CoveredLot.*.dll "$BEE_ARTIFACTS_DIR"/*.dag/CoveredLot.*.pdb \
  "$BEE_ARTIFACTS_DIR"/*.dag/Shared.Client*.dll "$BEE_ARTIFACTS_DIR"/*.dag/Shared.Client*.pdb
timeout_seconds=$UNITY_FIRST_RUN_TIMEOUT_SECONDS
for mode in "${MODES[@]}"; do
  for culture in "${CULTURES[@]}"; do
    step "Unity $mode tests under $culture" unity_tests "$mode" "$culture" "$timeout_seconds"
    timeout_seconds=$UNITY_TIMEOUT_SECONDS
  done
done
step "the repository after the Unity runs" repository_unchanged "$state_before"
for culture in "${CULTURES[@]}"; do
  step "UnityChecks under $culture" unity_checks "$culture"
done

echo "check: --- summary"
for line in "${summary[@]}"; do
  echo "check: $line"
done
seconds=$((SECONDS - total_started))
if [ "$failures" -gt 0 ]; then
  echo "check: $failures of ${#summary[@]} steps failed ($seconds s)" >&2
  exit 1
fi
echo "check: green: all ${#summary[@]} steps passed ($seconds s)"
