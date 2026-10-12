import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

main = soup.find('main', class_='doc')
sections = main.find_all('section', recursive=False)

for idx, sec in enumerate(sections):
    print(f"\n--- SECTION {idx} ---")
    elements = []
    for c in sec.children:
        if c.name:
            elements.append(c.name)
    print(f"Top-level elements count: {len(elements)}")
    from collections import Counter
    print(f"Element types: {Counter(elements)}")
