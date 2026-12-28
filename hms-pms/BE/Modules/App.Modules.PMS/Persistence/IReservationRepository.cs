using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Reservation"/> — bảng của MOD-06, ở module BookingStatus CHỈ ĐỌC để đếm <c>Reservation.BookingStatusId</c> (R-01-04-11, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-06 dùng NGUYÊN repository này (không ghi đè). Đếm của nguồn đặt phòng và của hình thức thanh toán (một dòng, M6, BatchDelete) đi qua hàm đọc gom nhóm nhận <c>HotelId</c> tường minh — <see cref="Reservation"/> chưa <c>IHotelScoped</c> (chờ MOD-06).
/// </summary>
public interface IReservationRepository : IEntityBaseRepository<Reservation>, IRoutedRepository<IReservationRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm đơn đặt phòng CỦA MỘT khách sạn theo từng nguồn đặt phòng bằng MỘT câu GROUP BY (nền của đếm tham chiếu một dòng và theo lô — R-01-04-8/9/21/22, DC-12, A-97).
    /// Tham số: <paramref name="hotelId"/> — khách sạn, lấy từ nguồn đặt phòng ĐÃ nạp qua repository có phạm vi (không lấy từ client); <paramref name="bookingStatusIds"/> — các Id nguồn đặt phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «BookingStatusId → số đơn» chỉ gồm nguồn CÓ đơn (hàng <c>BookingStatusId</c> NULL và đơn của khách sạn khác không tính). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="hotelId">Khách sạn của các nguồn đặt phòng cần đếm.</param>
    /// <param name="bookingStatusIds">Các Id nguồn đặt phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn theo từng Id nguồn có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByBookingStatusAsync(int hotelId, IReadOnlyCollection<int> bookingStatusIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm đơn đặt phòng CỦA MỘT khách sạn theo từng hình thức thanh toán bằng MỘT câu GROUP BY (nền của đếm tham chiếu một dòng và theo lô — R-01-07-8/9/22/23, DC-12, A-97).
    /// Tham số: <paramref name="hotelId"/> — khách sạn, lấy từ hình thức thanh toán ĐÃ nạp qua repository có phạm vi (không lấy từ client); <paramref name="paymentIds"/> — các Id hình thức cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «PaymentId → số đơn» chỉ gồm hình thức CÓ đơn (hàng <c>PaymentId</c> NULL và đơn của khách sạn khác không tính). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="hotelId">Khách sạn của các hình thức cần đếm.</param>
    /// <param name="paymentIds">Các Id hình thức thanh toán cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn theo từng Id hình thức có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByPaymentAsync(int hotelId, IReadOnlyCollection<int> paymentIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm bản ghi theo từng nhóm đối tác bằng MỘT câu GROUP BY trên <c>PartnerGroupId</c> (nền của đếm tham chiếu khi xoá nhóm — R-03-01-13, DC-12; module PartnerGroup #18, CHỈ THÊM).
    /// Tham số: <paramref name="partnerGroupIds"/> — các Id nhóm đối tác cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «PartnerGroupId → số dòng» chỉ gồm nhóm CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="partnerGroupIds">Các Id nhóm đối tác cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id nhóm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByPartnerGroupAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm đơn đặt phòng (mọi trạng thái) theo từng đối tác bằng MỘT câu GROUP BY trên <c>PartnerId</c> (module Partner #19 — đếm tham chiếu khi xoá đối tác, R-03-02-20, DC-12).
    /// Tham số: <paramref name="partnerIds"/> — Id đối tác (đã nạp qua repository có phạm vi); <paramref name="ct"/> — token huỷ. Trả về: «PartnerId → số đơn» chỉ gồm đối tác CÓ đơn. Tác dụng phụ: một lần đọc, không ghi.
    /// </summary>
    /// <param name="partnerIds">Các Id đối tác cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn theo từng đối tác.</returns>
    Task<Dictionary<int, int>> CountByPartnerAsync(IReadOnlyCollection<int> partnerIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: tìm đơn của khách sạn đang mở theo bộ lọc F-06-01 (R-06-01-3…8, -10) trong MỘT truy vấn, kèm tổng số dòng khớp (module Đặt phòng #28).
    /// Tham số: <paramref name="filter"/> — bộ lọc đã kiểm đầu vào; <paramref name="ct"/> — token huỷ. Trả về: trang đơn + tổng. Tác dụng phụ: một lần đọc, không ghi; ngữ cảnh rỗng ⇒ <c>HotelContextRequiredException</c>.
    /// </summary>
    /// <param name="filter">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang đơn và tổng số dòng khớp.</returns>
    Task<(List<Reservation> Items, int Total)> SearchFilteredAsync(ReservationSearchFilter filter, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm đơn của khách sạn đang mở theo TỪNG trạng thái cho hàng chip của danh sách (F-06-01 UI-06-01-3, R-06-01-4; dev 2026-12-03) — CÙNG điều kiện với <see cref="SearchFilteredAsync"/>
    /// (từ khoá, hai khoảng ngày, đối tác, tạm giữ quá hạn), trong MỘT câu GROUP BY. Tham số: <paramref name="filter"/> — bộ lọc đã kiểm (người gọi bỏ <c>Status</c>: số của mỗi chip không phụ thuộc chip đang chọn);
    /// <paramref name="ct"/> — token huỷ. Trả về: «trạng thái → số đơn» (chỉ nhóm có đơn). Tác dụng phụ: một lần đọc, không ghi.
    /// </summary>
    /// <param name="filter">Bộ lọc (bỏ trạng thái).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn theo trạng thái.</returns>
    Task<Dictionary<EReservationRoomStatus, int>> CountByStatusAsync(ReservationSearchFilter filter, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm đơn theo từng LỐI TẮT nghiệp vụ (1 Đến hôm nay · 2 Đi hôm nay · 3 Đang ở · 4 Tạm giữ quá hạn · 5 Còn nợ · 6 Chưa xếp hôm nay — decisions #94.2 / #130) trong tập của <paramref name="filter"/> (bỏ lối tắt đang bật).
    /// Tham số: <paramref name="filter"/> — bộ lọc đã kiểm, có ngày hệ thống / giờ hiện tại / đơn còn nợ; <paramref name="ct"/> — token huỷ.
    /// Trả về: tổng số đơn của tập + «mã lối tắt → số đơn» (đủ 6 mã). Tác dụng phụ: hai lần đọc, không ghi.
    /// </summary>
    /// <param name="filter">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tổng và số theo lối tắt.</returns>
    Task<(int Total, Dictionary<int, int> Counts)> CountShortcutsAsync(ReservationSearchFilter filter, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm đơn tạm giữ quá hạn của khách sạn đang mở bằng MỘT truy vấn (R-06-01-10): <c>IsHold</c>, còn phòng-đơn Booked, <c>HoldUntil</c> không sau <paramref name="now"/>.
    /// Tham số: <paramref name="now"/> — thời điểm hiện tại UTC+7; <paramref name="ct"/> — token huỷ. Trả về: số đơn. Tác dụng phụ: một lần đọc, không ghi.
    /// </summary>
    /// <param name="now">Thời điểm hiện tại (UTC+7).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn tạm giữ quá hạn.</returns>
    Task<int> CountOverdueHoldAsync(DateTime now, CancellationToken ct = default);

    /// <summary>Hàm làm gì: như <see cref="CountByPaymentAsync"/> nhưng CHỈ đếm đơn đang mở (Booked / In-house) — cảnh báo khi Ngừng sử dụng (A-241). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.</summary>
    /// <param name="ids">Các Id cần đếm (<c>Reservation.PaymentId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn đang mở theo từng Id có đơn.</returns>
    Task<Dictionary<int, int>> CountOpenByPaymentAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>Hàm làm gì: như <see cref="CountByBookingStatusAsync"/> nhưng CHỈ đếm đơn đang mở (Booked / In-house) — cảnh báo khi Ngừng sử dụng (A-241). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.</summary>
    /// <param name="ids">Các Id cần đếm (<c>Reservation.BookingStatusId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn đang mở theo từng Id có đơn.</returns>
    Task<Dictionary<int, int>> CountOpenByBookingStatusAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>Hàm làm gì: như <see cref="CountByPartnerAsync"/> nhưng CHỈ đếm đơn đang mở (Booked / In-house) — cảnh báo khi Ngừng sử dụng (A-241). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.</summary>
    /// <param name="ids">Các Id cần đếm (<c>Reservation.PartnerId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn đang mở theo từng Id có đơn.</returns>
    Task<Dictionary<int, int>> CountOpenByPartnerAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>Hàm làm gì: như <see cref="CountByPartnerGroupAsync"/> nhưng CHỈ đếm đơn đang mở (Booked / In-house) — cảnh báo khi Ngừng sử dụng (A-241). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.</summary>
    /// <param name="ids">Các Id cần đếm (<c>Reservation.PartnerGroupId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn đang mở theo từng Id có đơn.</returns>
    Task<Dictionary<int, int>> CountOpenByPartnerGroupAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
}
