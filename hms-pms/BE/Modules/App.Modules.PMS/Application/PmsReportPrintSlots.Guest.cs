using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hình sửa được của báo cáo khách. Khách theo quốc tịch / theo hạng khách là hai hình (khác cột bảng đầu). Thanh toán của khách KHÔNG mở: số bảng (1–3) và dòng nhãn của từng khối đổi theo dữ liệu,
/// mà bố cục riêng cố định số bảng.
/// </summary>
public static partial class PmsReportPrintSlots
{
    private static readonly PmsReportLayout GuestsByNationalityLayout = Layout("khach-theo-quoc-tich", "Khách theo quốc tịch", () => SampleGuests(viewMode: 0));
    private static readonly PmsReportLayout GuestsByClassLayout = Layout("khach-theo-hang-khach", "Khách theo hạng khách", () => SampleGuests(viewMode: 1));
    private static readonly PmsReportLayout CancelNoShowLayout = Layout("ty-le-huy-va-noshow", "Tỷ lệ huỷ và NoShow", SampleCancelNoShow);
    private static readonly PmsReportLayout StayLengthLayout = Layout("so-dem-luu-tru-trung-binh", "Số đêm lưu trú trung bình và số khách", SampleStayLength);
    private static readonly PmsReportLayout ServiceUsageLayout = Layout("dich-vu-su-dung", "Dịch vụ sử dụng", SampleServiceUsage);
    private static readonly PmsReportLayout OrdersLayout = Layout("theo-don", "Báo cáo theo đơn", SampleOrders);

    private static readonly PmsReportLayouts GuestsViews = new([GuestsByNationalityLayout, GuestsByClassLayout], values => values.Number("viewMode") == 1 ? GuestsByClassLayout : GuestsByNationalityLayout);
    private static readonly PmsReportLayouts CancelNoShowViews = PmsReportLayouts.One(CancelNoShowLayout);
    private static readonly PmsReportLayouts StayLengthViews = PmsReportLayouts.One(StayLengthLayout);
    private static readonly PmsReportLayouts ServiceUsageViews = PmsReportLayouts.One(ServiceUsageLayout);
    private static readonly PmsReportLayouts OrdersViews = PmsReportLayouts.One(OrdersLayout);

    /// <summary>Mọi hình sửa được của nhóm báo cáo khách.</summary>
    internal static IReadOnlyList<PmsReportLayout> GuestLayouts => [GuestsByNationalityLayout, GuestsByClassLayout, CancelNoShowLayout, StayLengthLayout, ServiceUsageLayout, OrdersLayout];

    /// <summary>Các hình sửa được của một báo cáo khách; <c>null</c> = báo cáo luôn xem bằng mẫu gốc (Thanh toán của khách).</summary>
    /// <param name="kind">Báo cáo.</param>
    /// <returns>Các hình hoặc <c>null</c>.</returns>
    public static PmsReportLayouts? LayoutsOf(EGuestReportKind kind) => kind switch
    {
        EGuestReportKind.GuestsByNationality => GuestsViews,
        EGuestReportKind.CancelNoShow => CancelNoShowViews,
        EGuestReportKind.StayLength => StayLengthViews,
        EGuestReportKind.ServiceUsage => ServiceUsageViews,
        EGuestReportKind.Orders => OrdersViews,
        _ => null,
    };

    /// <summary>Khách theo quốc tịch / hạng khách MẪU: bảng chính + bảng «Tổng hợp»; <paramref name="viewMode"/> 0 = theo quốc tịch, 1 = theo hạng khách.</summary>
    /// <param name="viewMode">Cách xem.</param>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleGuests(int viewMode)
        => SampleGuest(EGuestReportKind.GuestsByNationality, viewMode, [GuestReportRules.MsgProvisional(PmsReportSampleData.SystemDate)], (print, header) => print.Guests = new GuestReportGuestPageDTO
        {
            Header = header,
            Rows = PmsReportSampleData.Rows<GuestReportGuestRowDTO>(),
            Total = PmsReportSampleData.Total<GuestReportGuestRowDTO>(),
            TotalRows = 3,
            Summary = PmsReportSampleData.Row<GuestReportGuestSummaryDTO>(),
        });

