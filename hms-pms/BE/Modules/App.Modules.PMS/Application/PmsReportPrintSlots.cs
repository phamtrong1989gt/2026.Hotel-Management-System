using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Mẫu in và vị trí in của PMS cho màn «Thiết kế mẫu» của lõi (D-CORE-205 đợt 4 · 4.2): MỖI mẫu và MỖI vị trí khai ở MỘT chỗ này; nút in nào muốn khách sạn dùng bản riêng thì gọi
/// <see cref="IPmsReportPrinter.RenderAsync(string, Func{PTCore.Modules.Reporting.Application.ReportDocument}, string, CancellationToken)"/> với mã vị trí ở đây. Nút in CHƯA khai thì giữ nguyên đường in cũ (mẫu gốc).
/// <para>
/// Báo cáo hệ thống ở trung tâm «Báo cáo» khai theo NHÓM (doanh thu · vận hành · khách) ở <c>PmsReportPrintSlots.Revenue.cs</c> · <c>.Operations.cs</c> · <c>.Guest.cs</c>: MỖI «hình» chứng từ một mẫu + một vị trí in
/// (<see cref="PmsReportLayout"/>). Báo cáo đổi cột theo cách xem thì mỗi cách xem là một hình riêng. Night Audit (7–9 khối, vượt 4 bảng của lõi) và Thanh toán của khách (1–3 bảng tuỳ dữ liệu) KHÔNG mở sửa mẫu.
/// </para>
/// </summary>
public static partial class PmsReportPrintSlots
{
    /// <summary>
    /// Mã mẫu «Phiếu thanh toán Folio». Bản riêng của khách sạn gắn số theo VỊ TRÍ nên phiếu đổi hình thì mẫu phải mang mã mới, bản riêng thiết kế trên hình cũ không được dùng cho phiếu mới:
    /// <c>phieu-thanh-toan</c> → <c>phieu-thanh-toan-khach</c> (2026-12-28, đổi bảng và dòng tổng) → mã này (2026-12-31, khung thông tin từ sáu còn bốn mục).
    /// </summary>
    public const string ReceiptTemplate = "phieu-thanh-toan-khach-gon";

    /// <summary>Mã vị trí in của nút «Phiếu thanh toán» ở hộp Folio (<c>FolioController.ReceiptPdf</c>).</summary>
    public const string ReceiptSlot = "folio-phieu-thanh-toan";

    /// <summary>Mã mẫu «Giá phòng bình quân (ADR)» — báo cáo thí điểm cho sửa mẫu ở trung tâm báo cáo (A-220).</summary>
    public const string AdrTemplate = "doanh-thu-adr";

    /// <summary>Mã vị trí in của báo cáo ADR ở trung tâm báo cáo (<c>PmsReportSources.Revenue</c> khai cho nguồn <c>pms.revenue.adr</c>).</summary>
    public const string AdrSlot = "bao-cao-doanh-thu-adr";

    private static readonly Lazy<IReadOnlyList<PmsReportLayout>> AllReportLayouts = new(() => [.. RevenueLayouts, .. OperationsLayouts, .. GuestLayouts]);

    /// <summary>
    /// MỌI hình sửa được của báo cáo hệ thống ở trung tâm «Báo cáo» (doanh thu + vận hành + khách) — nguồn duy nhất để đăng ký mẫu / vị trí in và để bài kiểm duyệt từng hình.
    /// Dựng LƯỜI: các hình khai ở nhiều tệp của lớp này, thứ tự chạy khởi tạo tĩnh giữa các tệp không được bảo đảm.
    /// </summary>
    public static IReadOnlyList<PmsReportLayout> ReportLayouts => AllReportLayouts.Value;

    /// <summary>Khai mẫu và vị trí in của PMS.</summary>
    /// <param name="services">Bộ đăng ký DI.</param>
    /// <returns>Chính <paramref name="services"/>.</returns>
    public static IServiceCollection AddPmsReportPrintSlots(this IServiceCollection services)
    {
        // BẬT «Đầu trang dùng chung» của lõi (A-226, dev duyệt 2026-12-24): hai mẫu đặc biệt (A4 dọc · A4 ngang, KHÔNG có vị trí in — đúng thiết kế lõi) để khách sạn thiết kế MỘT đầu trang rồi ghép vào mọi mẫu `chung-tu`
        // cho sửa của PMS (phiếu Folio + các hình ở ReportLayouts). Chưa phát hành đầu trang chung ⇒ bản in KHÔNG đổi. Bật thì mã băm của mẫu nhận đầu trang chung đổi (ReportTemplateShape.SharedHeaderLayoutRevision = 3):
        // bản riêng đang dùng vẫn in nhưng hiện «Mẫu gốc đã đổi» — chọn «Bắt đầu lại từ mẫu gốc». Dữ liệu đầu trang (tên · địa chỉ · MST · điện thoại · email · tên công ty · logo) do IPmsReportHeader điền, một nguồn.
        services.AddReportSharedHeader();
        services
            .AddReportTemplate(ReceiptTemplate, "Phiếu thanh toán Folio", () => PmsReportDocuments.Receipt(SampleReceipt()))
            .AddReportPrintSlot(ReceiptSlot, "Phiếu thanh toán Folio", "Folio", ReceiptTemplate);
        foreach (var layout in ReportLayouts)
        {
            // Mỗi hình MỘT mẫu + MỘT vị trí (mẫu ĐẦU của vị trí là mặc định): khách sạn không phải chọn mẫu, chỉ sửa bố cục của mẫu đó.
            services.AddReportTemplate(layout.TemplateCode, layout.TemplateName, () => layout.Sample());
            services.AddReportPrintSlot(layout.SlotCode, layout.SlotName, ReportModule, layout.TemplateCode);
        }

        return services;
    }

