using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa tầng (PUT Edit). Tập trường như <see cref="CreateFloorCommand"/> TRỪ <c>ZoneId</c> + <see cref="Id"/>: <c>HotelId</c> và <c>ZoneId</c> KHÔNG có trong lệnh và KHÔNG đổi sau khi tạo (R-02-03-1/2; decisions #1 — giá trị lạ client gửi kèm bị bỏ qua, không có đường đổi khu vực của tầng);
/// Mã sửa được (R-02-03-3, BR-M02-008). KHÔNG có cờ xác nhận phụ.
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M02-151) — như lệnh thêm. Thứ tự khai <c>int?</c> + <c>[Required]</c> + <c>[Range]</c> như lệnh thêm (R-02-03-8).</para>
/// </summary>
public class EditFloorCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id tầng cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id tầng không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã tầng — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-02-03-3; Room lưu <c>FloorId</c>, không lưu Mã); kiểm trùng loại trừ chính bản ghi (R-02-03-7).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên tầng — như lệnh thêm; kiểm trùng THEO KHU VỰC HIỆN CỦA tầng, loại trừ chính bản ghi (R-02-03-7).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Thứ tự — BẮT BUỘC gửi lên, số nguyên 0..9999 (R-02-03-8); thiếu / ngoài miền ⇒ từ chối, KHÔNG lặng lẽ thành 0.</summary>
    [Required(ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    public int? Order { get; set; }

    /// <summary>
    /// Sử dụng / Ngừng sử dụng — BẮT BUỘC gửi lên, KHÔNG có giá trị mặc định ở lệnh SỬA: JSON thiếu trường (hoặc <c>null</c>) bị từ chối thay vì lặng lẽ bật lại tầng đang «Ngừng sử dụng» (mặc định <c>true</c> chỉ đúng ở lệnh THÊM).
    /// Dùng <c>bool?</c> + <c>[Required]</c>: MVC của host giải mã JSON bằng Newtonsoft rồi kiểm DataAnnotations. Bật lại khi khu vực cha đang Ngừng sử dụng ⇒ chặn PARENT_INACTIVE (R-02-03-11); còn phòng đang Sử dụng ⇒ chặn CHILD_ACTIVE (R-02-03-12);
    /// bước cảnh báo M4 khi chỉ còn phòng đã ngừng là của giao diện (R-02-03-13) — máy chủ KHÔNG ép cờ xác nhận [AI-PROPOSED; NEEDS CONFIRMATION: Q3 — mặc định KHÔNG].
    /// </summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Mốc của tầng lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại (A-140 C2; <see cref="CatalogEditStamp"/>).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
