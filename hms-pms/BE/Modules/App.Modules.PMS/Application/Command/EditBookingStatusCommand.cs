using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa nguồn đặt phòng (PUT Edit). Tập trường như <see cref="CreateBookingStatusCommand"/> + <see cref="Id"/>; KHÔNG trường nào bị khoá sau khi tạo, kể cả Mã (R-01-04-6, BR-M01-008). KHÔNG có cờ xác nhận đổi tên (khác MeasureUnit).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) — như lệnh thêm.</para>
/// </summary>
public class EditBookingStatusCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id nguồn đặt phòng cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id nguồn đặt phòng không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã nguồn đặt phòng — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-01-04-6); kiểm trùng loại trừ chính bản ghi (R-01-04-5).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên nguồn đặt phòng — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-01-04-5).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sử dụng / Ngừng sử dụng. Bước cảnh báo khi đổi true → false là của giao diện (M4); máy chủ KHÔNG đòi cờ xác nhận (decisions #7).</summary>
    /// <remarks>
    /// Nâng lõi 7.2.x (bộ dò edit-command-bool-default): lệnh SỬA KHÔNG có mặc định — client bỏ trường thì bị TỪ CHỐI, không lặng lẽ bật lại bản ghi
    /// đang Ngừng sử dụng (mặc định true chỉ ở lệnh thêm). <c>bool?</c> + <c>[Required]</c> vì MVC giải mã bằng Newtonsoft rồi kiểm DataAnnotations
    /// (<c>[Required]</c> trên <c>bool</c> không nullable vô tác dụng); dịch vụ chặn lần hai cho nơi gọi thẳng.
    /// </remarks>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Mốc của nguồn đặt phòng lúc người dùng mở hộp Sửa — <c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c> (A-140 C2, <see cref="CatalogEditStamp"/>). Lệch theo tick ⇒ ERR-STATE «đã được người khác thay đổi», KHÔNG ghi
    /// (vd Đặt Sử dụng / Ngừng sử dụng hàng loạt chạy giữa lúc mở hộp và lúc lưu). Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ.
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
