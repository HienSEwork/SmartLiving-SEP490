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
DOCX_FILE = os.path.join(DOCS_DIR, "Report4_Software Design Document.docx")
FOLDER_ID = "1fw2TcCtIvIUQ7TxUCjerNgIQ08bqoAj"

def sync():
    if not os.path.exists(DOCX_FILE):
        print(f"Error: {DOCX_FILE} not found!")
        return

    print(f"File to sync: {DOCX_FILE} ({os.path.getsize(DOCX_FILE)/(1024*1024):.2f} MB)")
    print(f"Checking Google Drive folder {FOLDER_ID}...")

    try:
        # Check folder access
        folder = drive.files().get(fileId=FOLDER_ID, fields='id, name').execute()
        print(f"Google Drive folder accessible: '{folder.get('name')}' [{FOLDER_ID}]")
    except Exception as e:
        print(f"\n[CHƯA CÓ QUYỀN TRUY CẬP GOOGLE DRIVE]:\n{e}")
        print("\n-> Bạn hãy mở Google Drive -> Folder 'Report' (hoặc file 'Report4_Software Design Document')")
        print("-> Bấm 'Chia sẻ' (Share) và thêm email:")
        print("   smartliving-mcp@sep490-510403.iam.gserviceaccount.com (quyền Editor)\n")
        return

    # Check if Report4 file already exists in folder
    q = f"'{FOLDER_ID}' in parents and name contains 'Report4' and trashed = false"
    res = drive.files().list(q=q, fields='files(id, name, mimeType)').execute()
    files = res.get('files', [])

    media = MediaFileUpload(
        DOCX_FILE, 
        mimetype='application/vnd.openxmlformats-officedocument.wordprocessingml.document',
        resumable=True
    )

    if files:
        target_file = files[0]
        file_id = target_file['id']
        print(f"Found existing file on Drive: '{target_file['name']}' [{file_id}]")
        print("Updating file on Google Drive...")
        updated = drive.files().update(
            fileId=file_id,
            media_body=media,
            fields='id, name, webViewLink'
        ).execute()
        print(f"[SUCCESS] Updated successfully! Link: {updated.get('webViewLink')}")
    else:
        print("Creating new file in folder...")
        file_metadata = {
            'name': 'Report4_Software Design Document.docx',
            'parents': [FOLDER_ID]
        }
        created = drive.files().create(
            body=file_metadata,
            media_body=media,
            fields='id, name, webViewLink'
        ).execute()
        print(f"[SUCCESS] Created successfully! Link: {created.get('webViewLink')}")

if __name__ == "__main__":
    sync()
