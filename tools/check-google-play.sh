#!/usr/bin/env bash
# Checks the Android library that speaks with Google Play for the shop (P15 item 6; Assets/Plugins/Android/
# GooglePlayBilling.androidlib) without a phone: compiles it as Gradle does, against the Android SDK Unity ships and Google's
# billing library, but with every warning an error; then plays it against a make-believe Google Play
# (tools/google-play/Checks.java), with stand-ins for the few parts of Android it uses and Google's own classes for
# products and purchases. Google's window, its server and its real signatures only a phone can try.
#
# It takes the JDK and the SDK from the editor ProjectVersion.txt names, and the billing library, in the version the
# library's build.gradle names, from Gradle's cache, where the first build with Google Play's billing puts it
# (tools/build-release.sh --billing).
#
# Usage: tools/check-google-play.sh
# Exit codes: 0 when every check held; 1 when the library or a check does not compile, or a check failed; 2 when the JDK,
# the SDK or the billing library is missing.
export LC_ALL=C LANG=C
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

readonly LIBRARY=Assets/Plugins/Android/GooglePlayBilling.androidlib
readonly CHECKS=tools/google-play

# windows_path <path>: the path as the JDK, a Windows program, reads it.
windows_path() {
  cygpath -m "$1" 2> /dev/null || echo "$1"
}

# As tools/build-release.sh finds them: the editors' folder is the last field of the CLI's last line.
editor_version="$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)"
editors="$(unity install-path 2> /dev/null | tr -d '\r' | awk -F '\t' 'NF { path = $NF } END { print path }' || true)"
android_tools="$editors/$editor_version/Editor/Data/PlaybackEngines/AndroidPlayer"
jdk="$android_tools/OpenJDK/bin"
android="$(find "$android_tools/SDK/platforms" -maxdepth 2 -name android.jar 2> /dev/null | sort | tail -n 1 || true)"
if [ -z "$editors" ] || [ ! -x "$jdk/javac.exe" ] || [ -z "$android" ]; then
  echo "check-google-play: Unity's JDK or Android SDK was not found under the CLI's install path for $editor_version" >&2
  exit 2
fi
billing_version="$(sed -n "s/^ *implementation 'com\.android\.billingclient:billing:\([0-9.]*\)'$/\1/p" "$LIBRARY/build.gradle")"
gradle_cache="$(cygpath -u "${GRADLE_USER_HOME:-$HOME/.gradle}")/caches/modules-2/files-2.1"
billing="$(find "$gradle_cache/com.android.billingclient/billing/$billing_version" -name "billing-$billing_version.aar" 2> /dev/null | head -n 1 || true)"
if [ -z "$billing_version" ] || [ -z "$billing" ]; then
  echo "check-google-play: Google's billing library '$billing_version' is not in Gradle's cache; a check build with it puts it there: tools/build-release.sh <name> <code> --check --billing" >&2
  exit 2
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
unzip -q "$billing" classes.jar -d "$work"
googles="$(windows_path "$work/classes.jar")"
mapfile -t library < <(find "$LIBRARY/src/main/java" -name '*.java' | sort)
mapfile -t checks < <(find "$CHECKS" -name '*.java' | sort)

# compile <folder> <class path> <option or source>...: shows the compiler's words when it fails.
compile() {
  local classes class_path
  classes="$(windows_path "$work/$1")"
  class_path="$2"
  shift 2
  if ! "$jdk/javac.exe" -encoding UTF-8 --release 17 -classpath "$class_path" -d "$classes" "$@" > "$work/javac.txt" 2>&1; then
    cat "$work/javac.txt" >&2
    return 1
  fi
}

if ! compile library "$(windows_path "$android");$googles" -Xlint:all -Werror "${library[@]}"; then
  echo "check-google-play: the library does not compile without a warning" >&2
  exit 1
fi
if ! compile checks "$googles" -Xlint:none "${library[@]}" "${checks[@]}"; then
  echo "check-google-play: the checks do not compile" >&2
  exit 1
fi
if ! "$jdk/java.exe" -classpath "$(windows_path "$work/checks");$googles" Checks; then
  echo "check-google-play: a check failed" >&2
  exit 1
fi
