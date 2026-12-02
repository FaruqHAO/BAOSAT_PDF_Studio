namespace BaosatPdf;

public sealed record PdfOperation(string Id, string Name, string Group, string Route, string Fields = "");

public static class Operations
{
    public static readonly PdfOperation[] All =
    [
        new("html-to-pdf", "HTML to PDF", "Convert", "forms/chromium/convert/html", "paperWidth,paperHeight,landscape"),
        new("url-to-pdf", "URL to PDF", "Convert", "forms/chromium/convert/url", "url,paperWidth,paperHeight"),
        new("markdown-to-pdf", "Markdown to PDF", "Convert", "forms/chromium/convert/markdown"),
        new("office-to-pdf", "Office to PDF", "Convert", "forms/libreoffice/convert"),
        new("screenshot-url", "Website screenshot", "Screenshots", "forms/chromium/screenshot/url", "url,format"),
        new("screenshot-html", "HTML screenshot", "Screenshots", "forms/chromium/screenshot/html", "format"),
        new("screenshot-markdown", "Markdown screenshot", "Screenshots", "forms/chromium/screenshot/markdown", "format"),
        Pdf("pipe", "Run PDF stages", "Pages", "stages"),
        Pdf("merge", "Merge PDFs", "Pages"),
        Pdf("split", "Split PDF", "Pages"),
        Pdf("select", "Select pages", "Pages", "pages"),
        Pdf("delete", "Delete pages", "Pages", "pages"),
        Pdf("insert", "Insert pages", "Pages"),
        Pdf("compose", "Compose pages", "Pages"),
        Pdf("rotate", "Rotate pages", "Pages", "pages,angle"),
        Pdf("stamp-text", "Stamp text", "Edit", "text,x,y"),
        Pdf("stamp-image", "Stamp image", "Edit"),
        Pdf("stamp-pdf", "Stamp PDF", "Edit"),
        Pdf("redact", "Redact regions", "Edit"),
        Pdf("set-metadata", "Set metadata", "Edit"),
        Pdf("clear-metadata", "Clear metadata", "Edit"),
        Pdf("set-bookmarks", "Set bookmarks", "Edit"),
        Pdf("set-form", "Fill forms", "Edit"),
        Pdf("flatten-form", "Flatten forms", "Edit"),
        Pdf("attach", "Embed attachments", "Edit"),
        Pdf("detach", "Remove attachments", "Edit"),
        Pdf("info", "Document info", "Inspect"),
        Pdf("metadata", "Read metadata", "Inspect"),
        Pdf("bookmarks", "Read bookmarks", "Inspect"),
        Pdf("attachments", "List attachments", "Inspect"),
        Pdf("form", "Read form fields", "Inspect"),
        Pdf("extract-attachments", "Extract attachments", "Inspect"),
        Pdf("extract-text", "Extract text", "Inspect"),
        Pdf("render", "Render pages", "Output"),
        Pdf("optimize", "Optimize PDF", "Output"),
        Pdf("convert-colors", "Convert colors", "Output"),
        Pdf("flatten-transparency", "Flatten transparency", "Output"),
        Pdf("autotag", "Add accessibility tags", "Output"),
        Pdf("validate", "Validate conformance", "Output"),
        Pdf("remediate", "Remediate conformance", "Output"),
        Pdf("encrypt", "Encrypt PDF", "Security"),
        Pdf("decrypt", "Decrypt PDF", "Security", "password"),
        Pdf("sign", "Sign PDF", "Security"),
        Pdf("timestamp", "Timestamp PDF", "Security", "timestampUrl")
    ];

    public static readonly IReadOnlyDictionary<string, PdfOperation> ById =
        All.ToDictionary(operation => operation.Id, StringComparer.Ordinal);

    private static PdfOperation Pdf(string id, string name, string group, string fields = "") =>
        new(id, name, group, "forms/pdf/" + id, fields);
}
