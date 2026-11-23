using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa ca (PUT Edit; R-10-09-4…9, 13, 15, 16). Tập trường như <see cref="CreateShiftDefinitionCommand"/> + <see cref="Id"/>, <see cref="ExpectedUpdatedDate"/>, <see cref="ConfirmUsed"/>; <c>HotelId</c> / <c>IsActive</c> KHÔNG có trong lệnh (bất biến / lệnh Ngừng dùng · Dùng lại riêng).
/// <para>[Rule] <see cref="Order"/> và <see cref="ExpectedUpdatedDate"/> khai kiểu «chưa chọn» (<c>?</c> + <c>[Required]</c>) — KHÔNG mặc định ở lệnh SỬA: JSON thiếu trường bị từ chối thay vì lặng lẽ đổi Thứ tự về 0 / bỏ khoá lạc quan (lessons #13).
/// <see cref="ConfirmUsed"/> là tham số của lệnh, KHÔNG lưu, KHÔNG mặc định <c>true</c> — thiếu ⇒ <c>false</c> (R-10-09-13). <see cref="ExpectedUpdatedDate"/> là <c>UpdatedDate</c> lúc người dùng mở màn — giao diện giữ NGUYÊN chuỗi nhận từ máy chủ.</para>
/// </summary>
public class EditShiftDefinitionCommand
{
    private string _name = string.Empty;

    /// <summary>Id ca cần sửa.</summary>
    [Required(ErrorMessage = "Id ca không hợp lệ")]
    [Range(1, int.MaxValue, ErrorMessage = "Id ca không hợp lệ")]
    public int? Id { get; set; }

    /// <summary>Tên ca — như lệnh thêm; kiểm trùng loại trừ chính ca (R-10-09-5).</summary>
    [Required(ErrorMessage = "Tên ca từ 1 đến 100 ký tự.")]
    [MaxLength(100, ErrorMessage = "Tên ca từ 1 đến 100 ký tự.")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Giờ bắt đầu «HH:mm».</summary>
    [Required(ErrorMessage = "Giờ phải từ 00:00 đến 23:59.")]
    public string StartTime { get; set; } = string.Empty;

    /// <summary>Giờ kết thúc «HH:mm».</summary>
    [Required(ErrorMessage = "Giờ phải từ 00:00 đến 23:59.")]
    public string EndTime { get; set; } = string.Empty;

    /// <summary>Thứ tự 0..9999 — BẮT BUỘC gửi lên ở lệnh sửa.</summary>
    [Required(ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999.")]
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999.")]
    public int? Order { get; set; }

    /// <summary><c>UpdatedDate</c> của ca lúc người dùng mở màn — lệch lúc lưu ⇒ <c>ERR-STATE</c> (R-10-09-16). Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ.</summary>
    [Required(ErrorMessage = "Thiếu mốc thời gian của ca — hãy tải lại rồi làm lại.")]
    public DateTime? ExpectedUpdatedDate { get; set; }

    /// <summary>Xác nhận đã biết ca đã được chọn ở ca làm việc khi đổi Tên / Giờ (R-10-09-13). Thiếu ⇒ <c>false</c>.</summary>
    public bool ConfirmUsed { get; set; }

    /// <summary>Mã ý định thao tác (≤ 64) — chống gửi trùng (R-10-09-15); sau <c>ERR-STATE</c> giao diện sinh mã MỚI.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
