using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hàm đếm tham chiếu DC-12 tới ô giá ngày (R-04-01-28): module giữ khoá ngoại tới <c>TicketPriceForDay</c> thay bản cài mặc định khi được sinh. Xoá giá gọi theo lô tối đa 100 mã ô, TRONG giao dịch xoá.
/// </summary>
public interface IDayPriceReferenceCounter
{
    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu các ô của MỘT lô. Tham số: <paramref name="priceIds"/> — tối đa 100 mã ô cùng bảng; <paramref name="ct"/> — token huỷ.
    /// Trả về: số bản ghi theo từng bảng (chỉ bảng có tham chiếu). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="priceIds">Mã các ô giá của lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi tham chiếu theo bảng.</returns>
    Task<IReadOnlyList<DayPriceReferenceCountDTO>> CountAsync(IReadOnlyList<int> priceIds, CancellationToken ct = default);
}
