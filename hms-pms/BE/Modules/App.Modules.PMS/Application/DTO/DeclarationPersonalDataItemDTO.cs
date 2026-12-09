using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của ba thẻ dữ liệu cá nhân (M13 Đã dọn · M14 Chờ dọn · M15 Hết thời hạn lưu — R-07-06-27…29). KHÔNG họ tên / số giấy tờ.</summary>
public class DeclarationPersonalDataItemDTO
{
    /// <summary>Mã hồ sơ.</summary>
    public int Id { get; set; }

    /// <summary>Mã khách.</summary>
    public int? CustomerId { get; set; }

    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string? BookingReference { get; set; }

    /// <summary>Trạng thái.</summary>
    public EStayDeclarationStatus Status { get; set; }

    /// <summary>Giờ đến.</summary>
    public DateTime? ArrivedAt { get; set; }

    /// <summary>Thời điểm dọn.</summary>
    public DateTime? PersonalDataClearedAt { get; set; }

    /// <summary>Thời điểm yêu cầu xoá.</summary>
    public DateTime? ErasureRequestedAt { get; set; }

    /// <summary>Mốc hết thời hạn lưu (ngày đến + RecordRetentionYears — R-07-06-21).</summary>
    public DateOnly? RetentionDueDate { get; set; }

    /// <summary>Số năm đã lưu (tròn) tính tới ngày hệ thống.</summary>
    public int? YearsStored { get; set; }
}
