namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Chi tiết hoá đơn CHỈ ĐỌC (M2; F-09-06 R-09-06-13…20, 43): phần hoá đơn dùng lại <see cref="EInvoiceDetailDTO"/> của #34 (dòng, bill, thuế, chuỗi quan hệ; số giấy tờ nguyên văn — D90)
/// + bảng kê nguồn của dòng gộp, mã định danh nhà cung cấp, lịch sử trạng thái dựng từ cột, cảnh báo.
/// </summary>
public class EInvoiceLogDetailDTO
{
    /// <summary>Hoá đơn (cùng hình với chi tiết của #34).</summary>
    public EInvoiceDetailDTO Invoice { get; set; } = new();

    /// <summary>Bảng kê giao dịch nguồn của dòng gộp (R-09-06-13).</summary>
    public List<EInvoiceLineSourceDTO> Sources { get; set; } = [];

    /// <summary>Mã định danh của nhà cung cấp (<c>EInvoiceProviderRef</c>, chỉ đọc — R-09-06-17).</summary>
    public List<EInvoiceProviderRefDTO> ProviderRefs { get; set; } = [];

    /// <summary>Lịch sử trạng thái (R-09-06-15).</summary>
    public List<EInvoiceStatusHistoryDTO> History { get; set; } = [];

    /// <summary>Cảnh báo hiện ở đầu hộp (FAST thiếu mã tra cứu — R-09-06-18; «Cần hỗ trợ kỹ thuật» — R-09-06-20).</summary>
    public List<string> Notices { get; set; } = [];

    /// <summary>Hoá đơn Đã điều chỉnh: không có lối sửa trong phần mềm (R-09-06-20).</summary>
    public bool NeedsTechnicalSupport { get; set; }
}
