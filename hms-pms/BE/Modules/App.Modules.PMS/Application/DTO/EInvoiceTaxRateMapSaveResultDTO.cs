namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả ghi ánh xạ: <see cref="ResultCode"/> ∈ «OK» · «ERR-DUP» · «ERR-BUSY» · mã từ chối (R-09-05-19).</summary>
public class EInvoiceTaxRateMapSaveResultDTO : ICommandRequestResult
{
    /// <summary>Id dòng đã ghi / xoá.</summary>
    public int? Id { get; set; }

    /// <summary>Dòng sau khi ghi (trống với xoá và nạp).</summary>
    public EInvoiceTaxRateMapDTO? Item { get; set; }

    /// <summary>Mức đã thêm bởi «Thêm ba mức phổ biến».</summary>
    public List<decimal> AddedRates { get; set; } = [];

    /// <summary>Mức đã có nên bỏ qua.</summary>
    public List<decimal> SkippedRates { get; set; } = [];

    /// <summary>Thông báo của lần nạp.</summary>
    public string? Notice { get; set; }

    /// <summary>Kết quả cũ của cùng <c>RequestId</c>.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Mã kết quả.</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
