import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

main = soup.find('main', class_='doc')
sections = main.find_all('section', recursive=False)
sec4 = sections[4]

headings = sec4.find_all(['h2', 'h3', 'h4', 'h5'])
print(f"Total headings in Sec4: {len(headings)}")
for h in headings[:25]:
    print(f"[{h.name}] {h.get_text(strip=True)}")
