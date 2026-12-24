"""
Writes a workbook for the translator into each of the game's languages. tools/words.sh runs it, after it has asked
dotnet/CoveredLot.Words for the texts:

    workbook.py [--store <folder>] <texts.json> <captures-folder> <workbooks-folder> [<language-tag>...]

A workbook has four pages: "Read me" and "Glossary" from guide.txt, "Texts" with a row for each text and a yellow column to
fill in, and "Pictures" from the game's captures, which pictures.txt names. With --store it has a fifth, "Store", with what
the game's page in the store says, from the folder's name.txt, short.txt, full.txt and news.txt. The last column of "Texts"
and of "Store" looks at each text as it is written. read_workbook.py reads the page "Texts" of a filled one back. It needs
the packages openpyxl and Pillow.
"""
import io
import json
import re
import sys
from dataclasses import dataclass
from pathlib import Path

from openpyxl import Workbook
from openpyxl.drawing.image import Image as SheetImage
from openpyxl.formatting.rule import FormulaRule
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.properties import PageSetupProperties
from PIL import Image

sys.dont_write_bytecode = True  # The module beside this one leaves no folder of its own in the repository.

import sheets

HERE = Path(__file__).resolve().parent

INK = "201E1D"
QUIET = "6B6562"
RED = "C62A12"
YELLOW = "FFF6CC"
RULE = "D8D3CE"
PAPER = "F3F2F2"

BODY = Font(name="Arial", size=10, color=INK)
BOLD = Font(name="Arial", size=10, color=INK, bold=True)
SMALL = Font(name="Arial", size=9, color=QUIET)
HEADING = Font(name="Arial", size=13, color=INK, bold=True)
TITLE = Font(name="Arial", size=20, color=INK, bold=True)
LINK = Font(name="Arial", size=10, color=INK, underline="single")
HEAD_PRINT = Font(name="Arial", size=10, color="FFFFFF", bold=True)
HEAD_FILL = PatternFill("solid", fgColor=INK)
TO_FILL_IN = PatternFill("solid", fgColor=YELLOW)
UNDER_AN_EXAMPLE = PatternFill("solid", fgColor=PAPER)
THIN = Side(style="thin", color=RULE)
CELL = Border(left=THIN, right=THIN, top=THIN, bottom=THIN)
WRAPPED = Alignment(vertical="top", wrap_text=True)
CENTRED = Alignment(horizontal="center", vertical="top")
AS_TEXT = "@"  # What a translator writes stays text, "+1" too.

# A picture as the file holds it and as the page shows it, in pixels, the page's columns under it, and how many stand beside
# one another. The rows under it are given their height, as a program's own differs, and a caption would end under a picture.
KEPT_WIDTH, SHOWN_WIDTH = 540, 300
PICTURE_COLUMN = 44
PICTURES_ACROSS = 6
ROW_PIXELS, ROW_POINTS = 20, 15

# About how many letters of the body's print a line across the first page has.
LETTERS_ACROSS = 150

# How many characters the store takes: of a game's name, the line under it, its description and what an update brings. The
# description is translated by its paragraphs, each of which may grow by this much, so that the whole keeps within the store's.
MOST_IN_NAME, MOST_IN_SHORT, MOST_IN_FULL, MOST_IN_NEWS = 30, 80, 4000, 500
PARAGRAPH_GROWTH = 1.6

# A text that shows how a row is filled in, in a language that is not the translator's: its English, its longest line, and
# what French and Spanish say.
EXAMPLE = ("Level {0} of {1}", 19)
EXAMPLES = {"French": "Niveau {0} sur {1}", "Spanish": "Nivel {0} de {1}"}


@dataclass(frozen=True)
class Guide:
    """What guide.txt says to one language: headings and paragraphs, and the glossary's rows."""
    parts: list
    glossary: list


@dataclass(frozen=True)
class StoreText:
    """A text of the game's page in the store: what the workbook calls it, its English, what it is for, and how long it may be."""
    title: str
    english: str
    note: str
    longest: int


@dataclass(frozen=True)
class Picture:
    """A picture of a page of the game: what it shows, its JPEG, and how many pixels tall it stands on the workbook's page."""
    shows: str
    jpeg: bytes
    height: int


def lines_of(name):
    """The lines of a file beside this one, without its comments and empty lines."""
    text = (HERE / name).read_text(encoding="utf-8")
    return [line for line in text.splitlines() if line and not line.startswith("#")]


