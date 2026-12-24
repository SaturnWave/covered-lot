"""
Prints the texts of a translator's workbook as JSON: the language's tag, and the key, the English and the translation of each
row. tools/words.sh runs it, and hands what it prints to dotnet/CoveredLot.Words, which holds it to the game's texts.

    read_workbook.py <workbook.xlsx>

It needs the package openpyxl.
"""
import json
import sys

from openpyxl import load_workbook

sys.dont_write_bytecode = True  # The module beside this one leaves no folder of its own in the repository.

import sheets


def as_the_game_has_it(value):
    """
    The cell's text with line feeds alone at its breaks and no spaces round its lines. The narrow space that French types set
    before a mark becomes the wider one, which cannot break either and is in every font.
    """
    text = "" if value is None else str(value)
    text = text.replace("_x000D_", "").replace("\r\n", "\n").replace("\r", "\n").replace("\u202f", "\u00a0")
    return "\n".join(line.strip(" \t") for line in text.strip().split("\n"))


def translation_in(path):
    book = load_workbook(path, read_only=True)
    if sheets.TEXTS not in book.sheetnames:
        sys.exit(f"read_workbook.py: the workbook has no page {sheets.TEXTS}")
    rows = book[sheets.TEXTS].iter_rows(values_only=True)
    headings = [str(heading) if heading else "" for heading in next(rows)]
    written = [column for column, heading in enumerate(headings) if sheets.tag_in(heading)]
    if len(written) != 1 or sheets.KEY not in headings or sheets.ENGLISH not in headings:
        sys.exit(f"read_workbook.py: the page {sheets.TEXTS} has other headings than the workbook had")
    key, english = headings.index(sheets.KEY), headings.index(sheets.ENGLISH)
    return {
        "language": sheets.tag_in(headings[written[0]]),
        "texts": [
            {"key": row[key], "english": row[english], "text": as_the_game_has_it(row[written[0]])}
            for row in rows if row[key]],
    }


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: read_workbook.py <workbook.xlsx>")
    sys.stdout.reconfigure(encoding="utf-8", newline="\n")
    json.dump(translation_in(sys.argv[1]), sys.stdout, ensure_ascii=False, indent=1)
