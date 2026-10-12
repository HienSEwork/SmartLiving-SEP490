import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

DOCX_PATH = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software Design Document.docx"
doc = docx.Document(DOCX_PATH)

print(f"=== Verifying {os.path.basename(DOCX_PATH)} ===")
print(f"File size: {os.path.getsize(DOCX_PATH) / (1024*1024):.2f} MB")
print(f"Total Paragraphs: {len(doc.paragraphs)}")
print(f"Total Tables: {len(doc.tables)}")
print(f"Total Sections: {len(doc.sections)}")

# Count embedded images
img_count = 0
for rel in doc.part.rels.values():
    if "image" in rel.target_ref:
        img_count += 1
print(f"Total Embedded Image Relationships: {img_count}")

print("\n--- First 25 Paragraphs (Cover & TOC) ---")
for i, p in enumerate(doc.paragraphs[:25]):
    t = p.text.strip()
    if t:
        print(f"P{i:02d} [{p.style.name}]: {t}")

print("\n--- Sample Headings in Document ---")
h_count = 0
for p in doc.paragraphs:
    if p.runs and p.runs[0].bold and p.runs[0].font.size and p.runs[0].font.size.pt >= 12:
        print(f" [{p.runs[0].font.size.pt}pt] {p.text.strip()[:80]}")
        h_count += 1
        if h_count >= 15:
            break
