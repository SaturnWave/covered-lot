#!/usr/bin/env bash
# What the scripts share that read an APK's manifest and XML resources with aapt2, from the Android SDK Unity ships:
# tools/check-backup.sh, tools/check-orientation.sh, tools/check-sharing.sh and tools/check-play-games.sh. Each sources this
# file from the repository root, then calls open_apk with its own arguments. It is meant to be sourced, not run.
export LC_ALL=C LANG=C

readonly ANDROID_NAMESPACE='http://schemas.android.com/apk/res/android:'

# Awk functions for what aapt2 dumps of an XML file. It writes an "E: <name> (line=<n>)" line for each element, after
# an "N: " line for each namespace the element declares, each of those two spaces further in; the element's attributes
# on "A: " lines two spaces past it; and its children further in still.
#   element(line), for an element's line: sets level (the root's is 1), name, parent, and indentation, the line's own.
#   attribute(line), for an attribute's line: sets attribute_name, without the resource ID aapt2 gives a framework
#   attribute, and attribute_value, without quotes or aapt2's "(Raw: ...)".
readonly AWK_XMLTREE='
  function indent_of(line) { match(line, /^ */); return RLENGTH }
  BEGIN { namespace_indent = -1 }
  /^ *N: / { if (namespace_indent < 0) namespace_indent = indent_of($0); next }
  function element(line,    position) {
    indentation = indent_of(line)
    position = namespace_indent >= 0 ? namespace_indent : indentation
    namespace_indent = -1
    while (levels > 0 && open_position[levels] >= position) levels--
    parent = levels > 0 ? open_name[levels] : ""
    name = line
    sub(/^ *E: /, "", name)
    sub(/ .*/, "", name)
    levels++
    open_position[levels] = position
    open_name[levels] = name
    level = levels
  }
  function attribute(line,    separator) {
    sub(/^ *A: /, "", line)
    separator = index(line, "=")
    attribute_name = substr(line, 1, separator - 1)
    attribute_value = substr(line, separator + 1)
    sub(/\(0x[0-9a-f]+\)$/, "", attribute_name)
    sub(/ \(Raw: .*\)$/, "", attribute_value)
    gsub(/^"|"$/, "", attribute_value)
  }
'

# open_apk <aapt2> <apk>: sets aapt2, apk and work, a folder of the script's own that is deleted when it ends. Without
# exactly these two arguments, an aapt2 or an APK, the script ends with exit code 2 and says why.
open_apk() {
  if [ "$#" -ne 2 ]; then
    echo "usage: $0 <aapt2> <apk>"
    exit 2
  fi
  aapt2="$1"
  apk="$2"
  if [ ! -x "$aapt2" ]; then
    echo "there is no aapt2 at '$aapt2'"
    exit 2
  fi
  if [ ! -f "$apk" ]; then
    echo "there is no APK at '$apk'"
    exit 2
  fi
  apk="$(cygpath -m "$apk" 2> /dev/null || echo "$apk")"
  work="$(mktemp -d)"
  trap 'rm -rf "$work"' EXIT
}

# dump <file> <what> <arguments...>: writes what aapt2 dumps of the APK to the file, carriage returns taken out. When
# aapt2 fails, the script ends with exit code 2, naming the dump and giving the start of aapt2's own message.
dump() {
  local file="$1"
  shift
  if ! MSYS_NO_PATHCONV=1 "$aapt2" dump "$@" "$apk" > "$work/dump.txt" 2> "$work/errors.txt"; then
    echo "aapt2 dump $1 failed: $(tr -d '\r' < "$work/errors.txt" | head -n 3 | tr '\n' ' ')"
    exit 2
  fi
  tr -d '\r' < "$work/dump.txt" > "$file"
}

# fail <reason>: ends the script with exit code 1, for this reason the APK does not hold what the script checks.
fail() {
  echo "$1"
  exit 1
}

# find_xml <reference> <what>: sets xml_file, the path in the APK of the one XML file that the manifest's reference
# (@0x...) stands for in every configuration, so that no copy for some phones (res/xml-v31, say) stands in for it there.
# What names the file in the reason when there is none.
find_xml() {
  local reference="$1" what="$2" id values value_count
  [[ "$reference" =~ ^@0x[0-9a-f]{8}$ ]] || fail "its manifest names no $what"
  id="${reference#@}"
  # The resource's values, one to a line, for every configuration: "<configuration> (file) <path> type=<type>".
  dump "$work/resources.txt" resources
  values="$(awk -v id="$id" '
    function indent_of(line) { match(line, /^ */); return RLENGTH }
    $1 == "resource" && $2 == id { in_resource = 1; resource_indent = indent_of($0); next }
    in_resource && indent_of($0) <= resource_indent { in_resource = 0 }
    in_resource { sub(/^ */, ""); print }
  ' "$work/resources.txt")"
  value_count="$(awk 'NF > 0 { count++ } END { print count + 0 }' <<< "$values")"
  [ "$value_count" -eq 1 ] || fail "its $what ($id) have $value_count values, where one file must hold them for every configuration"
  xml_file="$(awk '$1 == "()" && $2 == "(file)" && $4 == "type=XML" && NF == 4 { print $3 }' <<< "$values")"
  [ -n "$xml_file" ] || fail "its $what ($id) are not one XML file for every configuration: $values"
}

# need_class <class>: the APK's dex files must hold the class. Unity builds a Java source plug-in into them only while
# the plug-in is enabled for Android, and a class that the manifest names and the app does not hold stops the game at
# its start. The class is looked for as a dex file names it: a type descriptor, L, the name with / for each dot, and ;.
need_class() {
  if [ ! -f "$work/classes.dex" ] && ! unzip -p "$apk" 'classes*.dex' > "$work/classes.dex" 2> "$work/errors.txt"; then
    echo "unzip could not read the APK's dex files: $(tr -d '\r' < "$work/errors.txt" | head -n 3 | tr '\n' ' ')"
    exit 2
  fi
  grep -q -a -F "L${1//.//};" "$work/classes.dex" || fail "the APK's dex files hold no class $1"
}
