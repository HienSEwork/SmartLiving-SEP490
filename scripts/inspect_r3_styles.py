import os
import sys
import docx

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
r3 = docx.Document(os.path.join(docs_dir, "Report3_Software Requirement Specification.docx"))

print("=== Table 0 in Report 3 ===")
t0 = r3.tables[0]
print(f"Table 0: style={t0.style.name if t0.style else 'None'}, rows={len(t0.rows)}, cols={len(t0.columns)}")
for r in t0.rows[:3]:
    print([c.text.strip().replace('\n', ' ') for c in r.cells])

print("\n=== Heading Styles in Report 3 ===")
for style in r3.styles:
    if "Heading" in style.name or "Normal" in style.name or "Title" in style.name:
        font = style.font
        print(f"Style: '{style.name}', Font: {font.name}, Size: {font.size.pt if font.size else 'None'}, Bold: {font.bold}, Color: {font.color.rgb if font.color else 'None'}")
