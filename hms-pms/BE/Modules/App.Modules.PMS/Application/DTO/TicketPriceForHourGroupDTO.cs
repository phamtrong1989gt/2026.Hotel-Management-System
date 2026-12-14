namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm đối tác trong ô chọn của màn «Giá theo giờ» — chỉ các cột MOD-04 được đọc (R-04-02-3).</summary>
public class TicketPriceForHourGroupDTO
{
    /// <summary>Id nhóm.</summary>
    public int Id { get; set; }

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang Sử dụng.</summary>
    public bool Status { get; set; }

    /// <summary>Có ít nhất một bảng giá giờ đang áp dụng (R-04-02-29).</summary>
    public bool HasActivePrice { get; set; }
}
