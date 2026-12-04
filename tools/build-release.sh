#!/usr/bin/env bash
# Builds the Android release App Bundle (P12 item 9; Q85, Q86, Q89) for Google Play's internal testing track: package
# com.saturnwave.deduce, IL2CPP ARM64, API 25 to 36. Unity builds it signed with the debug key, through ReleaseBuild,
# which puts the release's package and version in place for its own run only:
#   unity build . --target Android --execute-method CoveredLot.EditorTools.ReleaseBuild.Android --android-export-type aab
#     --output-path <work>/unsigned.aab --timeout 3600 --no-tail --log-file artifacts/local/build/release.log
#     --args "-versionName <version> -versionCode <code> -bundleFor <play|check>"
# Then the script checks the bundle and signs it:
#   - bundletool, which Unity ships, reads the manifest: the package, the version's name and code, and no debuggable flag;
#   - the native libraries are for arm64-v8a alone, and each LOAD segment of each is aligned to 16 KB or more (Play's page
#     rule), as the llvm-readelf of the NDK the build used reads them;
#   - tools/StripSignature.java takes the debug key's signature off, and jarsigner signs the bundle with the upload key,
#     asking in this terminal for the passwords itself: they pass through neither this script, Unity, a file nor a log.
#     jarsigner -verify then checks the signature, and that the debug key's is gone.
# The upload keystore lives outside every repo and every synced folder, with an encrypted copy in the user's cloud storage
# (Q86); the script refuses one inside a git work tree and never makes one. With --check the bundle keeps the debug key's
# signature: a check of the pipeline, whose bundle Play refuses. A bundle for Play is refused while a text blank of the
# consent screen and Test data is still to be filled (Copy.UnfilledBlanks: the user's details, which are to come from
# outside the repository at build time, a step not built yet), and the refusal names each; a check is made anyway, with a
# warning. The CLI refuses
# uncommitted changes, so a bundle comes from a commit; --allow-dirty-build skips that guard. The editor's log and the
# CLI's output hold the CLI's access token, so they stay in the ignored build folder and the script never prints them,
# only the release build's own lines from the log, which hold none. If the editor dies mid-build, the script puts
# ProjectSettings.asset back as committed when it was so before. The script fails when the CLI fails, the bundle is
# missing, the editor wrote no log or one with a compiler error or warning for our code, the build changed what git sees,
# or a check of the bundle fails. It refuses to start while Temp/UnityLockfile exists. It builds the repository it belongs
# to, from whatever folder it is started.
#
# Usage: tools/build-release.sh <version-name> <version-code> (--check | --keystore <path> --alias <alias>) [--allow-dirty-build]
#   version-name: a letter or a digit, then at most 63 letters, digits and . _ + -, such as 0.12.1 (the play data's build);
#   version-code: 1 to 2100000000, higher than every bundle uploaded before.
# Exit codes: 0 when the bundle was built, checked and signed; 1 when the build, a check or the signing failed; 2 for a
# wrong argument, a missing keystore, no terminal for jarsigner's questions, a missing tool or Temp/UnityLockfile.
export LC_ALL=C LANG=C
set -euo pipefail

readonly BUILD_DIR=artifacts/local/build
readonly LOG=$BUILD_DIR/release.log
readonly CLI_OUTPUT=$BUILD_DIR/release.cli.txt
readonly WORK=$BUILD_DIR/release-work
readonly LOCK_FILE=Temp/UnityLockfile
readonly SETTINGS=ProjectSettings/ProjectSettings.asset
readonly TIMEOUT_SECONDS=3600
readonly METHOD=CoveredLot.EditorTools.ReleaseBuild.Android
readonly PACKAGE=com.saturnwave.deduce
readonly ABI=arm64-v8a
# 16 KB, Play's page size for native libraries.
readonly PAGE_ALIGNMENT=16384
readonly USAGE="usage: tools/build-release.sh <version-name> <version-code> (--check | --keystore <path> --alias <alias>) [--allow-dirty-build]"

cd "$(dirname "${BASH_SOURCE[0]}")/.."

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

[ "$#" -ge 2 ] || fail_usage "a version name and a version code are needed"
version_name="$1"
version_code="$2"
shift 2
[[ "$version_name" =~ ^[A-Za-z0-9][A-Za-z0-9._+-]{0,63}$ ]] || fail_usage "the version name must be a letter or a digit, then at most 63 letters, digits and . _ + -"
[[ "$version_code" =~ ^[1-9][0-9]{0,9}$ ]] && [ "$version_code" -le 2100000000 ] || fail_usage "the version code must run from 1 to 2100000000"

