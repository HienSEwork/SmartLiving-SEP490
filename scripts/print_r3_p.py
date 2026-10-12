import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
r3 = docx.Document(os.path.join(docs_dir, "Report3_Software Requirement Specification.docx"))

for i in range(24):
    p = r3.paragraphs[i]
    print(f"P{i:02d}: '{p.text}'")
