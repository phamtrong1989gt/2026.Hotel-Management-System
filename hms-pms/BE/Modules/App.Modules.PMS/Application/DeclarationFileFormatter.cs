using System.Globalization;
using System.Text;
using System.Xml;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ chuyển đổi định dạng MẶC ĐỊNH (chạy thử — R-07-02-11, 12; lược đồ của cổng chưa có, OQ-M07-001): XML UTF-8, gốc <c>KhaiBaoLuuTru</c>, mỗi khách một <c>Khach</c> gồm đúng năm phần tử
/// <c>HoTen</c>, <c>QuocTich</c>, <c>SoGiayTo</c>, <c>LoaiGiayTo</c>, <c>NgayDen</c> (yyyy-MM-dd). Ký tự đặc biệt được mã hoá bởi <see cref="XmlWriter"/>. Thay bộ khác chỉ đổi nội dung + đuôi (R-07-02-10).
/// </summary>
public static class DeclarationFileFormatter
{
    /// <summary>Mã bộ chuyển đổi ghi ở <c>StayDeclarationExport.FormatCode</c> (cột NOT NULL; cấu hình trống = bộ này).</summary>
    public const string DefaultFormatCode = "DEFAULT";

    /// <summary>Đuôi file của bộ mặc định.</summary>
    public const string Extension = "xml";

    /// <summary>
    /// Hàm làm gì: dựng nội dung file từ các dòng khai báo. Tham số: <paramref name="lines"/> — các dòng theo thứ tự lô. Trả về: byte UTF-8 (không BOM). Tác dụng phụ: không.
    /// </summary>
    /// <param name="lines">Các dòng khai báo.</param>
    /// <returns>Nội dung file.</returns>
    public static byte[] Build(IReadOnlyList<DeclarationExportLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true };
        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartDocument();
            writer.WriteStartElement("KhaiBaoLuuTru");
            foreach (var line in lines)
            {
                writer.WriteStartElement("Khach");
                writer.WriteElementString("HoTen", line.FullName);
                writer.WriteElementString("QuocTich", line.Nationality);
                writer.WriteElementString("SoGiayTo", line.IdNumber);
                writer.WriteElementString("LoaiGiayTo", line.IdTypeName);
                writer.WriteElementString("NgayDen", line.ArrivedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Hàm làm gì: tên file của lô (R-07-02-14): <c>KhaiBaoLuuTru_&lt;HotelId&gt;_&lt;yyyyMMdd_HHmmss&gt;_&lt;mã lô&gt;.xml</c> — thêm mã lô để nhiều lô trong cùng giây không trùng tên [AI-PROPOSED]; không dữ liệu cá nhân.
    /// Tham số: khách sạn; thời điểm tạo; mã lô. Trả về: tên file. Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="createdAt">Thời điểm tạo file.</param>
    /// <param name="batchId">Mã lô.</param>
    /// <returns>Tên file.</returns>
    public static string FileName(int hotelId, DateTime createdAt, int batchId)
        => string.Create(CultureInfo.InvariantCulture, $"KhaiBaoLuuTru_{hotelId}_{createdAt:yyyyMMdd_HHmmss}_{batchId}.{Extension}");

    /// <summary>
    /// Hàm làm gì: chuỗi chỉ gồm ký tự hợp lệ của XML 1.0 (A-130 mục 4): từng ký tự qua <see cref="XmlConvert.IsXmlChar"/>, cặp đại diện (surrogate) phải ĐỦ cặp — surrogate lẻ là không hợp lệ.
    /// Tham số: chuỗi (null / rỗng = hợp lệ). Trả về: true khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Chuỗi cần kiểm.</param>
    /// <returns>Hợp lệ.</returns>
    public static bool IsValidXmlText(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= text.Length || !XmlConvert.IsXmlSurrogatePair(text[i + 1], c)) return false;
                i++;
                continue;
            }

            if (!XmlConvert.IsXmlChar(c)) return false;   // gồm cả surrogate THẤP đứng lẻ
        }

        return true;
    }

    /// <summary>Hàm làm gì: mọi trường của MỘT dòng khai báo hợp lệ XML (<see cref="IsValidXmlText"/>). Tham số: dòng. Trả về: true khi hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="line">Dòng khai báo.</param>
    /// <returns>Hợp lệ.</returns>
    public static bool IsValidLine(DeclarationExportLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return IsValidXmlText(line.FullName) && IsValidXmlText(line.Nationality) && IsValidXmlText(line.IdNumber) && IsValidXmlText(line.IdTypeName);
    }
}