    /// <summary>Tên nhóm hiện ở màn «Thiết kế mẫu» cho mọi vị trí in của báo cáo hệ thống.</summary>
    public const string ReportModule = "Báo cáo";

    /// <summary>
    /// Một hình sửa được: mã mẫu = <paramref name="key"/>, mã vị trí = <c>bao-cao-{key}</c>; tên vị trí thêm «Báo cáo» ở đầu khi tên chưa mở đầu bằng chữ đó.
    /// </summary>
    /// <param name="key">Mã ngắn (a-z, 0-9, gạch ngang).</param>
    /// <param name="name">Tên hiện cho người dùng.</param>
    /// <param name="sample">Dựng dữ liệu mẫu.</param>
    /// <returns>Hình.</returns>
    private static PmsReportLayout Layout(string key, string name, Func<ReportDocument> sample)
        => new($"bao-cao-{key}", name.StartsWith("Báo cáo", StringComparison.Ordinal) ? name : $"Báo cáo {name}", key, name, sample);

    /// <summary>
    /// Báo cáo ADR MẪU (dữ liệu bịa, không phải của khách): dựng bằng CHÍNH hàm dựng thật <see cref="PmsReportDocuments.Revenue"/> nên nhãn thông tin, cột bảng và dòng Tổng đúng như khi xem.
    /// Mẫu phải ĐỦ HÌNH: có một ngày «Tạm tính» để cột cuối «Số liệu» có mặt, và cả bốn ghi chú có thể có (bố cục riêng chỉ chừa đúng số dòng ghi chú của mẫu, thiếu thì cảnh báo thật mất).
    /// Chứng từ thật lệch hình mẫu (bỏ cột trống, mất dòng «Điều kiện lọc»…) không xem bằng bản riêng mà xem bằng mẫu gốc — xem <see cref="PmsReportLayoutFit"/>.
    /// </summary>
    /// <returns>Báo cáo ADR một bảng, ba dòng ngày và dòng Tổng.</returns>
    public static ReportDocument SampleAdr()
        => PmsReportDocuments.Revenue(SampleAdrPrint(), new RevenueReportOutputCommand { Report = ERevenueReportKind.Adr, ViewMode = 0 }, PmsReportSampleData.Fields);

    /// <summary>Dữ liệu bản in ADR MẪU (bịa) — đầu vào của <see cref="SampleAdr"/>; bài kiểm dùng làm dữ liệu «khớp mẫu» của nguồn báo cáo.</summary>
    /// <returns>Dữ liệu bản in ADR.</returns>
    internal static RevenueReportPrintDTO SampleAdrPrint()
    {
        static RevenueReportAdrRowDTO Day(int day, decimal roomDay, decimal early, decimal late, int nights, decimal hour, decimal discount, bool provisional = false)
        {
            var revenue = roomDay + early + late + hour - discount;
            return new()
            {
                Label = new DateTime(2026, 1, day).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), Period = new DateTime(2026, 1, day), RoomDay = roomDay, EarlyIn = early, LateOut = late,
                RoomRevenue = revenue, SoldNights = nights, Adr = nights == 0 ? null : Math.Round(revenue / nights, 0), HourRevenue = hour, Discount = discount, Provisional = provisional,
            };
        }

        var rows = new List<RevenueReportAdrRowDTO>
        {
            Day(1, 8_500_000m, 0, 0, 9, 0, 0),
            Day(2, 9_350_000m, 200_000m, 0, 10, 300_000m, 150_000m),
            Day(3, 7_650_000m, 0, 150_000m, 8, 0, 0, provisional: true),
        };
        var total = new RevenueReportAdrRowDTO
        {
            Label = "Tổng", RoomDay = rows.Sum(x => x.RoomDay), EarlyIn = rows.Sum(x => x.EarlyIn), LateOut = rows.Sum(x => x.LateOut), RoomRevenue = rows.Sum(x => x.RoomRevenue),
            SoldNights = rows.Sum(x => x.SoldNights), HourRevenue = rows.Sum(x => x.HourRevenue), Discount = rows.Sum(x => x.Discount),
        };
        total.Adr = total.SoldNights == 0 ? null : Math.Round((total.RoomRevenue ?? 0) / total.SoldNights, 0);

