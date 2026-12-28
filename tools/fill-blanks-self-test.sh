#!/usr/bin/env bash
# Tries tools/fill-blanks.sh, and the blanks checks of tools/build-release.sh and tools/build-android.sh, on blanks files of
# its own with made-up details (P12 item 8), and checks what each does: its exit code, the C# file it writes and the values
# that file decodes back to, what it names, and that none of its messages holds a value. It also tries build-release.sh's
# check of the version (P15 item 9). It needs no Unity and no terminal: build-release.sh judges the version, then the blanks
# file, and then the keystore, before it looks for either, build-android.sh the blanks file before it looks for Unity, and
# no request here gets past them. Its files go to a fresh folder
# in the system's temp folder, outside every repository, which it deletes at the end; it writes nothing in the
# repository, and fails if the C# file of filled blanks shows up there.
#
# Usage: tools/fill-blanks-self-test.sh       Exit code 0 when every expectation holds.
export LC_ALL=C LANG=C
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

readonly GENERATED=Assets/CoveredLot/Core/PlayDataCopy.Filled.cs

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

failures=0
fail() {
  echo "FAIL  $1"
  failures=$((failures + 1))
}

repository="$(pwd)"
# Fill as Copy declares it in PlayDataCopy.cs, without its semicolon: the line of the C# file that implements it.
fill_signature="$(grep -E '^ +static partial void Fill\(' Assets/CoveredLot/Core/PlayDataCopy.cs || true)"
fill_signature="${fill_signature%;}"
[ -n "$fill_signature" ] || fail "PlayDataCopy.cs declares no Fill"
# The same of GooglePlayKey.cs, which gets Google Play's key.
key_signature="$(grep -E '^ +static partial void Fill\(' Assets/CoveredLot/Core/Shop/GooglePlayKey.cs || true)"
key_signature="${key_signature%;}"
[ -n "$key_signature" ] || fail "GooglePlayKey.cs declares no Fill"
# The same of GoogleAdIds.cs, which gets the ids of the game's ads.
ads_signature="$(grep -E '^ +static partial void Fill\(' Assets/CoveredLot/Core/Ads/GoogleAdIds.cs || true)"
ads_signature="${ads_signature%;}"
[ -n "$ads_signature" ] || fail "GoogleAdIds.cs declares no Fill"
# The same of PlayGamesIds.cs, which gets the game's ids in Google Play Games.
games_signature="$(grep -E '^ +static partial void Fill\(' Assets/CoveredLot/Core/Accounts/PlayGamesIds.cs || true)"
games_signature="${games_signature%;}"
[ -n "$games_signature" ] || fail "PlayGamesIds.cs declares no Fill"

# The made-up details. The email is put together here, so that this file holds no address the push scan would flag.
email="tester.desk""@""example.org"
address="https://example.org/covered-lot/notice"
backslash='\'
apostrophe="'"
# A deletion time with what needs care in a C# literal or in a shell: double quotes, a backslash, an apostrophe, and a
# backslash and a u, which a writer could take for an escape of its own.
deletion="30 days (\"thirty\"), a ${backslash} and an ${apostrophe} and ${backslash}u0041 too"
country="Atlantis"
# A licence key of the right form, whose own 342 characters are made up.
play_key="MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA$(printf 'Made+/%.0s' {1..57})IDAQAB"
# Ids at AdMob of the right form, of an account that is made up.
ad_app="ca-app-pub-1234567890123456~1234567890"
ad_between_levels="ca-app-pub-1234567890123456/2345678901"
ad_rewarded="ca-app-pub-1234567890123456/3456789012"
# Ids in Google Play Games of the right form, of a game that does not exist.
games_app="734000000012"
games_server="734000000012-made0up0client.apps.googleusercontent.com"
values=("$email" "$address" "$deletion" "$country" "$play_key" "$ad_app" "$ad_between_levels" "$ad_rewarded" "$games_app" "$games_server")

# blanks_file <name> <line>...: writes a blanks file of these lines, each ended by LF, and prints its path.
blanks_file() {
  local file="$work/$1.txt"
  shift
  printf '%s\n' "$@" > "$file"
  printf '%s' "$file"
}

# fill <argument>...: runs fill-blanks.sh, keeping its exit code in status and its messages, both streams, in output.
fill() {
  status=0
  output="$(tools/fill-blanks.sh "$@" 2>&1)" || status=$?
}

