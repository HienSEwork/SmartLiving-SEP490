import os
import sys
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from bs4 import BeautifulSoup, Tag
import shutil

sys.stdout.reconfigure(encoding='utf-8')

DOCS_DIR = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
HTML_PATH = os.path.join(DOCS_DIR, "Report4_Software_Design_Document.html")
DRIVE_TEMPLATE = os.path.join(os.path.dirname(__file__), "..", "config", "drive_report4_current.docx")
TEMPLATE_PATH = DRIVE_TEMPLATE if os.path.exists(DRIVE_TEMPLATE) else os.path.join(DOCS_DIR, "Report1_Project Introduction.docx")
OUTPUT_PATH = os.path.join(DOCS_DIR, "Report4_Software Design Document.docx")
UPDATED_PATH = os.path.join(DOCS_DIR, "Report4_Software Design Document_Updated.docx")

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
    clean_text = text.strip()
    # Explicitly use Word's Heading style
    p = doc.add_paragraph(style=f"Heading {level}")
    p.paragraph_format.keep_with_next = True
    p.text = ""
    run = p.add_run(clean_text)
    run.font.name = "Calibri"
    run.bold = True

    if level == 1:
        p.paragraph_format.space_before = Pt(18)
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
    clean_text = text.strip()
    if not clean_text and not bold_prefix:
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
    r = p.add_run(clean_text)
    r.font.name = "Calibri"
    r.font.size = Pt(11)
    return p

def add_caption(doc, text):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(3)
    p.paragraph_format.space_after = Pt(10)
    p.paragraph_format.keep_with_next = False
    r = p.add_run(text.strip())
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

