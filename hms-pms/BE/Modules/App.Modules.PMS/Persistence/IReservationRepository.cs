using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Reservation"/> — bảng của MOD-06, ở module BookingStatus CHỈ ĐỌC để đếm <c>Reservation.BookingStatusId</c> (R-01-04-11, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-06 dùng NGUYÊN repository này (không ghi đè). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (<c>CountAsync</c> cho đếm một nguồn); thêm MỘT hàm đọc gom nhóm cho thao tác hàng loạt (M6 / BatchDelete — R-01-04-21/22).
/// </summary>
public interface IReservationRepository : IEntityBaseRepository<Reservation>, IRoutedRepository<IReservationRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm đơn đặt phòng theo từng nguồn đặt phòng bằng MỘT câu GROUP BY (nền của đếm tham chiếu theo lô — R-01-04-21/22, DC-12).
    /// Tham số: <paramref name="bookingStatusIds"/> — các Id nguồn đặt phòng cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «BookingStatusId → số đơn» chỉ gồm nguồn CÓ đơn (hàng <c>BookingStatusId</c> NULL không tính). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="bookingStatusIds">Các Id nguồn đặt phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn theo từng Id nguồn có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByBookingStatusAsync(IReadOnlyCollection<int> bookingStatusIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm bản ghi theo từng nhóm đối tác bằng MỘT câu GROUP BY trên <c>PartnerGroupId</c> (nền của đếm tham chiếu khi xoá nhóm — R-03-01-13, DC-12; module PartnerGroup #18, CHỈ THÊM).
    /// Tham số: <paramref name="partnerGroupIds"/> — các Id nhóm đối tác cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «PartnerGroupId → số dòng» chỉ gồm nhóm CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="partnerGroupIds">Các Id nhóm đối tác cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id nhóm có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByPartnerGroupAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct = default);
}
