import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

print("Title:", soup.title.string if soup.title else "No title")
headers = soup.find_all(['h1', 'h2', 'h3', 'h4'])
print(f"Total headers: {len(headers)}")
for h in headers[:30]:
    print(f"[{h.name}] {h.get_text(strip=True)}")

tables = soup.find_all('table')
print(f"\nTotal tables: {len(tables)}")
for i, t in enumerate(tables[:5]):
    rows = t.find_all('tr')
    print(f"Table {i}: {len(rows)} rows")
    if rows:
        th = [c.get_text(strip=True) for c in rows[0].find_all(['th', 'td'])]
        print(" Header:", th)

images = soup.find_all('img')
print(f"\nTotal images: {len(images)}")
for img in images[:10]:
    print(" Img src:", img.get('src'))
