using PTCore.Modules.Identity.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>Đổi dữ liệu bản in của ba nhóm báo cáo thành chứng từ PDF. Cột lấy từ <c>export.json</c> nên PDF và Excel cùng cột, cùng nhãn.</summary>
public static partial class PmsReportDocuments
{
    private static ReportDocument Start(
        string reportName, string hotelName, string? address, string? title1, string? title2, string filterText, DateTime dataAt, MinApplicationUserDTO? user, int userId,
        List<ReportTable> tables, IEnumerable<string>? notes = null)
    {
        // Dòng «Điều kiện lọc» LUÔN có (không lọc gì ⇒ «Tất cả»): bản riêng của khách sạn gắn dòng thông tin theo thứ tự với nhãn là chữ cố định, bỏ dòng này thì «Số liệu lúc»
        // nằm dưới nhãn «Điều kiện lọc». Báo cáo không có ô lọc nào được nhập (vd Tiền cọc nhận trước khi để trống ô tìm) trước đây mất dòng này.
        var info = new List<ReportInfo>
        {
            new("Điều kiện lọc", string.IsNullOrWhiteSpace(filterText) ? "Tất cả" : filterText),
            new("Số liệu lúc", ReportValueText.Of(dataAt, "dd/MM/yyyy HH:mm")),
            new("Người thực hiện", string.IsNullOrWhiteSpace(user?.DisplayName) ? userId.ToString() : user.DisplayName),
        };

        return new ReportDocument(HotelHeader(hotelName, address, title1, title2), reportName.ToUpperInvariant())
        {
            Info = info,
            Tables = tables,
            Notes = [.. notes ?? []],
        }.FitToPage();
    }

    private static ReportTable Pairs(string title, params (string Label, string Value)[] rows) => new(
        [new ReportTableColumn("Chỉ tiêu", 3), new ReportTableColumn("Giá trị", 2, ReportColumnAlign.Right)],
        [.. rows.Select(row => new ReportTableRow([row.Label, row.Value]))],
        title);

    /// <summary>Nới một cột số ngắn mà tiêu đề dài: bộ dựng bảng của lõi chia bề rộng theo số liệu nên tiêu đề như «Tỷ lệ (%)» bị ngắt giữa dấu ngoặc.</summary>
    private static ReportTable Widen(ReportTable table, string column, float weight)
        => table with { Columns = [.. table.Columns.Select(x => x.Title == column ? x with { Weight = Math.Max(x.Weight, weight) } : x)] };

    private static InvalidOperationException NoData() => new("Bản in không có dữ liệu.");
}
