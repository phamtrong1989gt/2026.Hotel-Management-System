using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng ĐỌC khách mà module Khách hàng công bố cho module khác (A-08; KHÔNG endpoint): VW-09 (tìm nhanh, tra theo mã — chỉ cột trong phạm vi người đọc) và VW-18 (số giấy tờ theo lô cho MOD-07 / MOD-09).
/// CHỈ ĐỌC; <c>hotelId</c> bắt buộc và PHẢI bằng khách sạn của ngữ cảnh. Người gọi tự gác quyền ở endpoint của mình.
/// </summary>
public interface ICustomerDirectory
{
    /// <summary>VW-09 tìm nhanh: tối đa 20 khách chưa ẩn danh hoá / gộp khớp chuỗi ở họ tên, điện thoại, email, số giấy tờ (R-03-03-50).</summary>
    /// <param name="query">Khách sạn, người đọc, cột.</param>
    /// <param name="term">Chuỗi tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng chỉ gồm cột đã nêu.</returns>
    Task<APIResponse<List<CustomerDirectoryRowDTO>>> SearchAsync(CustomerDirectoryQuery query, string? term, CancellationToken ct = default);

    /// <summary>VW-09 tra theo 1–100 mã, kể cả khách ẩn danh hoá / gộp (kèm cờ); mã không thuộc khách sạn không có trong kết quả (R-03-03-53).</summary>
    /// <param name="query">Khách sạn, người đọc, cột.</param>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng.</returns>
    Task<APIResponse<List<CustomerDirectoryRowDTO>>> GetByIdsAsync(CustomerDirectoryQuery query, IReadOnlyCollection<int> customerIds, CancellationToken ct = default);

    /// <summary>VW-18: số giấy tờ nguyên văn + loại cho 1–5.000 mã khác nhau, mỗi mã một kết quả; chỉ MOD-07, MOD-09 (R-03-03-54).</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="reader">Module đọc.</param>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một kết quả mỗi mã.</returns>
    Task<APIResponse<List<CustomerIdentityNumberDTO>>> GetIdentityNumbersAsync(int? hotelId, ECustomerReader reader, IReadOnlyCollection<int> customerIds, CancellationToken ct = default);
}
