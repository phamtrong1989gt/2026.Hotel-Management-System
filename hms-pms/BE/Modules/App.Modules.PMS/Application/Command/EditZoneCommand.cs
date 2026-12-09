using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa khu vực (PUT Edit). Tập trường như <see cref="CreateZoneCommand"/> + <see cref="Id"/>; <c>HotelId</c> KHÔNG có trong lệnh và KHÔNG đổi sau khi tạo (R-02-02-1); Mã sửa được (R-02-02-2, BR-M02-008). KHÔNG có cờ xác nhận phụ.
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M02-151) — như lệnh thêm.</para>
/// </summary>
public class EditZoneCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id khu vực cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id khu vực không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã khu vực — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-02-02-2); kiểm trùng loại trừ chính bản ghi (R-02-02-6).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên khu vực — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-02-02-6).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Loại khu vực — BẮT BUỘC gửi lên, KHÔNG có giá trị mặc định ở lệnh SỬA (mặc định Khác chỉ đúng ở lệnh THÊM): JSON thiếu trường bị từ chối thay vì lặng lẽ đổi loại; <c>EZoneType?</c> + <c>[Required]</c> như <c>Status</c>.
    /// Miền 0..3 do dịch vụ kiểm bằng <c>Enum.IsDefined</c>; đổi sang khác Hotel khi còn phòng ⇒ chặn ZONE_HAS_ROOMS (R-02-02-10).
    /// </summary>
    [Required(ErrorMessage = "Loại khu vực không được để trống")]
    public EZoneType? Type { get; set; }

    /// <summary>
    /// Sử dụng / Ngừng sử dụng — BẮT BUỘC gửi lên, KHÔNG có giá trị mặc định ở lệnh SỬA: JSON thiếu trường (hoặc <c>null</c>) bị từ chối thay vì lặng lẽ bật lại khu vực đang «Ngừng sử dụng» (mặc định <c>true</c> chỉ đúng ở lệnh THÊM).
    /// Dùng <c>bool?</c> + <c>[Required]</c>: MVC của host giải mã JSON bằng Newtonsoft rồi kiểm DataAnnotations. Bước cảnh báo M4 khi chỉ còn tham chiếu đã ngừng là của giao diện (R-02-02-13); máy chủ KHÔNG đòi cờ xác nhận
    /// [AI-PROPOSED; NEEDS CONFIRMATION: Q3 — mặc định KHÔNG]; còn tầng / phòng đang Sử dụng ⇒ chặn CHILD_ACTIVE (R-02-02-11).
    /// </summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Mốc của khu vực lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại (A-140 C2; <see cref="CatalogEditStamp"/>).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
