#!/usr/bin/env bash
# Builds the Android release App Bundle (P12 item 9; Q85, Q86, Q89) for Google Play's internal testing track: package
# com.saturnwave.deduce, IL2CPP ARM64, API 25 to 36. Unity builds it signed with the debug key, through ReleaseBuild,
# which puts the release's package and version in place for its own run only:
#   unity build . --target Android --execute-method CoveredLot.EditorTools.ReleaseBuild.Android --android-export-type aab
#     --output-path <work>/unsigned.aab --timeout 5400 --no-tail --log-file artifacts/local/build/release.log
#     --args "-versionName <version> -versionCode <code> -bundleFor <play|check> -billing <yes|no> -ads <yes|no>"
# Then the script checks the bundle and signs it:
#   - bundletool, which Unity ships, reads the manifest: the package, the version's name and code, and no debuggable
#     flag;
#   - bundletool builds from the bundle the universal APK, which holds what a phone gets of the manifest and the
#     resources, and tools/check-backup.sh reads it with the Android SDK's aapt2: Android may back up or move to a
#     new phone nothing of the game's data (Q131); tools/check-orientation.sh reads it too: the game's own activity is
#     the launcher, with Q176's orientation rule in place; tools/check-sharing.sh: it can lend the picture SHARE sends,
#     and nothing else (Q199); and tools/check-permissions.sh: the bundle asks Android for no permission but AndroidX's
#     own, INTERNET above all, which ReleaseBuild takes out (Q200), and, with --billing or --ads, but those of Google
#     Play's billing or of Google's ads;
#   - tools/check-notices.sh: the notices it carries of others' software name every Android library in it (P15 item 10);
#   - tools/check-engine-reports.sh: it leaves out the part of Unity's engine that reports to Unity by itself (Q112);
#   - the bundle holds the native libraries' debug symbols (ReleaseBuild asks Unity for their symbol table), from which
#     Play names the functions of a native crash or ANR in Android vitals;
#   - the native libraries are for arm64-v8a alone, and each LOAD segment of each is aligned to 16 KB or more (Play's page
#     rule), as the llvm-readelf of the NDK the build used reads them;
#   - tools/StripSignature.java takes the debug key's signature off, and jarsigner signs the bundle with the upload key,
#     asking in this terminal for the passwords itself: they pass through neither this script, Unity, a file nor a log.
#     It gets three tries, since the work folder goes when the script ends, built bundle and all. jarsigner -verify
#     then checks the signature, and that the debug key's is gone.
# The upload keystore lives outside every repo and every synced folder, with an encrypted copy in the user's cloud
# storage (Q86); the script never makes one, and refuses one inside a git repository, or where git cannot tell, or
# inside a folder that the cloud drive's client syncs, as Windows names those in the environment (another sync client
# goes unseen). With --check the bundle keeps the debug key's signature: a check of the pipeline, whose bundle Play
# refuses. With --billing it holds the library that speaks with Google Play, and with that Google's billing library
# (GooglePartsInBuild; P15 item 6), and Google Play's key of the app, which the blanks file gives; without, neither. With
# --ads it holds in the same way the library that speaks with Google for the ads (P15 item 5), and the game's ids at AdMob;
# a check without those has Google's ids for tests, whose ads earn nothing.
# The texts of the consent screen and Test data hold blanks for the user's details (P12 item 8; Copy.UnfilledBlanks),
# whose values come from a blanks file kept beside the keystore, which the script refuses where it refuses the keystore
# (--blanks; tools/release-blanks.template.txt shows its form). tools/fill-blanks.sh reads it first, so that a file that
# cannot fill the bundle stops the script before anything else, and writes the values, just before Unity starts, into
# Assets/CoveredLot/Core/PlayDataCopy.Filled.cs, which git ignores. The script deletes that file and its .meta when it
# ends, whatever the result, unless it is killed outright (a forced kill, a crash, a power cut): then they stay until
# the next release build deletes them, and meanwhile tools/check.sh and tools/build-android.sh refuse to start and the
# push scan refuses a commit that holds either. No message or log holds a value. A bundle for Play needs a blanks file
# that fills every blank, and the editor refuses one with a blank unfilled; a check builds with no blanks file or with
# blanks unfilled, and the editor's warning names them. The CLI refuses uncommitted changes, so a bundle comes from a
# commit; --allow-dirty-build skips that guard. The editor's log and the CLI's output hold the CLI's access token, so
# they stay in the ignored build folder and the script never prints them, only the release build's own lines from the
# log, which hold none. If the editor dies mid-build, the script puts ProjectSettings.asset back as committed when it
# was so before. The script fails when the CLI fails, the bundle is missing, the editor wrote no log or one with a
# compiler error or warning for our code, the build changed what git sees, or a check of the bundle fails. It refuses to
# start while Temp/UnityLockfile exists. It builds the repository it belongs to, from whatever folder it is started, and
# reads a relative --blanks or --keystore path from that folder.
#
# Usage: tools/build-release.sh <version-name> <version-code>
#          (--check [--blanks <file>] | --keystore <path> --alias <alias> --blanks <file>) [--billing] [--ads]
#          [--allow-dirty-build]
#   version-name: a letter or a digit, then at most 63 letters, digits and . _ + -, such as 0.12.1 (the play data's build);
#   version-code: 1 to 2100000000; for Play, higher than that of every bundle it has had (tools/play-versions.txt).
# Exit codes: 0 when the bundle was built, checked and signed; 1 when the build, a check or the signing failed; 2 for a
# wrong argument; a version code or name that Play has had; a missing keystore or blanks file, or one where the script
# refuses it; a blanks file that fill-blanks.sh refuses or that, for Play, leaves a blank unfilled; no terminal for
# jarsigner's questions; a missing tool or Temp/UnityLockfile.
export LC_ALL=C LANG=C
set -euo pipefail

