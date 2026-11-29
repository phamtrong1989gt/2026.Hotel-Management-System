using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số tra ô chọn «Nhóm nguồn khách» của hộp đối tác (GET SearchGroups): từ khoá chứa trong Mã hoặc Tên.</summary>
public class PartnerLookupCommand
{
    /// <summary>Từ khoá Mã / Tên (trống = 10 mục đầu theo Mã).</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
