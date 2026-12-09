using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của việc hệ thống tự đổi trạng thái buồng phòng — K66 (đặt Dirty: EV-08 Check-out, EV-04 Đổi phòng, EV-10 đóng ngày) và K67 (EV-27 hoàn tác Check-out) — F-05-03 R-05-03-24…30.
/// Bên nhận sự kiện (<see cref="HousekeepingCheckedOutHandler"/>, <see cref="HousekeepingRoomMovedHandler"/>, <see cref="HousekeepingDayClosedHandler"/>, <see cref="HousekeepingCheckOutUndoneHandler"/> — K67 nối A-146) và test dùng chung.
/// </summary>
public static class HousekeepingAutoRules
{
    /// <summary>Tiền tố nhật ký của K66 nguồn 1 (Check-out).</summary>
    public const string SourceCheckout = "Check-out";

    /// <summary>Tiền tố nhật ký của K66 nguồn 2 (Đổi phòng — phòng cũ).</summary>
    public const string SourceMove = "Đổi phòng";

    /// <summary>Tiền tố nhật ký của K66 nguồn 3 (đóng ngày, CF-27).</summary>
    public const string SourceDayClose = "Đóng ngày";

    /// <summary>Tiền tố nhật ký của K67 (hoàn tác Check-out).</summary>
    public const string SourceUndoCheckout = "Hoàn tác Check-out";

    /// <summary>Câu từ chối khi phòng của sự kiện không có / khác khách sạn (HANDLER_FAILED) [AI-PROPOSED].</summary>
    public const string MsgHandlerFailed = "Không cập nhật được trạng thái buồng phòng của phòng này";

    /// <summary>
    /// Hàm làm gì: EV-08 có đặt Dirty không (R-05-03-24): CHỈ khi phòng chưa Dirty và chưa có cập nhật buồng phòng SAU giờ rời thực (<c>HousekeepingUpdatedAt</c> trống hoặc ≤ <paramref name="actualCheckOutTime"/>);
    /// DoNotDisturb cũng về Dirty (R-05-03-30). Tham số: trạng thái hiện tại, mốc cập nhật buồng phòng, giờ rời thực. Trả về: có ghi không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="current">Trạng thái hiện tại.</param>
    /// <param name="housekeepingUpdatedAt">Mốc cập nhật gần nhất.</param>
    /// <param name="actualCheckOutTime">Giờ rời thực của sự kiện.</param>
    /// <returns>Có đặt Dirty không.</returns>
    public static bool ShouldDirtyOnCheckout(EHousekeepingStatus current, DateTime? housekeepingUpdatedAt, DateTime actualCheckOutTime)
        => current != EHousekeepingStatus.Dirty && (housekeepingUpdatedAt is null || housekeepingUpdatedAt.Value <= actualCheckOutTime);

    /// <summary>Hàm làm gì: EV-04 có đặt phòng CŨ về Dirty không (R-05-03-25) — bất kể giá trị hiện tại, trừ khi đã Dirty. Tham số: trạng thái hiện tại. Trả về: có ghi không. Tác dụng phụ: không.</summary>
    /// <param name="current">Trạng thái hiện tại của phòng cũ.</param>
    /// <returns>Có đặt Dirty không.</returns>
    public static bool ShouldDirtyOnMove(EHousekeepingStatus current) => current != EHousekeepingStatus.Dirty;

    /// <summary>
    /// Hàm làm gì: EV-10 có đặt Dirty cho MỘT phòng đang ở không (R-05-03-27): loại DoNotDisturb, đã Dirty, phòng có cập nhật buồng phòng SAU thời điểm đóng ngày và phòng có khách vừa Check-in SAU thời điểm đó.
    /// Tham số: trạng thái hiện tại, mốc cập nhật buồng phòng, thời điểm đóng ngày của phong bì, giờ Check-in thực MUỘN NHẤT của các phòng-đơn Checkin của phòng. Trả về: có ghi không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="current">Trạng thái hiện tại.</param>
    /// <param name="housekeepingUpdatedAt">Mốc cập nhật gần nhất.</param>
    /// <param name="closedAt">Thời điểm đóng ngày (phong bì EV-10).</param>
    /// <param name="latestActualCheckIn">Giờ Check-in thực muộn nhất (null = không có).</param>
    /// <returns>Có đặt Dirty không.</returns>
    public static bool ShouldDirtyOnDayClose(EHousekeepingStatus current, DateTime? housekeepingUpdatedAt, DateTime closedAt, DateTime? latestActualCheckIn)
        => current != EHousekeepingStatus.Dirty
            && current != EHousekeepingStatus.DoNotDisturb
            && !(housekeepingUpdatedAt > closedAt)
            && !(latestActualCheckIn > closedAt);

    /// <summary>
    /// Hàm làm gì: EV-27 có trả trạng thái về giá trị trước Check-out không (K67, R-05-03-26): CHỈ khi chưa ai cập nhật sau giờ rời thực (mốc trống hoặc ≤ giờ rời thực — lần đặt Dirty của chính Check-out ghi ĐÚNG giờ rời thực
    /// nên không tính) và giá trị trả về khác giá trị hiện tại. Tham số: hiện tại, mốc cập nhật, giá trị trước Check-out (null ⇒ không trả), giờ rời thực. Trả về: có ghi không. Tác dụng phụ: không.
    /// Bên nhận: <see cref="HousekeepingCheckOutUndoneHandler"/> (A-146; thay chỗ cắm decisions #8).
    /// </summary>
    /// <param name="current">Trạng thái hiện tại.</param>
    /// <param name="housekeepingUpdatedAt">Mốc cập nhật gần nhất.</param>
    /// <param name="previous">Trạng thái trước Check-out (PrevHousekeepingStatus).</param>
    /// <param name="actualCheckOutTime">Giờ rời thực mang trong EV-27.</param>
    /// <returns>Có trả trạng thái không.</returns>
    public static bool ShouldRestoreOnUndoCheckout(EHousekeepingStatus current, DateTime? housekeepingUpdatedAt, EHousekeepingStatus? previous, DateTime actualCheckOutTime)
        => previous is { } prev
            && prev != current
            && (housekeepingUpdatedAt is null || housekeepingUpdatedAt.Value <= actualCheckOutTime);
}
