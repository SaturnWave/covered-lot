#!/usr/bin/env bash
# Checks what an APK has Android back up, and transfer to a new phone, of the game's data: the player's progress and
# nothing else (--progress, Q114), or nothing at all (--nothing, Q131). tools/build-android.sh asks the first of the
# development and the trial APK, and tools/build-release.sh the second of the universal APK that bundletool builds from
# the bundle (CoveredLot.EditorTools.BackupInBuild gives each build the one or the other), so that both read what a phone
# gets. aapt2, from the Android SDK Unity ships, reads:
#   - the merged manifest's application element: allowBackup, the rules it names, and no backup agent, whose code would
#     choose what it backs up whatever the rules say;
#   - each rules' resource: one file for every configuration, so that no copy for a newer Android (res/xml-v31, say)
#     stands in for it on the phones it names;
#   - that file, element by element. It must hold what follows and nothing else: no other section, element or attribute,
#     and no rule out of its place. Android reads domain and path as attributes with no namespace, so the check reads
#     them so too.
#       --progress: the data extraction rules, whose cloud-backup section and device-transfer section each include the
#       files that hold the player's progress, one by one, and the backup rules, which do so for Android 11 and lower. The
#       files are the ones the library's own backup rules name (RULES, below), which AndroidProgressBackupTests holds to
#       the files the game keeps;
#       --nothing: the data extraction rules, whose two sections each exclude every one of Android's nine domains whole
#       (path ".").
#
# Usage: tools/check-backup.sh (--progress | --nothing) <aapt2> <apk>
# Exit codes: 0 when the APK has just that backed up; 1 when it has not; 2 for a wrong argument, a missing aapt2 or APK,
# an APK aapt2 cannot read, or library rules that name no file. For 1 and 2 the one line on standard output says why,
# with the start of aapt2's own message when aapt2 failed.
export LC_ALL=C LANG=C
set -euo pipefail

readonly DOMAINS='root file database sharedpref external device_root device_file device_database device_sharedpref'
readonly RULES=Assets/Plugins/Android/BackupOfProgress.androidlib/src/main/res/xml/covered_lot_progress_backup_rules.xml

backed_up="${1:-}"
if [ "$backed_up" != --progress ] && [ "$backed_up" != --nothing ]; then
  echo "usage: $0 (--progress | --nothing) <aapt2> <apk>"
  exit 2
fi
shift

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

# need_allow_backup <value>: the application element sets allowBackup to it, and names no backup agent.
need_allow_backup() {
  local found
  found="$(value_of allowBackup)"
  [ "$found" = "$1" ] || fail "its manifest's application element sets allowBackup to '${found:-nothing}', not $1"
  [ -z "$(value_of backupAgent)" ] || fail "its manifest names a backup agent"
}

# need_rules <attribute> <what> <expected>: the XML file that the application element's attribute names holds the rules
# expected, and nothing else. Its outline has a line for each element: "root <name>", "section <name>", "<parent> <rule>
# <domain> <path>" for a rule, "(none)" standing for a domain or path it lacks, and "unexpected <name> in <parent>" for
# any other. Every other attribute is joined to its element's name with a "+".
need_rules() {
  local what="$2" expected="$3" outline difference
  find_xml "$(value_of "$1")" "$what"
  dump "$work/rules.txt" xmltree --file "$xml_file"
  outline="$(awk "$AWK_XMLTREE"'
    function flush() { if (item != "") print item (kind == "rule" ? " " domain " " path : ""); item = "" }
    function is_rule() {
      return (name == "include" || name == "exclude") && (level == 3 || (level == 2 && parent == "full-backup-content"))
    }
    /^ *E: / {
      flush()
      element($0)
      if (is_rule()) { kind = "rule"; item = parent " " name; domain = "(none)"; path = "(none)" }
      else if (level == 1) { kind = "root"; item = "root " name }
      else if (level == 2) { kind = "section"; item = "section " name }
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
  if [ "$outline" != "$expected" ]; then
    difference="$(diff <(echo "$expected") <(echo "$outline") | grep -E '^[<>]' | head -n 2 | tr '\n' ' ' || true)"
    fail "its $what ($xml_file) do not hold what they must, and nothing else (expected < found: $difference)"
  fi
}

# progress_in <list>: the lines of a list that includes the files of the player's progress, in the library's own order.
progress_in() {
  sed "s/^/$1 include external /" <<< "$progress_files"
}

# nothing_in <section>: the lines of a section that excludes every domain whole.
nothing_in() {
  local domain
  for domain in $DOMAINS; do
    echo "$1 exclude $domain ."
  done
}

# sections_with <function>: the outline of data extraction rules whose two sections each hold the lines it writes.
sections_with() {
  local section
  echo "root data-extraction-rules"
  for section in cloud-backup device-transfer; do
    echo "section $section"
    "$1" "$section"
  done
}

if [ "$backed_up" = --nothing ]; then
  need_allow_backup false
  need_rules dataExtractionRules "data extraction rules" "$(sections_with nothing_in)"
  exit 0
fi

progress_files="$(tr -d '\r' < "$RULES" | sed -n 's/^ *<include domain="external" path="\([^"]*\)" \/>$/\1/p')"
if [ -z "$progress_files" ]; then
  echo "$RULES names no file in the app's external files folder"
  exit 2
fi
need_allow_backup true
need_rules dataExtractionRules "data extraction rules" "$(sections_with progress_in)"
need_rules fullBackupContent "backup rules" "$(echo "root full-backup-content"; progress_in full-backup-content)"
