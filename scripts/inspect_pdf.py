import os
import sys

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
pdf_name = None
for f in os.listdir(docs_dir):
    if "report 4" in f.lower() and f.endswith(".pdf"):
        pdf_name = f
        break

print("PDF found:", pdf_name)
if pdf_name:
    import pypdf
    reader = pypdf.PdfReader(os.path.join(docs_dir, pdf_name))
    print("Num pages:", len(reader.pages))
    print("Page 1 text:")
    print(reader.pages[0].extract_text()[:500])
    print("Page 2 text:")
    print(reader.pages[1].extract_text()[:500])
