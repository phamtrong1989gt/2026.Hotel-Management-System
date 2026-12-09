using System.Globalization;
using System.Text;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Đọc tệp nhập danh sách khách (F-06-13 R-06-13-4): CSV UTF-8 (dấu phẩy, ngoặc kép kiểu RFC 4180, dòng đầu là ĐÚNG 9 tên cột theo thứ tự) hoặc xlsx qua bộ đọc Excel CỦA LÕI
/// (<see cref="IExcelImportService"/> — tìm dòng tiêu đề theo tên cột, bỏ dòng chú thích / ví dụ của mẫu). Sai mẫu cả tệp ⇒ lý do; không ghi gì. Mỗi lần đọc dựng lại từ byte của tệp tạm
/// — Xem trước và Áp dụng dùng CHUNG bộ đọc này (lessons #15).
/// </summary>
public sealed class ReservationGuestImportReader
{
    private static readonly UTF8Encoding _strictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private readonly IExcelImportService _excel;

    /// <summary>Hàm làm gì: khởi tạo bộ đọc.</summary>
    /// <param name="excel">Bộ đọc xlsx của lõi.</param>
    public ReservationGuestImportReader(IExcelImportService excel) => _excel = excel;

    /// <summary>Hàm làm gì: dựng spec cột của lõi cho tệp mẫu xlsx / bộ đọc xlsx (9 cột, không cột bắt buộc ở mức tệp — kiểm ô ở mức dòng).</summary>
    /// <returns>Spec.</returns>
    public static ImportSpec Spec() => new()
    {
        SheetName = "DanhSachKhach",
        TemplateFileName = "mau-nhap-danh-sach-khach",
        MaxRows = ReservationBatchRules.ImportMaxRows,
        Notes = ["Mỗi dòng điền ĐÚNG MỘT trong hai cột Mã phòng / Thứ tự phòng-đơn.", "Ngày sinh dd/MM/yyyy; Giờ vào dd/MM/yyyy HH:mm (giờ Việt Nam).", "Cột Số giấy tờ định dạng Văn bản (Text) để giữ số 0 đầu."],
        Columns =
        [
            Column("Mã phòng", nameof(ReservationGuestImportLine.RoomCode), "101", CellKind.Text),
            Column("Thứ tự phòng-đơn", nameof(ReservationGuestImportLine.RoomOrder), "", CellKind.Text),
            Column("Họ tên", nameof(ReservationGuestImportLine.FullName), "Nguyễn Văn A", CellKind.Text),
            Column("Giới tính", nameof(ReservationGuestImportLine.Sex), "Nam", CellKind.Text),
            Column("Quốc tịch", nameof(ReservationGuestImportLine.Nationality), "VN", CellKind.Text),
            Column("Số giấy tờ", nameof(ReservationGuestImportLine.IdentificationCard), "", CellKind.Text),
            Column("Loại giấy tờ", nameof(ReservationGuestImportLine.IdentificationType), "0", CellKind.Text),
            Column("Ngày sinh", nameof(ReservationGuestImportLine.Birthday), "01/01/1990", CellKind.Day),
            Column("Giờ vào", nameof(ReservationGuestImportLine.CheckInTime), "", CellKind.Time),
        ],
    };

    /// <summary>Kiểu đọc ô xlsx của cột.</summary>
    private enum CellKind
    {
        Text,
        Day,
        Time,
    }

    private static ImportColumn Column(string header, string property, string example, CellKind kind) => new()
    {
        Header = header, Property = property, Example = example,
        CellResolver = (cell, _) => Task.FromResult<(object?, string?)>((CellText(cell, kind), null)),   // không trả lỗi: lỗi ô kiểm ở mức dòng (R-06-13-7), dòng không bị lõi bỏ
    };