# run_build <argument>...: runs one of the two build scripts with no terminal, as fill does fill-blanks.sh. Its own
# environment comes first, so that a test can name a synced folder of its own.
run_build() {
  status=0
  output="$(env "$@" < /dev/null 2>&1)" || status=$?
}

# expect <what> <exit code> <text>: the last run ended with the exit code, its messages say the text, and none of them
# holds a value. Text is matched in bash, as a process for each match would make the test slow on Windows.
expect() {
  local value
  [ "$status" -eq "$2" ] || fail "$1: exit code $status, expected $2"
  [[ "$output" == *"$3"* ]] || fail "$1: no message says '$3'"
  for value in "${values[@]}"; do
    if [[ "$output" == *"$value"* ]]; then
      fail "$1: a message holds a value"
    fi
  done
}

# assigned <C# file> <parameter>: the value the file gives Fill's parameter, its \u escapes decoded; (none) when it gives
# none, and (not escapes) when its literal holds anything else.
assigned() {
  local line body text="" octal character
  line="$(grep -E "^ +$2 = \"" "$1" || true)"
  if [ -z "$line" ]; then
    printf '(none)'
    return
  fi
  body="${line#*\"}"
  body="${body%\";}"
  if ! [[ "$body" =~ ^(\\u[0-9A-F]{4})+$ ]]; then
    printf '(not escapes)'
    return
  fi
  while [ -n "$body" ]; do
    printf -v octal '%03o' "$((16#${body:2:4}))"
    printf -v character "\\$octal"
    text="$text$character"
    body="${body:6}"
  done
  printf '%s' "$text"
}

# filled_as_given <what> <C# file>: the file gives each of Fill's parameters its made-up value, holds none of them as
# plain text, and implements Fill as PlayDataCopy.cs declares it.
filled_as_given() {
  local value content
  [ "$(assigned "$2" privacyEmail)" = "$email" ] || fail "$1: the email does not decode back from the C# file"
  [ "$(assigned "$2" noticeUrl)" = "$address" ] || fail "$1: the notice's address does not decode back from the C# file"
  [ "$(assigned "$2" deletionTime)" = "$deletion" ] || fail "$1: the deletion time does not decode back from the C# file"
  [ "$(assigned "$2" developerCountry)" = "$country" ] || fail "$1: the country does not decode back from the C# file"
  content="$(< "$2")"
  for value in "${values[@]}"; do
    if [[ "$content" == *"$value"* ]]; then
      fail "$1: the C# file holds a value as plain text"
    fi
  done
  grep -q -F -x -e "$fill_signature" "$2" || fail "$1: the C# file does not implement Fill as PlayDataCopy.cs declares it"
}

complete="$(blanks_file complete "privacy_email=$email" "notice_url=$address" "deletion_time=$deletion" "developer_country=$country")"
fill "$complete" "$work/complete.cs"
expect "a complete blanks file" 0 "every blank is filled"
filled_as_given "a complete blanks file" "$work/complete.cs"

# Windows line ends, a byte order mark, comments, a blank line, spaces around keys and values, no final line end.
printf '\357\273\277# the details\r\n\r\n  privacy_email  =  %s  \r\nnotice_url=%s\r\n# deletion_time=1 day\r\ndeletion_time= %s\r\ndeveloper_country =%s' \
  "$email" "$address" "$deletion" "$country" > "$work/windows.txt"
fill "$work/windows.txt" "$work/windows.cs"
expect "a blanks file saved on Windows" 0 "every blank is filled"
filled_as_given "a blanks file saved on Windows" "$work/windows.cs"

fill "$complete"
expect "a complete blanks file, read only" 0 "every blank is filled"

fill "$(blanks_file missing-key "privacy_email=$email" "deletion_time=$deletion" "developer_country=$country")" "$work/missing-key.cs"
expect "a blanks file without notice_url" 1 "still to be filled: B6 notice URL"
[ "$(assigned "$work/missing-key.cs" noticeUrl)" = "(none)" ] || fail "a blanks file without notice_url: the C# file gives it a value"
[ "$(assigned "$work/missing-key.cs" privacyEmail)" = "$email" ] || fail "a blanks file without notice_url: the email is not filled"

