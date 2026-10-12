import os
import sys
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from bs4 import BeautifulSoup, Tag

sys.stdout.reconfigure(encoding='utf-8')

DOCS_DIR = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
HTML_PATH = os.path.join(DOCS_DIR, "Report4_Software_Design_Document.html")
TEMPLATE_PATH = os.path.join(DOCS_DIR, "Report1_Project Introduction.docx")
OUTPUT_PATH = os.path.join(DOCS_DIR, "Report4_Software Design Document.docx")

def set_cell_background(cell, fill_hex):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)

def set_cell_margins(cell, top=100, bottom=100, left=150, right=150):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = parse_xml(f'<w:tcMar {nsdecls("w")}><w:top w:w="{top}" w:type="dxa"/><w:bottom w:w="{bottom}" w:type="dxa"/><w:left w:w="{left}" w:type="dxa"/><w:right w:w="{right}" w:type="dxa"/></w:tcMar>')
    tcPr.append(tcMar)

def set_table_borders(table, color="B9C6D1", sz="4", val="single"):
    tblPr = table._tbl.tblPr
    borders = parse_xml(f'''
        <w:tblBorders {nsdecls("w")}>
            <w:top w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>
            <w:bottom w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>
            <w:left w:val="none"/>
            <w:right w:val="none"/>
            <w:insideH w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>
            <w:insideV w:val="none"/>
        </w:tblBorders>
    ''')
    tblPr.append(borders)

def add_styled_heading(doc, text, level):
    p = doc.add_paragraph()
    p.paragraph_format.keep_with_next = True
    run = p.add_run(text)
    run.font.name = "Calibri"
    run.bold = True

    if level == 1:
        p.paragraph_format.space_before = Pt(16)
        p.paragraph_format.space_after = Pt(6)
        run.font.size = Pt(16)
        run.font.color.rgb = RGBColor(0xC0, 0x00, 0x00) # Burgundy/Red
    elif level == 2:
        p.paragraph_format.space_before = Pt(14)
        p.paragraph_format.space_after = Pt(4)
        run.font.size = Pt(13.5)
        run.font.color.rgb = RGBColor(0x16, 0x32, 0x4F) # Deep Navy
    elif level == 3:
        p.paragraph_format.space_before = Pt(10)
        p.paragraph_format.space_after = Pt(3)
        run.font.size = Pt(12)
        run.font.color.rgb = RGBColor(0x1E, 0x4D, 0x78) # Navy Blue
    elif level == 4:
        p.paragraph_format.space_before = Pt(8)
        p.paragraph_format.space_after = Pt(2)
        run.font.size = Pt(11)
        run.font.color.rgb = RGBColor(0x2E, 0x75, 0xB5) # Slate Blue
    return p

def add_body_paragraph(doc, text, bold_prefix=None):
    if not text.strip() and not bold_prefix:
        return None
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.line_spacing = 1.15
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    if bold_prefix:
        r_pre = p.add_run(bold_prefix)
        r_pre.font.name = "Calibri"
        r_pre.font.size = Pt(11)
        r_pre.bold = True
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(11)
    return p

def add_caption(doc, text):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(3)
    p.paragraph_format.space_after = Pt(10)
    p.paragraph_format.keep_with_next = False
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(10)
    r.italic = True
    r.font.color.rgb = RGBColor(0x5F, 0x6B, 0x76)
    return p

def add_image_safely(doc, rel_path, max_width_in=6.0):
    full_path = os.path.join(DOCS_DIR, rel_path.replace('/', os.sep))
    if not os.path.exists(full_path):
        print(f"Warning: Image not found: {full_path}")
        return None
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.keep_with_next = True
    run = p.add_run()
    run.add_picture(full_path, width=Inches(max_width_in))
    return p

def add_styled_table(doc, table_tag):
    rows_data = []
    headers = []
    
    thead = table_tag.find('thead')
    if thead:
        for tr in thead.find_all('tr'):
            headers = [th.get_text(strip=True) for th in tr.find_all(['th', 'td'])]
    
    tbody = table_tag.find('tbody')
    body_trs = tbody.find_all('tr') if tbody else table_tag.find_all('tr')
    for tr in body_trs:
        cells = [td.get_text(strip=True) for td in tr.find_all(['td', 'th'])]
        if cells:
            if not headers and len(rows_data) == 0:
                headers = cells
            else:
                rows_data.append(cells)
                
    if not headers and not rows_data:
        return None
        
    num_cols = max(len(headers) if headers else 0, max((len(r) for r in rows_data), default=0))
    if num_cols == 0:
        return None
        
    t = doc.add_table(rows=0, cols=num_cols)
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(t)
    
    if headers:
        hdr_row = t.add_row()
        trPr = hdr_row._tr.get_or_add_trPr()
        trPr.append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))
        trPr.append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        
        for c_idx in range(num_cols):
            cell = hdr_row.cells[c_idx]
            cell_text = headers[c_idx] if c_idx < len(headers) else ""
            set_cell_background(cell, "16324F")
            set_cell_margins(cell, top=100, bottom=100, left=150, right=150)
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(2)
            p.paragraph_format.space_after = Pt(2)
            r = p.add_run(cell_text)
            r.font.name = "Calibri"
            r.font.size = Pt(10)
            r.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
            r.bold = True
            
    for r_idx, row_values in enumerate(rows_data):
        row = t.add_row()
        trPr = row._tr.get_or_add_trPr()
        trPr.append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        
        bg_fill = "F4F7FA" if r_idx % 2 == 1 else "FFFFFF"
        for c_idx in range(num_cols):
            cell = row.cells[c_idx]
            val = row_values[c_idx] if c_idx < len(row_values) else ""
            if bg_fill != "FFFFFF":
                set_cell_background(cell, bg_fill)
            set_cell_margins(cell, top=80, bottom=80, left=120, right=120)
            p = cell.paragraphs[0]
            p.paragraph_format.space_before = Pt(1)
            p.paragraph_format.space_after = Pt(1)
            r = p.add_run(val)
            r.font.name = "Calibri"
            r.font.size = Pt(9.5)
            
    p_after = doc.add_paragraph()
    p_after.paragraph_format.space_before = Pt(0)
    p_after.paragraph_format.space_after = Pt(6)
    return t

print("Helper setup complete.")
