using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Một dòng tệp Nhập Excel phòng (R-02-05-28; hộp Nhập Excel CHUẨN của lõi — A-90 mục 5): cột <c>Code · ZoneCode · FloorCode · RoomTypeCode · Order</c>. Ba mã được dịch sang Id bằng bộ giải của <c>RoomImportService</c>.
/// KHÁC <see cref="CreateRoomCommand"/>: <see cref="Order"/> được phép TRỐNG (tự tăng theo tầng — R-02-05-23), nên không dùng lệnh Thêm làm kiểu nhập.
/// </summary>
public class RoomImportRow
{
    private string _code = string.Empty;

    /// <summary>Số phòng — bắt buộc, ≤ 50.</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Khu vực (đã dịch từ <c>ZoneCode</c>).</summary>
    [Required(ErrorMessage = "Mã khu vực không được để trống")]
    public int? ZoneId { get; set; }

    /// <summary>Tầng (đã dịch từ <c>FloorCode</c>).</summary>
    [Required(ErrorMessage = "Mã tầng không được để trống")]
    public int? FloorId { get; set; }

    /// <summary>Loại phòng (đã dịch từ <c>RoomTypeCode</c>).</summary>
    [Required(ErrorMessage = "Mã loại phòng không được để trống")]
    public int? RoomTypeId { get; set; }

    /// <summary>Thứ tự 0..9999; TRỐNG = tự tăng theo tầng (R-02-05-23).</summary>
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    public int? Order { get; set; }
}
