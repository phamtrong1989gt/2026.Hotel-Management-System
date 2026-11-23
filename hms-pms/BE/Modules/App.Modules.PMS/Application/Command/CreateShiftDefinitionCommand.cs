using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm ca (POST CreateShiftDefinition; R-10-09-4…10, 15). <c>HotelId</c> KHÔNG có trong lệnh (máy chủ suy từ vai trò — R-10-09-2); ca mới luôn <b>Đang dùng</b> (<c>IsActive = true</c>) và <c>UpdatedDate</c> = <c>CreatedDate</c> (R-10-09-18) nên lệnh không mang hai trường đó.
/// <para>[Rule] <see cref="Name"/> được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (R-10-09-4). <see cref="StartTime"/> / <see cref="EndTime"/> là CHUỖI «HH:mm» để máy chủ tự kiểm định dạng (TIME_INVALID) thay vì lỗi giải mã JSON (decisions #10).
/// <see cref="Order"/> khai <c>int?</c>: bỏ trống ⇒ máy chủ đặt Order lớn nhất + 1 (R-10-09-9; chủ yếu cho Nhập Excel bỏ trống cột). <see cref="RequestId"/> bắt buộc ≤ 64 (R-10-09-15, DC-08): giao diện sinh MỘT lần mỗi ý định thao tác, giữ khi bấm lại.</para>
/// </summary>
public class CreateShiftDefinitionCommand
{
    private string _name = string.Empty;

    /// <summary>Tên ca — bắt buộc, 1..100 ký tự sau khi bỏ khoảng trắng đầu / cuối; duy nhất trong khách sạn không phân biệt hoa thường, kể cả ca Ngừng dùng (R-10-09-4 / 5).</summary>
    [Required(ErrorMessage = "Tên ca từ 1 đến 100 ký tự.")]
    [MaxLength(100, ErrorMessage = "Tên ca từ 1 đến 100 ký tự.")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Giờ bắt đầu «HH:mm» (00:00..23:59, giờ Việt Nam UTC+7) — bắt buộc (R-10-09-6).</summary>
    [Required(ErrorMessage = "Giờ phải từ 00:00 đến 23:59.")]
    public string StartTime { get; set; } = string.Empty;

    /// <summary>Giờ kết thúc «HH:mm» — bắt buộc, khác giờ bắt đầu; nhỏ hơn giờ bắt đầu = ca qua nửa đêm (R-10-09-6 / 7).</summary>
    [Required(ErrorMessage = "Giờ phải từ 00:00 đến 23:59.")]
    public string EndTime { get; set; } = string.Empty;

    /// <summary>Thứ tự 0..9999 (cho phép trùng); bỏ trống ⇒ lớn nhất hiện có + 1 (R-10-09-9).</summary>
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999.")]
    public int? Order { get; set; }

    /// <summary>Mã ý định thao tác (≤ 64) — chống gửi trùng (R-10-09-15).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
