using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm kho (POST Create). Tập trường = cột nghiệp vụ của <c>Warehouse</c>, bỏ khoá chính, <c>HotelId</c> (máy chủ gán từ vai trò đang dùng — R-02-16-1, A-83; KHÔNG có trong lệnh) và 4 cột kiểm toán (máy chủ điền — R-02-16-17).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (R-02-16-2) nên mọi kiểm tra sau đó (bắt buộc, độ dài, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API. Mã KHÔNG có luật tập ký tự.
/// Mã <c>KHO_CHINH</c> dành riêng cho Kho chính (R-02-16-5) — dịch vụ từ chối với kho thường (kiểm ngoài lệnh vì cần biết khách sạn).</para>
/// </summary>
public class CreateWarehouseCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã kho — bắt buộc, ≤ 50 (sau khi cắt khoảng trắng đầu / cuối); duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, kể cả kho Ngừng sử dụng (R-02-16-2/3/4, BR-M02-005/170); <c>KHO_CHINH</c> dành riêng (R-02-16-5).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên kho — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng; duy nhất THEO KHÁCH SẠN như <see cref="Code"/> (R-02-16-2/3/4, BR-M02-006/170).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật (R-02-16-10); mặc định này CHỈ đúng ở lệnh THÊM.</summary>
    public bool IsActive { get; set; } = true;
}
