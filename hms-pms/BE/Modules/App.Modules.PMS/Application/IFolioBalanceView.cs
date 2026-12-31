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
    /// (THÊM 2026-12-05 — Reservation decisions #113) kết quả mang thêm <see cref="FolioOrderBalance.RoomMoney"/>: khối tiền <see cref="FolioListMoney"/> TỪNG Folio phòng-đơn, cùng lần đọc, không trang 100, không áp <paramref name="asOfDate"/>.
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

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-03 cho lưới giá / sửa giá theo đêm của MOD-06 — B1 / B2, UI-06-01-14) VW-06 điểm «đêm đã có tiền phòng» cho NHIỀU phòng-đơn của MỘT đơn trong MỘT lần đọc —
    /// CÙNG tập với <see cref="FolioRoomFacts.ChargedNights"/> của <see cref="GetRoomFactsAsync"/>: <c>ROOM_DAY</c> gốc (không dòng điều chỉnh một phần <c>ReferentType</c> 2, không dòng bổ sung <c>PostMode</c> 1),
    /// không ở trang 100, theo phòng PHÁT SINH (<c>UseReservationRoomId</c>), ngày = <c>DateSystem</c>.
    /// Tham số: <paramref name="reservationId"/> — đơn; <paramref name="reservationRoomIds"/> — phòng-đơn cần đọc (rỗng ⇒ từ điển rỗng); <paramref name="ct"/> — token huỷ.
    /// Trả về: «phòng-đơn → các đêm đã có tiền phòng» (chỉ phòng-đơn có đêm). Tác dụng phụ: MỘT lần đọc chiếu cột hẹp, không khoá, không ghi.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="reservationRoomIds">Các phòng-đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đêm đã có tiền phòng theo phòng-đơn.</returns>
    Task<IReadOnlyDictionary<int, IReadOnlySet<DateTime>>> GetChargedNightsAsync(int reservationId, IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-28 cho «Việc hôm nay» của đơn — F-06-01 R-06-01-30) các phòng-đơn ĐANG Ở thuê ngày của MỘT đơn còn thiếu tiền phòng đêm <paramref name="night"/> — CÙNG hàm với kiểm Đóng ngày NA-06
    /// (<see cref="FolioRoomChargeNightAuditCheck"/>), nên việc hiện ở đơn đúng là việc sẽ chặn Đóng ngày. Trả về: Id phòng-đơn (rỗng khi đủ). Tác dụng phụ: chỉ đọc, tối đa ba câu truy vấn, không tăng theo số phòng.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="night">Đêm xét (ngày hệ thống).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn chưa đủ tiền phòng đêm đó.</returns>
    Task<IReadOnlyList<int>> GetRoomsMissingNightAsync(int reservationId, DateTime night, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-29 cho «Việc hôm nay» của đơn — F-06-01 R-06-01-30) trong các phòng-đơn đã cho, phòng nào CHƯA ghi đủ tiền phòng tới ngày trả của nó: CÙNG công thức <see cref="FolioRoomFacts.RoomFeeEnough"/>
    /// của cổng trả phòng (thuê ngày: mọi đêm; thuê giờ: có tiền giờ). Dùng để biết tiền khách đang dư là phải hoàn hay còn chờ trừ vào tiền phòng. Tác dụng phụ: chỉ đọc, số câu truy vấn không tăng theo số phòng.
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="reservationRoomIds">Các phòng-đơn cần xét.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn chưa ghi đủ tiền phòng.</returns>
    Task<IReadOnlySet<int>> GetRoomsMissingFeeAsync(int reservationId, IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-28 cho «Việc hôm nay» của đơn — F-06-01 R-06-01-30) các bill CHƯA VỀ 0 của phòng đã trả / huỷ / No-show của MỘT đơn, đúng phạm vi NA-19 (R-08-09-55) và NA-07 (R-08-09-43:
    /// cả đơn đã đóng thì tính luôn bill ở sổ quỹ chung). Tham số: đơn; ngày xét; token huỷ. Trả về: bill khác 0 (dương = khách còn nợ, âm = còn dư tiền của khách). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="reservationId">Id đơn.</param>
    /// <param name="date">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bill khác 0; đơn không có phòng nào đóng trong ngày thì rỗng.</returns>
    Task<IReadOnlyList<FolioBillBalance>> GetUnsettledFinalBillsAsync(int reservationId, DateTime date, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-03 cho cột «Số dư» của DANH SÁCH đơn MOD-06 — F-06-01 R-06-01-9, dev 2026-12-03) VW-06 <c>Balance</c> của NHIỀU đơn trong MỘT lần đọc — CÙNG công thức với
    /// <see cref="FolioOrderBalance.Balance"/> của <see cref="GetOrderBalanceAsync"/> khi không có <c>asOfDate</c> (tổng <c>Total</c> MỌI giao dịch của đơn, kể cả trang 100 — R-08-09-4…8).
    /// Tham số: <paramref name="reservationIds"/> — các đơn (một trang danh sách, ≤ 100; rỗng ⇒ từ điển rỗng); <paramref name="ct"/> — token huỷ.
    /// Trả về: «đơn → số dư» cho MỌI mã truyền vào thuộc khách sạn đang mở (đơn chưa có giao dịch ⇒ 0; mã của khách sạn khác không có dòng giao dịch nào nên cũng 0).
    /// Tác dụng phụ: MỘT lần đọc chiếu hai cột, không khoá, không ghi.
    /// </summary>
    /// <param name="reservationIds">Các đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dư theo đơn.</returns>
    Task<IReadOnlyDictionary<int, decimal>> GetOrderBalancesAsync(IReadOnlyCollection<int> reservationIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-04 — decisions #94.6) Id các đơn của khách sạn đang mở có số dư Folio &gt; 0 — tổng <c>Total</c> mọi giao dịch chưa huỷ (không trang 100), gom ở CSDL bằng MỘT câu; cho chip «Còn nợ» của danh sách
    /// (= cột «Tổng» &gt; 0). Tham số: <paramref name="ct"/> — token huỷ. Trả về: danh sách Id. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id đơn còn nợ.</returns>
    Task<IReadOnlyList<int>> GetOwingReservationIdsAsync(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: (THÊM 2026-12-04 — decisions #94.6) khối tiền theo bảng Transaction của NHIỀU đơn trong MỘT lần đọc (danh sách đơn): phí (Nature 0) và thu (Nature 1) chưa huỷ, giữ dấu sổ; xem <see cref="FolioListMoney"/>.
    /// Tham số: <paramref name="reservationIds"/> — các đơn (một trang); <paramref name="ct"/> — token huỷ. Trả về: «đơn → khối tiền» cho MỌI mã truyền vào (không có ⇒ 0). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="reservationIds">Các đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khối tiền theo đơn.</returns>
    Task<IReadOnlyDictionary<int, FolioListMoney>> GetListMoneyAsync(IReadOnlyCollection<int> reservationIds, CancellationToken ct = default);
}