def add_bullet_item(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.line_spacing = 1.15
    p.paragraph_format.left_indent = Inches(0.25)
    r_bullet = p.add_run("•  ")
    r_bullet.font.name = "Calibri"
    r_bullet.font.size = Pt(11)
    r_bullet.bold = True
    r = p.add_run(text.strip())
    r.font.name = "Calibri"
    r.font.size = Pt(11)
    return p

def add_numbered_item(doc, text, num=1):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.line_spacing = 1.15
    p.paragraph_format.left_indent = Inches(0.25)
    r_num = p.add_run(f"{num}.  ")
    r_num.font.name = "Calibri"
    r_num.font.size = Pt(11)
    r_num.bold = True
    r = p.add_run(text.strip())
    r.font.name = "Calibri"
    r.font.size = Pt(11)
    return p

def add_toc_row(doc, title, level):
    p = doc.add_paragraph()
    pPr = p._p.get_or_add_pPr()
    tabs = parse_xml(f'<w:tabs {nsdecls("w")}><w:tab w:val="right" w:leader="dot" w:pos="9072"/></w:tabs>')
    pPr.append(tabs)
    
    if level == 1:
        p.paragraph_format.space_before = Pt(4)
        p.paragraph_format.space_after = Pt(2)
        p.paragraph_format.left_indent = Inches(0)
    elif level == 2:
        p.paragraph_format.space_before = Pt(2)
        p.paragraph_format.space_after = Pt(1.5)
        p.paragraph_format.left_indent = Inches(0.22)
    elif level == 3:
        p.paragraph_format.space_before = Pt(1)
        p.paragraph_format.space_after = Pt(1)
        p.paragraph_format.left_indent = Inches(0.42)
    elif level == 4:
        p.paragraph_format.space_before = Pt(0.5)
        p.paragraph_format.space_after = Pt(1)
        p.paragraph_format.left_indent = Inches(0.62)
        
    r = p.add_run(title)
    r.font.name = "Calibri"
    if level == 1:
        r.font.size = Pt(11)
        r.bold = True
    elif level == 2:
        r.font.size = Pt(10.5)
        r.bold = True
    elif level == 3:
        r.font.size = Pt(10)
    else:
        r.font.size = Pt(9.5)
        
    r_tab = p.add_run("\t")
    r_tab.font.name = "Calibri"

def add_lof_row(doc, fig_title):
    p = doc.add_paragraph()
    pPr = p._p.get_or_add_pPr()
    tabs = parse_xml(f'<w:tabs {nsdecls("w")}><w:tab w:val="right" w:leader="dot" w:pos="9072"/></w:tabs>')
    pPr.append(tabs)
    p.paragraph_format.space_after = Pt(1.5)
    p.paragraph_format.left_indent = Inches(0.2)
    r = p.add_run(fig_title)
    r.font.name = "Calibri"
    r.font.size = Pt(10)
    r_tab = p.add_run("\t")
    r_tab.font.name = "Calibri"

def main():
    print(f"Loading template: {TEMPLATE_PATH}")
    doc = docx.Document(TEMPLATE_PATH)
    
    # Retain Cover Page intact (P0 to P20)
    total_p = len(doc.paragraphs)
    print(f"Template has {total_p} paragraphs. Retaining P0..P20 and removing P21..P{total_p-1}")
    for i in range(total_p - 1, 20, -1):
        p = doc.paragraphs[i]
        p._p.getparent().remove(p._p)
        
    for t in doc.tables:
        t._tbl.getparent().remove(t._tbl)
        
    doc.add_page_break()
    
    # Read HTML
    print(f"Reading HTML: {HTML_PATH}")
    with open(HTML_PATH, "r", encoding="utf-8") as f:
        soup = BeautifulSoup(f.read(), "html.parser")
        
    main_node = soup.find('main', class_='doc')
    
    # 1. Extract ALL headings directly from HTML (exact order & hierarchy)
    html_headings = []
    for h in main_node.find_all(['h2', 'h3', 'h4', 'h5']):
        if h.find_parent(id='toc-page'):
            continue
        txt = h.get_text(strip=True)
        if txt and txt not in ['SMARTLIVING', 'Report 4 — Software Design Document']:
            lvl = 1 if h.name == 'h2' else (2 if h.name == 'h3' else (3 if h.name == 'h4' else 4))
            html_headings.append((txt, lvl))
            
    print(f"Extracted {len(html_headings)} exact headings from HTML!")
    
    # 2. Extract Figures list from HTML #lof
    lof = soup.find('ul', id='lof')
    figures = []
    if lof:
        for li in lof.find_all('li'):
            txt = li.get_text(strip=True)
            if txt:
                figures.append(txt)
    print(f"Extracted {len(figures)} figures from HTML #lof!")
    
    # 3. Render Table of Contents
    add_styled_heading(doc, "Table of Contents", level=1)
    for title, lvl in html_headings:
        add_toc_row(doc, title, lvl)
        
    doc.add_page_break()
    
    # 4. Render List of Figures
    add_styled_heading(doc, "List of Figures", level=1)
    for fig in figures:
        add_lof_row(doc, fig)
        
    doc.add_page_break()
    
    sections = main_node.find_all('section', recursive=False)
    
    # Section 2: I. Record of Changes
    print("Processing Section 2: Record of Changes...")
    sec2 = sections[2]
    add_styled_heading(doc, "I. Record of Changes", level=1)
    add_body_paragraph(doc, "*A - Added, M - Modified, D - Deleted")
    tbl_roc = sec2.find('table', id='tbl-roc')
    if tbl_roc:
        add_styled_table(doc, tbl_roc)
    doc.add_page_break()
    
    # Section 3: II. Project Report
    print("Processing Section 3: Project Report...")
    sec3 = sections[3]
    add_styled_heading(doc, "II. Project Report", level=1)
    for child in sec3.children:
        if isinstance(child, Tag):
            if child.name == 'h2':
                continue
            elif child.name == 'h3':
                add_styled_heading(doc, child.get_text(strip=True), level=2)
            elif child.name == 'p':
                add_body_paragraph(doc, child.get_text(strip=True))
            elif child.name == 'div' and 'tw' in child.get('class', []):
                t = child.find('table')
                if t:
                    add_styled_table(doc, t)
    doc.add_page_break()
    
    # Section 4: III. Project Introduction
    print("Processing Section 4: Software Design Description (all subsections, tables & 224 diagrams)...")
    sec4 = sections[4]
    
    for child in sec4.children:
        if not isinstance(child, Tag):
            continue
            
        if child.name == 'h2':
            add_styled_heading(doc, child.get_text(strip=True), level=1)
        elif child.name == 'h3':
            add_styled_heading(doc, child.get_text(strip=True), level=2)
        elif child.name == 'h4':
            add_styled_heading(doc, child.get_text(strip=True), level=3)
        elif child.name == 'h5':
            add_styled_heading(doc, child.get_text(strip=True), level=4)
        elif child.name == 'p':
            classes = child.get('class', [])
            img = child.find('img')
            if img:
                add_image_safely(doc, img.get('src'))
            elif 'cap' in classes or child.get_text(strip=True).startswith('Figure '):
                add_caption(doc, child.get_text(strip=True))
            else:
                add_body_paragraph(doc, child.get_text(strip=True))
        elif child.name == 'div' and 'tw' in child.get('class', []):
            t = child.find('table')
            if t:
                add_styled_table(doc, t)
        elif child.name == 'ul':
            for li in child.find_all('li'):
                add_bullet_item(doc, li.get_text(strip=True))
        elif child.name == 'ol':
            for i, li in enumerate(child.find_all('li')):
                add_numbered_item(doc, li.get_text(strip=True), num=i+1)
                
    doc.add_page_break()
    
    # Section 5: References
    print("Processing Section 5: References...")
    sec5 = sections[5]
    add_styled_heading(doc, "References", level=1)
    for child in sec5.children:
        if isinstance(child, Tag):
            if child.name == 'ol':
                for i, li in enumerate(child.find_all('li')):
                    add_numbered_item(doc, li.get_text(strip=True), num=i+1)
            elif child.name == 'p':
                add_body_paragraph(doc, child.get_text(strip=True))
                
    print(f"Saving final document to: {UPDATED_PATH}")
    doc.save(UPDATED_PATH)
    file_size = os.path.getsize(UPDATED_PATH)
    print(f"SUCCESS! Saved {UPDATED_PATH} ({file_size / (1024*1024):.2f} MB)")
    
    # Attempt to copy to OUTPUT_PATH
    try:
        shutil.copy2(UPDATED_PATH, OUTPUT_PATH)
        print(f"Overwrote main file successfully: {OUTPUT_PATH}")
    except Exception as e:
        print(f"Note: {OUTPUT_PATH} is locked by another process ({e}). {UPDATED_PATH} is ready to use!")

if __name__ == "__main__":
    main()
