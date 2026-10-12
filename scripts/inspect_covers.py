import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"

def inspect_cover(filename):
    path = os.path.join(docs_dir, filename)
    print(f"=== Inspecting Cover of {filename} ===")
    doc = docx.Document(path)
    for i, p in enumerate(doc.paragraphs[:35]):
        text = p.text.strip()
        if text:
            print(f"P{i:02d} [{p.style.name}]: {text}")

inspect_cover("Report1_Project Introduction.docx")
print("\n" + "="*50 + "\n")
inspect_cover("Report2_Project Management Plan.docx")
print("\n" + "="*50 + "\n")
inspect_cover("Report3_Software Requirement Specification.docx")
