namespace App.Modules.PMS.Application.DTO;

/// <summary>Một trang của bảng xem trước sao chép giá kèm tổng số ô theo từng trạng thái và mã băm toàn bảng (R-04-01-35).</summary>
public class DayPriceCopyPreviewDTO
{
    /// <summary>Các ô của trang đang xem.</summary>
    public List<DayPriceCopyCellDTO> Items { get; set; } = [];

    /// <summary>Tổng số ô của toàn bảng.</summary>
    public int TotalRows { get; set; }

    /// <summary>Trang đang xem (bắt đầu 1).</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang đã áp.</summary>
    public int PageSize { get; set; }

    /// <summary>Ngày đầu khoảng đích (<c>yyyy-MM-dd</c>).</summary>
    public string TargetFromDate { get; set; } = string.Empty;

    /// <summary>Ngày cuối khoảng đích (dài đúng bằng khoảng nguồn).</summary>
    public string TargetToDate { get; set; } = string.Empty;

    /// <summary>Số ô <c>TAO_MOI</c>.</summary>
    public int CreateCount { get; set; }

    /// <summary>Số ô <c>CAP_NHAT</c>.</summary>
    public int UpdateCount { get; set; }

    /// <summary>Số ô <c>BO_QUA_NGUON_TRONG</c>.</summary>
    public int SkipSourceEmptyCount { get; set; }

    /// <summary>Số ô <c>BO_QUA_DICH_CO_GIA</c>.</summary>
    public int SkipTargetHasPriceCount { get; set; }

    /// <summary>Số ô <c>BO_QUA_KHONG_DOI</c>.</summary>
    public int SkipUnchangedCount { get; set; }

    /// <summary>Số ô <c>LOI_GIA_AM</c>.</summary>
    public int NegativeCount { get; set; }

    /// <summary>Số ô <c>LOI_VUOT_TRAN</c>.</summary>
    public int OverMaxCount { get; set; }

    /// <summary>Mã băm máy chủ tính trên toàn bảng; gửi lại ở lệnh Áp dụng sao chép.</summary>
    public string PreviewDigest { get; set; } = string.Empty;
}
