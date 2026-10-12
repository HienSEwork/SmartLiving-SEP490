import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
r1 = docx.Document(os.path.join(docs_dir, "Report1_Project Introduction.docx"))

for i in range(18, 25):
    p = r1.paragraphs[i]
    print(f"P{i:02d}: text='{p.text}', xml={p._p.xml[:200]}")
