using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>Phiếu thanh toán Folio (F-08-07): cùng nội dung với khung xem trước của hộp phiếu; mọi số tiền do máy chủ tính sẵn trong thân phiếu.</summary>
    /// <param name="body">Thân phiếu của Folio và trang đang chọn.</param>
    /// <returns>Chứng từ A4 dọc.</returns>
    public static ReportDocument Receipt(FolioReceiptBodyDTO body)
    {
        ArgumentNullException.ThrowIfNull(body);
        var manyPages = body.Sections.Count > 1;
        var folio = body.FolioLabel.StartsWith("FOLIO ", StringComparison.Ordinal) ? body.FolioLabel[6..] : body.FolioLabel;
        var info = new List<ReportInfo>
        {
            new("Khách sạn", body.HotelName),
            new("Đặt phòng", body.BookingReference),
            new("Người đặt", body.OrdererFullName),
            new("Folio", folio),
            new("Nhận", Moment(body.CheckInTime)),
            new("Trả", Moment(body.CheckOutTime)),
            new("Trang", body.Page?.ToString() ?? "Tất cả trang"),
            new("In lúc", Moment(body.PrintedAt)),
        };

        foreach (var section in body.Sections.Where(section => section.Info is not null))
        {
            var suffix = manyPages ? $" (trang {section.Page})" : string.Empty;
            var guest = section.Info!;
            (string Label, string? Value)[] lines =
            [
                ("Tên người nhận", guest.ReceiverName), ("Địa chỉ", guest.ReceiverAddress), ("Mã số thuế", guest.ReceiverTaxCode),
                ("Điện thoại", guest.ReceiverPhone), ("Email", guest.ReceiverEmail), ("Ghi chú", guest.Note),
            ];
            info.AddRange(lines.Where(line => !string.IsNullOrWhiteSpace(line.Value)).Select(line => new ReportInfo(line.Label + suffix, line.Value!.Trim())));
        }

        // MỘT bảng cho cả phiếu (nhiều trang bill / nhiều loại dịch vụ vẫn trong trần số bảng của mẫu chung): tên trang, tên nhóm và dòng cộng là dòng in đậm.
        var rows = new List<ReportTableRow>();
        foreach (var section in body.Sections)
        {
            if (manyPages) rows.Add(Heading($"TRANG {section.Page}"));
            foreach (var group in section.Groups)
            {
                rows.Add(Heading(group.ServiceTypeName));
                foreach (var line in group.Lines)
                {
                    rows.Add(new ReportTableRow(
                    [
                        ReportValueText.Of(line.DateSystem, "dd/MM/yyyy"), line.ServiceName, Count(line.Quantity), Money(line.Price),
                        Money(line.TotalDiscount), Money(line.TotalService), Money(line.TotalTax), Money(line.Total),
                    ]));
                    rows.AddRange(line.Items.Select(item => new ReportTableRow(
                        [string.Empty, $"— {item.ProductName}", Count(item.Quantity), Money(item.Price), string.Empty, string.Empty, string.Empty, Money(item.Total)])));
                }

                rows.Add(Sum("Tổng nhóm", group.Total));
            }

            if (manyPages)
                rows.AddRange(
                [
                    Sum($"Tổng tiền dịch vụ (trang {section.Page})", section.ServiceTotal), Sum($"Đã thanh toán (trang {section.Page})", section.PaidTotal),
                    Sum($"Công nợ đối tác (trang {section.Page})", section.ReceivableTotal), Sum($"Còn lại (trang {section.Page})", section.Balance),
                ]);
        }

        var table = new ReportTable(
            [
                new ReportTableColumn("Ngày", 1.3f, ReportColumnAlign.Center), new ReportTableColumn("Dịch vụ", 2.6f), new ReportTableColumn("SL", 0.7f, ReportColumnAlign.Right),
                new ReportTableColumn("Giá", 1.3f, ReportColumnAlign.Right), new ReportTableColumn("CK", 1, ReportColumnAlign.Right), new ReportTableColumn("Phí", 1, ReportColumnAlign.Right),
                new ReportTableColumn("Thuế", 1, ReportColumnAlign.Right), new ReportTableColumn("Tổng", 1.4f, ReportColumnAlign.Right),
            ],
            rows);

        // Đầu trang ở đây chỉ là DỰ PHÒNG (tên khách sạn từ thân phiếu) cho bản dựng thuần / test; bản in thật do PmsReportPrinter thay bằng đầu trang của khách sạn đang chọn (A-226).
        return new ReportDocument(HotelHeader(body.HotelName, null, null, null), body.Title)
        {
            Subtitle = body.Disclaimer,
            FontSize = 9,
            Info = info,
            Tables = [table],
            Totals =
            [
                new ReportTotal("Tổng tiền dịch vụ", Money(body.ServiceTotal)), new ReportTotal("Đã thanh toán", Money(body.PaidTotal)),
                new ReportTotal("Công nợ đối tác", Money(body.ReceivableTotal)), new ReportTotal("Còn lại", Money(body.Balance), Bold: true),
            ],
        };

        static ReportTableRow Heading(string text) => new([string.Empty, text, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty], Bold: true);

        static ReportTableRow Sum(string label, decimal value) => new([string.Empty, label, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, Money(value)], Bold: true);
    }

    /// <summary>Tiền VND không số lẻ, dấu chấm hàng nghìn.</summary>
    private static string Money(decimal value) => ReportValueText.Of(value, "#,0");

    /// <summary>Số lượng giữ tối đa 3 số lẻ.</summary>
    private static string Count(decimal value) => ReportValueText.Of(value, "#,0.###");

    /// <summary>Ngày giờ «dd/MM/yyyy HH:mm»; trống ⇒ gạch.</summary>
    private static string Moment(DateTime? value) => value is { } moment ? ReportValueText.Of(moment, "dd/MM/yyyy HH:mm") : "—";
}
