"""What workbook.py calls the pages and the columns of a translator's workbook, by which read_workbook.py finds them again."""
import re

READ_ME = "Read me"
GLOSSARY = "Glossary"
TEXTS = "Texts"
PICTURES = "Pictures"
STORE = "Store"

PAGE = "Page"
KEY = "Key"
ENGLISH = "English"


def heading_of(name, tag):
    """The heading of the column to fill in, which carries the language's tag."""
    return f"{name} ({tag})"


def tag_in(heading):
    """The tag in the heading of the column to fill in, or None for another column's heading."""
    found = re.search(r"\(([A-Za-z]{2}(?:-[A-Za-z]{2})?)\)$", heading or "")
    return found.group(1) if found else None
