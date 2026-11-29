namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-22 — bảng giá của khách sạn đổi (MOD-04; R-04-01-45): MỘT sự kiện cho mỗi lệnh ghi làm đổi giá, phát qua <see cref="IEventPublisher"/> TRONG giao dịch ghi (H3; outbox [chờ A-55], hiện chưa có bên nhận).
/// Tệp DÙNG CHUNG của ba module bảng giá (giá theo ngày, giá theo giờ, phụ phí).
/// </summary>
/// <param name="HotelId">Khách sạn của bảng giá.</param>
/// <param name="PriceSet">Bộ giá đã đổi: <see cref="Day"/> · <see cref="Hour"/> · <see cref="Eal"/>.</param>
/// <param name="RoomTypeIds">Loại phòng bị ảnh hưởng; danh sách rỗng = mọi loại phòng.</param>
/// <param name="PartnerGroupId">Nhóm nguồn khách; trống khi lệnh không theo một nhóm.</param>
/// <param name="FromDate">Ngày nhỏ nhất của các ô đổi; trống khi bộ giá không theo ngày.</param>
/// <param name="ToDate">Ngày lớn nhất của các ô đổi; trống khi bộ giá không theo ngày.</param>
public sealed record RatePriceChangedEvent(int HotelId, string PriceSet, IReadOnlyList<int> RoomTypeIds, int? PartnerGroupId, DateTime? FromDate, DateTime? ToDate)
{
    /// <summary>Giá theo ngày.</summary>
    public const string Day = "Day";

    /// <summary>Giá theo giờ.</summary>
    public const string Hour = "Hour";

    /// <summary>Phụ phí nhận sớm / trả muộn.</summary>
    public const string Eal = "EAL";
}
