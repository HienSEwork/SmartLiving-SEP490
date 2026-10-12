import os
import sys
import pypdf

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
pdf_path = os.path.join(docs_dir, "SEP490_18 – Report 4 – Software Design Document – SmartLiving.pdf")
reader = pypdf.PdfReader(pdf_path)

print("=== Checking Page 2 raw text with visitor or lines ===")
p2 = reader.pages[1]
lines = p2.extract_text().split('\n')
for l in lines[:30]:
    print(repr(l))
