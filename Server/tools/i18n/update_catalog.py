"""Keep the API's English message catalog in step with the Vietnamese messages in the code.

Usage (from Server/):  python -X utf8 tools/i18n/update_catalog.py
Scans src/ for Vietnamese string literals (interpolations become {0}, {1}, ...), keeps every existing translation of
src/SmartLiving.Api/Common/Localization/messages.en.json, adds new texts with an empty "en" (ignored at runtime, so the
message stays Vietnamese) and prints them so they can be translated. Multi-line texts (e-mail bodies) are skipped.
"""
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..", "src")
OUT = os.path.join(ROOT, "SmartLiving.Api", "Common", "Localization", "messages.en.json")
NEWLINE = "\n"
VI = re.compile("[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđĐ]")


def skip_string(src, i):
    """i points at the opening quote of a plain literal; returns the index after its closing quote."""
    verbatim = i > 0 and src[i - 1] == "@"
    i += 1
    while i < len(src):
        c = src[i]
        if verbatim and c == '"' and i + 1 < len(src) and src[i + 1] == '"':
            i += 2
            continue
        if not verbatim and c == "\\":
            i += 2
            continue
        if c == '"':
            return i + 1
        i += 1
    return i


def read_literal(src, i, interpolated, verbatim):
    """i points at the opening quote. Returns (template, holes, end index)."""
    out, holes = [], 0
    i += 1
    while i < len(src):
        c = src[i]
        if c == "\\" and not verbatim:
            nxt = src[i + 1]
            out.append({"n": "\n", "t": "\t", '"': '"', "\\": "\\"}.get(nxt, "\\" + nxt))
            i += 2
            continue
        if c == '"':
            if verbatim and src[i + 1:i + 2] == '"':
                out.append('"')
                i += 2
                continue
            return "".join(out), holes, i + 1
        if interpolated and c == "{":
            if src[i + 1:i + 2] == "{":
                out.append("{")
                i += 2
                continue
            depth, j = 1, i + 1
            while j < len(src) and depth:
                ch = src[j]
                if ch == '"':
                    j = skip_string(src, j)
                    continue
                if ch == "'":
                    j += 3 if src[j + 1] != "\\" else 4
                    continue
                if ch in "{([":
                    depth += 1
                elif ch in "})]":
                    depth -= 1
                j += 1
            out.append("{%d}" % holes)
            holes += 1
            i = j
            continue
        if interpolated and c == "}" and src[i + 1:i + 2] == "}":
            out.append("}")
            i += 2
            continue
        out.append(c)
        i += 1
    return "".join(out), holes, i


found = {}
for dirpath, dirs, files in os.walk(ROOT):
    dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
    for name in files:
        if not name.endswith(".cs"):
            continue
        path = os.path.join(dirpath, name)
        rel = os.path.relpath(path, ROOT).replace("\\", "/")
        src = open(path, encoding="utf-8-sig").read()
        i = 0
        while i < len(src):
            if src.startswith("//", i):
                i = src.find("\n", i)
                if i < 0:
                    break
                continue
            if src.startswith("/*", i):
                i = src.find("*/", i) + 2
                continue
            if src[i] == "'":
                i += 3 if src[i + 1] != "\\" else 4
                continue
            if src[i] == '"':
                prefix = src[max(0, i - 2):i]
                interpolated = "$" in prefix
                verbatim = "@" in prefix
                if src.startswith('"""', i):          # raw string literal: skip
                    i = src.find('"""', i + 3) + 3
                    continue
                text, holes, i = read_literal(src, i, interpolated, verbatim)
                if VI.search(text):
                    found.setdefault(text, (holes, rel))
                continue
            i += 1

known = {r["vi"]: r["en"] for r in json.load(open(OUT, encoding="utf-8"))} if os.path.exists(OUT) else {}
# Existing translations are never dropped (a branch behind main would otherwise lose main's texts).
texts = sorted({t for t in found if NEWLINE not in t} | set(known))
rows = [{"vi": text, "en": known.get(text, "")} for text in texts]
missing = [r["vi"] for r in rows if not r["en"]]
json.dump(rows, open(OUT, "w", encoding="utf-8", newline=NEWLINE), ensure_ascii=False, indent=1)
print(f"{len(rows)} texts, {len(missing)} without English:")
for text in missing:
    print("  ", text)
