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

divs = sec4.find_all('div', recursive=False)
print("Sec4 direct child divs count:", len(divs))
for i, d in enumerate(divs[:10]):
    classes = d.get('class', [])
    inner_tags = [c.name for c in d.find_all(True, recursive=False)]
    print(f"Div {i}: class={classes}, inner_tags={inner_tags}, text_len={len(d.get_text())}")
