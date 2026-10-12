import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

sec0 = soup.find('section', class_='cover')
print(sec0.prettify()[:2000])
