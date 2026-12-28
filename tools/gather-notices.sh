#!/usr/bin/env bash
# Writes Assets/StreamingAssets/Licences/Third-party-notices.txt, which every build carries: what the licences of the
# software of others in the game ask each copy to hold (P15 item 10). It has five parts:
#   1. the Android libraries under the Apache License 2.0, from tools/notices/android.txt;
#   2. that licence, from tools/notices/apache-2.0.txt;
#   3. the one Android library under the MIT License, with that licence as its makers give it, from
#      tools/notices/checker-qual.txt;
#   4. Google's own libraries, from tools/notices/google.txt. What they say of the software of others in them the build
#      gathers itself (Assets/Plugins/Android/GoogleNotices.androidlib);
#   5. Unity's packages: each that Packages/packages-lock.json names, but for the engine's own modules, with its version,
#      and then the list of others' software that some of them bring along ("Third Party Notices.md"), word for word.
# The licences of the font and the icons are files of their own beside it. Run this when a package's version changes, or
# one of the lists: ThirdPartyNoticesTests holds the file against them, and tools/check-notices.sh against the libraries
# that a release bundle says it holds.
#
# Usage: tools/gather-notices.sh [<package-cache>]
#   package-cache: where Unity keeps the packages, Library/PackageCache unless another checkout's is given.
# Exit codes: 0 when the file is written; 1 when a package is missing in the cache, or there in two versions.
export LC_ALL=C LANG=C
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

readonly NOTICES=Assets/StreamingAssets/Licences/Third-party-notices.txt
readonly CACHE="${1:-Library/PackageCache}"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

awk -F'"' '/^    "[^"]+": \{/ { name = $2 } /^      "version": / { print name, $4 }' Packages/packages-lock.json \
  | awk '$1 !~ /^com\.unity\.modules\./' > "$work/packages.txt"

while read -r name version; do
  folders=("$CACHE/$name@"*)
  if [ "${#folders[@]}" -ne 1 ] || [ ! -d "${folders[0]}" ]; then
    echo "gather-notices: $CACHE does not hold $name once; let Unity open the project, then run this again" >&2
    exit 1
  fi
  brought="$(find "${folders[0]}" -maxdepth 1 -iname 'third*party*notices.md')"
  if [ -n "$brought" ]; then
    printf '\n\n---------------- %s %s ----------------\n\n' "$name" "$version"
    # A byte order mark, carriage returns and spaces at a line's end are left out, as in every text of this repository.
    sed -e '1s/^\xEF\xBB\xBF//' -e 's/\r$//' -e 's/[[:space:]]*$//' "$brought"
  fi
done < "$work/packages.txt" > "$work/brought.txt"

# libraries_of <list>: its libraries, under those who hold their copyright.
libraries_of() {
  awk '/^#/ { next } /^\[/ { print "\n" substr($0, 2, length($0) - 2) ":"; next } { print "  " $0 }' "$1"
}

{
  cat <<'END'
Covered Lot: the software of others in this game

The font and the icons have files of their own beside this one, Archivo-OFL.txt and Lucide-ISC.txt.


1. ANDROID LIBRARIES

The game's package for Android holds these libraries as their makers publish them. They are under the Apache License,
Version 2.0, whose text is part 2.
END
  libraries_of tools/notices/android.txt
  printf '\n\n2. THE APACHE LICENSE, VERSION 2.0\n\n'
  cat tools/notices/apache-2.0.txt
  cat <<'END'


3. THE CHECKER FRAMEWORK'S ANNOTATIONS

A package with Google's ads holds this library too. It is under the MIT License, whose text follows.

  org.checkerframework:checker-qual

END
  cat tools/notices/checker-qual.txt
  cat <<'END'


4. GOOGLE'S LIBRARIES

A package with Google Play's billing or with Google's ads holds these too. They are under the Android Software Development
Kit License, which is at https://developer.android.com/studio/terms.html. What they say of the software of others in them
is in Google-libraries.txt beside this file.
END
  libraries_of tools/notices/google.txt
  printf "\n\n5. UNITY'S PACKAGES\n\nThe game is made with Unity. Its project uses these packages of Unity's, some of them only to build and test it:\n\n"
  sed 's/^/  /' "$work/packages.txt"
  printf '\nSome of them bring software of others along. What they say of it follows, word for word.\n'
  cat "$work/brought.txt"
} > "$work/notices.txt"

mv "$work/notices.txt" "$NOTICES"
echo "gather-notices: wrote $NOTICES ($(wc -l < "$NOTICES") lines)"
