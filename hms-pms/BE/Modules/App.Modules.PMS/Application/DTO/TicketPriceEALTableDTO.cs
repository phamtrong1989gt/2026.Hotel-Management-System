namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bảng phụ phí (loại phòng × nhóm đối tác) kèm mọi mốc của hai phần.</summary>
public class TicketPriceEALTableDTO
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

    /// <summary>Các mốc: đến sớm trước, về muộn sau, mỗi loại giờ tăng dần.</summary>
    public List<TicketPriceEALCheckInItemDTO> Items { get; set; } = [];
}
