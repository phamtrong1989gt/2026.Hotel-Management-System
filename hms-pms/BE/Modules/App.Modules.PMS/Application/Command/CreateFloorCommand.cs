using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm tầng (POST Create). Tập trường = cột nghiệp vụ của <c>Floor</c>, bỏ khoá chính, <c>HotelId</c> (máy chủ gán từ vai trò đang dùng — R-02-03-1, A-83; KHÔNG có trong lệnh) và 4 cột kiểm toán (máy chủ điền — R-02-03-16).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M02-151) nên mọi kiểm tra sau đó (bắt buộc, độ dài, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API. Mã KHÔNG có luật tập ký tự (R-02-03-3).</para>
/// <para>[Rule] <see cref="ZoneId"/> và <see cref="Order"/> khai kiểu CHO PHÉP «chưa nhập» (<c>int?</c> + <c>[Required]</c>), KHÔNG <c>required</c> và KHÔNG mặc định: host dùng Newtonsoft nên client bỏ trường mà kiểu không-null lặng lẽ cho 0 (R-02-03-2/8, PRD §10; decisions #17) —
/// với <c>int?</c> thì bỏ trường bị TỪ CHỐI đúng trường (không âm thầm khu vực 0 / Thứ tự 0). Thứ tự điền sẵn qua <c>GetNextOrder</c> (R-02-03-9). Khu vực CHỈ có ở lệnh THÊM: bất biến sau khi tạo (R-02-03-2).</para>
/// </summary>
public class CreateFloorCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Khu vực của tầng — BẮT BUỘC, khu vực CÙNG khách sạn và đang Sử dụng (R-02-03-2, R-02-03-11; kiểm ở dịch vụ bằng <c>RequireSameHotelAsync</c>); <c>null</c> = chưa chọn ⇒ bị từ chối dưới ô Khu vực.</summary>
    [Required(ErrorMessage = "Khu vực không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Khu vực không hợp lệ")]
    public int? ZoneId { get; set; }

    /// <summary>Mã tầng — bắt buộc, ≤ 50 (sau khi cắt khoảng trắng đầu / cuối); duy nhất THEO KHÁCH SẠN (R-02-03-3/4/7, BR-M02-005/151).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên tầng — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng; duy nhất THEO (khách sạn, khu vực) (R-02-03-5/6/7, BR-M02-006/095/151).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Thứ tự — BẮT BUỘC, số nguyên 0..9999, KHÔNG bắt buộc duy nhất, KHÔNG tự tăng khi lưu (R-02-03-8/9, BR-M02-028/151); <c>null</c> = chưa nhập ⇒ bị từ chối.</summary>
    [Required(ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    public int? Order { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật khi THÊM (R-02-03-15).</summary>
    public bool Status { get; set; } = true;
}
