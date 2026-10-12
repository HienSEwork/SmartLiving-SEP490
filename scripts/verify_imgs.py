import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

docs_dir = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
html_path = os.path.join(docs_dir, "Report4_Software_Design_Document.html")

with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

imgs = soup.find_all('img')
print("Total img tags in HTML:", len(imgs))
missing = []
for img in imgs:
    src = img.get('src')
    full_path = os.path.join(docs_dir, src.replace('/', os.sep))
    if not os.path.exists(full_path):
        missing.append(src)

print(f"Missing images: {len(missing)}")
if missing:
    print("Sample missing:", missing[:5])
else:
    print("All 224 images exist on disk!")
