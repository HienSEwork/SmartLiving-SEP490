import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

main = soup.find('main', class_='doc')
sections = main.find_all('section', recursive=False)
print(f"Total top-level sections in main.doc: {len(sections)}")
for i, sec in enumerate(sections):
    h = sec.find(['h1', 'h2', 'h3'])
    h_text = h.get_text(strip=True) if h else "(No heading)"
    p_count = len(sec.find_all('p'))
    t_count = len(sec.find_all('table'))
    img_count = len(sec.find_all('img'))
    print(f"Section {i} [{sec.get('class')}]: '{h_text}' | P: {p_count}, Tables: {t_count}, Images: {img_count}")
