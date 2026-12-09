using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh bật / tắt KẾT NỐI KÊNH BÁN của một khách sạn (POST ChannelSync, quyền riêng <c>Hotel/ChannelSync</c> — M02-F01-SETTING_EDIT, R-02-01-40…44). Chỉ dùng cho khách sạn ĐÃ có Id.
/// <para>[Rule] <see cref="ChannelSyncReason"/> bỏ khoảng trắng đầu / cuối ngay khi gán rồi phải dài 1–500 ký tự (R-02-01-41) — kể cả gọi thẳng API.</para>
/// </summary>
public class HotelChannelSyncCommand
{
    private string _reason = string.Empty;

    /// <summary>Id khách sạn.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id khách sạn không hợp lệ")]
    public int Id { get; set; }

    /// <summary>
    /// Giá trị MỚI của «Kết nối kênh bán» — BẮT BUỘC, KHÔNG có mặc định: <c>bool?</c> + <c>[Required]</c> (kiểu <c>bool</c> không-null sẽ lặng lẽ thành Tắt khi client bỏ trường — tắt kết nối nhầm là hành động nhạy cảm).
    /// </summary>
    [Required(ErrorMessage = "Giá trị kết nối kênh bán không được để trống")]
    public bool? ChannelSyncEnabled { get; set; }

    /// <summary>Lý do bật / tắt (CHỈ ở lệnh này, KHÔNG lưu thành cột — đi kèm dòng nhật ký) — 1–500 ký tự sau khi bỏ khoảng trắng đầu / cuối (R-02-01-41).</summary>
    [Required(ErrorMessage = "Lý do không được để trống")]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string ChannelSyncReason
    {
        get => _reason;
        set => _reason = value?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Mốc của khách sạn mà hộp Sửa đang hiện (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) lúc người dùng gạt công tắc — lệch ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>),
    /// KHÔNG ghi, giao diện nạp lại (A-142, A-143; <see cref="CatalogEditStamp"/>). Nhờ đó bản mà ChannelSync trả về chỉ khác bản hộp đang hiện ở hai cột kênh bán. Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ;
    /// <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (không bỏ qua kiểm).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
