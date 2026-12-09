namespace App.Modules.PMS.Persistence;

/// <summary>
/// Truy vấn GOM ở CSDL cho các kiểm cổng MOD-10 (F-10-07; A-123(3) «Sum / Count trong CSDL», điều phối chốt áp cho NA của MOD-10): cài ở <see cref="ShiftRepository"/> (tệp <c>ShiftRepository.Audit.cs</c>),
/// đăng ký DI = CÙNG thể hiện <see cref="IShiftRepository"/> (mẫu <see cref="IShiftRowLock"/>). Mọi truy vấn CHỈ ĐỌC, chỉ khách sạn của request (bộ lọc H1 + điều kiện <c>HotelId</c> tường minh).
/// </summary>
public interface IShiftAuditQueries
{
    /// <summary>
    /// Hàm làm gì: NA-12 — giao dịch có <c>DateSystem</c> = <paramref name="day"/> và có <c>ShiftId</c> mà vướng (a) hoặc (b) (R-10-07-27), MỘT truy vấn nối trái với <c>Shift</c>.
    /// Tham số: ngày D; token huỷ. Trả về: CHỈ các dòng vướng, sắp mã đơn → <c>CreatedDate</c> → mã (R-10-07-13). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="day">Ngày kinh doanh D.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vướng.</returns>
    Task<List<ShiftLinkIssueRow>> TransactionLinkIssuesAsync(DateTime day, CancellationToken ct = default);

    /// <summary>Hàm làm gì: NA-13 (a) — tổng thu / chi tiền mặt thật theo ca, GROUP BY <c>ShiftId</c>. Tham số: mã ca; token huỷ. Trả về: từ điển mã ca → tổng (ca không có giao dịch thì vắng). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="shiftIds">Mã ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tổng theo ca.</returns>
    Task<Dictionary<int, ShiftCashSums>> CashByShiftAsync(int[] shiftIds, CancellationToken ct = default);

    /// <summary>Hàm làm gì: NA-13 (a) — tổng Nộp két / Chi theo ca, GROUP BY <c>ShiftId</c> với luật dùng chung <c>ShiftMovementTotals</c>. Tham số: mã ca; token huỷ. Trả về: từ điển mã ca → tổng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="shiftIds">Mã ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tổng theo ca.</returns>
    Task<Dictionary<int, ShiftMovementSums>> MovementTotalsAsync(int[] shiftIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: NA-13 (c1) — số khoản Nộp két / Chi ghi sau <c>FirstCountedAt</c> của ca hoặc đã huỷ có <c>UpdatedDate</c> sau mốc, cộng số lần Sửa tiền đầu ca ghi sau mốc (R-10-07-30),
    /// đếm ở CSDL (nối với <c>Shift</c> để so mốc riêng từng ca). Tham số: mã ca; token huỷ. Trả về: từ điển mã ca → số (0 thì vắng). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="shiftIds">Mã ca (ca đóng thường).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số khoản / lần sửa ghi sau lần đếm đầu theo ca.</returns>
    Task<Dictionary<int, int>> LateRecordCountsAsync(int[] shiftIds, CancellationToken ct = default);
}
