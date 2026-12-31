using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using FluentAssertions;
using PTCore.Modules.Reporting.Application;
using Xunit;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>
/// F-08-07 (dev 2026-12-28): thân phiếu đổi thành chứng từ in — soát TỪNG Ô của phiếu hai trang có đủ mọi loại dòng, để không số nào rơi, lệch cột hay mang nhầm tên trang.
/// </summary>
public sealed class FolioReceiptDocumentTests
{
    private static readonly DateTime Day = new(2026, 12, 20);

    private static FolioReceiptTotalDTO Total(string key, decimal amount, bool strong = false) => new() { Key = key, Amount = amount, Strong = strong };

    private static FolioReceiptLineDTO Line(int id, int day, string name, decimal quantity, decimal price, decimal discount, decimal total, params FolioReceiptItemDTO[] items)
        => new() { Id = id, DateSystem = Day.AddDays(day), ServiceName = name, Quantity = quantity, Price = price, TotalDiscount = discount, Total = total, Items = [.. items] };

    private static FolioReceiptPaymentDTO Pay(int id, int day, string name, decimal? amount, decimal? refund = null, bool isVoid = false)
        => new() { Id = id, DateSystem = Day.AddDays(day), Name = name, Amount = amount, RefundAmount = refund, IsVoid = isVoid };

    private static FolioReceiptBodyDTO TwoPages(bool voided = false) => new()
    {
        Title = "PHIẾU THANH TOÁN", Disclaimer = "Phiếu này không phải hoá đơn GTGT", HotelName = "Khách sạn Mẫu",
        CustomerName = "Nguyễn Văn An", OrdererFullName = "Trần Thị Bình", BookingReference = "BK-1", FolioKey = 5, RoomCode = "103",
        CheckInTime = Day.AddHours(14), CheckOutTime = Day.AddDays(2).AddHours(12), PrintedAt = Day.AddDays(2).AddHours(11), ServiceFeeAmount = 47_619m, TaxAmount = 95_238m,
        Sections =
        [
            new FolioReceiptSectionDTO
            {
                Page = 1,
                Lines =
                [
                    Line(1, 0, "Tiền phòng", 1m, 1_000_000m, 100_000m, 900_000m),
                    Line(2, 1, "Minibar", 1m, 50_000m, 0m, 50_000m, new FolioReceiptItemDTO { ProductName = "Nước suối", Quantity = 2m, Price = 10_000m, Total = 20_000m },
                        new FolioReceiptItemDTO { ProductName = "Bia", Quantity = 1.5m, Price = 20_000m, Total = 30_000m }),
                ],
                Payments = [Pay(3, 0, "Tiền mặt", 700_000m), Pay(4, 1, voided ? "Huỷ khoản thu: Chuyển khoản" : "Hoàn tiền mặt", null, 30_000m, voided)],
                Totals =
                [
                    Total(FolioReceiptTotalKeys.Service, 950_000m), Total(FolioReceiptTotalKeys.Discount, 40_000m), Total(FolioReceiptTotalKeys.Adjustment, 10_000m), Total(FolioReceiptTotalKeys.Payable, 900_000m, true),
                    Total(FolioReceiptTotalKeys.Paid, 700_000m), Total(FolioReceiptTotalKeys.Refunded, 30_000m), Total(FolioReceiptTotalKeys.Remaining, 230_000m, true),
                ],
            },
            new FolioReceiptSectionDTO
            {
                Page = 2,
                Info = new FolioReceiptInfoDTO { ReceiverName = " Công ty Sao Mai ", ReceiverTaxCode = "0101234567", ReceiverAddress = "1 Lê Lợi" },
                Lines = [Line(5, 1, "Giặt là", 0.5m, 80_000m, 0m, 40_000m)],
                Payments = [Pay(6, 1, "Chuyển khoản", 60_000m)],
                Totals = [Total(FolioReceiptTotalKeys.Service, 40_000m), Total(FolioReceiptTotalKeys.Payable, 40_000m, true), Total(FolioReceiptTotalKeys.Paid, 60_000m), Total(FolioReceiptTotalKeys.RemainingBack, 20_000m, true)],
            },
        ],
        Totals = [Total(FolioReceiptTotalKeys.Payable, 940_000m, true), Total(FolioReceiptTotalKeys.Paid, 760_000m), Total(FolioReceiptTotalKeys.Remaining, 210_000m, true)],
    };

    private static string[] Text(ReportTable table) => [.. table.Rows.Select(row => (row.Bold ? "* " : string.Empty) + string.Join(" | ", row.Cells))];

    [Fact]
    public void HaiTrang_BangDichVu_DungTungO()
    {
        var table = PmsReportDocuments.Receipt(TwoPages()).Tables[0];

        table.Title.Should().Be("Dịch vụ đã sử dụng");
        table.Columns.Select(x => x.Title).Should().Equal("Ngày", "Dịch vụ", "SL", "Đơn giá", "Chiết khấu", "Thành tiền");
        Text(table).Should().Equal(
            "*  | TRANG 1 |  |  |  | ",
            "20/12/2026 | Tiền phòng | 1 | 1.000.000 | 100.000 | 900.000",
            "21/12/2026 | Minibar | 1 | 50.000 |  | 50.000",
            " | — Nước suối | 2 | 10.000 |  | 20.000",
            " | — Bia | 1,5 | 20.000 |  | 30.000",
            "*  | Giảm giá (trang 1) |  |  |  | 40.000",
            "*  | Điều chỉnh giảm (trang 1) |  |  |  | 10.000",
            "*  | Phải thanh toán (trang 1) |  |  |  | 900.000",
            "*  | TRANG 2 |  |  |  | ",
            "21/12/2026 | Giặt là | 0,5 | 80.000 |  | 40.000",
            "*  | Phải thanh toán (trang 2) |  |  |  | 40.000");
    }