def guide_for(tag):
    parts, glossary = [], []
    for line in lines_of("guide.txt"):
        only = re.match(r"\[([^\]]+)\] (.*)$", line)
        if only and tag not in only.group(1).split():
            continue
        line = only.group(2) if only else line
        if line.startswith("= "):
            parts.append(("heading", line[2:]))
        elif " | " in line:
            glossary.append(tuple(line.split(" | ", 1)))
        else:
            parts.append(("paragraph", line))
    return Guide([part for part in parts if part != ("heading", "Glossary")], glossary)


def store_texts(folder):
    """What the store's page says, from its four files; the description in its paragraphs."""
    def said(name):
        return (folder / name).read_text(encoding="utf-8").strip()

    paragraphs = said("full.txt").split("\n\n")
    texts = [
        StoreText("Name", said("name.txt"), "The name in the store. Covered Lot stays as it is; what follows the colon says what "
                  "kind of game it is, in words that players look for.", MOST_IN_NAME),
        StoreText("Short description", said("short.txt"), "The line under the name, which most people read before anything else.", MOST_IN_SHORT)]
    texts += [
        StoreText(f"Description, {number} of {len(paragraphs)}", paragraph,
                  "A paragraph of the page about the game." + (" Its first line is a heading." if paragraph.split("\n")[0].isupper() else ""),
                  round(len(paragraph) * PARAGRAPH_GROWTH))
        for number, paragraph in enumerate(paragraphs, start=1)]
    texts.append(StoreText("What is new", said("news.txt"), "What players read beside the update.", MOST_IN_NEWS))
    long = [text.title for text in texts if len(text.english) > text.longest]
    if long or len(said("full.txt")) * PARAGRAPH_GROWTH > MOST_IN_FULL:
        sys.exit(f"workbook.py: longer than the store takes: {', '.join(long) or 'the description, once translated'}")
    return texts


def named_pictures():
    """What pictures.txt names for each page of the game: the file of each picture, and what it shows."""
    pages, page = {}, None
    for line in lines_of("pictures.txt"):
        heading = re.match(r"\[([^\]]+)\]$", line)
        if heading:
            page = pages.setdefault(heading.group(1), [])
        else:
            page.append(tuple(line.split(": ", 1)))
    return pages


def small(file, shows):
    """The picture, small enough that a workbook with all of them can be sent by mail."""
    picture = Image.open(file).convert("RGB")
    picture = picture.resize((KEPT_WIDTH, round(picture.height * KEPT_WIDTH / picture.width)), Image.LANCZOS)
    kept = io.BytesIO()
    picture.save(kept, "JPEG", quality=82, optimize=True)
    return Picture(shows, kept.getvalue(), round(picture.height * SHOWN_WIDTH / picture.width))


def fit_to_paper(sheet):
    """Printed, the page is as wide as the paper on its side, and as long as it needs."""
    sheet.page_setup.orientation = "landscape"
    sheet.page_setup.fitToWidth, sheet.page_setup.fitToHeight = 1, 0
    sheet.sheet_properties.pageSetUpPr = PageSetupProperties(fitToPage=True)


def head(sheet, row, titles, widths=None):
    """A dark row of headings."""
    for column, title in enumerate(titles, start=1):
        cell = sheet.cell(row, column, title)
        cell.font, cell.fill, cell.alignment, cell.border = HEAD_PRINT, HEAD_FILL, WRAPPED, CELL
    for letter, width in zip("ABCDEFGH", widths or []):
        sheet.column_dimensions[letter].width = width


def put(cell, value, font=BODY, alignment=WRAPPED, fill=None):
    cell.value, cell.font, cell.alignment, cell.border = value, font, alignment, CELL
    if fill:
        cell.fill = fill


def to_fill_in(cell):
    cell.fill, cell.font, cell.alignment, cell.border, cell.number_format = TO_FILL_IN, BODY, WRAPPED, CELL, AS_TEXT


def longest_line_in(cell, lines):
    """A formula for the characters of the cell's longest line. A text of several lines is cut at its line feeds, each made as wide as no text is."""
    if lines == 1:
        return f"LEN({cell})"
    starts = ",".join(str(1 + 500 * line) for line in range(lines))
    return f'SUMPRODUCT(MAX(LEN(TRIM(MID(SUBSTITUTE({cell},CHAR(10),REPT(" ",500)),{{{starts}}},500)))))'


def look_at(cell, key, english, length, longest):
    """A formula that says what is not right with what the cell holds, and nothing while it is empty or right. The length is a formula too."""
    lines = english.count("\n") + 1
    # As WordTableJson has it: the form for one may leave its count out.
    places = [place for place in sorted(set(re.findall(r"\{\d\}", english))) if not (key.endswith(".one") and place == "{0}")]
    faults = [f'IF(ISERROR(FIND("{place}",{cell})),"{place} is missing. ","")' for place in places]
    faults.append(f'IF({length}>{longest},"Longer than {longest}. ","")')
    wanted = "one line" if lines == 1 else f"{lines} lines"
    faults.append(f'IF(LEN({cell})-LEN(SUBSTITUTE({cell},CHAR(10),""))<>{lines - 1},"It needs {wanted}. ","")')
    return f'=IF({cell}="","",TRIM({"&".join(faults)}))'


