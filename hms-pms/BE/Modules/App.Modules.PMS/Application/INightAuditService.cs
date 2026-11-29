using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ của controller <c>NightAudit</c> (MOD-11). Đợt 1 CHỈ ĐỌC (F-11-01 xem ngày hệ thống, R-11-01-24); Đóng ngày / Mở lại / Sửa ngày (F-11-02, 03, 05) HOÃN.</summary>
public interface INightAuditService : IService<TimeSystem>
{
    /// <summary>
    /// Hàm làm gì: dữ liệu hộp «Ngày hệ thống» của khách sạn đang làm việc. Tham số: <paramref name="ct"/> — token huỷ. Trả về: khách sạn, ngày hệ thống (trống nếu chưa có), ngày đồng hồ UTC+7, chênh lệch.
    /// Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dữ liệu hiển thị.</returns>
    Task<APIResponse<NightAuditCurrentDateDTO>> GetCurrentDate(CancellationToken ct = default);
}