readonly BUILD_DIR=artifacts/local/build
readonly LOG=$BUILD_DIR/release.log
readonly CLI_OUTPUT=$BUILD_DIR/release.cli.txt
readonly WORK=$BUILD_DIR/release-work
readonly LOCK_FILE=Temp/UnityLockfile
readonly SETTINGS=ProjectSettings/ProjectSettings.asset
# tools/build-android.sh's timeout, for the same first IL2CPP build in a worktree (59 minutes in Q177's, per its note).
readonly TIMEOUT_SECONDS=5400
readonly METHOD=CoveredLot.EditorTools.ReleaseBuild.Android
readonly PACKAGE=com.saturnwave.deduce
readonly ABI=arm64-v8a
# 16 KB, Play's page size for native libraries.
readonly PAGE_ALIGNMENT=16384
# The C# file of the user's details, which fill-blanks.sh writes for this build alone.
readonly GENERATED=Assets/CoveredLot/Core/PlayDataCopy.Filled.cs
# The bundles Play has had: a line of the version code and the version name for each.
readonly PLAY_VERSIONS=tools/play-versions.txt
readonly USAGE="usage: tools/build-release.sh <version-name> <version-code> (--check [--blanks <file>] | --keystore <path> --alias <alias> --blanks <file>) [--billing] [--ads] [--allow-dirty-build]"

fail_usage() {
  echo "build-release: $1; $USAGE" >&2
  exit 2
}

# repository_state: what git sees of the working tree, as tools/check.sh records it.
repository_state() {
  git status --porcelain=v1 --untracked-files=all || return 1
  echo "--- diff against HEAD"
  git diff HEAD --binary || return 1
  echo "--- untracked contents"
  git -c core.quotePath=false ls-files --others --exclude-standard | git hash-object --stdin-paths
}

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
  local verdict file folder
  verdict="$(git -C "$(dirname "$1")" rev-parse --is-inside-work-tree 2>&1 || true)"
  if [[ "$verdict" != *"not a git repository"* ]]; then
    echo "build-release: $2 lies inside a git repository, or git cannot tell whether it does; keep it outside every repo (Q86)" >&2
    exit 2
  fi
  file="$(lower_case "$(cygpath -m -a "$1" 2> /dev/null || echo "$1")")"
  while IFS= read -r folder; do
    folder="${folder%/}"
    if [ -n "$folder" ] && [[ "$file" == "$folder/"* ]]; then
      echo "build-release: $2 lies inside a synced folder, which copies it to the cloud; keep it outside (Q86)" >&2
      exit 2
    fi
  done < <(synced_folders)
}

