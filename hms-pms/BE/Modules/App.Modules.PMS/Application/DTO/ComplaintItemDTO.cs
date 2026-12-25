using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng danh sách khiếu nại (M15; F-13-04 R-13-04-14 / 20). Dữ liệu module khác đọc theo LÔ qua khung nhìn (R-13-04-15). Mô tả hiện ở cột «Nội dung» (R-13-04-17).</summary>
public class ComplaintItemDTO
{
    /// <summary>Mã khiếu nại.</summary>
    public int Id { get; set; }

    /// <summary>Thời điểm ghi nhận (ngày ghi nhận = ngày UTC+7 của giá trị này).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Mã đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng (VW-04).</summary>
    public string? BookingReference { get; set; }

    /// <summary>Trạng thái đơn (VW-04).</summary>
    public EReservationRoomStatus? ReservationStatus { get; set; }

    /// <summary>Phòng lúc ghi.</summary>
    public int? RoomId { get; set; }

    /// <summary>Số phòng lúc ghi (VW-07).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Phòng-đơn liên quan.</summary>
    public int? ReservationRoomId { get; set; }

    /// <summary>Số phòng hiện tại của phòng-đơn (VW-03 → VW-07).</summary>
    public string? CurrentRoomCode { get; set; }

    /// <summary>Loại khiếu nại.</summary>
    public int ComplaintCategoryId { get; set; }

    /// <summary>Tên loại (tra theo Id, kể cả loại đã Ngừng — VW-10).</summary>
    public string? ComplaintCategoryName { get; set; }

    /// <summary>Mức độ.</summary>
    public EComplaintSeverity Severity { get; set; }

    /// <summary>Trạng thái.</summary>
    public EComplaintStatus Status { get; set; }

    /// <summary>Người phụ trách.</summary>
    public int? AssignedUserId { get; set; }

    /// <summary>Tên người phụ trách (trống = Chưa phân công).</summary>
    public string? AssignedUserName { get; set; }

    /// <summary>Giao dịch đền bù đã gắn.</summary>
    public int? TransactionId { get; set; }

    /// <summary>Số tiền đền bù = giá trị tuyệt đối Total (VW-05); trống khi chưa gắn.</summary>
    public decimal? CompensationAmount { get; set; }

    /// <summary>Giao dịch đền bù đã huỷ (hiện «Đã huỷ»).</summary>
    public bool CompensationCancelled { get; set; }

    /// <summary>Người ghi nhận.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người ghi nhận (0 = «Hệ thống»).</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Mô tả khiếu nại (nội bộ; hồ sơ đã che mang «ĐÃ ẨN DANH» — R-13-04-17).</summary>
    public string Description { get; set; } = string.Empty;
}
