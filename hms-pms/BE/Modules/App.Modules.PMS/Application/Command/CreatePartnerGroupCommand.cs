using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm nhóm đối tác (POST Create) — cũng là lệnh ghi MỖI DÒNG của Nhập Excel (<c>PartnerGroupImportService</c>, api.yaml <c>Import</c>). Tập trường = cột nghiệp vụ của <c>PartnerGroup</c> + <see cref="HotelId"/> (chỉ để đối chiếu), bỏ khoá chính và 4 cột kiểm toán (máy chủ điền — R-03-01-18).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (R-03-01-3/4) nên mọi kiểm tra sau đó (bắt buộc, độ dài, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API. <see cref="IsOta"/> mặc định false, <see cref="Status"/> mặc định true khi THÊM (R-03-01-10/16).</para>
/// </summary>
public class CreatePartnerGroupCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>
    /// Khách sạn giao diện đang XEM — chỉ là LỰA CHỌN để đối chiếu (A-88): khác khách sạn của vai trò ⇒ 403 (HOTEL_MISMATCH, R-03-01-1). Trống = khách sạn của vai trò. KHÔNG BAO GIỜ được ghi vào bản ghi (<c>HotelId</c> do máy chủ gán từ vai trò — A-83).
    /// </summary>
    public int? HotelId { get; set; }

    /// <summary>Mã nhóm — bắt buộc, ≤ 50; bỏ khoảng trắng đầu / cuối khi gán (R-03-01-3).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên nhóm — bắt buộc, ≤ 200; bỏ khoảng trắng đầu / cuối khi gán (R-03-01-4).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Nhóm OTA — mặc định false (R-03-01-16).</summary>
    public bool IsOta { get; set; }

    /// <summary>Trạng thái — mặc định true (Sử dụng) khi thêm (R-03-01-10).</summary>
    public bool Status { get; set; } = true;
}
