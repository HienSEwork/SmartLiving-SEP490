import sys
import os
sys.stdout.reconfigure(encoding='utf-8')
from google.oauth2 import service_account
from googleapiclient.discovery import build

KEY_FILE = os.path.join(os.path.dirname(__file__), "..", "config", "google_service_account.json")
creds = service_account.Credentials.from_service_account_file(KEY_FILE, scopes=['https://www.googleapis.com/auth/drive'])
drive = build('drive', 'v3', credentials=creds)

folder_id = '1fw2TcCtIvIUQ7TxUCjerNgIQ08bqoAj'

print(f"=== Checking Folder {folder_id} ===")
try:
    folder = drive.files().get(fileId=folder_id, fields='id, name, mimeType, capabilities').execute()
    print("Folder info:", folder)
except Exception as e:
    print("Cannot get folder:", e)

print(f"\n=== Listing files in folder ===")
try:
    query = f"'{folder_id}' in parents and trashed = false"
    res = drive.files().list(q=query, fields='files(id, name, mimeType, modifiedTime)').execute()
    files = res.get('files', [])
    print(f"Found {len(files)} files:")
    for f in files:
        print(f" - [{f['id']}] {f['name']} ({f['mimeType']})")
except Exception as e:
    print("Error listing folder files:", e)

print(f"\n=== Listing all files accessible to Service Account ===")
try:
    res_all = drive.files().list(pageSize=50, fields='files(id, name, mimeType)').execute()
    all_files = res_all.get('files', [])
    print(f"Total accessible files: {len(all_files)}")
    for f in all_files:
        print(f" - [{f['id']}] {f['name']} ({f['mimeType']})")
except Exception as e:
    print("Error listing all files:", e)
