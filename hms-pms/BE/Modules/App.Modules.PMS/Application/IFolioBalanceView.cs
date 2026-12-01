namespace App.Modules.PMS.Application;

/// <summary>
/// VW-06 (số dư) và VW-22 (bill của đơn) mà MOD-08 công bố cho module khác (F-08-09 R-08-09-4…27; A-111 mục 2): dịch vụ TRONG TIẾN TRÌNH, gọi qua DI (A-08). Module khác KHÔNG đọc bảng <c>Transaction</c> trực tiếp để tính số dư.
/// CHỈ ĐỌC: không tạo / sửa / xoá bản ghi, không lấy khoá ghi, không ghi <c>adm.Log</c>, không phát sự kiện (R-08-09-2); gọi trong giao dịch của người gọi thì phản ánh đúng dữ liệu của giao dịch đó. Chỉ khách sạn của vai trò đang dùng (H1; R-08-09-3).
/// Reservation #28 đợt 3 sẽ gọi cho Check-out / huỷ; ĐỢT 2 KHÔNG sửa Reservation để gọi.
/// </summary>
public interface IFolioBalanceView
{
    /// <summary>
    /// Hàm làm gì: VW-06 theo đơn — <c>Balance</c> đơn và từng Folio, đơn hoàn tất (DC-16), công nợ treo. Tham số: <paramref name="reservationId"/> — đơn; <paramref name="asOfDate"/> — chỉ áp cho <c>Balance</c> (trống hoặc sau ngày hệ thống = ngày hệ thống hiện tại, KHÔNG báo lỗi — R-08-09-7);
    /// <paramref name="ct"/> — token huỷ. Trả về: kết quả, hoặc <c>null</c> khi đơn không tồn tại / thuộc khách sạn khác. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="reservationId">Id đơn.</param>
    /// <param name="asOfDate">Chỉ tính giao dịch có <c>DateSystem</c> không sau ngày này.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dư của đơn hoặc <c>null</c>.</returns>
    Task<FolioOrderBalance?> GetOrderBalanceAsync(int reservationId, DateTime? asOfDate = null, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: VW-22 — các bill CÓ giao dịch hiệu lực của nhiều đơn (1..100 mã), lọc dấu số dư, phân trang DC-14. Tham số: <paramref name="query"/> — danh sách đơn, dấu số dư, trang. Trả về: một trang bill hoặc từ chối cả lời gọi
    /// («Danh sách đơn không được rỗng» / «Danh sách đơn tối đa 100 mã»). Tác dụng phụ: chỉ đọc; mã đơn của khách sạn khác không tạo dòng; nhóm cột thông tin khách (R-08-09-24) KHÔNG công bố ở đợt 2.
    /// </summary>
    /// <param name="query">Điều kiện.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang bill.</returns>
    Task<FolioBillPageResult> GetBillsAsync(FolioBillQuery query, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: VW-06 theo phòng-đơn (điểm b–h): đủ tiền phòng (theo <paramref name="checkoutDate"/> và <paramref name="sameDayCheckout"/>), đóng sổ, số giao dịch hiệu lực, giờ ra đã tính, <c>RoomHourTotal</c>, cờ giờ / phụ phí, <c>AllowManualHourPrice</c>.
    /// Trả về: sự thật của phòng-đơn hoặc <c>null</c> khi phòng-đơn không tồn tại / thuộc khách sạn khác. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="reservationRoomId">Id phòng-đơn.</param>
    /// <param name="checkoutDate">Ngày trả kiểm (trống = ngày trả của phòng-đơn).</param>
    /// <param name="sameDayCheckout">Ra trong ngày nhận phòng (0 đêm).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Sự thật của phòng-đơn hoặc <c>null</c>.</returns>
    Task<FolioRoomFacts?> GetRoomFactsAsync(int reservationRoomId, DateTime? checkoutDate = null, bool sameDayCheckout = false, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: DC-16 — đơn đã HOÀN TẤT chưa (mọi phòng-đơn nhóm Cuối, tổng đơn và MỌI bill của mọi Folio bằng 0). Trả về: true / false; đơn không tồn tại ⇒ false. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="reservationId">Id đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>true khi đơn hoàn tất.</returns>
    Task<bool> IsOrderCompletedAsync(int reservationId, CancellationToken ct = default);
}
