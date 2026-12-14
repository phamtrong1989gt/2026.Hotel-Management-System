namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bảng giá giờ (loại phòng × nhóm đối tác) kèm mọi mốc.</summary>
public class TicketPriceForHourTableDTO
{
    /// <summary>Id bảng.</summary>
    public int Id { get; set; }

    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Nhóm đối tác.</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Tên bảng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang áp dụng.</summary>
    public bool IsActive { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày sửa gần nhất — cùng <see cref="CreatedDate"/> làm mốc khoá lạc quan.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Các mốc, giờ tăng dần.</summary>
    public List<TicketPriceForHourItemDTO> Items { get; set; } = [];
}
