import json
import os
import sys

# Ensure UTF-8 output on Windows
sys.stdout.reconfigure(encoding='utf-8')

from google.oauth2 import service_account
from googleapiclient.discovery import build
from googleapiclient.errors import HttpError

KEY_FILE = os.path.join(os.path.dirname(__file__), "..", "config", "google_service_account.json")

SCOPES = [
    "https://www.googleapis.com/auth/drive",
    "https://www.googleapis.com/auth/spreadsheets",
    "https://www.googleapis.com/auth/documents"
]

def check_access():
    print(f"Loading service account key from: {KEY_FILE}")
    if not os.path.exists(KEY_FILE):
        print("ERROR: Key file does not exist!")
        return

    with open(KEY_FILE, "r", encoding="utf-8") as f:
        data = json.load(f)
    print(f"Service Account Email: {data.get('client_email')}")
    print(f"Project ID: {data.get('project_id')}\n")

    credentials = service_account.Credentials.from_service_account_file(
        KEY_FILE, scopes=SCOPES
    )

    # 1. Check Google Drive API
    print("--- 1. Checking Google Drive API ---")
    try:
        drive_service = build("drive", "v3", credentials=credentials)
        results = drive_service.files().list(
            pageSize=20,
            fields="nextPageToken, files(id, name, mimeType, modifiedTime, webViewLink)"
        ).execute()
        files = results.get("files", [])
        print("[SUCCESS] Google Drive API connected successfully!")
        if not files:
            print("[INFO] Hiện tại chưa có file nào được chia sẻ với Service Account này.")
            print("💡 Để bot đọc/sửa được file, bạn chỉ cần mở file Google Doc / Sheet cần thao tác, bấm nút 'Share' (Chia sẻ) và thêm email:")
            print(f"   👉 {data.get('client_email')} (với quyền Editor)\n")
        else:
            print(f"[SUCCESS] Đã tìm thấy {len(files)} file đang có quyền truy cập:")
            for idx, item in enumerate(files, 1):
                print(f"  {idx}. [{item.get('mimeType').split('.')[-1]}] {item.get('name')} (ID: {item.get('id')})")
                if item.get('webViewLink'):
                    print(f"     Link: {item.get('webViewLink')}")
            print()
    except HttpError as error:
        print(f"[ERROR] Google Drive API error: {error}\n")
    except Exception as ex:
        print(f"[ERROR] Error: {ex}\n")

    # 2. Check Google Sheets API
    print("--- 2. Checking Google Sheets API ---")
    try:
        sheets_service = build("sheets", "v4", credentials=credentials)
        print("[SUCCESS] Google Sheets API service initialized and ready.")
    except Exception as ex:
        print(f"[ERROR] Google Sheets API error: {ex}")

    # 3. Check Google Docs API
    print("\n--- 3. Checking Google Docs API ---")
    try:
        docs_service = build("docs", "v1", credentials=credentials)
        print("[SUCCESS] Google Docs API service initialized and ready.")
    except Exception as ex:
        print(f"[ERROR] Google Docs API error: {ex}")

if __name__ == "__main__":
    check_access()
