import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

imgs = soup.find_all('img')
for i, img in enumerate(imgs[:5]):
    p = img.parent
    nxt = p.find_next_sibling()
    nxt_text = nxt.get_text(strip=True) if nxt else "None"
    print(f"Img {i} ({img.get('src')}) -> Next sibling: <{nxt.name if nxt else 'None'}> '{nxt_text}'")
