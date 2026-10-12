import os
import sys
import io
from google.oauth2 import service_account
from googleapiclient.discovery import build
from googleapiclient.http import MediaIoBaseDownload
import docx

sys.stdout.reconfigure(encoding='utf-8')

KEY_FILE = os.path.join(os.path.dirname(__file__), "..", "config", "google_service_account.json")
creds = service_account.Credentials.from_service_account_file(KEY_FILE, scopes=['https://www.googleapis.com/auth/drive'])
drive = build('drive', 'v3', credentials=creds)

file_id = "1o6UYexcYpth4G6VQPQ9ANUJ21tDP2hwc"
file_meta = drive.files().get(fileId=file_id, fields='id, name, mimeType, size').execute()
print("Drive File metadata:", file_meta)

request = drive.files().get_media(fileId=file_id)
fh = io.BytesIO()
downloader = MediaIoBaseDownload(fh, request)
done = False
while not done:
    status, done = downloader.next_chunk()
    print(f"Download {int(status.progress() * 100)}%")

fh.seek(0)
temp_path = os.path.join(os.path.dirname(__file__), "..", "config", "drive_report4_current.docx")
with open(temp_path, "wb") as f:
    f.write(fh.read())

print("Downloaded drive file to:", temp_path)
d = docx.Document(temp_path)
print(f"Total paragraphs in current Drive file: {len(d.paragraphs)}, tables: {len(d.tables)}")
print("--- First 20 paragraphs of current Drive file ---")
for i, p in enumerate(d.paragraphs[:20]):
    t = p.text.strip()
    if t:
        print(f"P{i:02d}: {t}")
