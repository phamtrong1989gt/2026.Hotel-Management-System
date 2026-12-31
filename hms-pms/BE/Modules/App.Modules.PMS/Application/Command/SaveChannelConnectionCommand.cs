using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lưu thẻ «Kết nối». Khoá để trống = giữ khoá đã lưu.</summary>
public class SaveChannelConnectionCommand
{
    [Required(ErrorMessage = "Mã trên Hotel Link không được để trống")]
    [MaxLength(ChannelConnection.PropertyCodeMaxLength, ErrorMessage = "Mã trên Hotel Link tối đa 100 ký tự")]
    public string? PropertyCode { get; set; }

    [MaxLength(ChannelConnection.AuthKeyMaxLength, ErrorMessage = "Khoá xác thực tối đa 200 ký tự")]
    public string? AuthKey { get; set; }

    [Required(ErrorMessage = "Chọn chế độ")]
    [EnumDataType(typeof(EChannelMode), ErrorMessage = "Chế độ không hợp lệ")]
    public EChannelMode? Mode { get; set; }

    /// <summary>Mốc khoá lạc quan nhận từ <c>Get</c> (<c>updatedDate</c>); chưa có dòng cấu hình thì null (A-142).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }
}
