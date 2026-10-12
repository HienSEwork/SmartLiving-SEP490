import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

temp_path = os.path.join(os.path.dirname(__file__), "..", "config", "drive_report4_current.docx")
d = docx.Document(temp_path)
for i, p in enumerate(d.paragraphs):
    t = p.text.strip()
    if t:
        print(f"P{i:02d} [{p.style.name}]: {t}")