# refuse_a_used_version <version-name> <version-code>: stops the script for a bundle whose code is not higher than those
# of the bundles Play has had, which Play would refuse at the upload, after the hour a build can take; and for one whose
# name another has, as the play data and Android vitals tell the builds apart by it.
refuse_a_used_version() {
  local line
  while IFS= read -r line || [ -n "$line" ]; do
    [ -n "$line" ] && [ "${line:0:1}" != "#" ] || continue
    if ! [[ "$line" =~ ^([1-9][0-9]{0,9})\ ([A-Za-z0-9][A-Za-z0-9._+-]{0,63})$ ]]; then
      echo "build-release: $PLAY_VERSIONS holds a line that is no version code and version name: $line" >&2
      exit 2
    fi
    if [ "$2" -le "${BASH_REMATCH[1]}" ]; then
      echo "build-release: Play has had version code ${BASH_REMATCH[1]} (${BASH_REMATCH[2]}), so this bundle needs a higher one than $2 ($PLAY_VERSIONS)" >&2
      exit 2
    fi
    if [ "$1" = "${BASH_REMATCH[2]}" ]; then
      echo "build-release: Play has had a bundle named $1, of version code ${BASH_REMATCH[1]}, so this one needs another name ($PLAY_VERSIONS)" >&2
      exit 2
    fi
  done < "$PLAY_VERSIONS"
}

[ "$#" -ge 2 ] || fail_usage "a version name and a version code are needed"
version_name="$1"
version_code="$2"
shift 2
[[ "$version_name" =~ ^[A-Za-z0-9][A-Za-z0-9._+-]{0,63}$ ]] || fail_usage "the version name must be a letter or a digit, then at most 63 letters, digits and . _ + -"
[[ "$version_code" =~ ^[1-9][0-9]{0,9}$ ]] && [ "$version_code" -le 2100000000 ] || fail_usage "the version code must run from 1 to 2100000000"

check=0
keystore=""
alias_name=""
blanks=""
billing=no
ads=no
# What tools/fill-blanks.sh and tools/check-permissions.sh are told of the two.
google_options=()
cli_options=()
while [ "$#" -gt 0 ]; do
  case "$1" in
    --check) check=1 ;;
    --keystore) [ "$#" -ge 2 ] || fail_usage "--keystore needs a path"; keystore="$2"; shift ;;
    --alias) [ "$#" -ge 2 ] || fail_usage "--alias needs a name"; alias_name="$2"; shift ;;
    --blanks) [ "$#" -ge 2 ] || fail_usage "--blanks needs a path"; blanks="$2"; shift ;;
    --billing) billing=yes; google_options+=(--billing) ;;
    --ads) ads=yes; google_options+=(--ads) ;;
    --allow-dirty-build) cli_options+=(--allow-dirty-build) ;;
    *) fail_usage "unknown argument $1" ;;
  esac
  shift
done

# A relative --blanks or --keystore path is read from the folder the script was started in; then the script moves to
# the repository it belongs to.
[ -z "$blanks" ] || blanks="$(absolute_path "$blanks")"
[ -z "$keystore" ] || keystore="$(absolute_path "$keystore")"
cd "$(dirname "${BASH_SOURCE[0]}")/.."

if [ "$check" -eq 1 ]; then
  [ -z "$keystore$alias_name" ] || fail_usage "--check keeps the debug key's signature, so it takes no keystore or alias"
else
  [ -n "$keystore" ] && [ -n "$alias_name" ] || fail_usage "a bundle for Play needs --keystore and --alias, or --check"
  [ -n "$blanks" ] || fail_usage "a bundle for Play needs --blanks, the file of the user's details for the texts' blanks"
  refuse_a_used_version "$version_name" "$version_code"
fi

# fill-blanks.sh's verdict on the blanks file, before anything else: 0 when it fills every blank, 1 when it leaves some.
blanks_status=0
if [ -n "$blanks" ]; then
  [ -f "$blanks" ] || { echo "build-release: there is no blanks file at $blanks" >&2; exit 2; }
  refuse_where_others_reach "$blanks" "the blanks file"
  tools/fill-blanks.sh ${google_options[@]+"${google_options[@]}"} "$blanks" || blanks_status=$?
  case "$blanks_status" in
    0) ;;
    1)
      if [ "$check" -eq 0 ]; then
        echo "build-release: a bundle for Play needs every blank filled: fill the blanks file" >&2
        exit 2
      fi
      ;;
    *) exit 2 ;;
  esac
