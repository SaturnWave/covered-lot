#!/usr/bin/env bash
# Checks that an APK lets Android back up and transfer nothing of the game's data (Q131). tools/build-android.sh runs
# it on the development APK, and tools/build-release.sh on the universal APK that bundletool builds from the bundle, so
# that both read what a phone gets. aapt2, from the Android SDK Unity ships, reads:
#   - the merged manifest's application element: allowBackup false, the data extraction rules named, and no backup
#     agent, whose code would choose what it backs up whatever the rules say;
#   - the rules' resource: one file for every configuration, so that no copy for a newer Android (res/xml-v31, say)
#     stands in for it on the phones it names;
#   - that file, element by element: a cloud-backup section and a device-transfer section, each excluding every one of
#     Android's nine domains whole (path "."), and nothing else: no include, no other section, element or attribute,
#     and no rule outside a section. Android reads domain and path as attributes with no namespace, so the check reads
#     them so too.
#
# Usage: tools/check-backup-off.sh <aapt2> <apk>
# Exit codes: 0 when the APK backs up and transfers nothing; 1 when it would; 2 for a wrong argument, a missing aapt2 or
# APK, or an APK aapt2 cannot read. For 1 and 2 the one line on standard output says why, with the start of aapt2's
# own message when aapt2 failed.
export LC_ALL=C LANG=C
set -euo pipefail

readonly ANDROID_NAMESPACE='http://schemas.android.com/apk/res/android:'
readonly DOMAINS='root file database sharedpref external device_root device_file device_database device_sharedpref'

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

if [ "$#" -ne 2 ]; then
  echo "usage: tools/check-backup-off.sh <aapt2> <apk>"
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

# fail <reason>: ends the script with exit code 1, for this reason the APK would let Android back up or transfer data.
fail() {
  echo "$1"
  exit 1
}

# The application element's attributes, one to a line: the name, a space, and the value.
dump "$work/manifest.txt" xmltree --file AndroidManifest.xml
attributes="$(awk "$AWK_XMLTREE"'
  /^ *E: / { element($0); in_application = (level == 2 && parent == "manifest" && name == "application"); next }
  in_application && /^ *A: / && indent_of($0) == indentation + 2 { attribute($0); print attribute_name " " attribute_value }
' "$work/manifest.txt")"

# value_of <attribute>: the application element's value of the android attribute; nothing when it has none.
value_of() {
  awk -v name="$ANDROID_NAMESPACE$1" '$1 == name { sub(/^[^ ]* /, ""); print }' <<< "$attributes"
}

allow_backup="$(value_of allowBackup)"
[ "$allow_backup" = false ] || fail "its manifest's application element sets allowBackup to '${allow_backup:-nothing}', not false"
[ -z "$(value_of backupAgent)" ] || fail "its manifest names a backup agent"
rules_reference="$(value_of dataExtractionRules)"
[[ "$rules_reference" =~ ^@0x[0-9a-f]{8}$ ]] || fail "its manifest names no data extraction rules"
rules_id="${rules_reference#@}"

# The rules' values, one to a line, for every configuration: "<configuration> (file) <path> type=<type>".
dump "$work/resources.txt" resources
values="$(awk -v id="$rules_id" '
  function indent_of(line) { match(line, /^ */); return RLENGTH }
  $1 == "resource" && $2 == id { in_resource = 1; resource_indent = indent_of($0); next }
  in_resource && indent_of($0) <= resource_indent { in_resource = 0 }
  in_resource { sub(/^ */, ""); print }
' "$work/resources.txt")"
value_count="$(awk 'NF > 0 { count++ } END { print count + 0 }' <<< "$values")"
[ "$value_count" -eq 1 ] \
  || fail "its data extraction rules ($rules_id) have $value_count values, where one file must hold them for every configuration"
rules_file="$(awk '$1 == "()" && $2 == "(file)" && $4 == "type=XML" && NF == 4 { print $3 }' <<< "$values")"
[ -n "$rules_file" ] || fail "its data extraction rules ($rules_id) are not one XML file for every configuration: $values"

# The rules' outline, a line for each element: "root <name>", "section <name>", "<section> <rule> <domain> <path>"
# for a rule in a section, "(none)" standing for a domain or path it lacks, and "unexpected <name> in <parent>" for any
# other. Every other attribute is joined to its element's name with a "+".
dump "$work/rules.txt" xmltree --file "$rules_file"
outline="$(awk "$AWK_XMLTREE"'
  function flush() { if (item != "") print item (kind == "rule" ? " " domain " " path : ""); item = "" }
  /^ *E: / {
    flush()
    element($0)
    if (level == 1) { kind = "root"; item = "root " name }
    else if (level == 2) { kind = "section"; item = "section " name }
    else if (level == 3 && (name == "include" || name == "exclude")) {
      kind = "rule"; item = parent " " name; domain = "(none)"; path = "(none)"
    }
    else { kind = "other"; item = "unexpected " name " in " parent }
    next
  }
  /^ *A: / && item != "" && indent_of($0) == indentation + 2 {
    attribute($0)
    if (kind == "rule" && attribute_name == "domain") domain = attribute_value
    else if (kind == "rule" && attribute_name == "path") path = attribute_value
    else item = item "+" attribute_name
  }
  END { flush() }
' "$work/rules.txt")"
expected="$(
  echo "root data-extraction-rules"
  for section in cloud-backup device-transfer; do
    echo "section $section"
    for domain in $DOMAINS; do
      echo "$section exclude $domain ."
    done
  done
)"
if [ "$outline" != "$expected" ]; then
  difference="$(diff <(echo "$expected") <(echo "$outline") | grep -E '^[<>]' | head -n 2 | tr '\n' ' ' || true)"
  fail "its data extraction rules ($rules_file) are not a cloud-backup and a device-transfer section that each exclude every domain whole, and nothing else (expected < found: $difference)"
fi
