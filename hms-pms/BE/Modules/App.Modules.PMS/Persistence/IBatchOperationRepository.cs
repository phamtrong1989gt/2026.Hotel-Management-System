using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="BatchOperation"/> (bảng NỀN TẢNG dùng chung, entity THEO KHÁCH SẠN — DC-13): mọi đọc / ghi qua lớp nền có phạm vi (H1). Tạo ở module #30 Housekeeping; module sau dùng lại.
/// </summary>
public interface IBatchOperationRepository : IEntityBaseRepository<BatchOperation>, IRoutedRepository<IBatchOperationRepository>
{
    /// <summary>
    /// Hàm làm gì: tra các lô theo danh sách mã chống lặp trong khách sạn của request (lô con tự chia của MỘT ý định — R-05-03-20). Tham số: <paramref name="requestIds"/> — mã đã chuẩn hoá; <paramref name="tracking"/> — theo dõi để sửa;
    /// <paramref name="ct"/> — token huỷ. Trả về: các lô tìm thấy (khách sạn khác KHÔNG thấy), sắp theo Id. Tác dụng phụ: một lần đọc; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="requestIds">Các mã chống lặp.</param>
    /// <param name="tracking">Theo dõi thực thể để sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các lô.</returns>
    Task<List<BatchOperation>> GetByRequestIdsAsync(IReadOnlyCollection<string> requestIds, bool tracking, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tra MỌI lô con của MỘT ý định — <c>RequestId</c> = <paramref name="rootRequestId"/> hoặc bắt đầu bằng «<paramref name="rootRequestId"/>#» (R-05-03-20). Tham số: mã gốc; <paramref name="tracking"/> — theo dõi để sửa; token huỷ.
    /// Trả về: các lô sắp theo Id tăng dần (khách sạn khác KHÔNG thấy). Tác dụng phụ: một lần đọc có phạm vi.
    /// </summary>
    /// <param name="rootRequestId">Mã ý định gốc.</param>
    /// <param name="tracking">Theo dõi thực thể để sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các lô.</returns>
    Task<List<BatchOperation>> GetByRootRequestIdAsync(string rootRequestId, bool tracking, CancellationToken ct = default);
}
