import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

main = soup.find('main', class_='doc')
headings = []
for h in main.find_all(['h2', 'h3', 'h4', 'h5']):
    if h.find_parent(id='toc-page'):
        continue
    tag = h.name
    classes = h.get('class', [])
    text = h.get_text(strip=True)
    if text and text != "SMARTLIVING" and text != "Report 4 — Software Design Document":
        headings.append((tag, classes, text))

print(f"Total headings in HTML: {len(headings)}")
for i, (tag, cls, txt) in enumerate(headings[:40]):
    print(f"{i:03d} <{tag} class='{cls}'>: {txt}")

print("...")
for i, (tag, cls, txt) in enumerate(headings[-20:], start=len(headings)-20):
    print(f"{i:03d} <{tag} class='{cls}'>: {txt}")
