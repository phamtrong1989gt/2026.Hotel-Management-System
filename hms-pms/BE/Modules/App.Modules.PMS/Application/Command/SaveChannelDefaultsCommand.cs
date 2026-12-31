using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lưu thẻ «Mặc định cho đơn từ kênh» — bắt buộc đủ cả ba (R-16-02-8).</summary>
public class SaveChannelDefaultsCommand
{
    [Required(ErrorMessage = "Chọn nguồn đặt phòng")]
    public int? BookingStatusId { get; set; }

    [Required(ErrorMessage = "Chọn đối tác")]
    public int? PartnerId { get; set; }

    [Required(ErrorMessage = "Chọn hình thức thanh toán")]
    public int? PaymentId { get; set; }

    /// <summary>Mốc khoá lạc quan nhận từ <c>Get</c> (<c>updatedDate</c>); chưa có dòng cấu hình thì null (A-142).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }
}
