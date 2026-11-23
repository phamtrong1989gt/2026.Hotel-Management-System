using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-21 — «khoá phòng đổi» (R-02-06-24): phát qua <see cref="IEventPublisher"/> TRONG cùng giao dịch khi ĐẶT khoá, ĐÓNG khoá và GIA HẠN (gia hạn phát đúng MỘT sự kiện thay cho hai). Hiện chỉ ghi log (outbox chờ A-55); EV-21 chưa có bên nhận (điểm gắn EP-04).
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="BlockId">Id khoá (gia hạn: khoá MỚI).</param>
/// <param name="RoomId">Phòng.</param>
/// <param name="Type">Loại khoá.</param>
/// <param name="StartDate">Ngày bắt đầu.</param>
/// <param name="PlannedEndDate">Ngày cuối dự kiến.</param>
/// <param name="ActualEndDate">Ngày đóng thực tế (có khi ĐÓNG).</param>
/// <param name="Reason">Lý do.</param>
/// <param name="ChangeType"><see cref="Added"/> · <see cref="Closed"/> · <see cref="Extended"/>.</param>
/// <param name="PreviousBlockId">Khoá cũ bị đóng của GIA HẠN; trống với «đặt» / «đóng».</param>
public sealed record RoomBlockChangedEvent(int HotelId, int BlockId, int RoomId, ERoomBlockType Type, DateTime StartDate, DateTime? PlannedEndDate, DateTime? ActualEndDate, string Reason, string ChangeType, int? PreviousBlockId = null)
{
    /// <summary>Loại sự kiện: khoá được ĐẶT (K78 và khoá hàng loạt).</summary>
    public const string Added = "DAT";

    /// <summary>Loại sự kiện: khoá được ĐÓNG (K80).</summary>
    public const string Closed = "DONG";

    /// <summary>Loại sự kiện: khoá được GIA HẠN (K79) — MỘT sự kiện duy nhất.</summary>
    public const string Extended = "GIA_HAN";
}
