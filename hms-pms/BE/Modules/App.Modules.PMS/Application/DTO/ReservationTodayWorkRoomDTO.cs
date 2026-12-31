using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng-đơn trong «việc hôm nay» (F-06-01 R-06-01-30).</summary>
public class ReservationTodayWorkRoomDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Số phòng; trống khi chưa xếp.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Tên loại phòng.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Trạng thái phòng-đơn (màn chọn đúng quyền hoàn tác cho việc <see cref="EReservationTodayWork.Unsettled"/>).</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Ngày hệ thống lúc phòng vào trạng thái đó: bằng ngày hệ thống hiện tại thì còn hoàn tác được (R-06-14-22, R-06-15-22).</summary>
    public DateOnly? StatusDateSystem { get; set; }

    /// <summary>
    /// Số phải xử lý ở Folio của phòng trước khi trả phòng, không bù trừ giữa các bill (cổng trả phòng xét từng bill, R-08-09-34): dương = tổng các bill khách còn nợ; hết nợ thì âm = tiền dư phải hoàn cho khách; 0 = đã cân,
    /// hoặc còn dư mà phòng chưa ghi đủ tiền phòng (chưa biết có phải hoàn không). Chỉ có ở phòng quá hạn / đến hạn trả, trống ở phòng khác.
    /// Ở việc <see cref="EReservationTodayWork.RoomMoney"/> (mọi bill đã về 0): số lệch của tiền ĐÍNH phòng, dương = còn thiếu, âm = thu thừa.
    /// </summary>
    public decimal? Due { get; set; }
}
