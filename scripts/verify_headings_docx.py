import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

DOCS_DIR = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
UPDATED_PATH = os.path.join(DOCS_DIR, "Report4_Software Design Document_Updated.docx")
doc = docx.Document(UPDATED_PATH)

heading_styles_count = {}
for p in doc.paragraphs:
    if p.style and "Heading" in p.style.name:
        heading_styles_count[p.style.name] = heading_styles_count.get(p.style.name, 0) + 1

print("Heading styles count in document body:")
for style_name, count in sorted(heading_styles_count.items()):
    print(f" - {style_name}: {count} paragraphs")

print("\n--- First 15 Heading paragraphs ---")
h_seen = 0
for i, p in enumerate(doc.paragraphs):
    if p.style and "Heading" in p.style.name:
        print(f"[{p.style.name}] {p.text.strip()}")
        h_seen += 1
        if h_seen >= 15:
            break
