import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
r1 = docx.Document(os.path.join(docs_dir, "Report1_Project Introduction.docx"))

print("=== Report 1 First 22 Paragraphs ===")
for i in range(min(23, len(r1.paragraphs))):
    p = r1.paragraphs[i]
    has_img = "w:drawing" in p._p.xml or "w:pict" in p._p.xml
    print(f"P{i:02d}: text='{p.text}', has_img={has_img}, align={p.alignment}")
