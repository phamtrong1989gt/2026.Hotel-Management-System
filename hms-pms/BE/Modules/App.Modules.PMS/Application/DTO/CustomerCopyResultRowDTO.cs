namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng kết quả Áp dụng (R-03-08-17): Đã sao (mã khách ở đích) · Bỏ qua (mã lý do) · Lỗi (mã). Họ tên / số giấy tờ KHÔNG lưu ở ResultJson — dựng lại khi trả.</summary>
public class CustomerCopyResultRowDTO
{
    /// <summary>Khách nguồn.</summary>
    public int SourceCustomerId { get; set; }

    /// <summary>Họ tên khách nguồn (dựng lại, không lưu).</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Số giấy tờ khách nguồn (dựng lại, không lưu).</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Kết quả.</summary>
    public ECustomerCopyResult Result { get; set; }

    /// <summary>Tên kết quả.</summary>
    public string ResultName { get; set; } = string.Empty;

    /// <summary>Mã lý do / lỗi (vd SOURCE_MERGED, SKIPPED_CHANGED).</summary>
    public string? Code { get; set; }

    /// <summary>Khách mới ở đích (Đã sao).</summary>
    public int? TargetCustomerId { get; set; }
}
