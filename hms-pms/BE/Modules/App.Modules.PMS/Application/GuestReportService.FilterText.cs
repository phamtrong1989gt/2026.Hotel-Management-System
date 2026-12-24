using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

// Dòng «Điều kiện lọc» in trên báo cáo: ghi TÊN. Chuỗi MÃ cho nhật ký vẫn do nơi dựng báo cáo tạo (R-15-17-38).
public partial class GuestReportService
{
    /// <summary>Hàm làm gì: dòng lọc F-15-18 bằng tên hình thức và loại. Tác dụng phụ: một lần đọc dịch vụ khi có chọn hình thức.</summary>
    private async Task<string> PaymentShownTextAsync(GuestReportPaymentQuery query, DateTime from, DateTime to, CancellationToken ct)
    {
        var serviceIds = (query.ServiceIds ?? []).Distinct().ToList();
        var kinds = ReportFilterText.Names(query.PaymentKinds, _paymentKindNames);
        var shift = query.UnassignedShiftOnly ? "Chỉ giao dịch không gắn ca" : query.ShiftId is { } id ? $"Ca: {id}" : "Ca: Tất cả";
        return $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Hình thức: {ReportFilterText.Names(serviceIds, await ServiceNamesAsync(serviceIds, ct))}; Loại: {kinds}; {shift}"
               + (query.IncludeCancelled ? "; Gồm giao dịch đã huỷ" : string.Empty) + (string.IsNullOrWhiteSpace(query.Keyword) ? string.Empty : "; Tìm kiếm: có nhập");
    }

    /// <summary>Hàm làm gì: dòng lọc F-15-17 bằng tên loại dịch vụ, dịch vụ, người ghi. Tác dụng phụ: tối đa ba lần đọc, chỉ với ô có chọn.</summary>
    private async Task<string> UsageShownTextAsync(GuestReportServiceUsageQuery query, DateTime from, DateTime to, CancellationToken ct)
    {
        var typeIds = (query.ServiceTypeIds ?? []).Distinct().ToList();
        var types = typeIds.Count == 0 ? [] : (await _serviceTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var serviceIds = (query.ServiceIds ?? []).Distinct().ToList();
        var users = (query.CreatedUserIds ?? []).Distinct().Select(id => new GuestReportServiceUsageRowDTO { CreatedUser = id }).ToList();
        if (users.Count > 0)
            await _userMapping.MapUserObjectsAsync<GuestReportServiceUsageRowDTO, MinApplicationUserDTO>(users);
        var userNames = users.ToDictionary(x => x.CreatedUser, x => x.CreatedUserObject?.DisplayName ?? string.Empty);
        return $"{GuestReportRules.Day(from)} – {GuestReportRules.Day(to)}; Loại dịch vụ: {ReportFilterText.Names(typeIds, types)}; Dịch vụ: {ReportFilterText.Names(serviceIds, await ServiceNamesAsync(serviceIds, ct))}; "
               + $"Người ghi: {ReportFilterText.Names(query.CreatedUserIds, userNames)}"
               + (query.IncludeCancelled ? "; Gồm giao dịch đã huỷ" : string.Empty) + (string.IsNullOrWhiteSpace(query.Keyword) ? string.Empty : "; Tìm kiếm: có nhập");
    }

    private static readonly Dictionary<int, string> _paymentKindNames = new() { [0] = "Thanh toán", [1] = "Đặt cọc", [2] = "Hoàn tiền", [3] = "Ghi công nợ" };
}
