import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

DOCS_DIR = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
r3 = docx.Document(os.path.join(DOCS_DIR, "Report3_Software Requirement Specification.docx"))
print("R3 P23 XML:", r3.paragraphs[23]._p.xml[:500])
print("R3 P24 XML:", r3.paragraphs[24]._p.xml[:500])
