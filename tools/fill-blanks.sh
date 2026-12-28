#!/usr/bin/env bash
# Fills the text blanks of the play data's screens (P12 item 8; consent.md's P12-8) for one release build, and gives one
# with Google Play's billing its key (P15 item 6), one with Google's ads its ids (P15 item 5) and one with Google Play
# Games the game's ids there (P15 item 7). The user's details come from a blanks file kept outside every repository and
# every synced folder, beside the upload keystore; tools/release-blanks.template.txt shows its form. Given a second path,
# the script writes them there as a C# file that implements the partial methods Fill of Copy, of GooglePlayKey, of
# GoogleAdIds and of PlayGamesIds: tools/build-release.sh, and tools/build-android.sh for a trial with Google Play Games,
# have it write Assets/CoveredLot/Core/PlayDataCopy.Filled.cs, which git ignores, just before Unity builds, and delete that
# file, and the .meta Unity gives it, when the build ends. Given none, it only reads the blanks file and names the blanks it
# leaves unfilled.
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
#                      line. With --billing it is a blank like the others; without, no C# file gets it and none lacks it;
#   admob_app, admob_between_levels, admob_rewarded
#                      the app's id at AdMob, and the ids of its ad units for the ads between levels and for those the
#                      player chooses to watch, as AdMob shows them. They are blanks with --ads alone, as the key is with
#                      --billing. Google's own ids for trying ads out are refused: a bundle with them earns nothing;
#   play_games_app, play_games_server
#                      the game's id in Google Play Games, a number, as the Play Console shows it, and the client id that
#                      Google's console gives the game's sign-in service (a credential of the kind "Web application"). They
#                      are blanks with --play-games alone. That client's secret is no business of this file's: only Unity's
#                      dashboard gets it, from the user.
# Each value is printable ASCII, as every text of the game is (Core's TextRules: the font holds no more), and written
# bare: a value in quotes is refused, while quotes inside one are kept. A key left out, left empty or left as
# [to be filled] stays a blank. The tests hold every text of the game to the banned words of Core's TextRules; the
# values are not held to them, as they are the user's own details.
#
# The values are the user's details, so no message of this script holds one, nor a line of the blanks file, and the C#
# file holds each character of a value as a \u escape, which makes any value a valid string literal.
#
# Usage: tools/fill-blanks.sh [--billing] [--ads] [--play-games] <blanks-file> [<generated-file>]
#   --billing: for a build with Google Play's billing;
#   --ads: for a build with Google's ads;
#   --play-games: for a build with Google Play Games.
# Exit codes: 0 when every blank is filled; 1 when some stay blanks, which it names (a check of the pipeline builds so,
# with a warning; a bundle for Play refuses it); 2 for a wrong argument, a blanks file that is missing, cannot be read
# or breaks a rule above, a C# file that cannot be written, or any other failure, and then nothing is written.
export LC_ALL=C LANG=C
set -Eeuo pipefail
# Exit code 1 tells tools/build-release.sh that blanks stay unfilled, so an unexpected failure must not end the
# script with it: the ERR trap ends it with 2, as a refusal, and takes back the C# file if this run wrote it.
written=0
trap 'unexpected_failure "$LINENO"' ERR

readonly USAGE="usage: tools/fill-blanks.sh [--billing] [--ads] [--play-games] <blanks-file> [<generated-file>]"
readonly TO_BE_FILLED="[to be filled]"
# Printable ASCII, spelled as a range: Git Bash counts the bytes of other letters as printable even under LC_ALL=C.
readonly ASCII_RE='^[ -~]+$'
readonly EMAIL_RE='^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$'
readonly ADDRESS_RE='^https://[^[:space:]]+$'
# What stands around the key itself is the same for every RSA key of 2048 bits, so a key that was cut short, or that lost
# a letter or gained a space on its way here, does not have this form. The key's own 342 characters are counted in two
# halves, as Git Bash counts no further than 255.
readonly PLAY_KEY_RE='^MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA[A-Za-z0-9+/]{171}[A-Za-z0-9+/]{171}IDAQAB$'
readonly AD_APP_RE='^ca-app-pub-[0-9]{16}~[0-9]{10}$'
readonly AD_UNIT_RE='^ca-app-pub-[0-9]{16}/[0-9]{10}$'
# How the ids begin that Google has for trying ads out.
readonly ADS_FOR_TESTS='ca-app-pub-3940256099942544'
readonly PLAY_GAMES_APP_RE='^[1-9][0-9]{8,14}$'
readonly PLAY_GAMES_SERVER_RE='^[0-9]+-[a-z0-9]+\.apps\.googleusercontent\.com$'
# Each blank of the texts: its key in the blanks file, its name in Copy.UnfilledBlanks, and its parameter of Copy's Fill.
readonly BLANKS=(
  "privacy_email|B3 privacy email|privacyEmail"
  "notice_url|B6 notice URL|noticeUrl"
  "deletion_time|B9 deletion time|deletionTime"
  "developer_country|developer's country|developerCountry"
)
# The same of each id of the ads: its key, its name in this script's messages, and its parameter of GoogleAdIds' Fill.
readonly AD_IDS=(
  "admob_app|the app's id at AdMob|app"
  "admob_between_levels|AdMob's unit for the ads between levels|betweenLevels"
  "admob_rewarded|AdMob's unit for the rewarded ads|rewarded"
)
# And of the game's in Google Play Games, for PlayGamesIds' Fill.
readonly PLAY_GAMES_IDS=(
  "play_games_app|the game's id in Google Play Games|app"
  "play_games_server|the client id of the game's sign-in service|server"
)

