namespace App.Modules.PMS.Application;

/// <summary>Ba ngoại lệ ghi đè của nhật ký chỉ ghi thêm (INV-01, R-14-04-4): K76 che địa chỉ (EV-24, hết hạn lưu CF-26) và đổi CustomerId khi gộp khách (EV-30). Mỗi cột ghi đè MỘT dòng adm.Log CÙNG giao dịch (R-14-04-49).</summary>
public interface INotificationAddressMasker
{
    /// <summary>Hàm làm gì: che mọi dòng chưa che của (khách sạn đang chạy, khách) — R-14-04-45, 48. Tham số: khách, token huỷ. Trả về: số dòng đã che. Tác dụng phụ: UPDATE + adm.Log và lưu TRONG giao dịch của nơi gọi (bên nhận EV-24 dùng chung DbContext của ẩn danh hoá — lỗi ⇒ ném, ẩn danh hoá lùi); theo lô 500.</summary>
    /// <param name="customerId">Khách đã ẩn danh hoá.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số dòng đã che.</returns>
    Task<int> MaskCustomerAsync(int customerId, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đổi CustomerId bị gộp sang khách giữ (R-14-04-50). Tham số: khách bị gộp, khách giữ, token huỷ. Trả về: số dòng đổi. Tác dụng phụ: UPDATE + adm.Log «CustomerId: cũ → mới», lưu TRONG giao dịch của nơi gọi (EV-30 — lỗi ⇒ ném, gộp lùi).</summary>
    /// <param name="mergedCustomerId">Khách bị gộp.</param>
    /// <param name="keepCustomerId">Khách giữ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số dòng đổi.</returns>
    Task<int> ReassignCustomerAsync(int mergedCustomerId, int keepCustomerId, CancellationToken ct = default);

    /// <summary>Hàm làm gì: che tối đa 1000 dòng quá hạn lưu, cũ nhất trước (R-14-04-47, CF-26). Tham số: số ngày lưu, bây giờ, token huỷ. Trả về: số dòng đã che. Tác dụng phụ: UPDATE + adm.Log.</summary>
    /// <param name="retentionDays">AddressRetentionDays.</param>
    /// <param name="now">Bây giờ (UTC+7).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số dòng đã che.</returns>
    Task<int> MaskExpiredAsync(int retentionDays, DateTime now, CancellationToken ct = default);
}
