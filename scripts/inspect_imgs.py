import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

imgs = soup.find_all('img')
print("Total images:", len(imgs))
for i, img in enumerate(imgs[:10]):
    parent = img.parent
    print(f"Img {i}: src='{img.get('src')}', parent=<{parent.name} class='{parent.get('class')}'>, parent text='{parent.get_text(strip=True)[:60]}'")