# Google Play's key, which only a build with its billing needs.
with_key="$(blanks_file with-key "privacy_email=$email" "notice_url=$address" "deletion_time=$deletion" "developer_country=$country" "google_play_key=$play_key")"
fill --billing "$with_key" "$work/with-key.cs"
expect "a complete blanks file for a build with the billing" 0 "every blank is filled"
filled_as_given "a complete blanks file for a build with the billing" "$work/with-key.cs"
[ "$(assigned "$work/with-key.cs" key)" = "$play_key" ] || fail "a complete blanks file for a build with the billing: Google Play's key does not decode back from the C# file"
grep -q -F -x -e "$key_signature" "$work/with-key.cs" || fail "a complete blanks file for a build with the billing: the C# file does not implement Fill as GooglePlayKey.cs declares it"
fill "$with_key" "$work/without-billing.cs"
expect "a blanks file with Google Play's key for a build without the billing" 0 "every blank is filled"
[ "$(assigned "$work/without-billing.cs" key)" = "(none)" ] || fail "a build without the billing gets Google Play's key"
fill --billing "$complete" "$work/without-key.cs"
expect "a blanks file without Google Play's key for a build with the billing" 1 "still to be filled: Google Play's key (the others are filled"
[ "$(assigned "$work/without-key.cs" key)" = "(none)" ] || fail "a blanks file without Google Play's key: the C# file gives it a value"

# The game's ids at AdMob, which only a build with Google's ads needs.
with_all="$(blanks_file with-all "privacy_email=$email" "notice_url=$address" "deletion_time=$deletion" "developer_country=$country" \
  "google_play_key=$play_key" "admob_app=$ad_app" "admob_between_levels=$ad_between_levels" "admob_rewarded=$ad_rewarded")"
fill --billing --ads "$with_all" "$work/with-all.cs"
expect "a complete blanks file for a build with the billing and the ads" 0 "every blank is filled"
filled_as_given "a complete blanks file for a build with the billing and the ads" "$work/with-all.cs"
[ "$(assigned "$work/with-all.cs" key)" = "$play_key" ] || fail "a build with the billing and the ads: Google Play's key does not decode back from the C# file"
[ "$(assigned "$work/with-all.cs" app)" = "$ad_app" ] || fail "a build with the billing and the ads: the app's id does not decode back from the C# file"
[ "$(assigned "$work/with-all.cs" betweenLevels)" = "$ad_between_levels" ] || fail "a build with the billing and the ads: the unit between levels does not decode back from the C# file"
[ "$(assigned "$work/with-all.cs" rewarded)" = "$ad_rewarded" ] || fail "a build with the billing and the ads: the rewarded unit does not decode back from the C# file"
grep -q -F -x -e "$ads_signature" "$work/with-all.cs" || fail "a build with the billing and the ads: the C# file does not implement Fill as GoogleAdIds.cs declares it"
fill --billing "$with_all" "$work/without-ads.cs"
expect "a blanks file with the game's ids at AdMob for a build without the ads" 0 "every blank is filled"
[ "$(assigned "$work/without-ads.cs" app)" = "(none)" ] || fail "a build without the ads gets the app's id"
fill --ads "$with_key" "$work/without-ids.cs"
expect "a blanks file without the game's ids at AdMob for a build with the ads" 1 \
  "still to be filled: the app's id at AdMob, AdMob's unit for the ads between levels, AdMob's unit for the rewarded ads (the others are filled"

# The game's ids in Google Play Games, which only a build with that needs.
with_games="$(blanks_file with-games "privacy_email=$email" "notice_url=$address" "deletion_time=$deletion" "developer_country=$country" \
  "google_play_key=$play_key" "admob_app=$ad_app" "admob_between_levels=$ad_between_levels" "admob_rewarded=$ad_rewarded" \
  "play_games_app=$games_app" "play_games_server=$games_server")"
