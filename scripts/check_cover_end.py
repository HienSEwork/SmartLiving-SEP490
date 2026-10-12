import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
for name in ["Report1_Project Introduction.docx", "Report2_Project Management Plan.docx", "Report3_Software Requirement Specification.docx"]:
    path = os.path.join(docs_dir, name)
    doc = docx.Document(path)
    print(f"=== {name} ===")
    found_pb = False
    for i, p in enumerate(doc.paragraphs[:35]):
        # check for page break
        has_pb = any('w:br' in run._r.xml and 'type="page"' in run._r.xml for run in p.runs) or ('w:br' in p._p.xml and 'type="page"' in p._p.xml)
        txt = p.text.strip()
        if txt:
            print(f" P{i:02d} [pb={has_pb}]: {txt}")
        if "Table of Contents" in txt or has_pb:
            print(f" -> Cover ends around P{i}")
            break
