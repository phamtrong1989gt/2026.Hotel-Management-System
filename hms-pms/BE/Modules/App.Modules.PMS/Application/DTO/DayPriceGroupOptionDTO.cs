namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm nguồn khách đang Sử dụng cho ô chọn của màn Giá theo ngày (R-04-01-3/4).</summary>
public class DayPriceGroupOptionDTO
{
    /// <summary>Id nhóm.</summary>
    public int Id { get; set; }

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhóm đã có ít nhất một bản ghi giá ngày (mọi loại phòng, mọi ngày); sai ⇒ giao diện ghi «(chưa có giá)» (R-04-01-39a).</summary>
    public bool HasPrice { get; set; }
}