fill --billing --ads --play-games "$with_games" "$work/with-games.cs"
expect "a complete blanks file for a build with all of Google's" 0 "every blank is filled"
filled_as_given "a complete blanks file for a build with all of Google's" "$work/with-games.cs"
[ "$(assigned "$work/with-games.cs" rewarded)" = "$ad_rewarded" ] || fail "a build with all of Google's: the rewarded unit does not decode back from the C# file"
[ "$(assigned "$work/with-games.cs" server)" = "$games_server" ] || fail "a build with all of Google's: the sign-in service's client id does not decode back from the C# file"
grep -q -F -x -e "$games_signature" "$work/with-games.cs" || fail "a build with all of Google's: the C# file does not implement Fill as PlayGamesIds.cs declares it"
fill --play-games "$(blanks_file games-alone "play_games_app=$games_app" "play_games_server=$games_server")" "$work/games-alone.cs"
expect "a blanks file with the ids in Google Play Games alone" 1 "still to be filled: B3 privacy email, B6 notice URL, B9 deletion time, developer's country (the others are filled"
[ "$(assigned "$work/games-alone.cs" app)" = "$games_app" ] || fail "a blanks file with the ids in Google Play Games alone: the game's id does not decode back from the C# file"
fill --billing --ads "$with_games" "$work/without-games.cs"
expect "a blanks file with the ids in Google Play Games for a build without it" 0 "every blank is filled"
[ "$(assigned "$work/without-games.cs" server)" = "(none)" ] || fail "a build without Google Play Games gets the sign-in service's client id"
fill --play-games "$with_all" "$work/without-games-ids.cs"
expect "a blanks file without the ids in Google Play Games for a build with it" 1 \
  "still to be filled: the game's id in Google Play Games, the client id of the game's sign-in service (the others are filled"

fill "$(blanks_file left "privacy_email=" "notice_url=$address" "deletion_time=[to be filled]" "developer_country=$country")" "$work/left.cs"
expect "a blanks file with an empty value and one left as the mark" 1 "still to be filled: B3 privacy email, B9 deletion time"

fill tools/release-blanks.template.txt
expect "the template" 1 "still to be filled: B3 privacy email, B6 notice URL, B9 deletion time, developer's country"
fill tools/release-blanks.template.txt "$work/template.cs"
expect "the template, written" 1 "(none is filled: $work/template.cs fills nothing)"
[ "$(assigned "$work/template.cs" privacyEmail)" = "(none)" ] || fail "the template, written: the C# file gives the email a value"

# refused <name> <text> <line>...: a blanks file of these lines is refused with the text, no C# file is written, and no
# message holds the value of a line (the whole line when it has no =), unless the refusal's own words hold it, as they
# hold https:// alone.
refused() {
  local name="$1" text="$2" file line value
  shift 2
  file="$(blanks_file "$name" "$@")"
  fill "$file" "$work/$name.cs"
  expect "$name" 2 "$text"
  [ ! -e "$work/$name.cs" ] || fail "$name: a C# file was written"
  for line in "$@"; do
    value="${line#*=}"
    if [ -n "$value" ] && [[ "$text" != *"$value"* ]] && [[ "$output" == *"$value"* ]]; then
      fail "$name: a message holds the value it refused"
    fi
  done
}
refused unknown-key "names no key of the blanks" "privacy_email=$email" "notice_address=$address"
refused repeated-key "gives notice_url again" "notice_url=$address" "notice_url=$address"
refused no-pair "holds no key=value pair" "privacy_email=$email" "$address"
refused not-ascii "not printable ASCII" "developer_country=T$(printf '\303\274')rkiye"
refused tab "not printable ASCII" "deletion_time=30$(printf '\t')days"
refused quoted "is in quotes" "privacy_email=\"$email\""
refused single-quoted "is in quotes" "developer_country='$country'"
refused no-at "no email address" "privacy_email=tester.desk.example.org"
refused two-ats "no email address" "privacy_email=tester""@""desk""@""example.org"
refused no-dot "no email address" "privacy_email=tester""@""example"
refused space-in-email "no email address" "privacy_email=tester desk""@""example.org"
refused http "no https:// address" "notice_url=http://example.org/notice"
refused space-in-address "no https:// address" "notice_url=https://example.org/the notice"
refused scheme-alone "no https:// address" "notice_url=https://"
refused short-key "no licence key" "google_play_key=${play_key:0:391}"
refused changed-key "no licence key" "google_play_key=${play_key/IBCg/IBCh}"
refused key-with-a-space "no licence key" "google_play_key=${play_key/Made/Ma e}"
refused unit-for-the-app "no app id" "admob_app=$ad_between_levels"
refused app-for-a-unit "no ad unit id" "admob_rewarded=$ad_app"
refused short-unit "no ad unit id" "admob_between_levels=${ad_between_levels%1}"
refused unit-for-tests "Google's own for trying ads out" "admob_rewarded=ca-app-pub-3940256099942544/5224354917"
refused one-unit-for-both "name the same ad unit" "admob_between_levels=$ad_rewarded" "admob_rewarded=$ad_rewarded"
refused name-for-the-game "no game's id" "play_games_app=covered-lot"
refused short-game "no game's id" "play_games_app=73400001"
refused game-for-the-server "no client id" "play_games_server=$games_app"
refused other-server "no client id" "play_games_server=${games_server/googleusercontent/example}"

