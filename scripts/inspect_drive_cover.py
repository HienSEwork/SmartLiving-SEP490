import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

temp_path = os.path.join(os.path.dirname(__file__), "..", "config", "drive_report4_current.docx")
d = docx.Document(temp_path)

print("=== Drive File Cover Page (P00 to P20) ===")
for i in range(min(21, len(d.paragraphs))):
    p = d.paragraphs[i]
    has_img = "w:drawing" in p._p.xml or "w:pict" in p._p.xml
    print(f"P{i:02d} [{p.style.name}]: text='{p.text}', has_img={has_img}, align={p.alignment}")
