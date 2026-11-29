using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Payment"/> (ca B — Operational, gắn route; entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>: mọi hàm đọc / ghi chuẩn của <see cref="IEntityBaseRepository{T}"/> tự lọc theo khách sạn của vai trò, hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403 — A-84, A-97). Không đường đọc chéo.
/// Khai thêm MỘT hàm cần truy vấn gom: <see cref="CountByStatusAsync"/> (hàng chip trạng thái, Rule 16). Đếm tham chiếu đơn đặt phòng đi qua <see cref="IReservationRepository.CountByPaymentAsync"/>; lọc Mã / Tên / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IPaymentRepository : IEntityBaseRepository<Payment>, IRoutedRepository<IPaymentRepository>, ICrossHotelWriteRepository<Payment>
{
    /// <summary>
    /// Hàm làm gì: đếm số hình thức thanh toán CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="Payment.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application;
    /// <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Payment, bool>> predicate, CancellationToken ct = default);
}
