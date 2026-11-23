using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Payment"/> (ca B — Operational, gắn route). Hàm đọc / ghi chuẩn (tìm phân trang, đếm, thêm, sửa, xoá) lấy từ <see cref="IEntityBaseRepository{T}"/>;
/// khai thêm hai hàm cần truy vấn gom: <see cref="CountByStatusAsync"/> (hàng chip trạng thái, Rule 16) và <see cref="CountReservationsByPaymentAsync"/> (đếm tham chiếu theo lô — R-01-07-22/23).
/// Lọc Mã / Tên / Trạng thái do dịch vụ dựng bằng <c>SearchBuilder</c>.
/// </summary>
public interface IPaymentRepository : IEntityBaseRepository<Payment>, IRoutedRepository<IPaymentRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm số hình thức thanh toán theo cờ <see cref="Payment.Status"/> bằng MỘT câu GROUP BY ở CSDL (nền của hàng chip trạng thái, Rule 16 — M1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (Mã / Tên; KHÔNG chứa cột chip), nhận biểu thức nguyên thuỷ để Persistence không phụ thuộc Command của Application;
    /// <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Payment, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm đơn đặt phòng (<see cref="Reservation"/>) theo từng hình thức thanh toán bằng MỘT câu GROUP BY (nền của đếm tham chiếu theo lô — R-01-07-22/23, DC-12).
    /// Tham số: <paramref name="paymentIds"/> — các Id hình thức thanh toán cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «PaymentId → số đơn» chỉ gồm hình thức CÓ đơn (hàng <c>PaymentId</c> NULL không tính). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// [AI-PROPOSED] Hàm đặt ở repository của CHÍNH module (đọc <c>Reservation</c> qua cùng DbContext) thay vì thêm vào <c>IReservationRepository</c>: repository đó là tệp của module khác (luật B2 — dùng nguyên, không ghi đè).
    /// </summary>
    /// <param name="paymentIds">Các Id hình thức thanh toán cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn theo từng Id hình thức có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountReservationsByPaymentAsync(IReadOnlyCollection<int> paymentIds, CancellationToken ct = default);
}
