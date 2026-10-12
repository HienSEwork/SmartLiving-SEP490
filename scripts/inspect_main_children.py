import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

main = soup.find('main', class_='doc')
print("Total children in main.doc:", len(list(main.children)))
for i, child in enumerate(main.children):
    if child.name:
        txt = child.get_text(strip=True)[:80]
        print(f"Child {i:03d} <{child.name} class='{child.get('class')}'>: {txt}")
    if i > 40:
        break
