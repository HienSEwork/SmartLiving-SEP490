namespace SmartLiving.Tests;

/// <summary>Smallest files that pass the content check of the uploads (BR-08): signature at the start, ending at the end.</summary>
internal static class SampleFiles
{
    /// <summary>A 1x1 PNG (signature, IHDR, IDAT, IEND).</summary>
    public static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgYGD4DwABBAEAwS2OUAAAAABJRU5ErkJggg==");

    public static readonly byte[] Pdf = Document("test document");

    /// <summary>A minimal PDF whose comment line says what it is, so two documents differ.</summary>
    public static byte[] Document(string label) => System.Text.Encoding.ASCII.GetBytes(
        $"%PDF-1.7\n%{label}\n1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n" +
        "2 0 obj << /Type /Pages /Kids [] /Count 0 >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF\n");

    /// <summary>Starts like a PDF but is only text: a forged header must not pass.</summary>
    public static readonly byte[] ForgedPdf = "%PDF-1.7\n<html><script>alert(1)</script></html>\n"u8.ToArray();
}
