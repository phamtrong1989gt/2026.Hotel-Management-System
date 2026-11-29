using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng LỆNH mà module Khách hàng công bố cho module khác (A-08; KHÔNG endpoint): CMD-04 tạo hoặc tìm khách (F-03-03, R-03-03-44…49) và CMD-09 ghi đồng ý bật (F-03-04, R-03-04-15…20).
/// <c>HotelId</c> của lệnh PHẢI bằng khách sạn của ngữ cảnh (khác ⇒ 403). Người gọi tự gác quyền ở endpoint của mình.
/// </summary>
public interface ICustomerCommands
{
    /// <summary>CMD-04 — chế độ <c>Check</c> trả kết quả dự kiến; <c>Apply</c> ghi và chống gửi trùng theo (khách sạn, <c>RequestId</c>).</summary>
    /// <param name="command">Thông tin khách + chính sách trùng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả <c>Created</c> / <c>Existing</c> / <c>Duplicate</c>, hoặc lỗi thiếu trường.</returns>
    Task<APIResponse<CustomerFindOrCreateResultDTO>> FindOrCreateAsync(FindOrCreateCustomerCommand command, CancellationToken ct = default);

    /// <summary>CMD-09 — bật đồng ý của MỘT kênh trong một giao dịch; chống gửi trùng theo <c>RequestId</c>.</summary>
    /// <param name="command">Khách, kênh, nguồn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả; khách ẩn danh / đã gộp ⇒ <c>ERR-STATE</c>.</returns>
    Task<APIResponse<CustomerConsentCommandResultDTO>> GrantConsentAsync(GrantCustomerConsentCommand command, CancellationToken ct = default);
}