check=0
keystore=""
alias_name=""
cli_options=()
while [ "$#" -gt 0 ]; do
  case "$1" in
    --check) check=1 ;;
    --keystore) [ "$#" -ge 2 ] || fail_usage "--keystore needs a path"; keystore="$2"; shift ;;
    --alias) [ "$#" -ge 2 ] || fail_usage "--alias needs a name"; alias_name="$2"; shift ;;
    --allow-dirty-build) cli_options+=(--allow-dirty-build) ;;
    *) fail_usage "unknown argument $1" ;;
  esac
  shift
done

if [ "$check" -eq 1 ]; then
  [ -z "$keystore$alias_name" ] || fail_usage "--check keeps the debug key's signature, so it takes no keystore or alias"
else
  [ -n "$keystore" ] && [ -n "$alias_name" ] || fail_usage "a bundle for Play needs --keystore and --alias, or --check"
  keystore="$(windows_path "$keystore")"
  [ -f "$keystore" ] || { echo "build-release: there is no keystore at $keystore" >&2; exit 2; }
  if git -C "$(dirname "$keystore")" rev-parse --is-inside-work-tree > /dev/null 2>&1; then
    echo "build-release: the keystore lies inside a git work tree; keep it outside every repo (Q86)" >&2
    exit 2
  fi
  [ -t 0 ] || { echo "build-release: jarsigner asks for the passwords, so run this in a terminal" >&2; exit 2; }
fi

if [ -e "$LOCK_FILE" ]; then
  echo "build-release: $LOCK_FILE exists, so a Unity editor may have this project open; close it and build again." >&2
  echo "build-release: if no editor is running, an editor that was ended left the file behind: delete the Temp folder." >&2
  exit 2
fi

# Unity's own tools: its JDK (java, jarsigner) and bundletool, in the editor ProjectVersion.txt names.
editor_version="$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)"
editors="$(unity install-path 2> /dev/null | tr -d '\r' | head -n 1 || true)"
android_tools="$editors/$editor_version/Editor/Data/PlaybackEngines/AndroidPlayer"
java="$android_tools/OpenJDK/bin/java.exe"
jarsigner="$android_tools/OpenJDK/bin/jarsigner.exe"
bundletool="$(find "$android_tools/Tools" -maxdepth 1 -name 'bundletool-all-*.jar' 2> /dev/null | sort | tail -n 1)"
if [ -z "$editors" ] || [ ! -x "$java" ] || [ ! -x "$jarsigner" ] || [ -z "$bundletool" ]; then
  echo "build-release: Unity's JDK or bundletool was not found under the CLI's install path for $editor_version" >&2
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
rm -rf "$WORK" "$bundle" "$LOG" "$CLI_OUTPUT"
mkdir -p "$WORK"

settings_were_committed=0
if git diff --quiet HEAD -- "$SETTINGS"; then
  settings_were_committed=1
fi
# finish: puts ProjectSettings.asset back when an editor that died mid-build left the release's settings in it.
finish() {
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

started=$SECONDS
status=0
if [ "$check" -eq 1 ]; then
  bundle_for=check
else
  bundle_for=play
fi
unity build . --target Android --execute-method "$METHOD" --output-path "$repo_root/$unsigned" --android-export-type aab \
  --timeout "$TIMEOUT_SECONDS" --log-file "$repo_root/$LOG" --no-tail --no-banner \
  --args "-versionName $version_name -versionCode $version_code -bundleFor $bundle_for" ${cli_options[@]+"${cli_options[@]}"} \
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

# manifest_value <xpath>: a value of the bundle's manifest, as bundletool dumps it; empty when it holds none. Git Bash
# would read an argument that starts with a slash as a path and rewrite it, so the call turns that off.
manifest_value() {
  MSYS_NO_PATHCONV=1 "$java" -jar "$bundletool" dump manifest --bundle="$(windows_path "$unsigned")" --xpath="$1" 2> /dev/null | tr -d '\r' || true
}
[ "$(manifest_value /manifest/@package)" = "$PACKAGE" ] || fail_check "the bundle's package is not $PACKAGE"
[ "$(manifest_value /manifest/@android:versionCode)" = "$version_code" ] || fail_check "the bundle's version code is not $version_code"
[ "$(manifest_value /manifest/@android:versionName)" = "$version_name" ] || fail_check "the bundle's version name is not $version_name"
[ "$(manifest_value /manifest/application/@android:debuggable)" != true ] || fail_check "the bundle is debuggable"

abis="$(unzip -Z1 "$unsigned" | sed -n 's#^base/lib/\([^/]*\)/.*#\1#p' | sort -u | tr '\n' ' ')"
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
  echo "build-release: jarsigner asks for the upload key's passwords"
  "$jarsigner" -keystore "$keystore" -sigalg SHA256withRSA -digestalg SHA-256 \
    -signedjar "$(windows_path "$bundle")" "$(windows_path "$WORK/stripped.aab")" "$alias_name"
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
fi