    /// <summary>Tỷ lệ huỷ và NoShow MẪU, đủ ba ghi chú có thể có.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleCancelNoShow()
        => SampleGuest(EGuestReportKind.CancelNoShow, 0, ["Tính theo: Ngày nhận", GuestReportRules.MsgCancelFeeNotConfigured, GuestReportRules.MsgProvisional(PmsReportSampleData.SystemDate)],
            (print, header) => print.CancelNoShow = new GuestReportCancelPageDTO
            {
                Header = header, Rows = PmsReportSampleData.Rows<GuestReportCancelRowDTO>(), Total = PmsReportSampleData.Total<GuestReportCancelRowDTO>(), TotalRows = 3,
            });

    /// <summary>Số đêm lưu trú trung bình MẪU, đủ hai ghi chú có thể có.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleStayLength()
        => SampleGuest(EGuestReportKind.StayLength, 0, ["Phòng-đơn thuê giờ không tính: 2", GuestReportRules.MsgProvisional(PmsReportSampleData.SystemDate)],
            (print, header) => print.StayLength = new GuestReportStayPageDTO
            {
                Header = header, Rows = PmsReportSampleData.Rows<GuestReportStayRowDTO>(), Total = PmsReportSampleData.Total<GuestReportStayRowDTO>(), TotalRows = 3,
            });

    /// <summary>Dịch vụ sử dụng MẪU: có dòng sản phẩm con (thụt vào dưới dòng dịch vụ), đủ hai ghi chú có thể có.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleServiceUsage()
        => SampleGuest(EGuestReportKind.ServiceUsage, 0, ["Có 1 dòng lệch Tổng cộng với Doanh thu thuần + Phí dịch vụ + Thuế (tổng lệch 1.000 đồng).", GuestReportRules.MsgProvisional(PmsReportSampleData.SystemDate)],
            (print, header) =>
            {
                var rows = PmsReportSampleData.Rows<GuestReportServiceUsageRowDTO>();
                rows[0].Items = PmsReportSampleData.Rows<GuestReportServiceItemDTO>(1);
                print.ServiceUsage = new GuestReportServiceUsagePageDTO
                {
                    Header = header, Rows = rows, Total = PmsReportSampleData.Total<GuestReportServiceUsageRowDTO>("Tổng", nameof(GuestReportServiceUsageRowDTO.ServiceName)), TotalRows = 3,
                };
            });

    /// <summary>Báo cáo theo đơn MẪU.</summary>
    /// <returns>Chứng từ mẫu.</returns>
    internal static ReportDocument SampleOrders()
        => SampleGuest(EGuestReportKind.Orders, 0, ["Số tiền luỹ kế đến 04/01/2026 08:00. " + GuestReportRules.MsgOrderMoneyNote],
            (print, header) => print.Orders = new GuestReportOrderPageDTO
            {
                Header = header, Rows = PmsReportSampleData.Rows<GuestReportOrderRowDTO>(), Total = PmsReportSampleData.Total<GuestReportOrderRowDTO>("Tổng", nameof(GuestReportOrderRowDTO.BookingReference)), TotalRows = 3,
            });

    private static ReportDocument SampleGuest(EGuestReportKind kind, int viewMode, IEnumerable<string> notes, Action<GuestReportPrintDTO, GuestReportHeaderDTO> attach)
    {
        var header = new GuestReportHeaderDTO
        {
            HotelName = "Khách sạn mẫu", Address = "1 Đường Mẫu, Quận 1", ReportName = GuestReportRules.ReportName(kind), FilterText = PmsReportSampleData.Period,
            DataAt = PmsReportSampleData.DataAt, SystemDate = PmsReportSampleData.SystemDate, UserId = 1, UserObject = new MinApplicationUserDTO { DisplayName = PmsReportSampleData.UserName }, Notes = [.. notes],
        };
        var print = new GuestReportPrintDTO { Header = header };
        attach(print, header);
        return PmsReportDocuments.Guest(print, viewMode, PmsReportSampleData.Fields);
    }
}
