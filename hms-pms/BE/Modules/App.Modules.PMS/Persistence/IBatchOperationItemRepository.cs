using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="BatchOperationItem"/> (bảng NỀN TẢNG dùng chung, KHÔNG <c>HotelId</c>): phạm vi khách sạn do DỊCH VỤ bảo đảm — chỉ gọi với Id lô ĐÃ nạp qua <see cref="IBatchOperationRepository"/> có phạm vi
/// (mẫu <see cref="IRoomConnectionRepository"/>). Khoá tổ hợp ⇒ hàm theo Id của lớp nền KHÔNG dùng được.
/// </summary>
public interface IBatchOperationItemRepository : IEntityBaseRepository<BatchOperationItem>, IRoutedRepository<IBatchOperationItemRepository>
{
    /// <summary>
    /// Hàm làm gì: đọc mọi dòng của các lô đã kiểm phạm vi, sắp theo (lô, số dòng). Tham số: <paramref name="batchIds"/> — Id lô (đã nạp có phạm vi); <paramref name="tracking"/> — theo dõi để sửa; <paramref name="ct"/> — token huỷ.
    /// Trả về: các dòng. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="batchIds">Id các lô.</param>
    /// <param name="tracking">Theo dõi thực thể để sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng của lô.</returns>
    Task<List<BatchOperationItem>> GetByBatchIdsAsync(IReadOnlyCollection<int> batchIds, bool tracking, CancellationToken ct = default);
}
