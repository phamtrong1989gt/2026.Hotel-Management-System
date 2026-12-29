using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Số khách và phòng CHƯA CÓ hồ sơ khai báo lưu trú của khách sạn (R-07-04-18): những hồ sơ lần «Làm mới dữ liệu» kế tiếp sẽ lập (<see cref="DeclarationRefresher"/>), nên làm mới xong là về 0; trừ phòng đã trả mà không có khách nào (R-07-04-19). MỘT định nghĩa cho kiểm Đóng ngày
/// NA-31, thẻ đếm của màn Khai báo lưu trú và «Việc hôm nay» của một đơn (<see cref="IStayDeclarationDueView"/>).
/// </summary>
/// <param name="GuestCount">Số khách, đếm theo từng phòng (một người ở hai phòng là hai hồ sơ).</param>
/// <param name="GuestRoomCount">Số phòng của các khách đó.</param>
/// <param name="EmptyRoomCount">Số phòng đang ở chưa nhập khách, chưa có hồ sơ.</param>
/// <param name="EarliestArrival">Giờ đến sớm nhất trong các phòng trên; trống khi không thiếu.</param>
public sealed record DeclarationMissingRecords(int GuestCount, int GuestRoomCount, int EmptyRoomCount, DateTime? EarliestArrival)
{
    /// <summary>Tổng số phòng còn thiếu hồ sơ (hai nhóm không trùng phòng).</summary>
    public int RoomCount => GuestRoomCount + EmptyRoomCount;

    /// <summary>Hàm làm gì: đếm phần còn thiếu của cả khách sạn. Tác dụng phụ: hai lần đọc.</summary>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    /// <param name="now">Giờ đồng hồ (UTC+7).</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm.</returns>
    internal static async Task<DeclarationMissingRecords> CountAsync(IStayDeclarationRepository declarations, DateTime now, DateTime businessDate, CancellationToken ct)
    {
        var guests = await GuestsAsync(declarations, null, now, businessDate, ct);
        var empty = await declarations.FindCheckedInRoomsWithoutGuestAsync(CheckedInBefore(now, businessDate), ct);
        return new(guests.Count, guests.DistinctBy(x => x.ReservationRoomId).Count(), empty.Count, guests.Select(x => x.ArrivedAt).Concat(empty.Select(x => x.ArrivedAt)).Min(x => (DateTime?)x));
    }

    /// <summary>
    /// Hàm làm gì: khách chưa có hồ sơ: phòng đang ở đã nhận quá 15 phút (R-07-04-24), và phòng đã trả trong 31 ngày gần nhất = khoảng của nút «Làm mới» ở đầu màn Khai báo lưu trú (R-07-04-20). Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    /// <param name="reservationId">Chỉ xét một đơn; trống = cả khách sạn.</param>
    /// <param name="now">Giờ đồng hồ (UTC+7).</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi (phòng, khách) một dòng.</returns>
    internal static Task<List<StayGuestWithoutDeclaration>> GuestsAsync(IStayDeclarationRepository declarations, int? reservationId, DateTime now, DateTime businessDate, CancellationToken ct)
        => declarations.FindGuestsWithoutDeclarationAsync(reservationId, CheckedInBefore(now, businessDate), businessDate.Date.AddDays(1 - DeclarationRules.MaxRangeDays), businessDate.Date.AddDays(1), ct);

    /// <summary>Giờ nhận phòng muộn nhất được xét = giờ nghiệp vụ trừ 15 phút (R-07-04-24; giờ nghiệp vụ theo ngày hệ thống, không phải đồng hồ máy).</summary>
    private static DateTime CheckedInBefore(DateTime now, DateTime businessDate) => ReservationActualTimeRules.ActualNow(now, businessDate).AddMinutes(-DeclarationRules.MissingRecordGraceMinutes);
}
