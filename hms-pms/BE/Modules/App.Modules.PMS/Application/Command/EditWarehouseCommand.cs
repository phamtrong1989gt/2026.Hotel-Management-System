using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa kho (PUT Edit). Tập trường như <see cref="CreateWarehouseCommand"/> + <see cref="Id"/>; <c>HotelId</c> KHÔNG có trong lệnh và KHÔNG đổi sau khi tạo (R-02-16-1); Mã của kho thường sửa được, Mã của Kho chính khoá ở dịch vụ (R-02-16-8, R-02-16-9). KHÔNG có cờ xác nhận phụ.
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (R-02-16-2) — như lệnh thêm.</para>
/// </summary>
public class EditWarehouseCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id kho cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id kho không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã kho — như lệnh thêm; MỌI kho (cả Kho chính) KHÔNG đổi được Mã sau khi tạo: Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» (R-02-16-8, R-02-16-9, dev 2026-12-09); kiểm trùng loại trừ chính bản ghi (R-02-16-4).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên kho — như lệnh thêm; sửa được kể cả Kho chính; kiểm trùng loại trừ chính bản ghi (R-02-16-4).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Sử dụng / Ngừng sử dụng — BẮT BUỘC gửi lên, KHÔNG có giá trị mặc định ở lệnh SỬA: JSON thiếu trường (hoặc <c>null</c>) bị từ chối thay vì lặng lẽ bật lại kho đang «Ngừng sử dụng» (mặc định <c>true</c> chỉ đúng ở lệnh THÊM — probe edit-command-bool-default).
    /// Dùng <c>bool?</c> + <c>[Required]</c>: MVC của host giải mã JSON bằng Newtonsoft rồi kiểm DataAnnotations. Tắt (true → false) bị chặn với Kho chính (MAIN_WAREHOUSE_NO_DEACTIVATE) và với kho là kho xuất của dịch vụ đang Sử dụng (USED_BY_ACTIVE_SERVICE) — R-02-16-8/11;
    /// bước cảnh báo M4 khi chỉ còn tham chiếu khác là của giao diện (R-02-16-12), máy chủ KHÔNG đòi cờ xác nhận [AI-PROPOSED; NEEDS CONFIRMATION: Q2 — mặc định KHÔNG].
    /// </summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? IsActive { get; set; }

    /// <summary>
    /// Mốc <c>UpdatedDate</c> của kho lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c> — <see cref="CatalogEditStamp"/>; giao diện gửi lại NGUYÊN chuỗi nhận từ GetById; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối) — lệch mốc hiện tại ⇒ ERR-STATE, không ghi
    /// (A-140 C2: danh mục có bật / tắt hàng loạt — chống ghi đè thay đổi của người khác, kể cả lượt bật / tắt hàng loạt chen giữa).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