def write_texts(sheet, language, rows_of_pictures):
    column = sheets.heading_of(language["name"], language["tag"])
    head(sheet, 1, [sheets.PAGE, sheets.KEY, sheets.ENGLISH, "What it is for", "Longest line", column, "Its longest line", "To look at"],
         [15, 25, 42, 58, 9, 46, 9, 28])
    for row, text in enumerate(language["texts"], start=2):
        put(sheet.cell(row, 1), text["page"], LINK)
        sheet.cell(row, 1).hyperlink = f"#'{sheets.PICTURES}'!A{rows_of_pictures[text['page']]}"
        sheet.cell(row, 1).font = LINK
        put(sheet.cell(row, 2), text["key"], SMALL)
        put(sheet.cell(row, 3), text["english"], BOLD)
        put(sheet.cell(row, 4), text["note"])
        put(sheet.cell(row, 5), text["longestLine"], BODY, CENTRED)
        to_fill_in(sheet.cell(row, 6))
        written = f"F{row}"
        length = longest_line_in(written, text["english"].count("\n") + 1)
        put(sheet.cell(row, 7), f'=IF({written}="","",{length})', SMALL, CENTRED)
        put(sheet.cell(row, 8), look_at(written, text["key"], text["english"], length, text["longestLine"]), Font(name="Arial", size=10, color=RED))
    last = len(language["texts"]) + 1
    sheet.conditional_formatting.add(f"F2:F{last}", FormulaRule(formula=['$H2<>""'], font=Font(color=RED)))
    sheet.freeze_panes = "D2"
    sheet.auto_filter.ref = f"A1:H{last}"
    return last


def write_store(sheet, language, texts):
    column = sheets.heading_of(language["name"], language["tag"])
    head(sheet, 1, ["Text", sheets.ENGLISH, "What it is for", "Longest", column, "Its length", "To look at"], [22, 70, 36, 9, 70, 9, 28])
    for row, text in enumerate(texts, start=2):
        put(sheet.cell(row, 1), text.title, BOLD)
        put(sheet.cell(row, 2), text.english)
        put(sheet.cell(row, 3), text.note)
        put(sheet.cell(row, 4), text.longest, BODY, CENTRED)
        to_fill_in(sheet.cell(row, 5))
        written = f"E{row}"
        length = f"LEN({written})"
        put(sheet.cell(row, 6), f'=IF({written}="","",{length})', SMALL, CENTRED)
        put(sheet.cell(row, 7), look_at(written, "", text.english, length, text.longest), Font(name="Arial", size=10, color=RED))
    sheet.freeze_panes = "B2"


def write_glossary(sheet, language, glossary):
    head(sheet, 1, ["Word", "What it means here", sheets.heading_of(language["name"], language["tag"])], [24, 84, 34])
    for row, (word, meaning) in enumerate(glossary, start=2):
        put(sheet.cell(row, 1), word, BOLD)
        put(sheet.cell(row, 2), meaning)
        to_fill_in(sheet.cell(row, 3))
    sheet.freeze_panes = "A2"


def write_pictures(sheet, pages):
    """Each page's pictures under its name, a few beside one another; returns the row each page begins in."""
    for column in range(1, PICTURES_ACROSS + 1):
        sheet.column_dimensions[get_column_letter(column)].width = PICTURE_COLUMN
    rows, row = {}, 1
    for page, pictures in pages.items():
        rows[page] = row
        sheet.cell(row, 1, page).font = HEADING
        row += 1
        for first in range(0, len(pictures), PICTURES_ACROSS):
            line = pictures[first:first + PICTURES_ACROSS]
            for column, picture in enumerate(line, start=1):
                caption = sheet.cell(row, column, picture.shows)
                caption.font, caption.alignment = BODY, WRAPPED
                image = SheetImage(io.BytesIO(picture.jpeg))
                image.width, image.height = SHOWN_WIDTH, picture.height
                sheet.add_image(image, f"{caption.column_letter}{row + 1}")
            taken = 1 + max(picture.height for picture in line) // ROW_PIXELS
            for under in range(row + 1, row + 1 + taken):
                sheet.row_dimensions[under].height = ROW_POINTS
            row += 2 + taken
        row += 1
    return rows


