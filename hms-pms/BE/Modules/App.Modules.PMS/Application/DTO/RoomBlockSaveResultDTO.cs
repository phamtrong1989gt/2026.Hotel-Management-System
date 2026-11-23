namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả K78 / K79 (POST CreateRoomBlock / ExtendRoomBlock): khoá vừa ghi, cảnh báo GATE-08 cho hộp M5 và cờ «trả lại kết quả cũ» khi gửi lại cùng <c>RequestId</c> (R-02-06-11).
/// </summary>
public class RoomBlockSaveResultDTO
{
    /// <summary>Mã kết quả Thành công.</summary>
    public const string CodeOk = "OK";

    /// <summary>Mã kết quả khi gửi lại cùng <c>RequestId</c> đã Thành công (R-02-06-11).</summary>
    public const string CodeDuplicate = "ERR-DUP";

    /// <summary>Mã kết quả khi từ chối do xung đột trạng thái (R-02-06-9 / 16 / 17): đặt ở <c>Data.ResultCode</c> của phản hồi LỖI để giao diện biết phải sinh <c>RequestId</c> MỚI (R-02-06-10).</summary>
    public const string CodeErrState = "ERR-STATE";

    /// <summary>Khoá vừa ghi (K79: khoá MỚI do gia hạn).</summary>
    public RoomBlockDTO? Block { get; set; }

    /// <summary>Cảnh báo GATE-08 từng đơn — hộp M5 hiện SAU khi ghi; rỗng khi không có. Khoá vẫn hiệu lực.</summary>
    public List<RoomBlockWarningDTO> Warnings { get; set; } = [];

    /// <summary><c>true</c> khi đây là kết quả CŨ của cùng <c>RequestId</c> (không ghi lần hai, không phát EV-21).</summary>
    public bool IsDuplicate { get; set; }

    /// <summary><see cref="CodeOk"/> · <see cref="CodeDuplicate"/> · <see cref="CodeErrState"/> (chỉ ở phản hồi lỗi xung đột trạng thái).</summary>
    public string ResultCode { get; set; } = CodeOk;
}