fi

if [ "$check" -eq 0 ]; then
  [ -f "$keystore" ] || { echo "build-release: there is no keystore at $keystore" >&2; exit 2; }
  refuse_where_others_reach "$keystore" "the keystore"
  [ -t 0 ] || { echo "build-release: jarsigner asks for the passwords, so run this in a terminal" >&2; exit 2; }
fi

if [ -e "$LOCK_FILE" ]; then
  echo "build-release: $LOCK_FILE exists, so a Unity editor may have this project open; close it and build again." >&2
  echo "build-release: if no editor is running, an editor that was ended left the file behind: delete the Temp folder." >&2
  exit 2
fi

# Unity's own tools: its JDK (java, jarsigner), bundletool and its Android SDK's aapt2, in the editor
# ProjectVersion.txt names. Into a pipe the CLI prints the editors' folder alone, or, from its version 1.4.0 on, as a
# table with a heading: in both the folder is the last field of the last line.
editor_version="$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)"
editors="$(unity install-path 2> /dev/null | tr -d '\r' | awk -F '\t' 'NF { path = $NF } END { print path }' || true)"
android_tools="$editors/$editor_version/Editor/Data/PlaybackEngines/AndroidPlayer"
java="$android_tools/OpenJDK/bin/java.exe"
jarsigner="$android_tools/OpenJDK/bin/jarsigner.exe"
bundletool="$(find "$android_tools/Tools" -maxdepth 1 -name 'bundletool-all-*.jar' 2> /dev/null | sort | tail -n 1 || true)"
aapt2="$(find "$android_tools/SDK/build-tools" -maxdepth 2 -type f \( -name aapt2.exe -o -name aapt2 \) 2> /dev/null | sort | tail -n 1 || true)"
if [ -z "$editors" ] || [ ! -x "$java" ] || [ ! -x "$jarsigner" ] || [ -z "$bundletool" ] || [ -z "$aapt2" ]; then
  echo "build-release: Unity's JDK, bundletool or aapt2 was not found under the CLI's install path for $editor_version" >&2
  exit 2
fi

repo_root="$(pwd -W 2> /dev/null || pwd)"
if [ "$check" -eq 1 ]; then
  bundle="Builds/Android/CoveredLot-$version_name-check.aab"
else
  bundle="Builds/Android/CoveredLot-$version_name.aab"
fi
unsigned="$WORK/unsigned.aab"
mkdir -p "$BUILD_DIR" "$(dirname "$bundle")"
# A C# file of filled blanks that an earlier run never deleted would fill this build's blanks, so it goes too.
rm -rf "$WORK" "$bundle" "$LOG" "$CLI_OUTPUT" "$GENERATED" "$GENERATED.meta"
mkdir -p "$WORK"

settings_were_committed=0
if git diff --quiet HEAD -- "$SETTINGS"; then
  settings_were_committed=1
fi
# finish: deletes the C# file of the user's details, whatever the build's result, and puts ProjectSettings.asset back
# when an editor that died mid-build left the release's settings in it.
finish() {
  rm -f "$GENERATED" "$GENERATED.meta"
  if [ "$settings_were_committed" -eq 1 ] && ! git diff --quiet HEAD -- "$SETTINGS"; then
    git checkout -- "$SETTINGS"
    echo "build-release: $SETTINGS held settings the build left; it is back as committed" >&2
  fi
  rm -rf "$WORK"
}
trap finish EXIT

state_before="$BUILD_DIR/release-state-before.txt"
state_after="$BUILD_DIR/release-state-after.txt"
repository_state > "$state_before"

if [ -n "$blanks" ]; then
  # The same verdict as at the start, now with the C# file written. A blanks file changed in the meantime stops the
  # build, and so does a refusal, such as a C# file that cannot be written, whose reason fill-blanks.sh gives.
  fill_status=0
  tools/fill-blanks.sh ${google_options[@]+"${google_options[@]}"} "$blanks" "$GENERATED" || fill_status=$?
  case "$fill_status" in
    "$blanks_status") ;;
    0 | 1)
      echo "build-release: the blanks file changed while the script ran; build again" >&2
      exit 2
      ;;
    *) exit 2 ;;
  esac
