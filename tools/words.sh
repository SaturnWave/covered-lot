#!/usr/bin/env bash
# Makes a workbook for the translator into each of the game's languages, and takes a filled one into the game (P15 item 8,
# docs/localisation.md). dotnet/CoveredLot.Words knows the texts, and tools/words holds what goes with them: a note on each
# text, the guide and the glossary, and the names of the pictures, which the game's captures give (README, "The languages").
#
# make writes covered-lot-<tag>.xlsx for each language, or for the tags given. The captures folder holds the folders of the
# capture runs (captures, meta-captures, ticket-captures, league-captures, duel-captures and shop-captures). With --store the
# workbooks also have the texts of the game's page in the store, from the folder's name.txt, short.txt, full.txt and news.txt.
# take reads a workbook, holds its texts to the game's, and writes Assets/CoveredLot/Resources/Words/<tag>.json. It takes
# nothing while a text is missing, has other places or lines than its English, was made from English the game no longer says,
# or has a word the game keeps out; and it names the lines that are longer than their room, which the screens then have to
# show. Unity gives a new table its .meta file at the next start of the editor.
#
# It needs Python 3 with openpyxl, and Pillow to make a workbook.
#
# Usage: tools/words.sh make [--store <folder>] <captures-folder> <workbooks-folder> [<language-tag>...]
#        tools/words.sh take <workbook.xlsx>
# Exit codes: 0 done; 1 when a step failed or the translation is refused; 2 on wrong arguments.
export LC_ALL=C LANG=C
set -euo pipefail

readonly SCRIPT_NAME=words
readonly WORK=artifacts/local/words
readonly TOOL=dotnet/CoveredLot.Words/bin/Release/net10.0/CoveredLot.Words.dll
readonly TABLES=Assets/CoveredLot/Resources/Words

usage() {
  echo "usage: tools/words.sh make [--store <folder>] <captures-folder> <workbooks-folder> [<language-tag>...] | take <workbook.xlsx>" >&2
  exit 2
}
refuse() {
  echo "$SCRIPT_NAME: $1" >&2
  exit 1
}
# python_3 <arguments...>: Python 3, by Windows' launcher where there is one.
python_3() {
  if command -v py > /dev/null; then py -3 "$@"; else python3 "$@"; fi
}

[ "$#" -ge 1 ] || usage
mode="$1"
shift
store=()
if [ "$mode" = make ] && [ "${1:-}" = --store ]; then
  [ "$#" -ge 2 ] || usage
  store=(--store "$(realpath "$2")") || refuse "there is no $2"
  shift 2
fi
case "$mode" in
  make) [ "$#" -ge 2 ] || usage ;;
  take) [ "$#" -eq 1 ] || usage ;;
  *) usage ;;
esac
# The paths are read from where the script was started, before it goes to the repository's root.
source_path="$(realpath "$1")" || refuse "there is no $1"
if [ "$mode" = make ]; then
  mkdir -p "$2"
  workbooks="$(realpath "$2")"
  tags=("${@:3}")
fi

cd "$(dirname "${BASH_SOURCE[0]}")/.."
mkdir -p "$WORK"
if ! (cd dotnet && dotnet build CoveredLot.Words -c Release -nologo) > "$WORK/build.log" 2>&1; then
  tail -n 40 "$WORK/build.log" >&2
  refuse "dotnet/CoveredLot.Words did not build"
fi

if [ "$mode" = make ]; then
  dotnet "$TOOL" list tools/words/notes.txt > "$WORK/texts.json" || refuse "the notes do not fit the texts"
  python_3 tools/words/workbook.py ${store[@]+"${store[@]}"} "$WORK/texts.json" "$source_path" "$workbooks" ${tags[@]+"${tags[@]}"}
else
  python_3 tools/words/read_workbook.py "$source_path" > "$WORK/translation.json" || refuse "the workbook does not read"
  dotnet "$TOOL" take "$WORK/translation.json" "$TABLES" || refuse "the translation is not taken"
fi
