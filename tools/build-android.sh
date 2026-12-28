#!/usr/bin/env bash
# Builds the Android development APK (design section 11, piece 12) through the Unity CLI:
#   unity build . --target Android --execute-method CoveredLot.EditorTools.DevelopmentBuild.Android
#     --output-path Builds/Android/CoveredLot-dev.apk --android-export-type apk --timeout 5400
#     --log-file artifacts/local/build/android.log
# The CLI refuses uncommitted changes, so a build comes from a commit; --allow-dirty-build, passed on to the CLI, skips
# that guard. With --execute-method the CLI returns the method's exit code, and it writes its provenance manifest next to
# the APK (Builds/ is ignored). The CLI's own output goes to artifacts/local/build/android.cli.txt.
#
# With --trial it builds the trial instead (U32), the whole game as the store's players are to have it, in an APK the user
# hands to a few people: Builds/Android/CoveredLot-trial.apk, through CoveredLot.EditorTools.TrialBuild.Android, without
# the development player. Its version is the number of commits it is built from, trial-<commits> and that as its code, so
# that a later one installs over an earlier one and says which it is at the foot of SETTINGS.
#
# With --ads either of them holds Google's ads (P15 item 5; GooglePartsInBuild) in place of those that only say that one
# would play. They are Google's ads for tests, by Google's own ids for that: no APK of this script has the game's.
#
# With --play-games the trial holds the library that asks Google Play Games who plays (P15 item 7), for the link of the
# player's account with it. Google has no ids for trying that out, so the APK gets the game's own, from the blanks file with
# the user's details, which tools/build-release.sh takes too (--blanks; tools/release-blanks.template.txt shows its form):
# tools/fill-blanks.sh writes them, just before Unity starts, into Assets/CoveredLot/Core/PlayDataCopy.Filled.cs, which git
# ignores, with whatever else of the user's details the texts have blanks for, and the script deletes that file and its .meta
# when it ends, whatever the result. The editor refuses such a trial without the game's ids. The script refuses a blanks file
# that lies inside a git repository, or where git cannot tell, or inside a synced folder (tools/user-files.sh), and reads a
# relative path from the folder it is started in.
#
# The script fails when:
#   - the CLI ends with an exit code other than 0;
#   - the APK is missing;
#   - the editor log holds a compiler error or warning (error CS or warning CS) for a file under Assets/CoveredLot. The
#     log holds only what this build compiled: when Bee serves the player's scripts from its cache, the log shows no
#     compile and this check has nothing to read; csc.rsp's -warnaserror+ stays the guard;
#   - tools/check-backup.sh, reading the APK with aapt2 from the Android SDK Unity ships, finds that Android would back up
#     or move to a new phone anything but the player's progress, or less of it (Q114), or cannot check it;
#   - tools/check-orientation.sh, reading the APK the same way, finds that it does not launch the game's own activity
#     with Q176's orientation rule in place, or cannot check it;
#   - tools/check-sharing.sh, reading it the same way too, finds that it cannot lend the picture SHARE sends, which stops
#     the game at its start, or that it lends more (Q199), or cannot check it;
#   - tools/check-engine-reports.sh, reading the APK's engine library, finds the part of Unity's engine in it that reports to
#     Unity by itself (Q112), or cannot check it;
#   - with --play-games, tools/check-play-games.sh, in the same way, finds that Google Play Games starts with the game, or
#     that it is not told which game it is (Q114), or cannot check it;
#   - the build changed what git sees (each file's status, the diff against HEAD and the untracked files' contents, as
#     tools/check.sh compares them), because the CLI's guard would refuse the next build. A successful build changes
#     files when Unity writes settings on a target's first build: review them, then commit or revert them. A failed
#     build can leave temporary entries, such as the Input System's preloaded actions asset in ProjectSettings.asset,
#     which Unity removes only after a successful build: revert those.
# It refuses to start while Temp/UnityLockfile exists, or when a build before it, killed outright, has left
# Assets/CoveredLot/Core/PlayDataCopy.Filled.cs behind, which holds the user's details, or its .meta. Unity's
# Gradle and Bee caches follow GRADLE_USER_HOME and BEE_CACHE_DIRECTORY in the environment the editor starts with
# (piece 12 checked both by path), so the script prints both. It builds the repository it belongs to, from whatever
# folder it is started.
#
# Usage: tools/build-android.sh [--trial [--play-games --blanks <file>]] [--ads] [--allow-dirty-build]
# Exit codes: 0 when the APK was built cleanly; 1 when the build or a check failed; 2 when Temp/UnityLockfile, the C#
# file of the user's details or its .meta exists, for a wrong argument, or for a blanks file that is missing, lies where the
# script refuses it, or that fill-blanks.sh refuses.
export LC_ALL=C LANG=C
set -euo pipefail

