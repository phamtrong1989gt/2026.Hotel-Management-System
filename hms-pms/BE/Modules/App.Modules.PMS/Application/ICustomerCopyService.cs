using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Sao chép hồ sơ khách từ khách sạn khác về khách sạn đang mở (MOD-03 · F-03-08, K69 — A-121): đọc nguồn CHỈ ĐỌC (đọc chéo, ngoại lệ có tên của INV-05), ghi CHỈ ở khách sạn đích của vai trò.
/// </summary>
public interface ICustomerCopyService
{
    /// <summary>Hàm làm gì: Xem trước — mỗi khách một kết quả (R-03-08-7…11), KHÔNG ghi.</summary>
    /// <param name="command">Nguồn + khách đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng xem trước, hoặc lỗi cả lệnh (SELECTION_REQUIRED / LIMIT_EXCEEDED / SOURCE_INVALID).</returns>
    Task<APIResponse<CustomerCopyPreviewDTO>> PreviewCopy(CopyCustomersCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Áp dụng — ghi khách mới ở đích, mỗi khách một giao dịch (R-03-08-12…25).</summary>
    /// <param name="command">Nguồn + khách + «Vẫn tạo» + RequestId.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả (gửi lại cùng RequestId ⇒ bảng lần đầu).</returns>
    Task<APIResponse<CustomerCopyResultDTO>> Copy(CopyCustomersCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tập khách sạn NGUỒN được phép (A-129 mục 3, R-03-08-4): khách sạn đang Sử dụng, khác khách sạn của vai trò, mà người dùng có vai trò ở đơn vị của nó (<c>adm.UserRoleDepartment</c> ↔ <c>Hotel.DepartmentMappingId</c>).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: Id khách sạn. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tập Id khách sạn nguồn được phép.</returns>
    Task<HashSet<int>> CopySourceHotelIdsAsync(CancellationToken ct = default);
}
