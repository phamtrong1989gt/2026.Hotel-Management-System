namespace App.Modules.PMS.Application.RoomChange;

/// <summary>Loại thay đổi phòng phải qua cổng GATE-08 (R-02-05-10): đổi loại phòng hoặc ngừng sử dụng (tắt Trạng thái). Bật lại, đổi khu vực / tầng / mã / thứ tự KHÔNG qua cổng (R-02-05-9, R-02-05-12).</summary>
public enum ERoomChangeKind
{
    /// <summary>Đổi <c>RoomTypeId</c> của phòng.</summary>
    ChangeRoomType = 0,

    /// <summary>Ngừng sử dụng phòng (<c>Status</c> true → false).</summary>
    Deactivate = 1,
}
