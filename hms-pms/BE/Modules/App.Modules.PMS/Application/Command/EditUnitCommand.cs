using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa đơn vị tính (PUT Edit). Tập trường như <see cref="CreateUnitCommand"/> + <see cref="Id"/> + <see cref="ConfirmUnitRename"/>; KHÔNG trường nào bị khoá sau khi tạo, kể cả Mã (R-01-03-6, BR-M01-008).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) — như lệnh thêm.</para>
/// </summary>
public class EditUnitCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id đơn vị tính cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id đơn vị tính không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã đơn vị tính — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-01-03-6); kiểm trùng loại trừ chính bản ghi (R-01-03-5).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên đơn vị tính — như lệnh thêm. Đổi tên khi còn tham chiếu mà <see cref="ConfirmUnitRename"/> ≠ true ⇒ máy chủ từ chối (R-01-03-11/12).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(100, ErrorMessage = "Tên tối đa 100 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sử dụng / Ngừng sử dụng. Bước cảnh báo khi đổi true → false là của giao diện (M4); máy chủ KHÔNG đòi cờ xác nhận (decisions #8).</summary>
    /// <remarks>
    /// Nâng lõi 7.2.x (bộ dò edit-command-bool-default): lệnh SỬA KHÔNG có mặc định — client bỏ trường thì bị TỪ CHỐI, không lặng lẽ bật lại bản ghi
    /// đang Ngừng sử dụng (mặc định true chỉ ở lệnh thêm). <c>bool?</c> + <c>[Required]</c> vì MVC giải mã bằng Newtonsoft rồi kiểm DataAnnotations
    /// (<c>[Required]</c> trên <c>bool</c> không nullable vô tác dụng); dịch vụ chặn lần hai cho nơi gọi thẳng.
    /// </remarks>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Đầu vào của lệnh Sửa — KHÔNG lưu ở <c>Unit</c>, không là ô trên form, không vào DTO đọc (model.yaml <c>commandOnly</c>; R-01-03-12, BR-M01-056). Mặc định false.
    /// Giao diện đặt true sau khi người dùng xác nhận hộp M5 «Xác nhận đổi tên»; máy chủ ép kể cả khi gọi thẳng API.
    /// </summary>
    public bool ConfirmUnitRename { get; set; }

    /// <summary>
    /// Mốc của đơn vị tính lúc người dùng mở hộp Sửa — <c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c> (A-140 C2, <see cref="CatalogEditStamp"/>). Lệch theo tick ⇒ ERR-STATE «đã được người khác thay đổi», KHÔNG ghi.
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ.
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
