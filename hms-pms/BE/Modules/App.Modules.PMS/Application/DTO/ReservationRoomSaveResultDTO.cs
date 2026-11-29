using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả gán phòng (K04) và Check-in (K05). <see cref="SystemDate"/> kèm khi <c>ERR-DAY</c>; <see cref="ConsentMessages"/> là câu «chưa ghi được đồng ý nhận thông báo…» (lỗi CMD-09 KHÔNG hoàn tác Check-in).</summary>
public class ReservationRoomSaveResultDTO : ICommandRequestResult
{
    public int ReservationRoomId { get; set; }
    public int ReservationId { get; set; }
    public EReservationRoomStatus Status { get; set; }
    public int? RoomId { get; set; }
    public DateTime? SystemDate { get; set; }
    public List<string> ConsentMessages { get; set; } = [];
    public bool IsDuplicate { get; set; }
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