    /// <summary>
    /// Hàm làm gì: chữ của ô xlsx theo GIÁ TRỊ THÔ (<see cref="ImportCell.Value"/> — review R3 major 3, A-146) thay vì chữ hiển thị: ô ngày thật (DateTime, hoặc số sê-ri mà EPPlus nạp kèm chữ hiển thị là ngày) ⇒ dd/MM/yyyy (Giờ vào: dd/MM/yyyy HH:mm, làm tròn phút)
    /// bất kể định dạng hiển thị của máy (m/d/yyyy không bị đọc đảo ngày / tháng); ô số nguyên ⇒ đủ chữ số (không «1.09E+11», không «101.00»); còn lại ⇒ chữ hiển thị.
    /// </summary>
    /// <param name="cell">Ô.</param>
    /// <param name="kind">Kiểu cột.</param>
    /// <returns>Chữ của ô.</returns>
    private static string CellText(ImportCell cell, CellKind kind) => cell.Value switch
    {
        DateTime day when kind == CellKind.Day => day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        DateTime time when kind == CellKind.Time => RoundToMinute(time).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
        // EPPlus nạp ô ngày từ tệp thành SỐ sê-ri (double) kèm chữ hiển thị là ngày ⇒ chữ KHÔNG phải số thì đó là ô ngày thật; chữ là số (vd «1990») giữ nguyên để kiểm ô báo sai
        double serial when kind != CellKind.Text && serial is > 0 and < 2958466 && !double.TryParse(cell.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out _)
            => kind == CellKind.Day
                ? DateTime.FromOADate(serial).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                : RoundToMinute(DateTime.FromOADate(serial)).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
        double number when kind == CellKind.Text && Math.Abs(number) < 1e15 && number == Math.Truncate(number) => number.ToString("0", CultureInfo.InvariantCulture),
        _ => cell.Text,
    };

    private static DateTime RoundToMinute(DateTime time)
        => new((time.Ticks + TimeSpan.TicksPerMinute / 2) / TimeSpan.TicksPerMinute * TimeSpan.TicksPerMinute, time.Kind);

