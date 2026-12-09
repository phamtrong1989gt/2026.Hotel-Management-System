namespace App.Modules.PMS.Application.DTO;

/// <summary>Ba thẻ đếm đầu danh sách (R-13-04-16) — KHÔNG theo bộ lọc, không lưu.</summary>
public class ComplaintSummaryDTO
{
    /// <summary>Số khiếu nại thuộc nhóm Chưa xử lý xong.</summary>
    public int OpenCount { get; set; }

    /// <summary>Trong đó mức Cao.</summary>
    public int HighCount { get; set; }

    /// <summary>Thuộc nhóm Chưa xử lý xong đang giao cho người đăng nhập.</summary>
    public int MineCount { get; set; }
}
