import os
import sys
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
r3_path = os.path.join(docs_dir, "Report3_Software Requirement Specification.docx")
doc = docx.Document(r3_path)

print("=== Sections & Margins ===")
for i, sec in enumerate(doc.sections):
    print(f"Section {i}: Top={sec.top_margin.inches}in, Bottom={sec.bottom_margin.inches}in, Left={sec.left_margin.inches}in, Right={sec.right_margin.inches}in")
    print(f" Header paragraphs: {len(sec.header.paragraphs)}, Footer paragraphs: {len(sec.footer.paragraphs)}")
    for p in sec.header.paragraphs:
        if p.text.strip():
            print("  Header text:", p.text.strip())
    for p in sec.footer.paragraphs:
        if p.text.strip():
            print("  Footer text:", p.text.strip())

print("\n=== Cover Page Paragraphs (until Table of Contents or Record of Changes) ===")
for i, p in enumerate(doc.paragraphs[:30]):
    text = p.text.strip()
    align = p.alignment
    style = p.style.name
    runs = [(r.text, r.font.name, r.font.size.pt if r.font.size else None, r.bold, r.italic) for r in p.runs if r.text.strip()]
    print(f"P{i:02d} [{style}, align={align}]: text='{text}' | runs={runs}")
    if "Record of Changes" in text:
        break
