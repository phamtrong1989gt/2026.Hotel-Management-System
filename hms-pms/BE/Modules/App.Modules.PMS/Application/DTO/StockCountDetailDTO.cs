namespace App.Modules.PMS.Application.DTO;

/// <summary>Đầu phiếu của M3 / M5: mọi trường <see cref="StockCountDTO"/> + đếm dòng + ngày hệ thống + quyền quyết định của NGƯỜI XEM (R-12-06-4, 6, 8, 9).</summary>
public class StockCountDetailDTO : StockCountDTO
{
    /// <summary>Số dòng cần ghi (Chưa ghi / Tồn đã đổi).</summary>
    public int PendingLineCount { get; set; }

    /// <summary>Số dòng cần ghi chưa có số đếm (khoá Ghi phiếu — R-12-04-15).</summary>
    public int MissingCountLineCount { get; set; }

    /// <summary>Số dòng Tồn đã đổi (g-note vàng + «Xác nhận tồn mới và ghi lại»).</summary>
    public int StockChangedLineCount { get; set; }

    /// <summary>Số dòng đã xong (Đã ghi / Khớp / Bỏ qua) — khoá Xoá phiếu nháp khi &gt; 0 (R-12-04-39).</summary>
    public int DoneLineCount { get; set; }

    /// <summary>Ngày hệ thống (null = chưa có — R-12-04-9).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Người xem được Duyệt / Từ chối (phiếu Chờ duyệt, khác người lập và người gửi — R-12-06-4).</summary>
    public bool CanResolve { get; set; }

    /// <summary>Câu hướng dẫn khi khoá Duyệt / Từ chối (R-12-06-6) hoặc phiếu qua ngày (R-12-06-9); null khi không khoá.</summary>
    public string? ResolveBlockedMessage { get; set; }

    /// <summary>CF-21 hiện tại của khách sạn (null = không dùng ngưỡng).</summary>
    public decimal? CurrentThreshold { get; set; }

    /// <summary>Số dòng có lệch đang hiện ở màn xem khác 0 — cùng điều kiện bộ lọc HasDifference (R-12-06-36); null = phiếu Nháp (đếm mù).</summary>
    public int? ViewDiffLineCount { get; set; }

    /// <summary>Số dòng có cờ Vượt ngưỡng — cùng điều kiện bộ lọc OverThreshold (R-12-06-36); null = phiếu Nháp (đếm mù).</summary>
    public int? OverThresholdLineCount { get; set; }
}
