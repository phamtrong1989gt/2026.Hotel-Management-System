namespace App.Modules.PMS.Application;

/// <summary>Khai báo lưu trú còn phải làm của MỘT đơn — MOD-07 công bố cho «Việc hôm nay» của đơn (F-06-01 R-06-01-30). CHỈ ĐỌC, không dữ liệu cá nhân.</summary>
public interface IStayDeclarationDueView
{
    /// <summary>
    /// Hàm làm gì: mọi khách của đơn còn phải khai báo, kèm hạn: hồ sơ chưa khai báo xong (cùng tập với NA-05, KỂ CẢ còn hạn) và khách đã nhận phòng mà CHƯA CÓ hồ sơ (cùng tập với NA-31, <see cref="DeclarationMissingRecords"/>) —
    /// hồ sơ không tự lập khi nhận phòng hay thêm khách (Declaration #9). Tác dụng phụ: chỉ đọc; số truy vấn không tăng theo số phòng.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phần khai báo còn phải làm.</returns>
    Task<StayDeclarationDue> GetByReservationAsync(int reservationId, DateTime businessDate, CancellationToken ct = default);
}