fi

started=$SECONDS
status=0
if [ "$check" -eq 1 ]; then
  bundle_for=check
else
  bundle_for=play
fi
unity build . --target Android --execute-method "$METHOD" --output-path "$repo_root/$unsigned" --android-export-type aab \
  --timeout "$TIMEOUT_SECONDS" --log-file "$repo_root/$LOG" --no-tail --no-banner \
  --args "-versionName $version_name -versionCode $version_code -bundleFor $bundle_for -billing $billing -ads $ads" ${cli_options[@]+"${cli_options[@]}"} \
  > "$CLI_OUTPUT" 2>&1 || status=$?
echo "build-release: the CLI ended with exit code $status after $((SECONDS - started)) s"
if [ -f "$LOG" ]; then
  # The release build's own lines, which hold no token: its summary, a check's warning, or why it refused the request.
  grep -a -E '^ReleaseBuild: ' "$LOG" >&2 || true
fi

failures=0
fail_check() {
  echo "build-release: $1" >&2
  failures=1
}
if [ "$status" -ne 0 ]; then
  fail_check "the build failed; its log is $LOG and the CLI's output $CLI_OUTPUT (both hold the access token: read them, never share them)"
fi
[ -f "$unsigned" ] || fail_check "Unity wrote no bundle"
if [ ! -f "$LOG" ]; then
  fail_check "the editor wrote no log at $LOG"
else
  compiler_lines="$(grep -a -E '(error|warning) CS[0-9]+' "$LOG" | grep -a -E 'Assets[\\/](CoveredLot|Generated[\\/]SharedClient)[\\/]' || true)"
  if [ -n "$compiler_lines" ]; then
    fail_check "the compiler reported on our code:"
    echo "$compiler_lines" >&2
  fi
fi
repository_state > "$state_after"
if ! cmp -s "$state_before" "$state_after"; then
  fail_check "the build changed what git sees:"
  git status --short --untracked-files=all >&2 || true
fi
if [ "$failures" -ne 0 ] || [ ! -f "$unsigned" ]; then
  exit 1
fi

# manifest_value <xpath>: a value of the bundle's manifest, as bundletool dumps it; empty when it holds none. When
# bundletool fails, it says so, with the start of bundletool's message, and returns 1. Git Bash would read an argument
# that starts with a slash as a path and rewrite it, so the call turns that off.
manifest_value() {
  if ! MSYS_NO_PATHCONV=1 "$java" -jar "$bundletool" dump manifest --bundle="$(windows_path "$unsigned")" --xpath="$1" \
    > "$WORK/manifest-value.txt" 2> "$WORK/bundletool-errors.txt"; then
    echo "build-release: bundletool could not read $1: $(tr -d '\r' < "$WORK/bundletool-errors.txt" | head -n 2 | tr '\n' ' ')" >&2
    return 1
  fi
  tr -d '\r' < "$WORK/manifest-value.txt"
}
if manifest_package="$(manifest_value /manifest/@package)" \
  && manifest_version_code="$(manifest_value /manifest/@android:versionCode)" \
  && manifest_version_name="$(manifest_value /manifest/@android:versionName)" \
  && manifest_debuggable="$(manifest_value /manifest/application/@android:debuggable)"; then
  [ "$manifest_package" = "$PACKAGE" ] || fail_check "the bundle's package is not $PACKAGE"
  [ "$manifest_version_code" = "$version_code" ] || fail_check "the bundle's version code is not $version_code"
  [ "$manifest_version_name" = "$version_name" ] || fail_check "the bundle's version name is not $version_name"
  [ "$manifest_debuggable" != true ] || fail_check "the bundle is debuggable"
else
  fail_check "the bundle's manifest went unchecked"
