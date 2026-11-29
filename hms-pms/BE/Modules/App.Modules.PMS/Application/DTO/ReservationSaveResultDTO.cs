namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả tạo đơn (K01). Lưu ở <c>CommandRequest.ResultJson</c> chỉ Id + mã (gửi lại cùng <c>RequestId</c> ⇒ <c>ERR-DUP</c> kèm đơn cũ). <see cref="Warnings"/> là cảnh báo mềm (vượt Tồn, đơn trùng, sức chứa).</summary>
public class ReservationSaveResultDTO : ICommandRequestResult
{
    public int ReservationId { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public List<int> ReservationRoomIds { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public bool IsDuplicate { get; set; }
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
