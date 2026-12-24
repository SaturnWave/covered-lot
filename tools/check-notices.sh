#!/usr/bin/env bash
# Checks that the notices a release bundle carries name every Android library in it (P15 item 10). The Android Gradle
# plugin writes the bundle's libraries into its metadata, for Google Play: a protocol buffer that holds, for each, its
# group, its artifact and its version one after the other, each after a byte for the field and one for its length. The
# notices are Assets/StreamingAssets/Licences/Third-party-notices.txt, which Unity copies into the bundle's assets and
# tools/gather-notices.sh writes. A library that is missing there goes into tools/notices/android.txt, under the licence
# that its maker's page or its .pom file names, before that script runs again. tools/build-release.sh runs this check.
#
# Usage: tools/check-notices.sh <bundle>
# Exit codes: 0 when the notices name every library; 1 when they do not; 2 for a wrong argument, or a bundle that unzip
# cannot read or that names no library. For 1 and 2 the one line on standard output says why.
export LC_ALL=C LANG=C
set -euo pipefail

readonly LIBRARIES=BUNDLE-METADATA/com.android.tools.build.libraries/dependencies.pb
readonly NOTICES=base/assets/Licences/Third-party-notices.txt

if [ "$#" -ne 1 ] || [ ! -f "$1" ]; then
  echo "usage: tools/check-notices.sh <bundle>, a file that is there"
  exit 2
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
if ! unzip -p "$1" "$LIBRARIES" > "$work/libraries.pb" 2> "$work/errors.txt"; then
  echo "unzip cannot read $LIBRARIES in the bundle: $(head -n 1 "$work/errors.txt")"
  exit 2
fi

# <group>:<artifact> for each library. The two fields' lengths are single bytes, as no name is longer than 127 letters.
awk -v RS='\n[\001-\177][A-Za-z0-9._-]+\022[\001-\177][A-Za-z0-9._-]+[\032\042\052]' '
  BEGIN { for (code = 1; code < 128; code++) value[sprintf("%c", code)] = code }
  RT != "" {
    group_length = value[substr(RT, 2, 1)]
    print substr(RT, 3, group_length) ":" substr(RT, 5 + group_length, value[substr(RT, 4 + group_length, 1)])
  }' "$work/libraries.pb" | sort -u > "$work/held.txt"
if [ ! -s "$work/held.txt" ]; then
  echo "the bundle's $LIBRARIES names no library"
  exit 2
fi

if ! unzip -p "$1" "$NOTICES" > "$work/notices.txt" 2> /dev/null; then
  echo "the bundle carries no $NOTICES"
  exit 1
fi
missing="$(comm -23 "$work/held.txt" <(sed 's/^ *//; s/\r$//' "$work/notices.txt" | sort -u) | tr '\n' ' ')"
if [ -n "$missing" ]; then
  echo "the notices do not name: $missing"
  exit 1
fi
