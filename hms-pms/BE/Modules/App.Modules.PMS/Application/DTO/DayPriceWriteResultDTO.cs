namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả một lệnh ghi giá đã thành công (Áp dụng, Xoá giá, Sao chép giá).</summary>
public class DayPriceWriteResultDTO
{
    /// <summary>Số ô tạo mới.</summary>
    public int CreatedCount { get; set; }

    /// <summary>Số ô cập nhật.</summary>
    public int UpdatedCount { get; set; }

    /// <summary>Số ô đã xoá.</summary>
    public int DeletedCount { get; set; }

    /// <summary>Số ô không ghi (không đổi / bị bỏ qua).</summary>
    public int SkippedCount { get; set; }
}
