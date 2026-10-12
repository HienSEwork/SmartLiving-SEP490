import os
import sys
from bs4 import BeautifulSoup

sys.stdout.reconfigure(encoding='utf-8')

html_path = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs\Report4_Software_Design_Document.html"
with open(html_path, "r", encoding="utf-8") as f:
    soup = BeautifulSoup(f.read(), "html.parser")

main = soup.find('main', class_='doc')
sections = main.find_all('section', recursive=False)
sec2 = sections[2]
print("Sec2 HTML:\n", sec2.prettify()[:1500])
