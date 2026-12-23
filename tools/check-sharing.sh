#!/usr/bin/env bash
# Checks that an APK can lend the picture that SHARE sends of a solved Daily Lot (Q199), and nothing else.
# tools/build-android.sh runs it on the development APK, and tools/build-release.sh on the universal APK that bundletool
# builds from the bundle, so that both read what a phone gets. Android makes every provider the manifest declares when the
# app starts: one whose class the app does not hold, that is exported, that may grant no address or that finds no paths
# stops the game there, before its first frame. aapt2, from the Android SDK Unity ships, reads:
#   - the merged manifest's provider com.saturnwave.deduce.SharedPicture, which the Android library
#     Assets/Plugins/Android/SharedPicture.androidlib declares: its authority, the app's id with .sharedpicture, by which
#     its class makes the addresses it gives out; exported false; grantUriPermissions true; and one meta-data, which names
#     its paths;
#   - those paths, one file for every configuration: the folder "shared" in the app's cache, and no other.
# Then unzip reads the APK's code: its dex files must hold the class (Assets/Plugins/Android/SharedPicture.java).
#
# Usage: tools/check-sharing.sh <aapt2> <apk>
# Exit codes: 0 when the APK holds all of that; 1 when it does not; 2 for a wrong argument, a missing aapt2 or APK, or
# an APK aapt2 or unzip cannot read. For 1 and 2 the one line on standard output says why, with the start of the tool's
# own message when aapt2 or unzip failed.
export LC_ALL=C LANG=C
set -euo pipefail

readonly PROVIDER=com.saturnwave.deduce.SharedPicture
readonly AUTHORITY_SUFFIX=.sharedpicture

source tools/apk-xml.sh
open_apk "$@"

# The app's id, and what the manifest says of the provider: "<attribute> <value>" for each of its attributes, and
# "<child element> <attribute> <value>" for those of the elements in it.
dump "$work/manifest.txt" xmltree --file AndroidManifest.xml
app_id="$(awk "$AWK_XMLTREE"'
  /^ *E: / { element($0); next }
  /^ *A: / && level == 1 && indent_of($0) == indentation + 2 { attribute($0); if (attribute_name == "package") print attribute_value }
' "$work/manifest.txt")"
declared="$(awk -v android="$ANDROID_NAMESPACE" -v provider="$PROVIDER" "$AWK_XMLTREE"'
  function flush() { if (is_ours) printf "%s", said; said = ""; is_ours = 0; provider_level = 0 }
  /^ *E: / {
    element($0)
    if (provider_level > 0 && level <= provider_level) flush()
    if (name == "provider" && parent == "application") { provider_level = level; owner = "" }
    else owner = name " "
    next
  }
  /^ *A: / && provider_level > 0 && indent_of($0) == indentation + 2 {
    attribute($0)
    if (index(attribute_name, android) == 1) attribute_name = substr(attribute_name, length(android) + 1)
    if (owner == "" && attribute_name == "name" && attribute_value == provider) is_ours = 1
    said = said owner attribute_name " " attribute_value "\n"
  }
  END { flush() }
' "$work/manifest.txt" | sort)"
[ -n "$declared" ] || fail "its manifest declares no provider $PROVIDER"

paths_reference="$(sed -n 's/^meta-data resource //p' <<< "$declared")"
expected="authorities $app_id$AUTHORITY_SUFFIX
exported false
grantUriPermissions true
meta-data name android.support.FILE_PROVIDER_PATHS
meta-data resource $paths_reference
name $PROVIDER"
if [ "$declared" != "$expected" ]; then
  difference="$(diff <(echo "$expected") <(echo "$declared") | grep -E '^[<>]' | head -n 2 | tr '\n' ' ' || true)"
  fail "its manifest declares $PROVIDER otherwise than its library does (expected < found: $difference)"
fi
find_xml "$paths_reference" "paths of the provider"

# The paths' outline, a line for each element: its name, after its parent's, and its attributes as <name>=<value>.
dump "$work/paths.txt" xmltree --file "$xml_file"
outline="$(awk "$AWK_XMLTREE"'
  /^ *E: / { if (NR > 1 && item != "") print item; element($0); item = (parent == "" ? "" : parent " ") name; next }
  /^ *A: / && indent_of($0) == indentation + 2 { attribute($0); item = item " " attribute_name "=" attribute_value }
  END { print item }
' "$work/paths.txt")"
[ "$outline" = "paths
paths cache-path name=shared path=shared/" ] \
  || fail "the paths of its provider ($xml_file) are not the folder \"shared\" in the app's cache alone: $(tr '\n' ';' <<< "$outline")"

need_class "$PROVIDER"
