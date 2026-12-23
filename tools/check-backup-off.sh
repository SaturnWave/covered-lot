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

readonly DOMAINS='root file database sharedpref external device_root device_file device_database device_sharedpref'

source tools/apk-xml.sh
open_apk "$@"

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
find_xml "$(value_of dataExtractionRules)" "data extraction rules"

# The rules' outline, a line for each element: "root <name>", "section <name>", "<section> <rule> <domain> <path>"
# for a rule in a section, "(none)" standing for a domain or path it lacks, and "unexpected <name> in <parent>" for any
# other. Every other attribute is joined to its element's name with a "+".
dump "$work/rules.txt" xmltree --file "$xml_file"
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
  fail "its data extraction rules ($xml_file) are not a cloud-backup and a device-transfer section that each exclude every domain whole, and nothing else (expected < found: $difference)"
fi
