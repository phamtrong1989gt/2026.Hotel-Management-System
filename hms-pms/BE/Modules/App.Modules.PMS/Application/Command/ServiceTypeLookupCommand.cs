using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số ô chọn loại dịch vụ (SearchServiceTypes, query string): từ khoá Mã / Tên và cờ chỉ lấy loại đang Sử dụng.</summary>
public class ServiceTypeLookupCommand
{
    /// <summary>Từ khoá tìm theo Mã hoặc Tên (không phân biệt hoa thường); trống = không lọc.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;

    /// <summary>true = CHỈ loại đang Sử dụng (ô chọn của hộp THÊM — R-02-10-5/6); false = mọi loại (ô lọc ở tiêu đề cột).</summary>
    public bool ActiveOnly { get; set; }
}
