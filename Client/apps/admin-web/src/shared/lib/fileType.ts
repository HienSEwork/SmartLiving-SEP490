/**
 * BR-08 on the client: what a picked file really is, read from its bytes (mirror of the server's FileSignature).
 * The browser sets `file.type` from the extension, so a document renamed to `cccd.jpg` passes that check; this one
 * does not. The server checks the content again and stays the authority.
 */
export type DetectedType = "image/jpeg" | "image/png" | "image/webp" | "application/pdf";

const HEAD = 16;
const TAIL = 1024;

const contains = (bytes: Uint8Array, text: string) => {
  const needle = Array.from(text, (c) => c.charCodeAt(0));
  for (let i = 0; i + needle.length <= bytes.length; i++) {
    if (needle.every((value, k) => bytes[i + k] === value)) return true;
  }
  return false;
};

export async function detectFileType(file: Blob): Promise<DetectedType | null> {
  const head = new Uint8Array(await file.slice(0, HEAD).arrayBuffer());
  const tail = new Uint8Array(await file.slice(Math.max(0, file.size - TAIL)).arrayBuffer());
  const at = (offset: number, ...values: number[]) => values.every((value, k) => head[offset + k] === value);
  const text = (offset: number, value: string) => at(offset, ...Array.from(value, (c) => c.charCodeAt(0)));

  if (head.length >= 4 && at(0, 0xff, 0xd8, 0xff) && head[3] >= 0xc0 && head[3] <= 0xfe && head[3] !== 0xd8 && head[3] !== 0xd9) {
    return "image/jpeg";
  }
  if (head.length >= 16 && at(0, 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a) && text(12, "IHDR") && contains(tail, "IEND")) {
    return "image/png";
  }
  if (head.length >= 16 && text(0, "RIFF") && text(8, "WEBP") && text(12, "VP8") && " LX".includes(String.fromCharCode(head[15]))) {
    return "image/webp";
  }
  if (head.length >= 5 && text(0, "%PDF-") && contains(tail, "%%EOF")) {
    return "application/pdf";
  }
  return null;
}

/** True when the content of the file is one of the allowed types, whatever its name says. */
export async function hasAllowedContent(file: Blob, allowed: readonly string[]): Promise<boolean> {
  const type = await detectFileType(file);
  return type !== null && allowed.includes(type);
}
