import os
import sys
import docx
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

DOCS_DIR = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"

# 1. Check what HTML buildToc collects
HTML_PATH = os.path.join(DOCS_DIR, "Report4_Software_Design_Document.html")
with open(HTML_PATH, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

main_doc = soup.find('main', class_='doc')
toc_headings = []
for h in main_doc.find_all(['h2', 'h3', 'h4']):
    if h.find_parent(id='toc-page'):
        continue
    classes = h.get('class', [])
    lvl = 1 if ('h1sec' in classes or h.name == 'h2') else (2 if h.name == 'h3' else 3)
    text = h.get_text(strip=True)
    if text and text != "SMARTLIVING" and text != "Report 4 — Software Design Document":
        toc_headings.append((text, lvl))

print(f"HTML TOC headings count: {len(toc_headings)}")
print("--- First 30 TOC headings from HTML ---")
for t, lvl in toc_headings[:30]:
    indent = "  " * (lvl - 1)
    print(f"{indent}[L{lvl}] {t}")

print("\n" + "="*50 + "\n")
# 2. Check Report 3 Table of Contents in docx
r3_path = os.path.join(DOCS_DIR, "Report3_Software Requirement Specification.docx")
r3 = docx.Document(r3_path)
print("--- Report 3 TOC paragraphs ---")
for i, p in enumerate(r3.paragraphs[20:50]):
    t = p.text.strip()
    if t:
        print(f" P{i+20} [{p.style.name}]: {t}")
