import os
import sys
import pypdf
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

DOCS_DIR = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"

# Extract from PDF
pdf_path = os.path.join(DOCS_DIR, "SEP490_18 – Report 4 – Software Design Document – SmartLiving.pdf")
reader = pypdf.PdfReader(pdf_path)

pdf_toc_lines = []
for p in range(1, 6):
    text = reader.pages[p].extract_text()
    for line in text.split('\n'):
        line = line.strip()
        if line and line != "Table of Contents" and not line.startswith("Page "):
            if line == "List of Figures":
                break
            pdf_toc_lines.append(line)

print(f"Total lines in PDF TOC: {len(pdf_toc_lines)}")
print("Sample PDF TOC lines:", pdf_toc_lines[:25])
print("Last 15 PDF TOC lines:", pdf_toc_lines[-15:])
