import argparse
import json
import os
import sys

sys.stdout.reconfigure(encoding='utf-8')

from google.oauth2 import service_account
from googleapiclient.discovery import build

KEY_FILE = os.path.join(os.path.dirname(__file__), "..", "config", "google_service_account.json")
SCOPES = [
    "https://www.googleapis.com/auth/drive",
    "https://www.googleapis.com/auth/spreadsheets",
    "https://www.googleapis.com/auth/documents"
]

def get_services():
    creds = service_account.Credentials.from_service_account_file(KEY_FILE, scopes=SCOPES)
    drive = build("drive", "v3", credentials=creds)
    sheets = build("sheets", "v4", credentials=creds)
    docs = build("docs", "v1", credentials=creds)
    return drive, sheets, docs

def list_files():
    drive, _, _ = get_services()
    results = drive.files().list(pageSize=50, fields="files(id, name, mimeType, modifiedTime, webViewLink)").execute()
    files = results.get("files", [])
    print(json.dumps(files, ensure_ascii=False, indent=2))

def read_sheet(spreadsheet_id, range_name="Sheet1!A1:Z100"):
    _, sheets, _ = get_services()
    result = sheets.spreadsheets().values().get(spreadsheetId=spreadsheet_id, range=range_name).execute()
    values = result.get("values", [])
    print(json.dumps(values, ensure_ascii=False, indent=2))

def append_sheet(spreadsheet_id, range_name, rows_json):
    _, sheets, _ = get_services()
    rows = json.loads(rows_json)
    body = {"values": rows}
    result = sheets.spreadsheets().values().append(
        spreadsheetId=spreadsheet_id,
        range=range_name,
        valueInputOption="USER_ENTERED",
        body=body
    ).execute()
    print(f"Updated {result.get('updates', {}).get('updatedRows', 0)} rows.")

def read_doc(document_id):
    _, _, docs = get_services()
    doc = docs.documents().get(documentId=document_id).execute()
    text = ""
    for item in doc.get("body", {}).get("content", []):
        if "paragraph" in item:
            for element in item["paragraph"].get("elements", []):
                text += element.get("textRun", {}).get("content", "")
    print(text)

def append_doc(document_id, text):
    _, _, docs = get_services()
    requests = [
        {
            "insertText": {
                "endOfSegmentLocation": {},
                "text": text
            }
        }
    ]
    docs.documents().batchUpdate(documentId=document_id, body={"requests": requests}).execute()
    print(f"Successfully appended text to doc {document_id}")

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    subparsers = parser.add_subparsers(dest="command")

    subparsers.add_parser("list")

    p_read_sheet = subparsers.add_parser("read_sheet")
    p_read_sheet.add_argument("id")
    p_read_sheet.add_argument("--range", default="A1:Z100")

    p_append_sheet = subparsers.add_parser("append_sheet")
    p_append_sheet.add_argument("id")
    p_append_sheet.add_argument("--range", default="Sheet1!A1")
    p_append_sheet.add_argument("--rows", required=True)

    p_read_doc = subparsers.add_parser("read_doc")
    p_read_doc.add_argument("id")

    p_append_doc = subparsers.add_parser("append_doc")
    p_append_doc.add_argument("id")
    p_append_doc.add_argument("--text", required=True)

    args = parser.parse_args()

    if args.command == "list":
        list_files()
    elif args.command == "read_sheet":
        read_sheet(args.id, args.range)
    elif args.command == "append_sheet":
        append_sheet(args.id, args.range, args.rows)
    elif args.command == "read_doc":
        read_doc(args.id)
    elif args.command == "append_doc":
        append_doc(args.id, args.text)
    else:
        parser.print_help()
