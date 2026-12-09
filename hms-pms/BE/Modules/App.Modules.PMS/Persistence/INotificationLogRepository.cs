using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="NotificationLog"/> — bảng của MOD-14; ở module Customer (#20) CHỈ ĐỌC để đếm <c>CustomerId</c> (R-03-03-36, DC-12; luật B1–B2). Entity THEO KHÁCH SẠN (hàm chuẩn đã lọc theo khách sạn của request).
/// </summary>
public interface INotificationLogRepository : IEntityBaseRepository<NotificationLog>, IRoutedRepository<INotificationLogRepository>
{
    /// <summary>Đếm dòng nhật ký gửi của khách sạn đang mở theo mẫu đã dùng — MỘT truy vấn gom (IX_NotificationLog_TemplateId); module Mẫu thông báo (#42) dùng để chặn xoá (R-14-01-14).</summary>
    /// <param name="templateIds">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id mẫu → số dòng (mẫu không có dòng không có khoá).</returns>
    Task<Dictionary<int, int>> CountByTemplateAsync(IReadOnlyCollection<int> templateIds, CancellationToken ct = default);

    /// <summary>
    /// Đếm dòng nhật ký của khách sạn đang mở theo <c>Status</c> bằng MỘT câu GROUP BY (chip trạng thái M1 — module NotificationLog #45, R-14-04-51). Tham số: <paramref name="predicate"/> — bộ lọc đã dựng ở dịch vụ (KHÔNG chứa Status);
    /// <paramref name="ct"/> — token huỷ. Trả về: Status → số dòng. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo trạng thái.</returns>
    Task<Dictionary<byte, int>> CountByStatusAsync(Expression<Func<NotificationLog, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Chiếm khoá ứng dụng ĐỘC QUYỀN chủ = PHIÊN kết nối (R-14-04-13, R-14-04-40 — module #45): giữ qua lời gọi nhà cung cấp mà KHÔNG giữ giao dịch CSDL. Tham số: <paramref name="resource"/> — tên khoá (≤ 255);
    /// <paramref name="timeout"/> — thời gian chờ tối đa (0 = không chờ); <paramref name="ct"/> — token huỷ. Trả về: đối tượng nhả khoá (Dispose ⇒ <c>sp_releaseapplock</c> + đóng kết nối đã mở), hoặc <c>null</c> khi hết thời gian chờ.
    /// Tác dụng phụ: mở kết nối của DbContext và giữ tới khi nhả.
    /// </summary>
    /// <param name="resource">Tên khoá.</param>
    /// <param name="timeout">Thời gian chờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khoá đã chiếm hoặc null.</returns>
    Task<IAsyncDisposable?> TryAcquireSendLockAsync(string resource, TimeSpan timeout, CancellationToken ct = default);
}
