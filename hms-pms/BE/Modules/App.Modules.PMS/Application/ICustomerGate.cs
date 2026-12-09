using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-11 — cổng kiểm trước khi ẩn danh hoá / gộp khách (MOD-03 làm chủ; F-03-05 R-03-05-5…8, F-03-07 R-03-07-8…10): chạy MỌI <see cref="ICustomerGateCheck"/> đã đăng ký rồi gộp kết quả.
/// </summary>
public interface ICustomerGate
{
    /// <summary>
    /// Hàm làm gì: chạy cổng cho (các) khách của khách sạn đang mở. Tham số: <paramref name="operation"/> — thao tác; <paramref name="customerIds"/> — mã khách; <paramref name="isBatch"/> — lô (thêm kiểm thời hạn lưu); <paramref name="ct"/> — token huỷ.
    /// Trả về: vướng gộp (bên đăng ký quá CF-31 ⇒ vướng chặn <c>QUA_THOI_GIAN</c>; ném lỗi ⇒ vướng chặn <c>KIEM_TRA_LOI</c>). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="operation">Thao tác.</param>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="isBatch">Lô ẩn danh hoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả cổng.</returns>
    Task<CustomerGateResultDTO> RunAsync(ECustomerGateOperation operation, IReadOnlyList<int> customerIds, bool isBatch, CancellationToken ct);
}
