#!/usr/bin/env bash
# Checks the Android libraries that speak with Google's own, without a phone: GooglePlayBilling.androidlib, with its billing
# library, for the shop (P15 item 6), GoogleAds.androidlib, with its ad library and the one that asks for consent, for the
# ads (P15 item 5), and GooglePlayGames.androidlib, with its library for that, for the link of the player's account (P15 item
# 7). They are in Assets/Plugins/Android. It compiles each as Gradle does, against the Android SDK Unity
# ships and Google's libraries, but with every warning an error; then it plays each against a make-believe Google
# (Checks.java in the library's folder under tools/android-libraries), with stand-ins for the few parts of Android they use
# and Google's own classes for whatever Google only hands over. Google's windows, its ads, its servers and its real
# signatures only a phone can try.
#
# It takes the JDK and the SDK from the editor ProjectVersion.txt names, and Google's libraries, in the versions that each
# library's build.gradle names, from Gradle's cache, where the first build that holds them puts them
# (tools/build-release.sh --billing --ads --play-games).
#
# Usage: tools/check-android-libraries.sh
# Exit codes: 0 when every check held; 1 when a library or its checks do not compile, or a check failed; 2 when the JDK,
# the SDK or one of Google's libraries is missing.
export LC_ALL=C LANG=C
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

readonly LIBRARIES=Assets/Plugins/Android
readonly CHECKS=tools/android-libraries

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
  echo "check-android-libraries: Unity's JDK or Android SDK was not found under the CLI's install path for $editor_version" >&2
  exit 2
fi
gradle_cache="$(cygpath -u "${GRADLE_USER_HOME:-$HOME/.gradle}")/caches/modules-2/files-2.1"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

# googles_classes <the library's folder> <group>:<artifact>: prints the path of the classes of one of Google's libraries, in
# the version that the library's build.gradle names.
googles_classes() {
  local group="${2%%:*}" artifact="${2#*:}" version archive
  version="$(sed -n "s/^ *implementation '$group:$artifact:\([0-9.]*\)'$/\1/p" "$1/build.gradle")"
  # The ad library has the classes a game calls in a second library, which it brings along in its own version.
  [ "$artifact" != play-services-ads ] || artifact=play-services-ads-api
  archive="$(find "$gradle_cache/$group/$artifact/$version" -name "$artifact-$version.aar" 2> /dev/null | head -n 1 || true)"
  if [ -z "$version" ] || [ -z "$archive" ]; then
    echo "check-android-libraries: Google's $2 '$version' is not in Gradle's cache; a check build with it puts it there: tools/build-release.sh <name> <code> --check --billing --ads --play-games" >&2
    exit 2
  fi
  unzip -q "$archive" classes.jar -d "$work/$artifact"
  windows_path "$work/$artifact/classes.jar"
}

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

# check <library> <folder of its checks> <group>:<artifact>...: compiles the library against these of Google's, and plays it.
check() {
  local name="$1" folder="$LIBRARIES/$1.androidlib" checks_folder="$CHECKS/$2" googles="" classes one
  local library=() checks=()
  shift 2
  for one in "$@"; do
    classes="$(googles_classes "$folder" "$one")"
    googles="${googles:+$googles;}$classes"
  done
  mapfile -t library < <(find "$folder/src/main/java" -name '*.java' | sort)
  mapfile -t checks < <(find "$CHECKS/stand-ins" "$checks_folder" -name '*.java' | sort)

  echo "check-android-libraries: $name"
  # Google's class files name annotations whose own classes are not here: that is not the library's fault.
  if ! compile "$name" "$(windows_path "$android");$googles" -Xlint:all,-classfile -Werror "${library[@]}"; then
    echo "check-android-libraries: $name does not compile without a warning" >&2
    exit 1
  fi
  if ! compile "$name-checks" "$googles" -Xlint:none "${library[@]}" "${checks[@]}"; then
    echo "check-android-libraries: the checks of $name do not compile" >&2
    exit 1
  fi
  if ! "$jdk/java.exe" -classpath "$(windows_path "$work/$name-checks");$googles" Checks; then
    echo "check-android-libraries: a check of $name failed" >&2
    exit 1
  fi
}

check GooglePlayBilling google-play com.android.billingclient:billing
check GoogleAds google-ads com.google.android.gms:play-services-ads com.google.android.ump:user-messaging-platform
check GooglePlayGames google-play-games com.google.android.gms:play-services-games-v2 com.google.android.gms:play-services-basement com.google.android.gms:play-services-tasks
