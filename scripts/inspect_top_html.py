import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

for tag in soup.body.children:
    if tag.name:
        text = tag.get_text(strip=True)[:100]
        print(f"<{tag.name} class='{tag.get('class')}'> {text}")
    if tag.name == 'table':
        break
