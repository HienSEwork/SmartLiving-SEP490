import os
import sys
import docx
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"

def inspect_docx(filename):
    path = os.path.join(docs_dir, filename)
    print(f"=== Inspecting {filename} ===")
    doc = docx.Document(path)
    print(f"Total paragraphs: {len(doc.paragraphs)}, Total tables: {len(doc.tables)}, Total sections: {len(doc.sections)}")
    print("--- First 15 paragraphs ---")
    for i, p in enumerate(doc.paragraphs[:15]):
        if p.text.strip():
            print(f"P{i} [{p.style.name}]: {p.text.strip()[:100]}")
    if doc.tables:
        print("--- First Table info ---")
        t = doc.tables[0]
        print(f"Rows: {len(t.rows)}, Cols: {len(t.columns)}")
        for r_idx, row in enumerate(t.rows[:5]):
            cells = [c.text.strip().replace('\n', ' ') for c in row.cells]
            print(f" Row {r_idx}: {cells}")

inspect_docx("Report1_Project Introduction.docx")
print("\n" + "="*50 + "\n")
inspect_docx("Report3_Software Requirement Specification.docx")
