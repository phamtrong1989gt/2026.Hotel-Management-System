namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của tệp Xuất Báo cáo nhanh cuối ngày (MỘT trang tính cùng nội dung và thứ tự với trang báo cáo — R-15-07-25): chỉ tiêu + giá trị đã định dạng.</summary>
public class OperationsReportFlashLineDTO
{
    /// <summary>Khối.</summary>
    public string Block { get; set; } = string.Empty;

    /// <summary>Chỉ tiêu.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Giá trị (đã định dạng; «-» khi mẫu số 0 / chưa cấu hình).</summary>
    public string Value { get; set; } = string.Empty;
}
