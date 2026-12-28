using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>Hình sửa được của báo cáo vận hành. Khách đến và đi có hai hình (theo phòng-đơn / gom theo đơn).</summary>
public static partial class PmsReportPrintSlots
{
    private static readonly PmsReportLayout GuestLedgerLayout = Layout("guest-ledger", "Guest Ledger", SampleGuestLedger);
    private static readonly PmsReportLayout CityLedgerLayout = Layout("city-ledger", "City Ledger", SampleCityLedger);
    private static readonly PmsReportLayout DepositLayout = Layout("tien-coc-nhan-truoc", "Tiền cọc nhận trước", SampleDeposit);
    private static readonly PmsReportLayout ArrivalByRoomLayout = Layout("khach-den-va-di", "Khách đến và đi", () => SampleArrival(groupByReservation: false));
    private static readonly PmsReportLayout ArrivalByReservationLayout = Layout("khach-den-va-di-gom-theo-don", "Khách đến và đi — gom theo đơn", () => SampleArrival(groupByReservation: true));
    private static readonly PmsReportLayout DailyFlashLayout = Layout("nhanh-cuoi-ngay", "Báo cáo nhanh cuối ngày", SampleDailyFlash);
    private static readonly PmsReportLayout StockLayout = Layout("ton-kho", "Tồn kho", SampleStock);
    private static readonly PmsReportLayout InternalControlLayout = Layout("kiem-soat-noi-bo", "Kiểm soát nội bộ", SampleInternalControl);

    private static readonly PmsReportLayouts GuestLedgerViews = PmsReportLayouts.One(GuestLedgerLayout);
    private static readonly PmsReportLayouts CityLedgerViews = PmsReportLayouts.One(CityLedgerLayout);
    private static readonly PmsReportLayouts DepositViews = PmsReportLayouts.One(DepositLayout);
    private static readonly PmsReportLayouts ArrivalViews = new([ArrivalByRoomLayout, ArrivalByReservationLayout], values => values.Flag("groupByReservation") ? ArrivalByReservationLayout : ArrivalByRoomLayout);
    private static readonly PmsReportLayouts DailyFlashViews = PmsReportLayouts.One(DailyFlashLayout);
    private static readonly PmsReportLayouts StockViews = PmsReportLayouts.One(StockLayout);
    private static readonly PmsReportLayouts InternalControlViews = PmsReportLayouts.One(InternalControlLayout);

    /// <summary>Mọi hình sửa được của nhóm báo cáo vận hành.</summary>
    internal static IReadOnlyList<PmsReportLayout> OperationsLayouts => [GuestLedgerLayout, CityLedgerLayout, DepositLayout, ArrivalByRoomLayout, ArrivalByReservationLayout, DailyFlashLayout, StockLayout, InternalControlLayout];

    /// <summary>Các hình sửa được của một báo cáo vận hành; <c>null</c> = báo cáo luôn xem bằng mẫu gốc.</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Các hình hoặc <c>null</c>.</returns>
    public static PmsReportLayouts? LayoutsOf(EOperationsReportKind kind) => kind switch
    {
        EOperationsReportKind.GuestLedger => GuestLedgerViews,
        EOperationsReportKind.CityLedger => CityLedgerViews,
        EOperationsReportKind.Deposit => DepositViews,
        EOperationsReportKind.ArrivalDeparture => ArrivalViews,
        EOperationsReportKind.DailyFlash => DailyFlashViews,
        EOperationsReportKind.Stock => StockViews,
        EOperationsReportKind.InternalControl => InternalControlViews,
        _ => null,
    };

    /// <summary>Guest Ledger MẪU.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleGuestLedger()
        => SampleOperations(EOperationsReportKind.GuestLedger, "Loại số dư: Tất cả khác 0", false,
            (print, header) => print.GuestLedger = OperationsSamplePage<OperationsReportGuestLedgerRowDTO>(header, []));

    /// <summary>City Ledger MẪU (có ghi chú «Đến ngày sau ngày hệ thống…» — ghi chú duy nhất có thể có).</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleCityLedger()
        => SampleOperations(EOperationsReportKind.CityLedger, "Đến ngày: 03/01/2026", false,
            (print, header) => print.CityLedger = OperationsSamplePage<OperationsReportCityLedgerRowDTO>(header, [OperationsReportRules.MsgAsOfAfterSystem(PmsReportSampleData.SystemDate)]));