def write_read_me(sheet, language, guide, last_text):
    sheet.sheet_view.showGridLines = False
    for letter, width in zip("ABCDE", [34, 16, 40, 24, 24]):
        sheet.column_dimensions[letter].width = width
    sheet["A1"].value, sheet["A1"].font = f"Covered Lot: {language['name']}", TITLE
    row, texts = 3, f"{sheets.TEXTS}!F2:F{last_text}"
    for title, formula in [
            ("Texts written", f'=COUNTA({texts})&" of "&ROWS({texts})'),
            ("Texts to look at again", f'=COUNTIF({sheets.TEXTS}!H2:H{last_text},"?*")')]:
        sheet.cell(row, 1, title).font = BODY
        sheet.cell(row, 2, formula).font = BOLD
        sheet.cell(row, 2).alignment = Alignment(horizontal="left")
        row += 1
    for kind, text in guide.parts:
        row += 1
        if kind == "heading":
            row += 1
            sheet.cell(row, 1, text).font = HEADING
            continue
        sheet.merge_cells(start_row=row, start_column=1, end_row=row, end_column=5)
        sheet.cell(row, 1, text).font = BODY
        sheet.cell(row, 1).alignment = WRAPPED
        sheet.row_dimensions[row].height = 13.5 * -(-len(text) // LETTERS_ACROSS) + 4
    write_example(sheet, row + 2, "Spanish" if language["tag"] == "fr" else "French")


def write_example(sheet, row, language):
    english, longest = EXAMPLE
    sheet.cell(row, 1, f"A row that is filled in, for {language}").font = HEADING
    head(sheet, row + 1, [sheets.ENGLISH, "Longest line", language, "Its longest line", "To look at"])
    example = row + 2
    put(sheet.cell(example, 1), english, BOLD, fill=UNDER_AN_EXAMPLE)
    put(sheet.cell(example, 2), longest, BODY, CENTRED, UNDER_AN_EXAMPLE)
    put(sheet.cell(example, 3), EXAMPLES[language], fill=UNDER_AN_EXAMPLE)
    length = longest_line_in(f"C{example}", 1)
    put(sheet.cell(example, 4), f"={length}", SMALL, CENTRED, UNDER_AN_EXAMPLE)
    put(sheet.cell(example, 5), look_at(f"C{example}", "", english, length, longest), fill=UNDER_AN_EXAMPLE)


def write_workbook(language, pages, store, folder):
    book = Workbook()
    read_me = book.active
    read_me.title = sheets.READ_ME
    glossary, texts, pictures = (book.create_sheet(name) for name in (sheets.GLOSSARY, sheets.TEXTS, sheets.PICTURES))
    guide = guide_for(language["tag"])
    write_glossary(glossary, language, guide.glossary)
    last_text = write_texts(texts, language, write_pictures(pictures, pages))
    if store:
        write_store(book.create_sheet(sheets.STORE), language, store)
    write_read_me(read_me, language, guide, last_text)
    for sheet in book.worksheets:
        fit_to_paper(sheet)
    path = folder / f"covered-lot-{language['tag']}.xlsx"
    book.save(path)
    print(f"{path.name}: {len(language['texts'])} texts, {path.stat().st_size / 1e6:.1f} MB")


def main(arguments):
    store = []
    if len(arguments) > 1 and arguments[0] == "--store":
        store, arguments = store_texts(Path(arguments[1])), arguments[2:]
    if len(arguments) < 3:
        sys.exit("usage: workbook.py [--store <folder>] <texts.json> <captures-folder> <workbooks-folder> [<language-tag>...]")
    languages = json.loads(Path(arguments[0]).read_text(encoding="utf-8"))
    captures, folder, wanted = Path(arguments[1]), Path(arguments[2]), arguments[3:]
    unknown = set(wanted) - {language["tag"] for language in languages}
    if unknown:
        sys.exit(f"workbook.py: no language of the game: {', '.join(sorted(unknown))}")
    named = named_pictures()
    faults = [f"no picture {file}" for pictures in named.values() for file, _ in pictures if not (captures / file).is_file()]
    faults += [f"no pictures of the page {page}" for page in dict.fromkeys(text["page"] for text in languages[0]["texts"]) if not named.get(page)]
    if faults:
        sys.exit("\n".join(f"workbook.py: {fault}" for fault in faults))
    pages = {page: [small(captures / file, shows) for file, shows in pictures] for page, pictures in named.items()}
    folder.mkdir(parents=True, exist_ok=True)
    for language in languages:
        if not wanted or language["tag"] in wanted:
            write_workbook(language, pages, store, folder)


if __name__ == "__main__":
    main(sys.argv[1:])
