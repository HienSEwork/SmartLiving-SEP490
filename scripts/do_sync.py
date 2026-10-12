import os
import sys
from google.oauth2 import service_account
from googleapiclient.discovery import build
from googleapiclient.http import MediaFileUpload

sys.stdout.reconfigure(encoding='utf-8')

KEY_FILE = os.path.join(os.path.dirname(__file__), "..", "config", "google_service_account.json")
creds = service_account.Credentials.from_service_account_file(
    KEY_FILE, 
    scopes=['https://www.googleapis.com/auth/drive']
)
drive = build('drive', 'v3', credentials=creds)

DOCS_DIR = r"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Docs"
UPDATED_FILE = os.path.join(DOCS_DIR, "Report4_Software Design Document_Updated.docx")
MAIN_FILE = os.path.join(DOCS_DIR, "Report4_Software Design Document.docx")
DOCX_FILE = UPDATED_FILE if os.path.exists(UPDATED_FILE) else MAIN_FILE
FILE_ID = "1o6UYexcYpth4G6VQPQ9ANUJ21tDP2hwc"

print(f"Uploading {DOCX_FILE} ({os.path.getsize(DOCX_FILE)/(1024*1024):.2f} MB) to Google Drive file [{FILE_ID}]...")

media = MediaFileUpload(
    DOCX_FILE,
    mimetype='application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    resumable=True
)

request = drive.files().update(
    fileId=FILE_ID,
    media_body=media,
    fields='id, name, mimeType, modifiedTime, webViewLink'
)

response = None
while response is None:
    status, response = request.next_chunk()
    if status:
        print(f"Upload progress: {int(status.progress() * 100)}%")

print("SUCCESS! File updated on Google Drive.")
print("File metadata:", response)