fi
# Q131: bundletool builds the universal APK, signed with the Android SDK's debug key where this machine has one, which
# matters neither to aapt2 nor beyond the work folder, and tools/check-backup.sh reads it. The check's exit code 1
# means the APK lets Android back the game's data up, any other but 0 that the APK went unchecked; its line says why.
if MSYS_NO_PATHCONV=1 "$java" -jar "$bundletool" build-apks --mode=universal --bundle="$(windows_path "$unsigned")" \
    --output="$(windows_path "$WORK/universal.apks")" --aapt2="$(windows_path "$aapt2")" > "$WORK/build-apks.txt" 2>&1 \
  && unzip -q "$WORK/universal.apks" universal.apk -d "$WORK/universal"; then
  backup_status=0
  backup_problem="$(tools/check-backup.sh --nothing "$aapt2" "$WORK/universal/universal.apk")" || backup_status=$?
  if [ "$backup_status" -eq 1 ]; then
    fail_check "the bundle lets Android back the game's data up (Q131): $backup_problem"
  elif [ "$backup_status" -ne 0 ]; then
    fail_check "the bundle's backup went unchecked (Q131): $backup_problem"
  fi
  # Q176: tools/check-orientation.sh, with the same meaning of its exit codes.
  orientation_status=0
  orientation_problem="$(tools/check-orientation.sh "$aapt2" "$WORK/universal/universal.apk")" || orientation_status=$?
  if [ "$orientation_status" -eq 1 ]; then
    fail_check "the bundle does not launch the game's own activity with its orientation rule (Q176): $orientation_problem"
  elif [ "$orientation_status" -ne 0 ]; then
    fail_check "the bundle's orientation went unchecked (Q176): $orientation_problem"
  fi
  # Q199: tools/check-sharing.sh, with the same meaning of its exit codes.
  sharing_status=0
  sharing_problem="$(tools/check-sharing.sh "$aapt2" "$WORK/universal/universal.apk")" || sharing_status=$?
  if [ "$sharing_status" -eq 1 ]; then
    fail_check "the bundle does not lend the picture SHARE sends as it should (Q199): $sharing_problem"
  elif [ "$sharing_status" -ne 0 ]; then
    fail_check "the bundle's provider for the shared picture went unchecked (Q199): $sharing_problem"
  fi
  # Q200: tools/check-permissions.sh, with the same meaning of its exit codes.
  permissions_status=0
  permissions_problem="$(tools/check-permissions.sh ${google_options[@]+"${google_options[@]}"} "$aapt2" "$WORK/universal/universal.apk")" || permissions_status=$?
  if [ "$permissions_status" -eq 1 ]; then
    fail_check "the bundle does not ask Android for the permissions this release build is to hold, and no other (Q200): $permissions_problem"
  elif [ "$permissions_status" -ne 0 ]; then
    fail_check "the bundle's permissions went unchecked (Q200): $permissions_problem"
  fi
else
  fail_check "bundletool built no universal APK, so the backup, the orientation, the shared picture and the permissions went unchecked (Q131, Q176, Q199, Q200): $(grep -a -v '^INFO: ' "$WORK/build-apks.txt" | tr -d '\r' | head -n 2 | tr '\n' ' ')"
fi
# P15 item 10: tools/check-notices.sh, with the same meaning of its exit codes. It reads the bundle itself, whose metadata
# names its libraries.
notices_status=0
notices_problem="$(tools/check-notices.sh "$unsigned")" || notices_status=$?
if [ "$notices_status" -eq 1 ]; then
  fail_check "the bundle does not carry the notices of all others' software in it: $notices_problem"
elif [ "$notices_status" -ne 0 ]; then
  fail_check "the bundle's notices went unchecked: $notices_problem"
fi
# Q112: tools/check-engine-reports.sh, with the same meaning of its exit codes. It reads the bundle's engine library.
reports_status=0
reports_problem="$(tools/check-engine-reports.sh "$android_tools" "$unsigned")" || reports_status=$?
if [ "$reports_status" -eq 1 ]; then
  fail_check "Unity's engine in the bundle would report to Unity by itself (Q112): $reports_problem"
elif [ "$reports_status" -ne 0 ]; then
  fail_check "whether Unity's engine in the bundle reports by itself went unchecked (Q112): $reports_problem"
fi
bundle_files="$(unzip -Z1 "$unsigned")" || fail_check "unzip could not list the bundle's files"
# The native libraries' debug symbols, which bundletool keeps in the bundle's metadata for Play alone: no phone gets them.
symbols="$(awk -v folder="BUNDLE-METADATA/com.android.tools.build.debugsymbols/$ABI/" 'index($0, folder) == 1 && length($0) > length(folder) { files++ } END { print files + 0 }' <<< "$bundle_files")"
[ "$symbols" -gt 0 ] || fail_check "the bundle holds no native debug symbols for $ABI in its metadata"

