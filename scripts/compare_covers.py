import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
for name in ["Report1_Project Introduction.docx", "Report2_Project Management Plan.docx", "Report3_Software Requirement Specification.docx"]:
    print(f"=== {name} ===")
    d = docx.Document(os.path.join(docs_dir, name))
    for i in range(25):
        if i < len(d.paragraphs):
            t = d.paragraphs[i].text.strip()
            if t:
                print(f" P{i}: {t}")
