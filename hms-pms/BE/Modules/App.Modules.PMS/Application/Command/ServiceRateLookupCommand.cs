using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số ô «Chọn từ danh mục» mức thuế / phí (SearchTaxLevels · SearchChargeLevels, query string): từ khoá theo giá trị hiển thị.</summary>
public class ServiceRateLookupCommand
{
    /// <summary>Từ khoá tìm theo giá trị hiển thị (vd «10»); trống = không lọc.</summary>
    [MaxLength(20, ErrorMessage = "Từ khoá tối đa 20 ký tự")]
    public string Key { get; set; } = string.Empty;
}
