using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Modules.ReportCenter.Application;

namespace App.Modules.PMS.Application;

public static partial class PmsReportSources
{
    /// <summary>Báo cáo khách (F-15-14…19).</summary>
    public static PmsReportSource Guest(IServiceProvider provider, EGuestReportKind kind)
    {
        var service = provider.GetRequiredService<IGuestReportService>();
        var contexts = provider.GetRequiredService<PmsReportContexts>();
        var printer = provider.GetRequiredService<IPmsReportPrinter>();
        var header = provider.GetRequiredService<IPmsReportHeader>();
        var (code, name) = kind switch
        {
            EGuestReportKind.GuestsByNationality => ("pms.guest.nationality", "Khách theo quốc tịch và hạng khách"),
            EGuestReportKind.CancelNoShow => ("pms.guest.cancel", "Tỷ lệ huỷ và NoShow"),
            EGuestReportKind.StayLength => ("pms.guest.stay-length", "Số đêm lưu trú trung bình"),
            EGuestReportKind.ServiceUsage => ("pms.guest.service-usage", "Dịch vụ sử dụng"),
            EGuestReportKind.GuestPayments => ("pms.guest.payments", "Thanh toán của khách"),
            EGuestReportKind.Orders => ("pms.guest.orders", "Báo cáo theo đơn"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        return new PmsReportSource(code, name, "GuestReport", header,
            async ct => GuestParameters(kind, await contexts.GuestAsync(ct)),
            (values, ct) =>
            {
                var command = GuestCommand(kind, values);
                return DocumentAsync(service.Print(command, ct), data => PmsReportDocuments.Guest(data, command.ViewMode, printer.Fields));
            },
            async (parameter, ct) =>
            {
                if (parameter != "partnerIds") return [];
                var partners = await service.GetPartners(new GuestReportPartnerQuery { PageIndex = 1, PageSize = 100 }, ct);
                return [.. (partners.Data ?? []).Select(x => new ReportOption(x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), x.Name))];
            },
            layouts: PmsReportPrintSlots.LayoutsOf(kind));   // sửa mẫu (A-220…): trừ Thanh toán của khách (số bảng đổi theo dữ liệu)
    }

    private static IReadOnlyList<ReportParameter> GuestParameters(EGuestReportKind kind, GuestReportContextDTO context)
    {
        var month = Range(context.MonthStart, context.SystemDate);
        var roomTypes = Many("roomTypeIds", "Loại phòng", context.RoomTypes.Select(x => (x.Id, x.Name)));
        return kind switch
        {
            EGuestReportKind.GuestsByNationality => [month, Choice("viewMode", "Xem theo", "Theo quốc tịch", "Theo hạng khách")],
            EGuestReportKind.CancelNoShow =>
            [
                month,
                Choice("viewMode", "Xem theo", "Theo loại phòng", "Theo nhóm nguồn khách"),
                Choice("basisMode", "Tính theo", "Ngày nhận", "Ngày đặt"),
                roomTypes,
            ],
            EGuestReportKind.StayLength => [month, roomTypes],
            EGuestReportKind.ServiceUsage =>
            [
                month,
                Many("serviceTypeIds", "Loại dịch vụ", context.ServiceTypes.Select(x => (x.Id, x.Name))),
                Many("serviceIds", "Dịch vụ", context.RevenueServices.Select(x => (x.Id, x.Name))),
                Keyword("Mã đơn hoặc số phòng"),
                Flag("includeCancelled", "Gồm giao dịch đã huỷ"),
            ],
            EGuestReportKind.GuestPayments =>
            [
                month,
                Many("serviceIds", "Hình thức thanh toán", context.PaymentServices.Select(x => (x.Id, x.Name))),
                Many("paymentKinds", "Loại thanh toán", [(0, "Thanh toán"), (1, "Đặt cọc"), (2, "Hoàn tiền"), (3, "Ghi công nợ")]) with { Default = "0,1,2,3" },
                Keyword("Mã đơn hoặc số phòng"),
                Flag("includeCancelled", "Gồm giao dịch đã huỷ"),
            ],
            EGuestReportKind.Orders =>
            [
                month,
                Choice("basisMode", "Tính theo", "Ngày trả", "Ngày nhận", "Ngày ghi giao dịch"),
                Choice("orderStatus", "Trạng thái đơn", "Tất cả", "In-house", "Checked out"),
                new ReportParameter("partnerIds", "Đối tác", ReportParameterKind.MultiSelect) { DynamicOptions = true },
                new ReportParameter("roomCode", "Số phòng", ReportParameterKind.Text),
            ],
            _ => [],
        };
    }

    private static GuestReportOutputCommand GuestCommand(EGuestReportKind kind, PmsReportValues values)
    {
        var (from, to) = values.Range("range");
        var command = new GuestReportOutputCommand
        {
            Report = kind,
            FromDate = from,
            ToDate = to,
            ViewMode = values.Number("viewMode"),
            BasisMode = values.Number("basisMode"),
            RoomTypeIds = values.Ids("roomTypeIds"),
            ServiceTypeIds = values.Ids("serviceTypeIds"),
            ServiceIds = values.Ids("serviceIds"),
            PartnerIds = values.Ids("partnerIds"),
            Keyword = values.Text("keyword"),
            RoomCode = values.Text("roomCode"),
            IncludeCancelled = values.Flag("includeCancelled"),
            OrderStatus = values.Number("orderStatus"),
        };
        if (values.Ids("paymentKinds") is { Count: > 0 } kinds) command.PaymentKinds = kinds;   // bỏ trống = mọi loại (mặc định của lệnh)
        return command;
    }
}
