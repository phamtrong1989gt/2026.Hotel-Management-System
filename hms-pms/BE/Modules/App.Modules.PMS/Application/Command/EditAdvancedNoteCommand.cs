using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa ghi chú nâng cao (PUT Edit). Tập trường như <see cref="CreateAdvancedNoteCommand"/> + <see cref="Id"/>; KHÔNG trường nào bị khoá sau khi tạo, kể cả Mã (R-01-05-6, BR-M01-008). KHÔNG có cờ xác nhận đổi tên.
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M01-047) — như lệnh thêm. Lệnh Sửa là GHI ĐÈ ĐẦY ĐỦ (PUT): <see cref="Type"/> trống nghĩa là đặt lại «Chưa phân loại», ô Loại của hộp Sửa luôn gửi giá trị hiện tại [AI-PROPOSED].</para>
/// </summary>
public class EditAdvancedNoteCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id ghi chú nâng cao cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id ghi chú nâng cao không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã ghi chú nâng cao — như lệnh thêm; sửa được, KHÔNG cảnh báo khi đổi (R-01-05-6); kiểm trùng loại trừ chính bản ghi (R-01-05-5).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên ghi chú nâng cao — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-01-05-5).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Loại — như lệnh thêm: trống / 0 / 1, ngoài miền ⇒ "Loại không hợp lệ" (R-01-05-10). Đổi Loại KHÔNG kèm cảnh báo (giai đoạn 1 chưa có màn nào dùng Loại).</summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>
    /// Sử dụng / Ngừng sử dụng — BẮT BUỘC, KHÔNG có giá trị mặc định (mặc định bật chỉ đúng ở lệnh THÊM, R-01-05-7): client gọi thẳng API mà bỏ trường này không được lặng lẽ BẬT LẠI bản ghi đang Ngừng sử dụng.
    /// Kiểu <c>bool?</c> + <c>[Required]</c> vì host MVC đọc JSON bằng Newtonsoft và Newtonsoft KHÔNG tôn trọng từ khoá <c>required</c> của C# (<c>{}</c> vẫn giải mã ra <c>false</c>, không báo lỗi): thiếu trường → null → 400 "Trạng thái không được để trống".
    /// Bước cảnh báo khi đổi true → false là của giao diện (M4, R-01-05-8); máy chủ KHÔNG đòi cờ xác nhận (decisions #11, đã chốt 2026-11-21).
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
