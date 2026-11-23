namespace App.Modules.PMS.Application.RoomChange;

/// <summary>Kết quả cổng GATE-08 cho MỘT phòng (R-02-05-36): Hợp lệ · Cảnh báo (mềm — chỉ ghi khi người dùng xác nhận) · Chặn (không ghi).</summary>
public enum ERoomGateVerdict
{
    /// <summary>Không có vướng — cho qua.</summary>
    Valid = 0,

    /// <summary>Cảnh báo mềm (vd phòng-đơn Booked giữ phòng, gộp theo đơn) — chỉ ghi khi người dùng xác nhận (R-02-05-11).</summary>
    Warning = 1,

    /// <summary>Chặn (vd phòng đang Checkin; hoặc cổng không trả được kết quả — R-02-05-10) — không ghi.</summary>
    Blocked = 2,
}
