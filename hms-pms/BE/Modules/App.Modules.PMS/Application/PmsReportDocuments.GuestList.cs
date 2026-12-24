using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>Danh sách khách lưu trú giao cơ quan công an (F-07-07): cùng cột, dòng tổng và hai ô ký với bản in trên hộp. CÓ dữ liệu cá nhân — chỉ dựng trong yêu cầu, không lưu.</summary>
    /// <param name="data">Dữ liệu bản in (máy chủ đã ghi nhật ký).</param>
    /// <returns>Chứng từ A4 ngang.</returns>
    public static ReportDocument GuestList(DeclarationGuestListPrintDTO data)
    {
        ArgumentNullException.ThrowIfNull(data);
        static string Day(DateOnly? day) => ReportValueText.Of(day, "dd/MM/yyyy");

        var table = new ReportTable(
            [
                new ReportTableColumn("STT", 0.6f, ReportColumnAlign.Right), new ReportTableColumn("Họ và tên", 2), new ReportTableColumn("Giới tính", 0.8f, ReportColumnAlign.Center),
                new ReportTableColumn("Ngày sinh", 1.1f, ReportColumnAlign.Center), new ReportTableColumn("Quốc tịch", 1.1f), new ReportTableColumn("Loại và số giấy tờ", 2),
                new ReportTableColumn("Địa chỉ", 2.4f), new ReportTableColumn("Số phòng", 0.8f, ReportColumnAlign.Center), new ReportTableColumn("Ngày đến", 1.1f, ReportColumnAlign.Center),
                new ReportTableColumn("Ngày đi", 1.1f, ReportColumnAlign.Center), new ReportTableColumn("Trạng thái khai báo", 1.3f),
            ],
            [.. data.Rows.Select(row => new ReportTableRow(
            [
                row.Sequence.ToString(), row.FullName, row.Sex ?? string.Empty, Day(row.Birthday), row.NationalityName ?? string.Empty, row.IdentificationText ?? string.Empty,
                row.Address ?? string.Empty, row.RoomCode ?? string.Empty, Day(row.ArrivalDate),
                row.DepartureIsPlanned && row.DepartureDate is not null ? $"{Day(row.DepartureDate)} (dự kiến)" : Day(row.DepartureDate), row.DeclarationStatusText,
            ]))]);

        // Đầu trang ở đây chỉ là DỰ PHÒNG (tên · địa chỉ · MST từ dữ liệu bản in) cho bản dựng thuần / test; bản in thật do PmsReportPrinter thay bằng đầu trang của khách sạn đang chọn,
        // đúng quy tắc «tiêu đề công ty 1 / 2» như mọi bản in khác (A-226).
        return new ReportDocument(HotelHeader(data.HotelName, data.HotelAddress, null, null, data.HotelTaxCode), "DANH SÁCH KHÁCH LƯU TRÚ")
        {
            Subtitle = $"Từ {Day(data.FromDate)} đến {Day(data.ToDate)} · In lúc {ReportValueText.Of(data.PrintedAt, "dd/MM/yyyy HH:mm")} · Người lập: {data.PreparedBy}",
            Landscape = true,
            FontSize = 8,
            Tables = [table],
            Totals = [new ReportTotal("Tổng số khách", data.Rows.Count.ToString(), Bold: true)],
            Signatures = ["Người lập", "Đại diện khách sạn"],
        };
    }
}
