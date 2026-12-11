#!/usr/bin/env bash
# Plays the game bot (Q160) on the one phone adb reaches and gives the run's verdict (the game bot's terms, Q1): it starts
# the installed development build with the bot run and its settings, waits until the app has quit, copies the run's
# folder off the phone into artifacts/local/bot-phone, takes the bot's own verdict from its report, judges the play data
# of the legs that sent with tools/validate-records.sh, and exits with the worse of the two. It installs, deletes and
# changes nothing on the phone: `am start -S` stops the game first, as the README's other runs do, and the bot plays in a
# folder of its own, bot/run-NNN under Application.persistentDataPath, never the install's save or play data, and gives
# the phone its touch back and quits when the run ends, fails or throws. On a phone that path is the app's external files
# folder, which adb's shell reads as it is, without run-as. The phone must be unlocked, with the game's development build
# installed (tools/build-android.sh); the run keeps the screen on. A run still going when the wait ends is left to go on:
# `adb shell am force-stop com.saturnwave.deduce.dev` stops it.
#
# Usage: tools/bot-phone-run.sh <adb> <engine-dir> <settings> [<hours>]
#   <adb>: the Android SDK's adb; <engine-dir>: the engine repository, for validate-records.sh;
#   <settings>: the bot run's settings line, as "seed=1,bot=planner3,legs=long-run,from=1";
#   <hours>: how long to wait for the app to quit, 3 by default.
# Exit codes: 0 the bot passed and so did the play data; 1 a check failed, or the app ended before the bot wrote its
# report; 2 bad arguments, no phone or more than one, run-as refused, no run folder made (the log says why), a run still
# going after the wait, a folder that could not be copied, or what validate-records.sh exits 2 for.
export LC_ALL=C LANG=C
set -euo pipefail

readonly PACKAGE=com.saturnwave.deduce.dev
# The game's own activity (Q176), which the custom main manifest makes the launcher.
readonly ACTIVITY=com.saturnwave.deduce.CoveredLotActivity
# The bot's runs folder on the phone: Application.persistentDataPath, the app's external files folder, and bot in it
# (BotRunHost.RunsFolderName).
readonly RUNS=/sdcard/Android/data/$PACKAGE/files/bot
readonly REPORT=bot-report.txt
readonly COPIES=artifacts/local/bot-phone
readonly POLL_SECONDS=15

usage() {
  echo "usage: tools/bot-phone-run.sh <adb> <engine-dir> <settings> [<hours>]" >&2
  exit 2
}
refuse() {
  echo "bot-phone-run: $1" >&2
  exit 2
}

[ "$#" -eq 3 ] || [ "$#" -eq 4 ] || usage
adb="$1"
engine="$2"
settings="$3"
hours="${4:-3}"
[[ "$hours" =~ ^[1-9][0-9]*$ ]] || usage
# The line goes through the phone's shell, so it keeps to the characters a settings line has.
[[ "$settings" =~ ^[a-z0-9=,+-]+$ ]] || refuse "a settings line holds only lower-case letters, digits, '=', ',', '+' and '-'"

cd "$(dirname "${BASH_SOURCE[0]}")/.."

# phone <adb arguments>: adb with Git Bash's path conversion off for the call, as every path adb is given here is the
# phone's, as /sdcard is, not this machine's; the conversion stays on for the rest of the script.
phone() {
  MSYS_NO_PATHCONV=1 "$adb" "$@"
}

# run_folders: the bot's run folders on the phone, one per line in order; none before the first run.
run_folders() {
  phone shell ls "$RUNS" 2> /dev/null | tr -d '\r' | grep -E '^run-[0-9]{3}$' | sort || true
}

# is_running: whether the game's process is alive.
is_running() {
  [ -n "$(phone shell pidof "$PACKAGE" 2> /dev/null | tr -d '\r')" ]
}

# 1. One phone, with a development build: run-as reaches only a debuggable build, and only a development build plays
# the bot.
state="$(phone get-state 2>&1 | tr -d '\r')" || refuse "adb reaches no phone, or more than one: $state"
[ "$state" = device ] || refuse "the phone is $state, not ready"
phone shell run-as "$PACKAGE" true > /dev/null 2>&1 || refuse "run-as cannot reach $PACKAGE: is the development build installed?"

# 2. The run, started like the README's other runs, and waited for.
before="$(run_folders)"
phone shell am start -S -W -n "$PACKAGE/$ACTIVITY" -e covered-lot-run bot -e covered-lot-bot "$settings" > /dev/null
deadline=$((SECONDS + hours * 3600))
while sleep "$POLL_SECONDS" && is_running; do
  [ "$SECONDS" -lt "$deadline" ] || refuse "the game was still running after $hours hour(s): the run goes on, on the phone"
done

# 3. The run's folder, copied off the phone.
run="$(comm -13 <(printf '%s\n' "$before") <(run_folders) | tail -n 1)"
[ -n "$run" ] || refuse "the bot made no run folder: its settings may be no bot run's (adb logcat -d -s Unity says why)"
rm -rf "${COPIES:?}/$run"
mkdir -p "$COPIES"
# tar reads the archive from stdin, as GNU tar would take a "D:" file name for a remote host.
if ! phone exec-out tar -c -C "$RUNS" "$run" | (cd "$COPIES" && tar -x -f -); then
  refuse "$run could not be copied off the phone"
fi
echo "bot-phone-run: $run is copied to $COPIES/$run"

# 4. The bot's verdict, from its report.
report="$COPIES/$run/$REPORT"
bot_status=1
if [ ! -f "$report" ]; then
  echo "bot-phone-run: $run has no report: the app ended before the bot did (adb logcat -d -s Unity says why)" >&2
else
  cat "$report"
  if grep -q '^result: PASSED' "$report"; then
    bot_status=0
  fi
fi

# 5. The play data's verdict, for the legs that sent.
data_status=0
if find "$COPIES/$run" -name greybox-outbox.json -o -type d -name play-data | grep -q .; then
  tools/validate-records.sh "$engine" "$COPIES/$run" || data_status=$?
else
  echo "bot-phone-run: no leg of $run sent play data, so there is none to judge"
fi

status=$((bot_status > data_status ? bot_status : data_status))
echo "bot-phone-run: the bot $bot_status, the play data $data_status: exit $status"
exit "$status"
