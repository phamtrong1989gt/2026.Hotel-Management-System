namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm điều kiện trả phòng mà MOD-08 đăng ký vào GATE-03 (Check-out) và GATE-04 (huỷ hoặc NoShow) (F-08-09 R-08-09-28, 33…39; A-111 mục 2): dịch vụ TRONG TIẾN TRÌNH; chủ cổng (MOD-06) gọi trong giao dịch của họ và gộp vướng của mọi bên đăng ký.
/// CHỈ ĐỌC (R-08-09-2). KHÔNG làm GATE-05, 06, 10, 12 và kiểm NA (chờ #24 đợt 2, #29, #34 …). Reservation #28 đợt 3 sẽ gọi; ĐỢT 2 KHÔNG sửa Reservation để gọi. Khối «Điều kiện trả phòng» (M24) dùng chính hai hàm này ở chế độ xem trước.
/// </summary>
public interface IFolioCheckoutGate
{
    /// <summary>
    /// Hàm làm gì: GATE-03 — thiếu tiền phòng (<c>THIEU_TIEN_PHONG</c>, Chặn), số dư từng bill của Folio phòng-đơn khác 0 (<c>SO_DU_BILL</c>, Chặn), phòng cuối của đơn thì mọi bill của mọi Folio còn lại (kể cả MAIN) cũng phải bằng 0, Tiền DV khác Tiền thanh toán đính phòng (<c>LECH_THANH_TOAN_PHONG</c>, Chặn — Reservation decisions #148), và cảnh báo về muộn (<c>THIEU_PHU_PHI_EAL_OUT</c>, Cảnh báo).
    /// Tham số: <paramref name="request"/> — ngữ cảnh lệnh. Trả về: danh sách vướng (rỗng nếu đạt); phòng-đơn không tồn tại hoặc thuộc khách sạn khác ⇒ MỘT vướng Chặn <c>NOT_FOUND</c>. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="request">Ngữ cảnh GATE-03.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các vướng.</returns>
    Task<IReadOnlyList<FolioGateIssue>> CheckCheckoutAsync(FolioCheckoutGateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: GATE-04 — mỗi bill của Folio phòng-đơn được chọn PHẢI bằng 0; nếu sau thao tác đơn không còn phòng-đơn Booked / Checkin thì MỌI bill của mọi Folio kể cả sổ quỹ chung cũng bằng 0 (DC-16). Mỗi bill khác 0 là một vướng Chặn <c>SO_DU_BILL</c>.
    /// Tham số: <paramref name="request"/> — đơn và các phòng-đơn được chọn. Trả về: danh sách vướng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="request">Ngữ cảnh GATE-04.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các vướng.</returns>
    Task<IReadOnlyList<FolioGateIssue>> CheckCancelAsync(FolioCancelGateRequest request, CancellationToken ct = default);
}
