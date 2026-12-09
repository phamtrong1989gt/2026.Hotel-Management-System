using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa loại dịch vụ (PUT Edit). Tập trường như <see cref="CreateServiceTypeCommand"/> + <see cref="Id"/>; <c>HotelId</c> bất biến nên KHÔNG có trong lệnh (R-02-09-1). Mã và Tên sửa được; ba thuộc tính khoá (Bản chất · Gắn phòng · Loại thanh toán)
/// bị máy chủ chặn khi loại đã có dịch vụ (R-02-09-12/13) — kiểm ở dịch vụ, không ở lệnh.
/// <para>[Rule] <see cref="Status"/> và <see cref="RequireRoom"/> kiểu <c>bool?</c> + <c>[Required]</c>, KHÔNG <c>= true</c> và KHÔNG <c>required bool</c>: lệnh Sửa mà client bỏ trường không được lặng lẽ bật lại / đổi (Newtonsoft của host — bài học PaymentMethod, probe <c>edit-command-bool-default</c>).</para>
/// </summary>
public class EditServiceTypeCommand : IValidatableObject
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id loại dịch vụ cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id loại dịch vụ không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã loại dịch vụ — như lệnh thêm; sửa được; kiểm trùng loại trừ chính bản ghi (R-02-09-7).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên loại dịch vụ — như lệnh thêm; kiểm trùng loại trừ chính bản ghi (R-02-09-7).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Bản chất — như lệnh thêm; KHOÁ khi loại đã có dịch vụ (R-02-09-12/13).</summary>
    [Required(ErrorMessage = "Bản chất không được để trống")]
    public EServiceTypeNature? Nature { get; set; }

    /// <summary>Gắn phòng — như lệnh thêm; KHOÁ khi loại đã có dịch vụ (R-02-09-12/13).</summary>
    [Required(ErrorMessage = "Gắn phòng không được để trống")]
    public bool? RequireRoom { get; set; }

    /// <summary>Loại thanh toán — như lệnh thêm; KHOÁ khi loại đã có dịch vụ (R-02-09-12/13).</summary>
    public EServiceTypePaymentKind? PaymentKind { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng — BẮT BUỘC có mặt. Bật → tắt khi còn dịch vụ đang Sử dụng bị chặn (R-02-09-16); bước cảnh báo tham chiếu M4 là của giao diện, máy chủ KHÔNG đòi cờ xác nhận [AI-PROPOSED — như #3].</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Hàm làm gì: kiểm luật chéo trường Bản chất ↔ Loại thanh toán (R-02-09-8…10) — như <see cref="CreateServiceTypeCommand.Validate"/>. Tham số: <paramref name="validationContext"/> — ngữ cảnh kiểm (không dùng).
    /// Trả về: lỗi mang tên trường; rỗng = hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="validationContext">Ngữ cảnh kiểm của <c>Validator</c>.</param>
    /// <returns>Các lỗi chéo trường.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => ServiceTypeRules.Validate(Nature, PaymentKind);

    /// <summary>
    /// Mốc của loại dịch vụ lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), giao diện nạp lại (A-140 C2; <see cref="CatalogEditStamp"/>).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
