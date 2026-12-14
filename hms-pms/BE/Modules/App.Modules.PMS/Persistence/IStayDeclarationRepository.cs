using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StayDeclaration"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-07, ở module Phòng (#11) CHỈ ĐỌC để đếm <c>RoomId</c> (R-02-05-14, DC-12; luật B1–B2).
/// Không có dịch vụ / controller đi kèm ở đây; module sở hữu dùng NGUYÊN repository này (không ghi đè phần đã có).
/// </summary>
public interface IStayDeclarationRepository : IEntityBaseRepository<StayDeclaration>, IRoutedRepository<IStayDeclarationRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm dòng StayDeclaration theo từng phòng bằng MỘT câu GROUP BY trên <c>RoomId</c> (nền của đếm tham chiếu DC-12), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm KHÁCH (mã khách khác nhau) theo quốc tịch trên hồ sơ còn hiệu lực (<c>IsObsolete</c> false, <c>IsPersonalDataCleared</c> false, <c>CustomerId</c> khác trống), CHỈ trong khách sạn của request (R-07-05-16).
    /// Mỗi khách được tính MỘT lần theo hồ sơ còn hiệu lực MỚI NHẤT (Id lớn nhất) của khách. Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: mỗi quốc tịch (kể cả trống) một dòng; không có hồ sơ ⇒ rỗng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số khách theo quốc tịch.</returns>
    Task<List<StayGuestNationalityCount>> CountCurrentGuestsByNationalityAsync(CancellationToken ct = default);

    // ── Module sở hữu #37 (Declaration) ──

    /// <summary>
    /// Hàm làm gì: lọc + sắp + phân trang hồ sơ khai báo của khách sạn của request (luôn loại hồ sơ có <c>ErasureRequestedAt</c> — R-07-01-36). Tham số: <paramref name="filter"/> — điều kiện; <paramref name="pageIndex"/> — trang từ 1; <paramref name="pageSize"/> — cỡ trang đã kẹp; <paramref name="ct"/> — token huỷ.
    /// Trả về: các hồ sơ của trang + tổng số khớp. Tác dụng phụ: hai lần đọc, không ghi.
    /// </summary>
    /// <param name="filter">Điều kiện lọc.</param>
    /// <param name="pageIndex">Trang (từ 1).</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang hồ sơ và tổng số.</returns>
    Task<(List<StayDeclaration> Items, int Total)> SearchFilteredAsync(StayDeclarationFilter filter, int pageIndex, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: như <see cref="SearchFilteredAsync"/> nhưng trả MỌI hồ sơ khớp (không phân trang, không theo dõi) — cho tập chốt của Xuất theo bộ lọc và tính hạn trong bộ nhớ (F-07-04).
    /// Tham số: điều kiện; token huỷ. Trả về: danh sách đã sắp. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="filter">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mọi hồ sơ khớp.</returns>
    Task<List<StayDeclaration>> ListFilteredAsync(StayDeclarationFilter filter, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm hồ sơ khớp theo từng trạng thái (hàng chip). Tham số: điều kiện (người gọi bỏ điều kiện trạng thái); token huỷ.
    /// Trả về: từ điển «trạng thái → số» chỉ gồm trạng thái có hồ sơ. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="filter">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số hồ sơ theo trạng thái.</returns>
    Task<Dictionary<EStayDeclarationStatus, int>> CountByStatusAsync(StayDeclarationFilter filter, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: phòng-đơn cần làm mới cho nút Làm mới dữ liệu (R-07-01-37): phòng-đơn Checkin / Checkout giao khoảng + phòng-đơn có hồ sơ còn hiệu lực đến trong khoảng.
    /// Tham số: <paramref name="from"/> — đầu khoảng (0 giờ); <paramref name="toExclusive"/> — ngày sau ngày cuối; <paramref name="ct"/> — token huỷ. Trả về: phòng-đơn kèm đơn. Tác dụng phụ: hai lần đọc.
    /// </summary>
    /// <param name="from">Đầu khoảng.</param>
    /// <param name="toExclusive">Cuối khoảng (không tính).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn cần làm mới.</returns>
    Task<List<StayRoomToRefresh>> FindRoomsToRefreshAsync(DateTime from, DateTime toExclusive, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: trong các phòng-đơn đưa vào, phòng-đơn nào thuộc loại phòng «Không lưu trú» (R-02-04-22) — không lập hồ sơ khai báo, không vào danh sách giao công an (R-07-01-52).
    /// Tham số: mã phòng-đơn; token huỷ. Trả về: tập mã phòng-đơn không lưu trú. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="reservationRoomIds">Phòng-đơn cần xét.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mã phòng-đơn không lưu trú.</returns>
    Task<HashSet<int>> FindNonLodgingRoomIdsAsync(IReadOnlyCollection<int> reservationRoomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: phòng-đơn đang Checkin từ trước <paramref name="checkedInBefore"/> mà chưa có hồ sơ còn hiệu lực (thẻ «Phòng đang ở chưa có hồ sơ», NA-31 — R-07-04-18).
    /// Tham số: mốc giờ (giờ truy vấn trừ 15 phút); token huỷ. Trả về: phòng-đơn kèm đơn và giờ Check-in. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="checkedInBefore">Mốc giờ Check-in muộn nhất được xét.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng-đơn thiếu hồ sơ.</returns>
    Task<List<StayRoomWithoutDeclaration>> FindCheckedInRoomsWithoutDeclarationAsync(DateTime checkedInBefore, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: lọc + tính hạn TẠI CSDL + lọc tình trạng hạn + sắp hạn tăng dần (chưa xác định ở cuối) + phân trang (F-07-04 R-07-04-9…14; A-130 mục 5).
    /// Tham số: điều kiện lọc; tham số hạn; tình trạng (0 Quá hạn · 1 Còn hạn · 2 Chưa xác định · khác = Tất cả); trang; cỡ trang; token huỷ. Trả về: trang + tổng. Tác dụng phụ: hai lần đọc.
    /// </summary>
    /// <param name="filter">Điều kiện lọc.</param>
    /// <param name="deadline">Tham số hạn.</param>
    /// <param name="state">Tình trạng hạn.</param>
    /// <param name="pageIndex">Trang (từ 1).</param>
    /// <param name="pageSize">Cỡ trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang và tổng số.</returns>
    Task<(List<StayDeclarationDeadlineRow> Items, int Total)> SearchByDeadlineAsync(StayDeclarationFilter filter, DeclarationDeadlineQuery deadline, byte state, int pageIndex, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: bốn số đếm quá hạn / chưa xác định tính TẠI CSDL (R-07-04-15, NA-05 R-07-04-21) — không nạp hồ sơ. Tham số: điều kiện lọc (tập nhắc); tham số hạn; token huỷ.
    /// Trả về: số đếm. Tác dụng phụ: bốn câu COUNT.
    /// </summary>
    /// <param name="filter">Điều kiện lọc.</param>
    /// <param name="deadline">Tham số hạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm.</returns>
    Task<StayDeclarationOverdueCounts> CountOverdueAsync(StayDeclarationFilter filter, DeclarationDeadlineQuery deadline, CancellationToken ct = default);

    /// <summary>
    /// Đếm theo trạng thái trên tập QUÁ HẠN (hạn &lt; giờ hiện tại, không được miễn) của điều kiện — hàng chip khi bật «Quá hạn» (R-07-04-3).
    /// </summary>
    /// <param name="filter">Điều kiện lọc.</param>
    /// <param name="deadline">Tham số hạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số hồ sơ theo trạng thái.</returns>
    Task<Dictionary<EStayDeclarationStatus, int>> CountByStatusOverdueAsync(StayDeclarationFilter filter, DeclarationDeadlineQuery deadline, CancellationToken ct = default);
}
