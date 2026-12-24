#!/usr/bin/env bash
# Fills the text blanks of the play data's screens (P12 item 8; consent.md's P12-8) for one release build, and gives one
# with Google Play's billing its key (P15 item 6). The user's details come from a blanks file kept outside every
# repository and every synced folder, beside the upload keystore; tools/release-blanks.template.txt shows its form. Given
# a second path, the script writes them there as a C# file that implements the partial methods Fill of Copy and of
# GooglePlayKey: tools/build-release.sh has it write Assets/CoveredLot/Core/PlayDataCopy.Filled.cs, which git ignores,
# just before Unity builds, and deletes that file, and the .meta Unity gives it, when the build ends. Given none, it only
# reads the blanks file and names the blanks it leaves unfilled.
#
# The blanks file holds one key=value pair per line, with LF or CRLF line ends and an optional UTF-8 byte order mark;
# blank lines and lines that start with # are skipped, and the white space around a key or a value is trimmed. The
# keys, with their codes in blanks-tr.md:
#   privacy_email      B3, the email that answers questions on privacy: no space, one @ and a dot after it;
#   notice_url         B6, the address of the full notice: https:// and then no space;
#   deletion_time      B9, how long the developer takes to delete play data already sent, as "within" reads it: 30 days;
#   developer_country  the developer's country, which the consent screen names;
#   google_play_key    Google Play's licence key of the app, by which the game knows what Google has signed: the public
#                      half of an RSA key of 2048 bits as the Play Console shows it, 392 characters of base64 in one
#                      line. With --billing it is a blank like the others; without, no C# file gets it and none lacks it.
# Each value is printable ASCII, as every text of the game is (Core's TextRules: the font holds no more), and written
# bare: a value in quotes is refused, while quotes inside one are kept. A key left out, left empty or left as
# [to be filled] stays a blank. The tests hold every text of the game to the banned words of Core's TextRules; the
# values are not held to them, as they are the user's own details.
#
# The values are the user's details, so no message of this script holds one, nor a line of the blanks file, and the C#
# file holds each character of a value as a \u escape, which makes any value a valid string literal.
#
# Usage: tools/fill-blanks.sh [--billing] <blanks-file> [<generated-file>]
#   --billing: for a build with Google Play's billing.
# Exit codes: 0 when every blank is filled; 1 when some stay blanks, which it names (a check of the pipeline builds so,
# with a warning; a bundle for Play refuses it); 2 for a wrong argument, a blanks file that is missing, cannot be read
# or breaks a rule above, a C# file that cannot be written, or any other failure, and then nothing is written.
export LC_ALL=C LANG=C
set -Eeuo pipefail
# Exit code 1 tells tools/build-release.sh that blanks stay unfilled, so an unexpected failure must not end the
# script with it: the ERR trap ends it with 2, as a refusal, and takes back the C# file if this run wrote it.
written=0
trap 'unexpected_failure "$LINENO"' ERR

readonly USAGE="usage: tools/fill-blanks.sh [--billing] <blanks-file> [<generated-file>]"
readonly TO_BE_FILLED="[to be filled]"
# Printable ASCII, spelled as a range: Git Bash counts the bytes of other letters as printable even under LC_ALL=C.
readonly ASCII_RE='^[ -~]+$'
readonly EMAIL_RE='^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$'
readonly ADDRESS_RE='^https://[^[:space:]]+$'
# What stands around the key itself is the same for every RSA key of 2048 bits, so a key that was cut short, or that lost
# a letter or gained a space on its way here, does not have this form. The key's own 342 characters are counted in two
# halves, as Git Bash counts no further than 255.
readonly PLAY_KEY_RE='^MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA[A-Za-z0-9+/]{171}[A-Za-z0-9+/]{171}IDAQAB$'
# Each blank: its key in the blanks file, its name in Copy.UnfilledBlanks, and its parameter of Fill.
readonly BLANKS=(
  "privacy_email|B3 privacy email|privacyEmail"
  "notice_url|B6 notice URL|noticeUrl"
  "deletion_time|B9 deletion time|deletionTime"
  "developer_country|developer's country|developerCountry"
)

billing=0
if [ "${1:-}" = "--billing" ]; then
  billing=1
  shift
fi
if [ "$#" -lt 1 ] || [ "$#" -gt 2 ]; then
  echo "fill-blanks: $USAGE" >&2
  exit 2
fi
blanks_file="$1"
generated="${2:-}"

# refuse <reason>: stops with exit code 2, having written nothing. No reason holds a value or a line of the file.
refuse() {
  echo "fill-blanks: $1; nothing is written" >&2
  exit 2
}

# unexpected_failure <line>: the ERR trap's stop.
unexpected_failure() {
  if [ "$written" -eq 1 ]; then
    rm -f -- "$generated"
  fi
  echo "fill-blanks: an unexpected failure at line $1; nothing is written" >&2
  exit 2
}

