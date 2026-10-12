import os
import sys
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.oxml import parse_xml
from docx.oxml.ns import nsdecls

sys.stdout.reconfigure(encoding='utf-8')

doc = docx.Document()
p = doc.add_paragraph()
pPr = p._p.get_or_add_pPr()
tabs = parse_xml(f'<w:tabs {nsdecls("w")}><w:tab w:val="right" w:leader="dot" w:pos="9000"/></w:tabs>')
pPr.append(tabs)

r = p.add_run("1.1 Assumptions\t")
r2 = p.add_run("5")
print("TOC paragraph created successfully!")