source "$(dirname "${BASH_SOURCE[0]}")/user-files.sh"

readonly BUILD_DIR=artifacts/local/build
readonly LOG=$BUILD_DIR/android.log
readonly CLI_OUTPUT=$BUILD_DIR/android.cli.txt
readonly LOCK_FILE=Temp/UnityLockfile
# A worktree's first IL2CPP build compiles the engine's code for ARM64 (the project's first also filled the Gradle
# cache): 29 minutes for the project's first build, and 59 for a second worktree's (Q177), whose editor the CLI's
# timeout, then an hour, stopped as it shut down, after the APK was written. So the timeout is an hour and a half.
readonly TIMEOUT_SECONDS=5400
readonly GENERATED=Assets/CoveredLot/Core/PlayDataCopy.Filled.cs
readonly USAGE="usage: tools/build-android.sh [--trial [--play-games --blanks <file>]] [--ads] [--allow-dirty-build]"
readonly STARTED_IN="$PWD"

cd "$(dirname "${BASH_SOURCE[0]}")/.."

fail_usage() {
  echo "build-android: $1; $USAGE" >&2
  exit 2
}

# repository_state: what git sees of the working tree, as tools/check.sh records it: every file's status, untracked
# files included, the diff against HEAD, and the content hashes of the untracked files, which the diff leaves out.
repository_state() {
  git status --porcelain=v1 --untracked-files=all || return 1
  echo "--- diff against HEAD"
  git diff HEAD --binary || return 1
  echo "--- untracked contents"
  git -c core.quotePath=false ls-files --others --exclude-standard | git hash-object --stdin-paths
}

trial=no
apk=Builds/Android/CoveredLot-dev.apk
method=CoveredLot.EditorTools.DevelopmentBuild.Android
version=""
ads=no
play_games=no
blanks=""
cli_options=()
while [ "$#" -gt 0 ]; do
  case "$1" in
    --allow-dirty-build) cli_options+=(--allow-dirty-build) ;;
    --trial)
      trial=yes
      apk=Builds/Android/CoveredLot-trial.apk
      method=CoveredLot.EditorTools.TrialBuild.Android
      commits="$(git rev-list --count HEAD)"
      version="-versionName trial-$commits -versionCode $commits "
      ;;
    --ads) ads=yes ;;
    --play-games) play_games=yes ;;
    --blanks)
      [ "$#" -ge 2 ] || fail_usage "--blanks needs a path"
      blanks="$(cd "$STARTED_IN" && absolute_path "$2")"
      shift
      ;;
    *) fail_usage "unknown argument $1" ;;
  esac
  shift
done
if [ "$play_games" = yes ]; then
  [ "$trial" = yes ] || fail_usage "--play-games is for the trial (--trial): the development build has a player of its own"
  [ -n "$blanks" ] || fail_usage "--play-games needs --blanks, the file with the game's ids in Google Play Games"
  [ -f "$blanks" ] || { echo "build-android: there is no blanks file at $blanks" >&2; exit 2; }
  refuse_where_others_reach "$blanks" "the blanks file"
elif [ -n "$blanks" ]; then
  fail_usage "--blanks is for --play-games alone"
fi

if [ -e "$LOCK_FILE" ]; then
  echo "build-android: $LOCK_FILE exists, so a Unity editor may have this project open; close it and build again." >&2
  echo "build-android: if no editor is running, an editor that was ended left the file behind: delete the Temp folder." >&2
  exit 2
fi
for leftover in "$GENERATED" "$GENERATED.meta"; do
  if [ -e "$leftover" ]; then
    echo "build-android: a build left $leftover behind: delete $GENERATED, which holds the user's details, and its .meta." >&2
    exit 2
  fi
