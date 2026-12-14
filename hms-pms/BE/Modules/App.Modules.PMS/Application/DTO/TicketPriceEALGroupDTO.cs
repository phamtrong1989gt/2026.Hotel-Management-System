namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm đối tác trong ô chọn của màn phụ phí — chỉ các cột MOD-04 được đọc (R-04-03-3).</summary>
public class TicketPriceEALGroupDTO
{
    /// <summary>Id nhóm.</summary>
    public int Id { get; set; }

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang Sử dụng.</summary>
    public bool Status { get; set; }

    /// <summary>Có ít nhất một bảng phụ phí đang áp dụng (R-04-03-30).</summary>
    public bool HasActivePrice { get; set; }
}
