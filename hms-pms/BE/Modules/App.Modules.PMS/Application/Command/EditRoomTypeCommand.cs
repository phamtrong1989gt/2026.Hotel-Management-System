using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa loại phòng (PUT Edit). Tập trường như <see cref="CreateRoomTypeCommand"/> + <see cref="Id"/>; <c>HotelId</c> KHÔNG có trong lệnh và KHÔNG đổi sau khi tạo (R-02-04-1); Mã sửa được (R-02-04-2, BR-M02-008). KHÔNG có cờ xác nhận phụ.
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M02-151) — như lệnh thêm. Sức chứa / Thứ tự khai <c>int?</c> + <c>[Required]</c> + <c>[Range]</c> như lệnh thêm (R-02-04-7/8).</para>
/// </summary>
public class EditRoomTypeCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id loại phòng cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id loại phòng không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã loại phòng — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-02-04-2); kiểm trùng loại trừ chính bản ghi (R-02-04-6).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên loại phòng — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-02-04-6).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sức chứa — BẮT BUỘC gửi lên, số nguyên 1..20 (R-02-04-7); thiếu / ngoài miền ⇒ từ chối, KHÔNG lặng lẽ thành 0.</summary>
    [Required(ErrorMessage = "Sức chứa phải là số nguyên từ 1 đến 20")]
    [Range(1, 20, ErrorMessage = "Sức chứa phải là số nguyên từ 1 đến 20")]
    public int? GuestNumber { get; set; }

    /// <summary>Thứ tự — BẮT BUỘC gửi lên, số nguyên 0..9999 (R-02-04-8); thiếu / ngoài miền ⇒ từ chối, KHÔNG lặng lẽ thành 0.</summary>
    [Required(ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    public int? Order { get; set; }

    /// <summary>
    /// Sử dụng / Ngừng sử dụng — BẮT BUỘC gửi lên, KHÔNG có giá trị mặc định ở lệnh SỬA: JSON thiếu trường (hoặc <c>null</c>) bị từ chối thay vì lặng lẽ bật lại loại phòng đang «Ngừng sử dụng» (mặc định <c>true</c> chỉ đúng ở lệnh THÊM).
    /// Dùng <c>bool?</c> + <c>[Required]</c>: MVC của host giải mã JSON bằng Newtonsoft rồi kiểm DataAnnotations. Bước cảnh báo M4 khi chỉ còn tham chiếu đã ngừng là của giao diện (R-02-04-12); máy chủ KHÔNG đòi cờ xác nhận
    /// [AI-PROPOSED; PRD Q3 đã chốt — mặc định KHÔNG]; còn phòng đang Sử dụng ⇒ chặn CHILD_ACTIVE (R-02-04-11).
    /// </summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// «Không lưu trú» (R-02-04-22) — bỏ trường (<c>null</c>) = GIỮ NGUYÊN giá trị đang lưu, không lặng lẽ tắt. Đổi giá trị khi loại phòng còn phòng-đơn Booked / Checkin bị chặn (R-02-04-23).
    /// </summary>
    public bool? IsNonLodging { get; set; }

    /// <summary>
    /// Mốc của loại phòng lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại (A-140 C2; <see cref="CatalogEditStamp"/>).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
