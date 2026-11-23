using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm khu vực (POST Create) — cũng là lệnh ghi MỖI DÒNG của Nhập Excel (<c>ZoneImportService</c>, api.yaml <c>Import</c>). Tập trường = cột nghiệp vụ của <c>Zone</c>, bỏ khoá chính, <c>HotelId</c> (máy chủ gán từ vai trò đang dùng — R-02-02-1, A-83; KHÔNG có trong lệnh)
/// và 4 cột kiểm toán (máy chủ điền — R-02-02-16).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M02-151) nên mọi kiểm tra sau đó (bắt buộc, độ dài, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API. Mã KHÔNG có luật tập ký tự (khác BookingStatus).
/// Miền của <see cref="Type"/> (0..3) do dịch vụ kiểm bằng <c>Enum.IsDefined</c> (giá trị số ngoài miền vẫn giải mã được từ JSON — R-02-02-7).</para>
/// </summary>
public class CreateZoneCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã khu vực — bắt buộc, ≤ 50 (sau khi cắt khoảng trắng đầu / cuối); duy nhất THEO KHÁCH SẠN (R-02-02-2/4/6, BR-M02-005/151).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên khu vực — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng; duy nhất THEO KHÁCH SẠN (R-02-02-3/4/6, BR-M02-006/151).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Loại khu vực — mặc định Khác (<see cref="EZoneType.Other"/>, KHÔNG để mặc định của enum = Hotel); miền 0..3 do dịch vụ kiểm (R-02-02-7, BR-M02-023).</summary>
    public EZoneType Type { get; set; } = EZoneType.Other;

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật (R-02-02-15).</summary>
    public bool Status { get; set; } = true;
}