# trim <text>: sets trimmed to the text without the white space around it, the carriage return of a CRLF line end
# included. These helpers set a variable rather than print, as a subshell for each line and each character would make
# the script slow on Windows.
trim() {
  trimmed="${1#"${1%%[![:space:]]*}"}"
  trimmed="${trimmed%"${trimmed##*[![:space:]]}"}"
}

# literal <value>: sets csharp_literal to the value as a C# string literal, each of its characters a \u escape.
literal() {
  local value="$1" index escape
  csharp_literal='"'
  for ((index = 0; index < ${#value}; index++)); do
    printf -v escape '\\u%04X' "'${value:index:1}"
    csharp_literal="$csharp_literal$escape"
  done
  csharp_literal="$csharp_literal\""
}

[ -f "$blanks_file" ] || refuse "there is no blanks file at $blanks_file"
head -c 1 -- "$blanks_file" > /dev/null 2>&1 || refuse "the blanks file at $blanks_file cannot be read"
if [ -n "$generated" ] && [ -d "$generated" ]; then
  refuse "$generated is a folder, not a C# file"
fi

privacy_email=""
notice_url=""
deletion_time=""
developer_country=""
google_play_key=""
seen=" "
byte_order_mark="$(printf '\357\273\277')"
line_number=0
while IFS= read -r line || [ -n "$line" ]; do
  line_number=$((line_number + 1))
  if [ "$line_number" -eq 1 ]; then
    line="${line#"$byte_order_mark"}"
  fi
  trim "$line"
  line="$trimmed"
  case "$line" in
    "" | "#"*) continue ;;
    *=*) ;;
    *) refuse "line $line_number of the blanks file holds no key=value pair" ;;
  esac
  trim "${line%%=*}"
  key="$trimmed"
  trim "${line#*=}"
  value="$trimmed"
  case "$key" in
    privacy_email | notice_url | deletion_time | developer_country | google_play_key) ;;
    *) refuse "line $line_number of the blanks file names no key of the blanks (privacy_email, notice_url, deletion_time, developer_country, google_play_key)" ;;
  esac
  case "$seen" in
    *" $key "*) refuse "line $line_number of the blanks file gives $key again" ;;
  esac
  seen="$seen$key "
  if [ -n "$value" ] && [ "$value" != "$TO_BE_FILLED" ]; then
    [[ "$value" =~ $ASCII_RE ]] || refuse "the value of $key holds a character that is not printable ASCII, which the game's font lacks"
    case "$value" in
      \"*\" | \'*\') refuse "the value of $key is in quotes: write it bare (quotes inside a value are kept)" ;;
    esac
    case "$key" in
      privacy_email) [[ "$value" =~ $EMAIL_RE ]] || refuse "the value of privacy_email is no email address: no space, one @ and a dot after it" ;;
      notice_url) [[ "$value" =~ $ADDRESS_RE ]] || refuse "the value of notice_url is no https:// address with no space" ;;
      google_play_key) [[ "$value" =~ $PLAY_KEY_RE ]] || refuse "the value of google_play_key is no licence key as the Play Console shows it: 392 letters, digits, + and / in one line" ;;
    esac
  fi
  printf -v "$key" '%s' "$value"
done < "$blanks_file"

unfilled=""
# assign <value> <the blank's name> <parameter>: sets assignment to the line of Fill that gives its parameter the value; for
# a value still to be filled it is empty, and unfilled names the blank.
assign() {
  assignment=""
  if [ -z "$1" ] || [ "$1" = "$TO_BE_FILLED" ]; then
    unfilled="${unfilled:+$unfilled, }$2"
    return
  fi
  literal "$1"
  assignment="            $3 = $csharp_literal;"$'\n'
}

assignments=""
for blank in "${BLANKS[@]}"; do
  key="${blank%%|*}"
  rest="${blank#*|}"
  assign "${!key}" "${rest%%|*}" "${rest#*|}"
  assignments="$assignments$assignment"
done
key_assignment=""
if [ "$billing" -eq 1 ]; then
  assign "$google_play_key" "Google Play's key" key
  key_assignment="$assignment"
fi

# write_generated: the C# file that puts the filled values in place of their blanks.
write_generated() {
  {
    echo "// Written by tools/fill-blanks.sh from the blanks file outside the repository, for one release build alone. Git"
    echo "// ignores this file and tools/build-release.sh deletes it when the build ends: never commit it."
    echo "namespace CoveredLot.Core"
    echo "{"
    echo "    public static partial class Copy"
    echo "    {"
    echo "        static partial void Fill(ref string privacyEmail, ref string noticeUrl, ref string deletionTime, ref string developerCountry)"
    echo "        {"
    printf '%s' "$assignments"
    echo "        }"
    echo "    }"
    echo "}"
    if [ -n "$key_assignment" ]; then
      echo
      echo "namespace CoveredLot.Core.Shop"
      echo "{"
      echo "    public static partial class GooglePlayKey"
      echo "    {"
      echo "        static partial void Fill(ref string key)"
      echo "        {"
      printf '%s' "$key_assignment"
      echo "        }"
      echo "    }"
      echo "}"
    fi
  } > "$generated"
}

if [ -n "$generated" ]; then
  if ! write_generated; then
    rm -f -- "$generated" || refuse "$generated could not be written, nor what was written of it deleted: delete it"
    refuse "$generated could not be written"
  fi
  written=1
fi
if [ -z "$unfilled" ]; then
  echo "fill-blanks: every blank is filled${generated:+, in $generated}"
  exit 0
fi
where_filled=""
if [ -n "$generated" ] && [ -n "$assignments$key_assignment" ]; then
  where_filled=" (the others are filled, in $generated)"
elif [ -n "$generated" ]; then
  where_filled=" (none is filled: $generated fills nothing)"
fi
echo "fill-blanks: still to be filled: $unfilled$where_filled" >&2
exit 1
