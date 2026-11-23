using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số ô chọn kho xuất (SearchWarehouses, query string): từ khoá Mã / Tên.</summary>
public class ServiceWarehouseLookupCommand
{
    /// <summary>Từ khoá tìm theo Mã hoặc Tên (không phân biệt hoa thường); trống = không lọc.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
