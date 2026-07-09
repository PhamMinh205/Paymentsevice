using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Services.Reports;

public interface IDocumentExportService
{
    Task<byte[]> ExportExcelAsync(string userId, DateTime? from, DateTime? to);
    Task<byte[]> ExportPdfAsync(string userId, DateTime? from, DateTime? to);
}

public class DocumentExportService : IDocumentExportService
{
    private readonly PaymentDbContext _db;
    public DocumentExportService(PaymentDbContext db) => _db = db;

    public async Task<byte[]> ExportExcelAsync(string userId, DateTime? from, DateTime? to)
    {
        var items = await Query(userId, from, to).OrderBy(item => item.TransactionDate).ToListAsync();
        var xml = new StringBuilder();
        xml.Append("""<?xml version="1.0" encoding="utf-8"?><?mso-application progid="Excel.Sheet"?>""");
        xml.Append("""<Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet"><Worksheet ss:Name="Giao dịch"><Table>""");
        AddRow(xml, ["Ngày", "Loại", "Danh mục", "Ví", "Số tiền", "Mô tả", "Ghi chú"], true);
        foreach (var item in items)
            AddRow(xml, [
                item.TransactionDate.ToString("dd/MM/yyyy"),
                item.Category?.Type == CategoryType.Income ? "Thu" : "Chi",
                item.Category?.Name ?? "",
                item.Wallet?.Name ?? "",
                item.Amount.ToString("0.##", CultureInfo.InvariantCulture),
                item.Description,
                item.Note ?? ""
            ], false);
        xml.Append("</Table></Worksheet></Workbook>");
        return Encoding.UTF8.GetBytes(xml.ToString());
    }

    public async Task<byte[]> ExportPdfAsync(string userId, DateTime? from, DateTime? to)
    {
        var items = await Query(userId, from, to).OrderByDescending(item => item.TransactionDate).Take(80).ToListAsync();
        var income = items.Where(item => item.Category?.Type == CategoryType.Income).Sum(item => item.Amount);
        var expense = items.Where(item => item.Category?.Type == CategoryType.Expense).Sum(item => item.Amount);
        var lines = new List<string>
        {
            "MONYX - BAO CAO THU CHI",
            $"Thoi gian: {(from?.ToString("dd/MM/yyyy") ?? "dau ky")} - {(to?.ToString("dd/MM/yyyy") ?? DateTime.Today.ToString("dd/MM/yyyy"))}",
            $"Tong thu: {income:N0} VND    Tong chi: {expense:N0} VND    Chenh lech: {income - expense:N0} VND",
            new string('-', 86)
        };
        lines.AddRange(items.Select(item =>
            $"{item.TransactionDate:dd/MM/yyyy} | {(item.Category?.Type == CategoryType.Income ? "THU" : "CHI"),3} | {Trim(item.Description, 32),-32} | {item.Amount,14:N0} VND"));
        return BuildSimplePdf(lines);
    }

    private IQueryable<Transaction> Query(string userId, DateTime? from, DateTime? to)
    {
        var query = _db.Transactions.AsNoTracking().Include(item => item.Category).Include(item => item.Wallet)
            .Where(item => item.UserId == userId);
        if (from.HasValue) query = query.Where(item => item.TransactionDate >= from.Value);
        if (to.HasValue) query = query.Where(item => item.TransactionDate < to.Value.Date.AddDays(1));
        return query;
    }

    private static void AddRow(StringBuilder xml, IEnumerable<string> values, bool header)
    {
        xml.Append("<Row>");
        foreach (var value in values)
        {
            var type = decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out _) && !header ? "Number" : "String";
            xml.Append($"<Cell><Data ss:Type=\"{type}\">{System.Security.SecurityElement.Escape(value)}</Data></Cell>");
        }
        xml.Append("</Row>");
    }

    private static byte[] BuildSimplePdf(IReadOnlyList<string> lines)
    {
        var content = new StringBuilder("BT /F1 10 Tf 40 800 Td 12 TL ");
        foreach (var line in lines.Take(58))
            content.Append($"({EscapePdf(line)}) Tj T* ");
        content.Append("ET");
        var stream = Encoding.ASCII.GetBytes(content.ToString());
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>",
            $"<< /Length {stream.Length} >>\nstream\n{content}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>"
        };
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int> { 0 };
        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
            pdf.Append($"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }
        var xref = Encoding.ASCII.GetByteCount(pdf.ToString());
        pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        for (var index = 1; index < offsets.Count; index++) pdf.Append($"{offsets[index]:D10} 00000 n \n");
        pdf.Append($"trailer << /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    private static string EscapePdf(string value) => value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    private static string Trim(string value, int length) => value.Length <= length ? value : value[..(length - 3)] + "...";
}
