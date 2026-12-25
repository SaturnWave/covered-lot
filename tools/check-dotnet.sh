#!/usr/bin/env bash
# Runs the .NET checks of the Unity-free code. It builds dotnet/CoveredLot.Core.Tests in Release, which builds
# dotnet/CoveredLot.Core from the same files Unity compiles (Assets/CoveredLot/Core) against the engine DLLs in
# Assets/Generated, and dotnet/CoveredLot.Online.Tests, which compiles the game's Online part (Assets/CoveredLot/Online)
# over stand-ins for Unity's calls. It runs the tests of both twice: under tr-TR, then under sv-SE. The tests require
# PUZZLE_TEST_CULTURE and fail without it. It runs from dotnet/, so dotnet/global.json pins the SDK.
# TRX results go to artifacts/local/dotnet/<culture>/. No Unity editor is needed. It checks the
# repository it belongs to, from whatever folder it is started.
#
# Usage: tools/check-dotnet.sh
# Exit codes: 0 when each of the four runs passes every test, with at least one test each and none skipped;
# 1 otherwise.
export LC_ALL=C LANG=C
set -euo pipefail

readonly CULTURES=(tr-TR sv-SE)
readonly PROJECTS=(CoveredLot.Core.Tests CoveredLot.Online.Tests)
readonly RESULTS=../artifacts/local/dotnet

cd "$(dirname "${BASH_SOURCE[0]}")/../dotnet"

# run_tests <project> <culture>: one test run; prints why and returns 1 when it fails, reports no test or
# leaves a test not passed (skipped tests count as not passed).
run_tests() {
  local project="$1" culture="$2"
  local results="$RESULTS/$culture"
  local trx="$results/$project.trx"
  # errexit is off inside a function called from an if, so every step checks its own status.
  mkdir -p "$results" || return 1

  if ! PUZZLE_TEST_CULTURE="$culture" dotnet test "$project" -c Release -nologo \
      --logger "trx;LogFileName=$project.trx" --results-directory "$results"; then
    echo "check-dotnet: the tests of $project failed under $culture" >&2
    return 1
  fi

  if [ ! -f "$trx" ]; then
    echo "check-dotnet: no TRX result was written for $project under $culture" >&2
    return 1
  fi
  local counters total passed
  counters="$(grep -o '<Counters [^>]*' "$trx")" || counters=""
  total="$(sed -n 's/.* total="\([0-9]*\)".*/\1/p' <<< "$counters")"
  passed="$(sed -n 's/.* passed="\([0-9]*\)".*/\1/p' <<< "$counters")"
  if [ -z "$total" ] || [ "$total" -eq 0 ]; then
    echo "check-dotnet: the run of $project under $culture reported no test" >&2
    return 1
  fi
  if [ "$passed" != "$total" ]; then
    echo "check-dotnet: ${passed:-no} of $total tests of $project passed under $culture; a skipped test fails the check" >&2
    return 1
  fi
  echo "check-dotnet: $total tests of $project passed under $culture"
}

# No result of an earlier run is left that could be taken for this one's.
rm -rf "$RESULTS"
failures=0
for project in "${PROJECTS[@]}"; do
  for culture in "${CULTURES[@]}"; do
    if ! run_tests "$project" "$culture"; then
      failures=$((failures + 1))
    fi
  done
done

if [ "$failures" -gt 0 ]; then
  echo "check-dotnet: $failures of $((${#PROJECTS[@]} * ${#CULTURES[@]})) test runs failed" >&2
  exit 1
fi
echo "check-dotnet: green under ${CULTURES[*]}"
