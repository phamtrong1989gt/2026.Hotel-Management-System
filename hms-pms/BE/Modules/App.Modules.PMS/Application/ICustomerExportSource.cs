using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Nguồn dòng của Xuất Excel danh sách khách (R-03-03-62/64) cho khung xuất của lõi: «theo bộ lọc» đi <c>SearchPagedAsync</c>, «Xuất đã chọn» đi <c>IExportRowsEnricher</c>. Cả hai chỉ trả khách của khách sạn của vai trò, chưa ẩn danh hoá,
/// bằng kiểu dòng KHÔNG có số giấy tờ và ngày sinh.
/// </summary>
public interface ICustomerExportSource : ISearchPagedService<CustomerExportRowDTO, CustomerSearchPagedCommand>, IExportRowsEnricher<CustomerExportRowDTO>
{
    /// <summary>Kiểm TRƯỚC khi xuất: <c>search.HotelId</c> khác khách sạn của vai trò ⇒ 403; đơn vị chưa gán khách sạn ⇒ 400.</summary>
    /// <param name="request">Yêu cầu xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task PrepareAsync(ExportRequest<CustomerSearchPagedCommand> request, CancellationToken ct = default);

    /// <summary>Ghi MỘT dòng nhật ký của lần xuất đã thành công: khách sạn, phạm vi / bộ lọc (không giá trị cá nhân), số dòng.</summary>
    /// <param name="request">Yêu cầu xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LogAsync(ExportRequest<CustomerSearchPagedCommand> request, CancellationToken ct = default);
}
