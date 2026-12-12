using PTCore.Modules.AuditLog.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Đọc nhật ký thao tác <c>adm.Log</c> CỦA MỘT ĐƠN trên CSDL Operational (nhật ký đi theo dữ liệu — OperationalContext nạp cấu hình Log của lõi) cho tab Lịch sử của hộp chi tiết đơn (B5, 2026-12-03).
/// CHỈ ĐỌC: dòng <c>Object = 'Reservation'</c> của đơn, và dòng thao tác tiền (<c>Transaction</c> theo mã giao dịch · <c>Folio</c> theo mã đơn) — người gọi PHẢI kiểm đơn thuộc khách sạn đang mở TRƯỚC
/// (bảng nhật ký không có <c>HotelId</c>) và chỉ đưa mã giao dịch của chính đơn đó.
/// </summary>
public interface IReservationLogRepository : IEntityBaseRepository<Log>, IRoutedRepository<IReservationLogRepository>
{
    /// <summary>
    /// Hàm làm gì: tối đa <paramref name="take"/> dòng nhật ký TIỀN mới nhất của đơn (mọi dòng của các giao dịch <paramref name="transactionIds"/> và dòng mã «MoveTransaction» của Folio đơn).
    /// Tham số: <paramref name="reservationId"/> — đơn; <paramref name="transactionIds"/> — giao dịch của đơn (rỗng ⇒ rỗng); <paramref name="take"/> — số dòng tối đa; <paramref name="ct"/> — token huỷ.
    /// Trả về: dòng, Id giảm dần (không theo dõi). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="transactionIds">Giao dịch của đơn.</param>
    /// <param name="take">Số dòng tối đa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng nhật ký.</returns>
    Task<List<Log>> ListMoneyLinesAsync(int reservationId, IReadOnlyCollection<int> transactionIds, int take, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tối đa <paramref name="take"/> dòng nhật ký của đơn CŨ HƠN con trỏ (thứ tự <c>CreatedDate</c> giảm dần rồi <c>Id</c> giảm dần), lọc nhóm tiền tố hành động và phòng-đơn ở SQL.
    /// Tham số: <paramref name="reservationId"/> — đơn; <paramref name="includePrefixes"/> — chỉ lấy câu mở đầu bằng một trong các tiền tố (null = mọi câu); <paramref name="excludePrefixes"/> — bỏ câu mở đầu
    /// bằng các tiền tố này; <paramref name="roomTokens"/> — câu phải chứa một trong các chuỗi (lọc phòng-đơn; null = không lọc); <paramref name="before"/> — con trỏ (thời điểm, Id, gồm cả thời điểm bằng khi
    /// <paramref name="sameAtAllowed"/>); <paramref name="take"/> — số dòng tối đa; <paramref name="ct"/> — token huỷ. Trả về: dòng (không theo dõi). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="includePrefixes">Tiền tố cần lấy.</param>
    /// <param name="excludePrefixes">Tiền tố cần bỏ.</param>
    /// <param name="roomTokens">Chuỗi nhận diện phòng-đơn.</param>
    /// <param name="before">Con trỏ (thời điểm, Id) — null = mới nhất.</param>
    /// <param name="sameAtAllowed">true ⇒ lấy cả dòng CÙNG thời điểm con trỏ (mọi Id); false ⇒ cùng thời điểm chỉ khi Id nhỏ hơn.</param>
    /// <param name="take">Số dòng tối đa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng nhật ký.</returns>
    Task<List<Log>> ListForReservationAsync(int reservationId, IReadOnlyCollection<string>? includePrefixes, IReadOnlyCollection<string> excludePrefixes, IReadOnlyCollection<string>? roomTokens,
        (DateTime At, int Id)? before, bool sameAtAllowed, int take, CancellationToken ct = default);
}