    [Theory]
    [InlineData(false, "Hoàn lại khách", "Hoàn tiền mặt")]
    [InlineData(true, "Hoàn / huỷ", "Huỷ khoản thu: Chuyển khoản")]   // khoản bị huỷ không phải tiền trao cho khách ⇒ cột không được gọi là tiền hoàn
    public void HaiTrang_BangThanhToan_DungTungO_CotHoanGoiDungTen(bool voided, string header, string name)
    {
        var table = PmsReportDocuments.Receipt(TwoPages(voided)).Tables[1];

        table.Title.Should().Be("Thanh toán");
        table.Columns.Select(x => x.Title).Should().Equal("Ngày", "Hình thức thanh toán", "Số tiền", header);
        Text(table).Should().Equal(
            "*  | TRANG 1 |  | ",
            "20/12/2026 | Tiền mặt | 700.000 | ",
            $"21/12/2026 | {name} |  | 30.000",
            "*  | Còn phải trả (trang 1) | 230.000 | ",
            "*  | TRANG 2 |  | ",
            "21/12/2026 | Chuyển khoản | 60.000 | ",
            $"*  | {FolioReceiptTotalKeys.Label(FolioReceiptTotalKeys.RemainingBack)} (trang 2) | 20.000 | ");
    }

    [Fact]
    public void ThongTinDauPhieu_CauThuePhi_TongVaOKy()
    {
        var document = PmsReportDocuments.Receipt(TwoPages());

        document.Info.Select(x => $"{x.Label}: {x.Value}").Should().Equal(
            "Khách hàng: Nguyễn Văn An", "Mã đặt phòng: BK-1", "Phòng: 103", "Nhận phòng – Trả phòng: 20/12/2026 14:00 – 22/12/2026 12:00", "Người đặt: Trần Thị Bình",
            "Tên người nhận (trang 2): Công ty Sao Mai", "Địa chỉ (trang 2): 1 Lê Lợi", "Mã số thuế (trang 2): 0101234567");
        document.Subtitle.Should().Be("Phiếu này không phải hoá đơn GTGT · In lúc 22/12/2026 11:00");
        document.Notes.Should().Equal("Thành tiền đã gồm phí phục vụ 47.619 và thuế 95.238.");
        document.Totals.Select(x => (x.Label, x.Value, x.Bold)).Should().Equal(("Phải thanh toán", "940.000", true), ("Khách đã trả", "760.000", false), ("Còn phải trả", "210.000", true));
        document.Signatures.Should().Equal("Khách hàng", "Thu ngân");
    }

    [Theory]
    [InlineData(true, true, "20/12/2026 14:00 – 22/12/2026 12:00")]
    [InlineData(true, false, "20/12/2026 14:00 – —")]
    [InlineData(false, false, "—")]   // sổ quỹ chung không có giờ phòng
    public void NhanTraPhong_MotO_TrongCaHaiThiMotGach(bool hasIn, bool hasOut, string expected)
    {
        var body = TwoPages();
        if (!hasIn) body.CheckInTime = null;
        if (!hasOut) body.CheckOutTime = null;

        PmsReportDocuments.Receipt(body).Info[3].Should().Be(new ReportInfo("Nhận phòng – Trả phòng", expected));
    }

    /// <summary>
    /// Dev 2026-12-31 «cho gọn một trang»: phiếu 4 dòng dịch vụ + 3 dòng thanh toán từng sang trang hai chỉ có ô ký. Dịch vụ dựng PDF không chạy trong bài kiểm nên canh phần làm phiếu dài ra: khung thông tin của phiếu
    /// thường không quá hai hàng (thêm «Người đặt» là ba), mỗi hàng hai mục; chữ bảng cỡ 9.
    /// </summary>
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void PhieuThuong_KhungThongTinKhongDaiThem(bool orderer, int rows)
    {
        var body = PmsReportPrintSlots.SampleReceipt();
        if (orderer) body.OrdererFullName = "Trần Thị Bình";

        var document = PmsReportDocuments.Receipt(body);

        ((document.Info.Count + 1) / 2).Should().Be(rows);
        document.FontSize.Should().Be(9);
        document.Notes.Count.Should().BeLessThanOrEqualTo(1);
    }

    [Theory]
    [InlineData(47_619, 0, "Thành tiền đã gồm phí phục vụ 47.619.")]
    [InlineData(0, 95_238, "Thành tiền đã gồm thuế 95.238.")]
    [InlineData(0, 0, null)]
    public void CauThuePhi_BoVeBangKhong(int fee, int tax, string? expected)
    {
        var body = TwoPages();
        (body.ServiceFeeAmount, body.TaxAmount) = (fee, tax);

        PmsReportDocuments.Receipt(body).Notes.Should().Equal(expected is null ? [] : [expected]);
    }

    [Fact]
    public void InMotTrang_KhongTenTrangTrongBang_KhongDongTongCuaTrang_KhongCotThua()
    {
        var body = TwoPages();
        body.Sections = [body.Sections[1]];
        (body.IsPartial, body.Page, body.OrdererFullName) = (true, 2, body.CustomerName);

        var document = PmsReportDocuments.Receipt(body);

        Text(document.Tables[0]).Should().Equal("21/12/2026 | Giặt là | 0,5 | 80.000 | 40.000");
        Text(document.Tables[1]).Should().Equal("21/12/2026 | Chuyển khoản | 60.000");
        document.Info.Skip(4).Select(x => $"{x.Label}: {x.Value}").Should().Equal("Trang: 2", "Địa chỉ: 1 Lê Lợi", "Mã số thuế: 0101234567");
    }
}