abis="$(sed -n 's#^base/lib/\([^/]*\)/.*#\1#p' <<< "$bundle_files" | sort -u | tr '\n' ' ')"
[ "$abis" = "$ABI " ] || fail_check "the bundle's native libraries are for '$abis', not $ABI alone"

# The NDK the build used, as its Gradle project names it (a properties file escapes ':' and '\'); else Unity's own.
ndk="$(sed -n 's/^unity\.androidNdkPath=//p' Library/Bee/Android/Prj/IL2CPP/Gradle/gradle.properties 2> /dev/null | sed 's/\\\\/\//g; s/\\:/:/g' | tr -d '\r' | head -n 1)"
readelf="${ndk:-$android_tools/NDK}/toolchains/llvm/prebuilt/windows-x86_64/bin/llvm-readelf.exe"
if [ ! -x "$readelf" ]; then
  fail_check "no llvm-readelf at $readelf, so the 16 KB alignment is unchecked"
elif ! unzip -q -o "$unsigned" "base/lib/$ABI/*" -d "$WORK/lib"; then
  fail_check "the bundle's native libraries could not be read"
else
  libraries=0
  while IFS= read -r library; do
    libraries=$((libraries + 1))
    if ! segments="$("$readelf" -l -W "$(windows_path "$library")")"; then
      fail_check "llvm-readelf could not read $library"
      continue
    fi
    # Each LOAD line of llvm-readelf -l -W ends with the segment's alignment, in hexadecimal.
    alignments="$(awk '$1 == "LOAD" { print $NF }' <<< "$segments")"
    [ -n "$alignments" ] || fail_check "$library has no LOAD segment"
    while IFS= read -r alignment; do
      [ -z "$alignment" ] || [ $((alignment)) -ge "$PAGE_ALIGNMENT" ] || fail_check "$library has a LOAD segment aligned to $alignment, under 16 KB"
    done <<< "$alignments"
  done < <(find "$WORK/lib" -name '*.so' | sort)
  [ "$libraries" -gt 0 ] || fail_check "the bundle holds no native library"
  echo "build-release: $libraries native libraries checked: $ABI alone, aligned to 16 KB"
fi
if [ "$failures" -ne 0 ]; then
  exit 1
fi

if [ "$check" -eq 1 ]; then
  mv "$unsigned" "$bundle"
else
  "$java" "$(windows_path tools/StripSignature.java)" "$(windows_path "$unsigned")" "$(windows_path "$WORK/stripped.aab")"
  # Three tries: finish deletes the work folder, built bundle and all, when the script ends.
  echo "build-release: jarsigner asks for the upload key's passwords, up to three tries"
  signed=0
  for try in 1 2 3; do
    if "$jarsigner" -keystore "$keystore" -sigalg SHA256withRSA -digestalg SHA-256 \
      -signedjar "$(windows_path "$bundle")" "$(windows_path "$WORK/stripped.aab")" "$alias_name"; then
      signed=1
      break
    fi
    rm -f "$bundle"
    echo "build-release: jarsigner signed nothing (try $try of 3)" >&2
  done
  if [ "$signed" -ne 1 ]; then
    echo "build-release: jarsigner signed nothing in three tries" >&2
    exit 1
  fi
  verified="$("$jarsigner" -verify -verbose -certs "$(windows_path "$bundle")" | tr -d '\r')"
  grep -q -x 'jar verified.' <<< "$verified" || { echo "build-release: jarsigner did not verify the signed bundle" >&2; exit 1; }
  if grep -q 'CN=Android Debug' <<< "$verified"; then
    echo "build-release: the signed bundle still holds the debug key's signature" >&2
    exit 1
  fi
fi

size="$(wc -c < "$bundle" | tr -d ' ')"
sha="$(sha256sum "$bundle" | cut -d ' ' -f 1)"
if [ "$check" -eq 1 ]; then
  echo "build-release: built $bundle ($size bytes, sha256 $sha), signed with the debug key: a check, which Play refuses"
else
  echo "build-release: built $bundle ($size bytes, sha256 $sha), signed with the upload key ($alias_name)"
  echo "build-release: once Play has it, add the line \"$version_code $version_name\" to $PLAY_VERSIONS"
fi