done
if [ "$play_games" = yes ]; then
  trap 'rm -f "$GENERATED" "$GENERATED.meta"' EXIT
  # Exit code 1 says that some details are still to be filled, which a trial does without, but for the ids: those the editor asks for.
  fill_status=0
  tools/fill-blanks.sh --play-games "$blanks" "$GENERATED" || fill_status=$?
  [ "$fill_status" -le 1 ] || exit 2
fi

# No apostrophe may stand in these defaults: inside a double-quoted expansion, bash reads one as a quote.
echo "build-android: GRADLE_USER_HOME=${GRADLE_USER_HOME:-<unset: the default Gradle home>}"
echo "build-android: BEE_CACHE_DIRECTORY=${BEE_CACHE_DIRECTORY:-<unset: the default Bee cache>}"

# Unity's Android SDK, in the editor ProjectVersion.txt names, for aapt2. Into a pipe the CLI prints the editors' folder
# alone, or, from its version 1.4.0 on, as a table with a heading: in both the folder is the last field of the last line.
editor_version="$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')"
editors="$(unity install-path 2> /dev/null | tr -d '\r' | awk -F '\t' 'NF { path = $NF } END { print path }' || true)"
android_player="$editors/$editor_version/Editor/Data/PlaybackEngines/AndroidPlayer"
build_tools="$android_player/SDK/build-tools"

# The editor wants absolute paths. Git Bash's pwd -W gives the Windows form; elsewhere pwd is the absolute path.
repo_root="$(pwd -W 2>/dev/null || pwd)"
mkdir -p "$BUILD_DIR" "$(dirname "$apk")"
rm -f "$apk" "$LOG" "$CLI_OUTPUT"
# The state files hold the whole diff against HEAD, so they stay in the ignored build folder.
state_before="$BUILD_DIR/state-before.txt"
state_after="$BUILD_DIR/state-after.txt"
repository_state > "$state_before"

started=$SECONDS
status=0
unity build . --target Android --execute-method "$method" --output-path "$repo_root/$apk" --android-export-type apk \
  --timeout "$TIMEOUT_SECONDS" --log-file "$repo_root/$LOG" --no-tail --no-banner --args "$version-ads $ads -playGames $play_games" ${cli_options[@]+"${cli_options[@]}"} \
  > "$CLI_OUTPUT" 2>&1 || status=$?
echo "build-android: the CLI ended with exit code $status after $((SECONDS - started)) s"

failures=0
if [ "$status" -ne 0 ]; then
  echo "build-android: the build failed; see $LOG and $CLI_OUTPUT" >&2
  failures=1
fi
if [ ! -f "$apk" ]; then
  echo "build-android: there is no APK at $apk" >&2
  failures=1
fi
if [ ! -f "$LOG" ]; then
  echo "build-android: the editor wrote no log at $LOG" >&2
  failures=1
else
  # Unity writes compiler paths with backslashes or with slashes. -a reads the log as text even if it holds a NUL byte,
  # which would make grep print only "Binary file matches".
  compiler_lines="$(grep -a -E '(error|warning) CS[0-9]+' "$LOG" | grep -a -E 'Assets[\\/](CoveredLot|Generated[\\/]SharedClient)[\\/]' || true)"
  if [ -n "$compiler_lines" ]; then
    echo "build-android: the compiler reported on our code:" >&2
    echo "$compiler_lines" >&2
    failures=1
  fi
