import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
r3_path = os.path.join(docs_dir, "Report3_Software Requirement Specification.docx")
doc = docx.Document(r3_path)

for i, p in enumerate(doc.paragraphs[:25]):
    # check drawing or images
    has_img = "w:drawing" in p._p.xml or "w:pict" in p._p.xml
    if has_img:
        print(f"P{i} has drawing/image!")
