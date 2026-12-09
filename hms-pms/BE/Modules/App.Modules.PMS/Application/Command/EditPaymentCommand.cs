using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa hình thức thanh toán (PUT Edit). Tập trường như <see cref="CreatePaymentCommand"/> + <see cref="Id"/>; KHÔNG trường nào bị khoá sau khi tạo, kể cả Mã (R-01-07-6, BR-M01-008). KHÔNG có cờ xác nhận đổi tên (khác MeasureUnit).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) — như lệnh thêm.</para>
/// </summary>
public class EditPaymentCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id hình thức thanh toán cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id hình thức thanh toán không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã hình thức thanh toán — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-01-07-6); kiểm trùng loại trừ chính bản ghi (R-01-07-5).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên hình thức thanh toán — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-01-07-5).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Sử dụng / Ngừng sử dụng — BẮT BUỘC gửi lên, KHÔNG có giá trị mặc định ở lệnh SỬA: JSON thiếu trường (hoặc <c>null</c>) bị từ chối thay vì lặng lẽ bật lại bản ghi đang «Ngừng sử dụng»
    /// (mặc định <c>true</c> chỉ đúng ở lệnh THÊM — generate-module.md «Tập trường lệnh»; _pending lenh-sua-status-mac-dinh-true). Dùng <c>bool?</c> + <c>[Required]</c>: MVC của host giải mã JSON bằng Newtonsoft rồi kiểm DataAnnotations.
    /// Bước cảnh báo khi đổi true → false là của giao diện (M4, R-01-07-8); máy chủ KHÔNG đòi cờ xác nhận [AI-PROPOSED; NEEDS CONFIRMATION — mặc định KHÔNG, module.yaml notes.referenceCount].
    /// </summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Mốc khoá lạc quan (A-140 C2): <c>UpdatedDate ?? CreatedDate</c> của bản ghi lúc người dùng mở hộp Sửa — giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ. Lệch (so theo tick) ⇒ ERR-STATE <see cref="CatalogEditStamp.StateChangedMessage"/> (<c>Field = ExpectedUpdatedDate</c>), không ghi.
    /// Kiểu <c>DateTime?</c> + <c>[Required]</c> (lessons #13): JSON thiếu trường bị từ chối thay vì lặng lẽ bỏ khoá lạc quan.
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