fi
# Q114: tools/check-backup.sh reads the APK with the SDK's aapt2. Its exit code 1 means that Android would not back up the
# player's progress and that alone, any other but 0 that the APK went unchecked; its line says why.
if [ -f "$apk" ]; then
  aapt2="$(find "$build_tools" -maxdepth 2 -type f \( -name aapt2.exe -o -name aapt2 \) 2> /dev/null | sort | tail -n 1 || true)"
  backup_status=0
  backup_problem="$(tools/check-backup.sh --progress "$aapt2" "$apk")" || backup_status=$?
  if [ "$backup_status" -eq 1 ]; then
    echo "build-android: the APK does not have Android back up the player's progress and that alone (Q114): $backup_problem" >&2
    failures=1
  elif [ "$backup_status" -ne 0 ]; then
    echo "build-android: the APK's backup went unchecked (Q114), with the aapt2 under $build_tools: $backup_problem" >&2
    failures=1
  fi
  # Q176: tools/check-orientation.sh, with the same aapt2 and the same meaning of its exit codes.
  orientation_status=0
  orientation_problem="$(tools/check-orientation.sh "$aapt2" "$apk")" || orientation_status=$?
  if [ "$orientation_status" -eq 1 ]; then
    echo "build-android: the APK does not launch the game's own activity with its orientation rule (Q176): $orientation_problem" >&2
    failures=1
  elif [ "$orientation_status" -ne 0 ]; then
    echo "build-android: the APK's orientation went unchecked (Q176), with the aapt2 under $build_tools: $orientation_problem" >&2
    failures=1
  fi
  # Q199: tools/check-sharing.sh, in the same way.
  sharing_status=0
  sharing_problem="$(tools/check-sharing.sh "$aapt2" "$apk")" || sharing_status=$?
  if [ "$sharing_status" -eq 1 ]; then
    echo "build-android: the APK does not lend the picture SHARE sends as it should (Q199): $sharing_problem" >&2
    failures=1
  elif [ "$sharing_status" -ne 0 ]; then
    echo "build-android: the APK's provider for the shared picture went unchecked (Q199), with the aapt2 under $build_tools: $sharing_problem" >&2
    failures=1
  fi
  # Q112: tools/check-engine-reports.sh, with the same meaning of its exit codes. It reads the APK's engine library.
  reports_status=0
  reports_problem="$(tools/check-engine-reports.sh "$android_player" "$apk")" || reports_status=$?
  if [ "$reports_status" -eq 1 ]; then
    echo "build-android: Unity's engine in the APK would report to Unity by itself (Q112): $reports_problem" >&2
    failures=1
  elif [ "$reports_status" -ne 0 ]; then
    echo "build-android: whether Unity's engine in the APK reports by itself went unchecked (Q112): $reports_problem" >&2
    failures=1
  fi
  # Q114: tools/check-play-games.sh, in the same way as the three before.
  if [ "$play_games" = yes ]; then
    play_games_status=0
    play_games_problem="$(tools/check-play-games.sh "$aapt2" "$apk")" || play_games_status=$?
    if [ "$play_games_status" -eq 1 ]; then
      echo "build-android: Google Play Games in the APK does not wait for the player, or does not know the game (Q114): $play_games_problem" >&2
      failures=1
    elif [ "$play_games_status" -ne 0 ]; then
      echo "build-android: Google Play Games in the APK went unchecked (Q114), with the aapt2 under $build_tools: $play_games_problem" >&2
      failures=1
    fi
  fi
fi

repository_state > "$state_after"
if ! cmp -s "$state_before" "$state_after"; then
  if [ "$status" -ne 0 ]; then
    echo "build-android: the failed build changed what git sees; a failed build can leave temporary entries, so revert" >&2
    echo "build-android: what it changed (git checkout -- <file>) rather than commit it:" >&2
  else
    echo "build-android: the build changed what git sees; review what it changed, then commit or revert it before the" >&2
    echo "build-android: next build:" >&2
  fi
  status_lines_before="$(sed '/^--- diff against HEAD$/q' "$state_before")"
  status_lines_after="$(sed '/^--- diff against HEAD$/q' "$state_after")"
  if [ "$status_lines_before" = "$status_lines_after" ]; then
    echo "build-android: a file that already differed from HEAD, or an untracked file, changed; one of these:" >&2
    git status --short --untracked-files=all >&2 || true
  else
    echo "build-android: git status before (<) and after (>) the build:" >&2
    diff <(echo "$status_lines_before") <(echo "$status_lines_after") >&2 || true
  fi
  failures=1
fi

if [ "$failures" -ne 0 ]; then
  exit 1
fi
size="$(wc -c < "$apk" | tr -d ' ')"
sha="$(sha256sum "$apk" | cut -d ' ' -f 1)"
echo "build-android: built $apk ($size bytes, sha256 $sha)"