billing=0
ads=0
play_games=0
while [ "$#" -gt 0 ]; do
  case "$1" in
    --billing) billing=1 ;;
    --ads) ads=1 ;;
    --play-games) play_games=1 ;;
    *) break ;;
  esac
  shift
done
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
admob_app=""
admob_between_levels=""
admob_rewarded=""
play_games_app=""
play_games_server=""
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
    privacy_email | notice_url | deletion_time | developer_country | google_play_key | admob_app | admob_between_levels | admob_rewarded | play_games_app | play_games_server) ;;
    *) refuse "line $line_number of the blanks file names no key of the blanks (privacy_email, notice_url, deletion_time, developer_country, google_play_key, admob_app, admob_between_levels, admob_rewarded, play_games_app, play_games_server)" ;;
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
      admob_app) [[ "$value" =~ $AD_APP_RE ]] || refuse "the value of admob_app is no app id as AdMob shows it: ca-app-pub-, 16 digits, ~ and 10 digits" ;;
      admob_between_levels | admob_rewarded) [[ "$value" =~ $AD_UNIT_RE ]] || refuse "the value of $key is no ad unit id as AdMob shows it: ca-app-pub-, 16 digits, / and 10 digits" ;;
      play_games_app) [[ "$value" =~ $PLAY_GAMES_APP_RE ]] || refuse "the value of play_games_app is no game's id as the Play Console shows it: a number of 9 to 15 digits" ;;
      play_games_server) [[ "$value" =~ $PLAY_GAMES_SERVER_RE ]] || refuse "the value of play_games_server is no client id as Google's console shows it: digits, a -, letters and digits, and .apps.googleusercontent.com" ;;
    esac
    case "$value" in
      "$ADS_FOR_TESTS"*) refuse "the value of $key is Google's own for trying ads out, with which the game would earn nothing" ;;
    esac
  fi
  printf -v "$key" '%s' "$value"
done < "$blanks_file"
if [[ "$admob_between_levels" =~ $AD_UNIT_RE ]] && [ "$admob_between_levels" = "$admob_rewarded" ]; then
  refuse "admob_between_levels and admob_rewarded name the same ad unit, and each kind of ad needs its own"
fi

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

# assign_each <blank>...: sets assignments to the lines of Fill for these blanks, each given as BLANKS holds them.
assign_each() {
  local blank key rest
  assignments=""
  for blank in "$@"; do
    key="${blank%%|*}"
    rest="${blank#*|}"
    assign "${!key}" "${rest%%|*}" "${rest#*|}"
    assignments="$assignments$assignment"
  done
}

assign_each "${BLANKS[@]}"
text_assignments="$assignments"
key_assignment=""
if [ "$billing" -eq 1 ]; then
  assign_each "google_play_key|Google Play's key|key"
  key_assignment="$assignments"
fi
ad_assignments=""
if [ "$ads" -eq 1 ]; then
  assign_each "${AD_IDS[@]}"
  ad_assignments="$assignments"
fi
play_games_assignments=""
if [ "$play_games" -eq 1 ]; then
  assign_each "${PLAY_GAMES_IDS[@]}"
  play_games_assignments="$assignments"
fi

# class_with_fill <namespace> <class, as its own file declares it> <Fill's parameters> <assignments>
class_with_fill() {
  echo "namespace $1"
  echo "{"
  echo "    public $2"
  echo "    {"
  echo "        static partial void Fill($3)"
  echo "        {"
  printf '%s' "$4"
  echo "        }"
  echo "    }"
  echo "}"
}

# write_generated: the C# file that puts the filled values in place of their blanks.
write_generated() {
  {
    echo "// Written by tools/fill-blanks.sh from the blanks file outside the repository, for one build alone. Git ignores this"
    echo "// file, and the script that makes the build deletes it when that ends: never commit it."
    class_with_fill CoveredLot.Core "static partial class Copy" \
      "ref string privacyEmail, ref string noticeUrl, ref string deletionTime, ref string developerCountry" "$text_assignments"
    if [ -n "$key_assignment" ]; then
      echo
      class_with_fill CoveredLot.Core.Shop "static partial class GooglePlayKey" "ref string key" "$key_assignment"
    fi
    if [ -n "$ad_assignments" ]; then
      echo
      class_with_fill CoveredLot.Core.Ads "sealed partial class GoogleAdIds" "ref string app, ref string betweenLevels, ref string rewarded" "$ad_assignments"
    fi
    if [ -n "$play_games_assignments" ]; then
      echo
      class_with_fill CoveredLot.Core.Accounts "sealed partial class PlayGamesIds" "ref string app, ref string server" "$play_games_assignments"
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
if [ -n "$generated" ] && [ -n "$text_assignments$key_assignment$ad_assignments$play_games_assignments" ]; then
  where_filled=" (the others are filled, in $generated)"
elif [ -n "$generated" ]; then
  where_filled=" (none is filled: $generated fills nothing)"
fi
echo "fill-blanks: still to be filled: $unfilled$where_filled" >&2
exit 1
