using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa nhóm đối tác (PUT Edit). Tập trường = tập Thêm + <c>Id</c>; <see cref="HotelId"/> chỉ để đối chiếu (không đổi khách sạn của bản ghi — bất biến, R-03-01-1). Mã và Tên bỏ khoảng trắng đầu / cuối khi gán (R-03-01-3/4).
/// <para>[Rule] <see cref="IsOta"/> và <see cref="Status"/> là <c>bool?</c> + <c>[Required]</c> (KHÔNG mặc định — lessons #13): client bỏ trường ⇒ bị từ chối, không lặng lẽ tắt cờ Nhóm OTA hoặc BẬT LẠI nhóm đang Ngừng sử dụng.</para>
/// </summary>
public class EditPartnerGroupCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id nhóm cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id nhóm đối tác không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Khách sạn giao diện đang XEM — chỉ để đối chiếu (A-88): khác khách sạn của vai trò ⇒ 403. KHÔNG bao giờ ghi vào bản ghi.</summary>
    public int? HotelId { get; set; }

    /// <summary>Mã nhóm — bắt buộc, ≤ 50; sửa được (R-03-01-9).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên nhóm — bắt buộc, ≤ 200.</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Nhóm OTA — bắt buộc gửi (có / không); sửa mọi lúc (R-03-01-16).</summary>
    [Required(ErrorMessage = "Nhóm OTA không được để trống")]
    public bool? IsOta { get; set; }

    /// <summary>Trạng thái — bắt buộc gửi; tắt KHÔNG bị chặn (R-03-01-12).</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Mốc <c>UpdatedDate</c> của nhóm lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c> — <see cref="CatalogEditStamp"/>; giao diện gửi lại NGUYÊN chuỗi nhận từ GetById; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối) — lệch mốc hiện tại ⇒ ERR-STATE, không ghi
    /// (A-140 C2: danh mục có bật / tắt hàng loạt — chống ghi đè thay đổi của người khác, kể cả lượt bật / tắt hàng loạt chen giữa).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