    /// <summary>Tiền cọc nhận trước MẪU.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleDeposit()
        => SampleOperations(EOperationsReportKind.Deposit, "Tìm kiếm: có nhập", false,
            (print, header) => print.Deposits = OperationsSamplePage<OperationsReportDepositRowDTO>(header, [OperationsReportRules.MsgDepositNote]));

    /// <summary>Tồn kho MẪU: không có dòng Tổng (báo cáo thật không tính tổng giữa các sản phẩm), có ghi chú ngưỡng khi xem theo kho.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleStock()
        => SampleOperations(EOperationsReportKind.Stock, PmsReportSampleData.Period, false,
            (print, header) => print.Stock = OperationsSamplePage<OperationsReportStockRowDTO>(header, [OperationsReportRules.MsgThresholdNote], withTotal: false));

    /// <summary>Kiểm soát nội bộ MẪU: hai bảng, cùng bộ cột ở cả ba cách xem.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleInternalControl()
        => SampleOperations(EOperationsReportKind.InternalControl, $"{PmsReportSampleData.Period}; Xem theo: Theo người", false, (print, header) => print.InternalControl = new OperationsReportInternalControlDTO
        {
            Header = header,
            Rows = PmsReportSampleData.Rows<OperationsReportInternalControlRowDTO>(),
            Total = PmsReportSampleData.Total<OperationsReportInternalControlRowDTO>(),
            StockRows = PmsReportSampleData.Rows<OperationsReportInternalStockRowDTO>(),
            StockTotal = PmsReportSampleData.Total<OperationsReportInternalStockRowDTO>(),
            Notes = [OperationsReportRules.MsgInternalControlNote],
        });

    /// <summary>Khách đến và đi MẪU: <paramref name="groupByReservation"/> false = mỗi dòng một phòng-đơn, true = mỗi dòng một đơn đặt (bộ cột khác nhau).</summary>
    /// <param name="groupByReservation">Gom theo đơn.</param>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleArrival(bool groupByReservation)
        => SampleOperations(EOperationsReportKind.ArrivalDeparture, "Ngày: 03/01/2026; Loại danh sách: Khách đến", groupByReservation, (print, header) => print.ArrivalDeparture = new OperationsReportArrivalPageDTO
        {
            Header = header,
            Rows = PmsReportSampleData.Rows<OperationsReportArrivalRowDTO>(),
            Groups = PmsReportSampleData.Rows<OperationsReportArrivalGroupRowDTO>(),
            TotalRows = 3,
            ShowHousekeeping = true,
        });

    /// <summary>Báo cáo nhanh cuối ngày MẪU: một bảng hai cột, tên khối là dòng đậm (số dòng tuỳ dữ liệu, bố cục lặp theo số dòng).</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleDailyFlash()
        => SampleOperations(EOperationsReportKind.DailyFlash, "Ngày kinh doanh: 03/01/2026", false, (print, header) =>
        {
            var flash = PmsReportSampleData.Row<OperationsReportDailyFlashDTO>();
            flash.Header = header;
            flash.Date = PmsReportSampleData.SystemDate;
            flash.TopServices = PmsReportSampleData.Rows<OperationsReportTopServiceDTO>();
            flash.Warnings = ["Mẫu cảnh báo"];
            print.DailyFlash = flash;
        });

    private static ReportDocument SampleOperations(EOperationsReportKind kind, string filter, bool groupByReservation, Action<OperationsReportPrintDTO, OperationsReportHeaderDTO> attach)
    {
        var header = new OperationsReportHeaderDTO
        {
            HotelName = "Khách sạn mẫu", Address = "1 Đường Mẫu, Quận 1", ReportName = OperationsReportRules.ReportName(kind), FilterText = filter,
            DataAt = PmsReportSampleData.DataAt, SystemDate = PmsReportSampleData.SystemDate, UserId = 1, UserObject = new MinApplicationUserDTO { DisplayName = PmsReportSampleData.UserName },
        };
        var print = new OperationsReportPrintDTO { Header = header };
        attach(print, header);
        return PmsReportDocuments.Operations(print, new OperationsReportOutputCommand { Report = kind, GroupByReservation = groupByReservation }, PmsReportSampleData.Fields);
    }

    private static OperationsReportPageDTO<TRow> OperationsSamplePage<TRow>(OperationsReportHeaderDTO header, IEnumerable<string> notes, bool withTotal = true) where TRow : class, new() => new()
    {
        Header = header,
        Rows = PmsReportSampleData.Rows<TRow>(),
        Total = withTotal ? PmsReportSampleData.Total<TRow>() : null,
        TotalRows = 3,
        Notes = [.. notes],
    };
}