        var header = new RevenueReportHeaderDTO
        {
            HotelName = "Khách sạn mẫu", Address = "1 Đường Mẫu, Quận 1", ReportName = "Giá phòng bình quân (ADR)", FilterText = "Từ 01/01/2026 đến 03/01/2026 · Theo ngày",
            DataAt = new DateTime(2026, 1, 4, 8, 0, 0, DateTimeKind.Unspecified), SystemDate = new DateTime(2026, 1, 3), UserId = 1, UserObject = new MinApplicationUserDTO { DisplayName = "Nguyễn Văn Mẫu" },
        };
        return new RevenueReportPrintDTO
        {
            Header = header,
            Adr = new RevenueReportPageDTO<RevenueReportAdrRowDTO>
            {
                Header = header, Rows = rows, Total = total, TotalRows = rows.Count,
                HasSystemDay = true, HasReopenedDay = true, RoomDayNotConfigured = true, MismatchCount = 1,   // đủ bốn ghi chú có thể có
            },
        };
    }

    /// <summary>
    /// Chứng từ có in được bằng bố cục riêng của khách sạn ở vị trí này không (<see cref="PmsReportLayoutFit"/>). Chỉ phiếu thanh toán cần hỏi lúc in: dòng tổng và dòng thông tin của nó thay đổi theo từng phiếu.
    /// Báo cáo ở trung tâm «Báo cáo» đã tự kiểm trước khi chọn vị trí in (<c>ResolvePrintSlot</c>) nên luôn trả <c>true</c>.
    /// </summary>
    /// <param name="slotCode">Mã vị trí in.</param>
    /// <param name="document">Chứng từ thật.</param>
    /// <returns><c>false</c> ⇒ phải in bằng mẫu gốc.</returns>
    public static bool FitsOwnLayout(string slotCode, ReportDocument document)
        => slotCode != ReceiptSlot || PmsReportLayoutFit.Fits(PmsReportDocuments.Receipt(SampleReceipt()), document);

    /// <summary>
    /// Thân phiếu MẪU (dữ liệu bịa, không phải của khách): cùng hình với phiếu thật — chạy cùng hàm dựng <see cref="PmsReportDocuments.Receipt"/> nên nhãn thông tin, cột bảng và dòng tổng đúng như khi in.
    /// Hình là phiếu HAY GẶP nhất (có cột chiết khấu; không giảm giá toàn đơn, không hoàn tiền, không công nợ): bố cục riêng ghi cứng nhãn theo mẫu nên phiếu có dòng khác mẫu thì in bằng mẫu gốc (<see cref="FitsOwnLayout"/>).
    /// </summary>
    /// <returns>Thân phiếu mẫu một trang.</returns>
    public static FolioReceiptBodyDTO SampleReceipt()
    {
        var day = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Unspecified);
        Transaction Row(int id, int offset, string name, decimal price, decimal total, byte nature = 0, byte? kind = null, decimal discount = 0, decimal fee = 0, decimal tax = 0, bool products = false) => new()
        {
            Id = id, DateSystem = day.AddDays(offset), ServiceName = name, Nature = nature, PaymentKind = kind, Quantity = 1, Price = price, TotalDiscount = discount, TotalService = fee, TotalTax = tax, Total = total,
            BillType = (byte)(products ? EBillType.BillItems : EBillType.Default),
        };
        var content = FolioReceiptBuilder.Build(
            [
                Row(1, 0, "Tiền phòng theo ngày", 1_155_000m, 1_155_000m, fee: 50_000m, tax: 105_000m),
                Row(2, 1, "Minibar", 30_000m, 30_000m, tax: 2_222m, products: true),
                Row(3, 1, "Giặt ủi", 100_000m, 90_000m, discount: 10_000m, tax: 6_667m),
                Row(4, 0, "Đặt cọc chuyển khoản", 500_000m, -500_000m, nature: 1, kind: 1),
                Row(5, 2, "Thanh toán tiền mặt", 775_000m, -775_000m, nature: 1, kind: 0),
            ],
            [new TransactionItem { Id = 1, TransactionId = 2, ProductId = 1, ProductName = "Nước suối", Quantity = 2, Price = 15_000m, Total = 30_000m }]);
        return new FolioReceiptBodyDTO
        {
            Title = FolioRules.MsgReceiptTitle, Disclaimer = FolioRules.MsgReceiptNotInvoice, HotelName = "Khách sạn mẫu", BookingReference = "DP-000001", CustomerName = "Nguyễn Văn Mẫu", OrdererFullName = "Nguyễn Văn Mẫu",
            FolioKey = 1, RoomCode = "101", CheckInTime = day.AddHours(14), CheckOutTime = day.AddDays(2).AddHours(12), PrintedAt = day.AddDays(2).AddHours(11.5),
            Sections = [new FolioReceiptSectionDTO { Page = 1, Lines = content.Lines, Payments = content.Payments, Totals = FolioReceiptBuilder.Totals(content.Sums) }],
            Totals = FolioReceiptBuilder.Totals(content.Sums), ServiceFeeAmount = content.Sums.Fee, TaxAmount = content.Sums.Tax,
        };
    }
}