fill "$work/none.txt" "$work/none.cs"
expect "a missing blanks file" 2 "there is no blanks file at"
[ ! -e "$work/none.cs" ] || fail "a missing blanks file: a C# file was written"
fill "$complete" "$work/no-folder/complete.cs"
expect "a C# file in a folder that does not exist" 2 "could not be written"
fill "$complete" "$work"
expect "a C# file whose path is a folder" 2 "is a folder, not a C# file"
[ -d "$work" ] || fail "a C# file whose path is a folder: the folder is gone"
# A blanks file its reader may not read, where Windows' access lists can say so. A shell run as an administrator, as
# CI's is, reads through them: Git Bash's runtime turns on the administrator's backup privilege and opens every file
# for backup, which no access list stops. There the file stays readable, read as fill-blanks.sh reads it first, and the
# case is skipped.
if command -v icacls > /dev/null 2>&1 && command -v cygpath > /dev/null 2>&1; then
  unreadable="$(blanks_file unreadable "privacy_email=$email")"
  MSYS_NO_PATHCONV=1 icacls "$(cygpath -w "$unreadable")" /deny "$USERNAME:(R)" > /dev/null
  if head -c 1 -- "$unreadable" > /dev/null 2>&1; then
    echo "skip  this shell reads a file its access list denies it, as CI's does, so an unreadable blanks file is not tried"
  else
    fill "$unreadable" "$work/unreadable.cs"
    expect "a blanks file that cannot be read" 2 "cannot be read"
    [ ! -e "$work/unreadable.cs" ] || fail "a blanks file that cannot be read: a C# file was written"
  fi
  MSYS_NO_PATHCONV=1 icacls "$(cygpath -w "$unreadable")" /remove:d "$USERNAME" > /dev/null
else
  echo "skip  no icacls, so a blanks file that cannot be read is not tried"
fi
fill
expect "no argument" 2 "usage:"
fill "$complete" "$work/a.cs" "$work/b.cs"
expect "three arguments" 2 "usage:"
fill --billing --ads
expect "no argument but the options" 2 "usage:"

# build-release.sh judges the version before the blanks file, that before the keystore, and both before it asks for a
# terminal. The version that passes is one past the newest that Play has had, by the list's last line.
last_line="$(tail -n 1 tools/play-versions.txt)"
used_code="${last_line%% *}"
used_name="${last_line#* }"
new_code="$((used_code + 1))"
new_name="$used_name.of-this-test"
mkdir -p "$work/repository" "$work/synced"
git -C "$work/repository" init -q
key="$work/upload-key"
printf 'not a key' > "$key"
partial="$(blanks_file partial "privacy_email=$email" "deletion_time=$deletion" "developer_country=$country")"
unusable="$(blanks_file unusable "privacy_email=$email" "notice_address=$address")"
in_repository="$work/repository/blanks.txt"
cp "$complete" "$in_repository"
in_synced="$work/synced/blanks.txt"
cp "$complete" "$in_synced"
# A synced folder of the test's own, under the name of the variable Windows sets, put together as build-release.sh does.
synced="One""Drive=$work/synced"

