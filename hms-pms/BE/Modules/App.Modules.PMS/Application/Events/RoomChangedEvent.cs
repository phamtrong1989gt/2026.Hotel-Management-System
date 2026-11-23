namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-31 — phòng đổi làm đổi số phòng cho thuê (R-02-05-16/17): MỖI phòng một sự kiện, phát qua <see cref="IEventPublisher"/> (H3; hiện ghi log, outbox [chờ A-55]).
/// <see cref="BatchId"/> luôn trống ở module #11 (khung lô DC-13 hoãn — A-90 mục 2).
/// </summary>
/// <param name="HotelId">Khách sạn của phòng.</param>
/// <param name="RoomId">Id phòng.</param>
/// <param name="RoomTypeId">Loại phòng HIỆN TẠI (sau thay đổi; lúc xoá = loại lúc xoá).</param>
/// <param name="OldRoomTypeId">Loại phòng cũ — trống nếu không đổi loại.</param>
/// <param name="ChangeType">Loại thay đổi: <see cref="Added"/> · <see cref="Deactivated"/> · <see cref="Reactivated"/> · <see cref="RoomTypeChanged"/> · <see cref="Deleted"/>.</param>
/// <param name="OldCode">Mã phòng cũ — chỉ khi <see cref="Deleted"/>.</param>
/// <param name="BatchId">Mã lô DC-13 — luôn trống ở #11.</param>
public sealed record RoomChangedEvent(int HotelId, int RoomId, int RoomTypeId, int? OldRoomTypeId, string ChangeType, string? OldCode, int? BatchId)
{
    /// <summary>Tạo phòng (thêm lẻ, theo dải, nhập file).</summary>
    public const string Added = "THEM_PHONG";

    /// <summary>Tắt Trạng thái (sửa, ngừng hàng loạt).</summary>
    public const string Deactivated = "NGUNG_SU_DUNG";

    /// <summary>Bật lại phòng đã ngừng.</summary>
    public const string Reactivated = "SU_DUNG_LAI";

    /// <summary>Đổi loại phòng (sửa, đổi loại hàng loạt).</summary>
    public const string RoomTypeChanged = "DOI_LOAI_PHONG";

    /// <summary>Xoá thật phòng đang Sử dụng.</summary>
    public const string Deleted = "XOA_PHONG";
}
