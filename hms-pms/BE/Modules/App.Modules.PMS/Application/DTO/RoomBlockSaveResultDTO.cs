namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả K78 / K79 (POST CreateRoomBlock / ExtendRoomBlock): khoá vừa ghi, cảnh báo GATE-08 cho hộp M5 và cờ «trả lại kết quả cũ» khi gửi lại cùng <c>RequestId</c> (R-02-06-11).
/// </summary>
public class RoomBlockSaveResultDTO : ICommandRequestResult
{
    /// <summary>Khoá vừa ghi (K79: khoá MỚI do gia hạn).</summary>
    public RoomBlockDTO? Block { get; set; }

    /// <summary>Cảnh báo GATE-08 từng đơn — hộp M5 hiện SAU khi ghi; rỗng khi không có. Khoá vẫn hiệu lực.</summary>
    public List<RoomBlockWarningDTO> Warnings { get; set; } = [];

    /// <summary><c>true</c> khi đây là kết quả CŨ của cùng <c>RequestId</c> (không ghi lần hai, không phát EV-21).</summary>
    public bool IsDuplicate { get; set; }

    /// <summary><see cref="CommandRequestGuard.CodeOk"/> · <see cref="CommandRequestGuard.CodeDuplicate"/> · <see cref="CommandRequestGuard.CodeErrState"/> (ở phản hồi LỖI xung đột trạng thái — R-02-06-9 / 16 / 17 — để giao diện sinh <c>RequestId</c> mới, R-02-06-10).</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