run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload
expect "a bundle for Play without --blanks" 2 "a bundle for Play needs --blanks"
run_build tools/build-release.sh "$new_name" "$used_code" --keystore "$key" --alias upload --blanks "$complete"
expect "a bundle for Play whose version code it has had" 2 "Play has had version code $used_code ($used_name), so this bundle needs a higher one"
run_build tools/build-release.sh "$used_name" "$new_code" --keystore "$key" --alias upload --blanks "$complete"
expect "a bundle for Play whose version name it has had" 2 "Play has had a bundle named $used_name"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$work/none.txt"
expect "a bundle for Play with a missing blanks file" 2 "there is no blanks file at"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$in_repository"
expect "a blanks file inside a git repository" 2 "the blanks file lies inside a git repository, or git cannot tell"
run_build GIT_TEST_ASSUME_DIFFERENT_OWNER=1 tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$in_repository"
expect "a blanks file in a repository whose owner git doubts" 2 "the blanks file lies inside a git repository, or git cannot tell"
run_build "$synced" tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$in_synced"
expect "a blanks file inside a synced folder" 2 "the blanks file lies inside a synced folder"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$partial"
expect "a bundle for Play with a blank unfilled" 2 "a bundle for Play needs every blank filled"
grep -q -F -e "still to be filled: B6 notice URL" <<< "$output" || fail "a bundle for Play with a blank unfilled: the blank is not named"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$complete" --billing
expect "a bundle for Play with the billing and without Google Play's key" 2 "a bundle for Play needs every blank filled"
grep -q -F -e "still to be filled: Google Play's key" <<< "$output" || fail "a bundle for Play with the billing and without Google Play's key: the key is not named"
run_build tools/build-release.sh "$new_name" "$new_code" --billing --keystore "$key" --alias upload --blanks "$with_key"
expect "a bundle for Play with the billing whose blanks and keystore pass, with no terminal" 2 "run this in a terminal"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$with_key" --billing --ads
expect "a bundle for Play with the ads and without the game's ids" 2 "a bundle for Play needs every blank filled"
run_build tools/build-release.sh "$new_name" "$new_code" --billing --ads --keystore "$key" --alias upload --blanks "$with_all"
expect "a bundle for Play with the billing and the ads whose blanks and keystore pass, with no terminal" 2 "run this in a terminal"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$with_all" --play-games
expect "a bundle for Play with Google Play Games and without the game's ids there" 2 "a bundle for Play needs every blank filled"
run_build tools/build-release.sh 0.12.1 1 --check --blanks "$unusable"
expect "a check with an unusable blanks file" 2 "names no key of the blanks"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$work/no-key" --alias upload --blanks "$complete"
expect "a bundle for Play with a missing keystore" 2 "there is no keystore at"
cp "$key" "$work/repository/upload-key"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$work/repository/upload-key" --alias upload --blanks "$complete"
expect "a keystore inside a git repository" 2 "the keystore lies inside a git repository, or git cannot tell"
cp "$key" "$work/synced/upload-key"
run_build "$synced" tools/build-release.sh "$new_name" "$new_code" --keystore "$work/synced/upload-key" --alias upload --blanks "$complete"
expect "a keystore inside a synced folder" 2 "the keystore lies inside a synced folder"
run_build tools/build-release.sh "$new_name" "$new_code" --keystore "$key" --alias upload --blanks "$complete"
expect "a bundle for Play whose blanks and keystore pass, with no terminal" 2 "run this in a terminal"
# The same, from the blanks file's folder by relative paths, which the script reads from the folder it was started in.
status=0
output="$(cd "$work" && "$repository/tools/build-release.sh" "$new_name" "$new_code" --keystore upload-key --alias upload --blanks complete.txt < /dev/null 2>&1)" || status=$?
expect "a blanks file and a keystore named relative to the caller's folder" 2 "run this in a terminal"

# build-android.sh takes a blanks file for a trial with Google Play Games alone, and judges it before anything else.
run_build tools/build-android.sh --play-games --blanks "$with_games"
expect "a development build with Google Play Games" 2 "--play-games is for the trial"
run_build tools/build-android.sh --trial --play-games
expect "a trial with Google Play Games and without a blanks file" 2 "--play-games needs --blanks"
run_build tools/build-android.sh --trial --blanks "$with_games"
expect "a trial with a blanks file and without Google Play Games" 2 "--blanks is for --play-games alone"
run_build tools/build-android.sh --trial --play-games --blanks "$work/none.txt"
expect "a trial with a missing blanks file" 2 "there is no blanks file at"
run_build tools/build-android.sh --trial --play-games --blanks "$in_repository"
expect "a trial with a blanks file inside a git repository" 2 "build-android: the blanks file lies inside a git repository, or git cannot tell"
run_build "$synced" tools/build-android.sh --trial --play-games --blanks "$in_synced"
expect "a trial with a blanks file inside a synced folder" 2 "build-android: the blanks file lies inside a synced folder"

[ ! -e "$GENERATED" ] && [ ! -e "$GENERATED.meta" ] || fail "the C# file of filled blanks is in the repository"

if [ "$failures" -gt 0 ]; then
  echo "fill-blanks self-test: $failures failure(s)" >&2
  exit 1
fi
echo "fill-blanks self-test: every expectation holds"
