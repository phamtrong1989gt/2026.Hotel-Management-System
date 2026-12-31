using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportDocuments
{
    /// <summary>
    /// Phiếu thanh toán đưa cho khách (F-08-07, dev 2026-12-28): cùng nội dung với khung xem trước của hộp phiếu; mọi con số không âm và do máy chủ tính sẵn trong thân phiếu (<see cref="FolioReceiptBuilder"/>).
    /// Hai bảng LUÔN có và đúng thứ tự (dịch vụ, thanh toán); cột chỉ hiện khi có số giữ <see cref="ReportTableColumn.Slot"/> để bản riêng của khách sạn không trôi cột.
    /// </summary>
    /// <param name="body">Thân phiếu của Folio và trang đang chọn.</param>
    /// <returns>Chứng từ A4 dọc.</returns>
    public static ReportDocument Receipt(FolioReceiptBodyDTO body)
    {
        ArgumentNullException.ThrowIfNull(body);

        // Đầu trang ở đây chỉ là DỰ PHÒNG (tên khách sạn từ thân phiếu) cho bản dựng thuần / test; bản in thật do PmsReportPrinter thay bằng đầu trang của khách sạn đang chọn (A-226).
        return new ReportDocument(HotelHeader(body.HotelName, null, null, null), body.Title)
        {
            Subtitle = $"{body.Disclaimer} · In lúc {Moment(body.PrintedAt)}",
            FontSize = 9,
            Info = ReceiptInfo(body),
            Tables = [ReceiptServices(body), ReceiptPayments(body)],
            Totals = [.. body.Totals.Select(x => new ReportTotal(FolioReceiptTotalKeys.Label(x.Key), Money(x.Amount), x.Strong))],
            Notes = ReceiptTaxNote(body.ServiceFeeAmount, body.TaxAmount) is { } note ? [note] : [],
            Signatures = ["Khách hàng", "Thu ngân"],
        };
    }

    /// <summary>
    /// Bốn mục cố định (R-08-07-6), rồi các mục chỉ in khi có: người đặt khác khách hàng, trang (khi in một phần), thông tin khách của từng trang (R-08-07-7).
    /// Khung này xếp hai mục một hàng và mỗi hàng chiếm chỗ của hơn hai dòng bảng: thêm mục là bill ngắn lại sang trang hai chỉ có ô ký (dev 2026-12-31 «cho gọn một trang»), nên giờ in nằm ở dòng phụ dưới tên phiếu.
    /// </summary>
    private static List<ReportInfo> ReceiptInfo(FolioReceiptBodyDTO body)
    {
        var info = new List<ReportInfo>
        {
            new("Khách hàng", body.CustomerName),
            new("Mã đặt phòng", body.BookingReference),
            new("Phòng", body.RoomCode ?? (body.FolioKey == 0 ? "Chung cho cả đơn" : "Chưa xếp phòng")),
            new("Nhận phòng – Trả phòng", Stay(body.CheckInTime, body.CheckOutTime)),
        };
        if (!string.Equals(body.OrdererFullName, body.CustomerName, StringComparison.Ordinal))
            info.Add(new("Người đặt", body.OrdererFullName));
        if (body is { IsPartial: true, Page: { } page })
            info.Add(new("Trang", page.ToString()));

        var manyPages = body.Sections.Count > 1;
        foreach (var section in body.Sections.Where(section => section.Info is not null))
        {
            var suffix = manyPages ? $" (trang {section.Page})" : string.Empty;
            var guest = section.Info!;
            (string Label, string? Value)[] lines =
            [
                ("Tên người nhận", manyPages ? guest.ReceiverName : null), ("Địa chỉ", guest.ReceiverAddress), ("Mã số thuế", guest.ReceiverTaxCode),
                ("Điện thoại", guest.ReceiverPhone), ("Email", guest.ReceiverEmail), ("Ghi chú", guest.Note),
            ];
            info.AddRange(lines.Where(line => !string.IsNullOrWhiteSpace(line.Value)).Select(line => new ReportInfo(line.Label + suffix, line.Value!.Trim())));
        }

        return info;
    }

    /// <summary>Bảng «Dịch vụ đã sử dụng»; nhiều trang thì tên trang và các số giảm / phải thanh toán của trang là dòng in đậm.</summary>
    private static ReportTable ReceiptServices(FolioReceiptBodyDTO body)
    {
        var showDiscount = body.Sections.Any(section => section.Lines.Any(line => line.TotalDiscount > 0));
        List<ReportTableColumn> columns =
        [
            new("Ngày", 1.3f, ReportColumnAlign.Center) { Slot = 0 }, new("Dịch vụ", 3.4f) { Slot = 1 }, new("SL", 0.7f, ReportColumnAlign.Right) { Slot = 2 },
            new("Đơn giá", 1.5f, ReportColumnAlign.Right) { Slot = 3 },
        ];
        if (showDiscount) columns.Add(new("Chiết khấu", 1.3f, ReportColumnAlign.Right) { Slot = 4 });
        columns.Add(new("Thành tiền", 1.6f, ReportColumnAlign.Right) { Slot = 5 });

        var rows = new List<ReportTableRow>();
        foreach (var section in body.Sections)
        {
            var totals = section.Totals.Where(x => x.Key is FolioReceiptTotalKeys.Discount or FolioReceiptTotalKeys.Adjustment or FolioReceiptTotalKeys.Payable or FolioReceiptTotalKeys.PayableBack).ToList();
            var manyPages = body.Sections.Count > 1 && (section.Lines.Count > 0 || totals.Count > 0);
            if (manyPages) rows.Add(Row(string.Empty, $"TRANG {section.Page}", string.Empty, string.Empty, string.Empty, string.Empty, bold: true));
            foreach (var line in section.Lines)
            {
                rows.Add(Row(ReportValueText.Of(line.DateSystem, "dd/MM/yyyy"), line.ServiceName, Count(line.Quantity), Money(line.Price), line.TotalDiscount > 0 ? Money(line.TotalDiscount) : string.Empty, Money(line.Total)));
                rows.AddRange(line.Items.Select(item => Row(string.Empty, $"— {item.ProductName}", Count(item.Quantity), Money(item.Price), string.Empty, Money(item.Total))));
            }

            if (manyPages)
                rows.AddRange(totals.Select(x => Row(string.Empty, $"{FolioReceiptTotalKeys.Label(x.Key)} (trang {section.Page})", string.Empty, string.Empty, string.Empty, Money(x.Amount), bold: true)));
        }

        if (rows.Count == 0) rows.Add(Row(string.Empty, "Chưa có dịch vụ", string.Empty, string.Empty, string.Empty, string.Empty));
        return new ReportTable(columns, rows, "Dịch vụ đã sử dụng");

        ReportTableRow Row(string date, string name, string quantity, string price, string discount, string total, bool bold = false)
            => new(showDiscount ? [date, name, quantity, price, discount, total] : [date, name, quantity, price, total], bold);
    }

    /// <summary>Bảng «Thanh toán»; nhiều trang thì tên trang và số còn phải trả của trang là dòng in đậm.</summary>
    private static ReportTable ReceiptPayments(FolioReceiptBodyDTO body)
    {
        var refunds = body.Sections.SelectMany(section => section.Payments).Where(payment => payment.RefundAmount is not null).ToList();
        var showRefund = refunds.Count > 0;
        List<ReportTableColumn> columns =
        [
            new("Ngày", 1.3f, ReportColumnAlign.Center) { Slot = 0 }, new("Hình thức thanh toán", 4.4f) { Slot = 1 }, new("Số tiền", 1.6f, ReportColumnAlign.Right) { Slot = 2 },
        ];
        if (showRefund) columns.Add(new(refunds.Any(payment => payment.IsVoid) ? "Hoàn / huỷ" : "Hoàn lại khách", 1.6f, ReportColumnAlign.Right) { Slot = 3 });

        var manyPages = body.Sections.Count > 1;
        var rows = new List<ReportTableRow>();
        foreach (var section in body.Sections)
        {
            if (manyPages) rows.Add(Row(string.Empty, $"TRANG {section.Page}", string.Empty, string.Empty, bold: true));
            rows.AddRange(section.Payments.Select(payment => Row(ReportValueText.Of(payment.DateSystem, "dd/MM/yyyy"), payment.Name, Optional(payment.Amount), Optional(payment.RefundAmount))));
            if (manyPages)
                rows.AddRange(section.Totals.Where(x => x.Key is FolioReceiptTotalKeys.Remaining or FolioReceiptTotalKeys.RemainingBack)
                    .Select(x => Row(string.Empty, $"{FolioReceiptTotalKeys.Label(x.Key)} (trang {section.Page})", Money(x.Amount), string.Empty, bold: true)));
        }

        if (rows.Count == 0) rows.Add(Row(string.Empty, "Chưa có thanh toán", string.Empty, string.Empty));
        return new ReportTable(columns, rows, "Thanh toán");

        ReportTableRow Row(string date, string name, string amount, string refund, bool bold = false) => new(showRefund ? [date, name, amount, refund] : [date, name, amount], bold);

        static string Optional(decimal? value) => value is { } number ? Money(number) : string.Empty;
    }

    /// <summary>«Thành tiền đã gồm phí phục vụ … và thuế ….» — vế bằng 0 thì bỏ, cả hai bằng 0 thì không có câu này (R-08-07-8).</summary>
    private static string? ReceiptTaxNote(decimal fee, decimal tax) => (fee > 0, tax > 0) switch
    {
        (true, true) => $"Thành tiền đã gồm phí phục vụ {Money(fee)} và thuế {Money(tax)}.",
        (true, false) => $"Thành tiền đã gồm phí phục vụ {Money(fee)}.",
        (false, true) => $"Thành tiền đã gồm thuế {Money(tax)}.",
        _ => null,
    };

    /// <summary>Tiền VND không số lẻ, dấu chấm hàng nghìn.</summary>
    private static string Money(decimal value) => ReportValueText.Of(value, "#,0");

    /// <summary>Số lượng giữ tối đa 3 số lẻ.</summary>
    private static string Count(decimal value) => ReportValueText.Of(value, "#,0.###");

    /// <summary>«giờ nhận – giờ trả»; sổ quỹ chung không có cả hai ⇒ MỘT gạch.</summary>
    private static string Stay(DateTime? checkIn, DateTime? checkOut) => checkIn is null && checkOut is null ? "—" : $"{Moment(checkIn)} – {Moment(checkOut)}";

    /// <summary>Ngày giờ «dd/MM/yyyy HH:mm»; trống ⇒ gạch.</summary>
    private static string Moment(DateTime? value) => value is { } moment ? ReportValueText.Of(moment, "dd/MM/yyyy HH:mm") : "—";
}