    /// <summary>Hàm làm gì: nội dung tệp mẫu CSV UTF-8 (có BOM để Excel mở đúng dấu): dòng tiêu đề + một dòng ví dụ.</summary>
    /// <returns>Byte của tệp.</returns>
    public static byte[] CsvTemplate()
    {
        var text = string.Join(",", ReservationBatchRules.ImportHeaders) + "\r\n101,,Nguyễn Văn A,Nam,VN,,,01/01/1990,\r\n";
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text)];
    }

    /// <summary>
    /// Hàm làm gì: đọc mọi dòng dữ liệu. Tham số: nội dung; đuôi tệp (<c>.csv</c> / <c>.xlsx</c>); token huỷ.
    /// Trả về: (các dòng, null) hoặc (null, lý do sai mẫu cả tệp). Tác dụng phụ: không.
    /// </summary>
    /// <param name="content">Nội dung tệp.</param>
    /// <param name="extension">Đuôi tệp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng hoặc lý do.</returns>
    public async Task<(List<ReservationGuestImportLine>? Lines, string? Error)> ReadAsync(byte[] content, string extension, CancellationToken ct)
    {
        if (content.Length == 0)
            return (null, "file rỗng");
        if (content.Length > ReservationBatchRules.ImportMaxBytes)
            return (null, "quá 2 MB");
        (List<ReservationGuestImportLine>? Lines, string? Error) result = string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase) ? await ReadXlsxAsync(content, ct)
            : string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase) ? ReadCsv(content)
            : (null, "chỉ nhận xlsx hoặc csv UTF-8");
        if (result.Lines is { } lines)
        {
            if (lines.Count == 0)
                return (null, "không có dòng dữ liệu");
            if (lines.Count > ReservationBatchRules.ImportMaxRows)
                return (null, $"quá {ReservationBatchRules.ImportMaxRows} dòng");
        }
        return result;
    }

    private async Task<(List<ReservationGuestImportLine>?, string?)> ReadXlsxAsync(byte[] content, CancellationToken ct)
    {
        var lines = new List<ReservationGuestImportLine>();
        using var stream = new MemoryStream(content, writable: false);
        ImportResultDTO outcome;
        try
        {
            outcome = await _excel.ImportAsync<ReservationGuestImportLine>(stream, Spec(), (line, row, _) =>
            {
                line.RowNo = row;   // số dòng Excel hiện (dòng tiêu đề / chú thích tính cả) — «Dòng n» khớp tệp (review R3 minor)
                lines.Add(line);
                return Task.FromResult<string?>(null);
            }, dryRun: false, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, "không phải tệp xlsx hợp lệ");
        }
        if (!string.IsNullOrWhiteSpace(outcome.FileError))
            return (null, outcome.FileError);
        if (outcome.Rows.FirstOrDefault(x => !x.Ok) is { } bad)
            return (null, string.Create(CultureInfo.InvariantCulture, $"dòng {bad.Row}: {bad.Message}"));   // lõi bỏ dòng lỗi khỏi commit ⇒ không để mất dòng trong lặng lẽ
        return (lines.OrderBy(x => x.RowNo).ToList(), null);
    }

    private static (List<ReservationGuestImportLine>?, string?) ReadCsv(byte[] content)
    {
        string text;
        try
        {
            var offset = content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF ? 3 : 0;
            text = _strictUtf8.GetString(content, offset, content.Length - offset);
        }
        catch (DecoderFallbackException)
        {
            return (null, "file CSV không mã hoá UTF-8");
        }

        var records = ParseCsv(text);
        if (records.Count == 0)
            return (null, "thiếu dòng tiêu đề");
        var header = records[0].Select(x => x.Trim()).ToList();
        if (header.Count < ReservationBatchRules.ImportHeaders.Length || !ReservationBatchRules.ImportHeaders.Select((name, i) => string.Equals(header[i], name, StringComparison.OrdinalIgnoreCase)).All(x => x))
            return (null, "thiếu cột hoặc sai tên / thứ tự cột (cần: " + string.Join(", ", ReservationBatchRules.ImportHeaders) + ")");

        var lines = new List<ReservationGuestImportLine>();
        for (var index = 1; index < records.Count; index++)
        {
            var record = records[index];
            if (record.All(string.IsNullOrWhiteSpace))
                continue;
            string? Cell(int i) => i < record.Count && !string.IsNullOrWhiteSpace(record[i]) ? record[i].Trim() : null;
            lines.Add(new ReservationGuestImportLine
            {
                RowNo = index + 1,   // số dòng như Excel hiện khi mở tệp (tiêu đề = dòng 1; dòng trống vẫn tính) — review R3 minor
                RoomCode = Cell(0), RoomOrder = Cell(1), FullName = Cell(2), Sex = Cell(3), Nationality = Cell(4),
                IdentificationCard = Cell(5), IdentificationType = Cell(6), Birthday = Cell(7), CheckInTime = Cell(8),
            });
            if (lines.Count > ReservationBatchRules.ImportMaxRows)
                break;   // đủ để báo «quá 500 dòng», không đọc tiếp
        }
        return (lines, null);
    }

    /// <summary>Tách CSV (dấu phẩy; ô trong ngoặc kép được chứa dấu phẩy / xuống dòng; "" = một dấu ngoặc kép).</summary>
    private static List<List<string>> ParseCsv(string text)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
                continue;
            }
            switch (c)
            {
                case '"' when cell.Length == 0: quoted = true; break;
                case ',': record.Add(cell.ToString()); cell.Clear(); break;
                case '\r': break;
                case '\n': record.Add(cell.ToString()); cell.Clear(); records.Add(record); record = []; break;
                default: cell.Append(c); break;
            }
        }
        if (cell.Length > 0 || record.Count > 0)
        {
            record.Add(cell.ToString());
            records.Add(record);
        }
        return records;
    }
}
