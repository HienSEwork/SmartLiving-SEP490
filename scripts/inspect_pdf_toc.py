import os
import sys
import pypdf

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
pdf_path = os.path.join(docs_dir, "SEP490_18 – Report 4 – Software Design Document – SmartLiving.pdf")

reader = pypdf.PdfReader(pdf_path)
print("=== PDF Pages 2 to 6 (Table of Contents) ===")
for p_num in range(1, 6):
    text = reader.pages[p_num].extract_text()
    print(f"\n--- Page {p_num+1} ---")
    print(text[:800])
    if "Record of Changes" in text and p_num > 1:
        break
