using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm loại phòng (POST Create) — cũng là lệnh ghi MỖI DÒNG của Nhập Excel (<c>RoomTypeImportService</c>, api.yaml <c>Import</c>). Tập trường = cột nghiệp vụ của <c>RoomType</c>, bỏ khoá chính, <c>HotelId</c> (máy chủ gán từ vai trò đang dùng — R-02-04-1, A-83; KHÔNG có trong lệnh)
/// và 4 cột kiểm toán (máy chủ điền — R-02-04-15).
/// <para>[Rule] Mã và Tên được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (BR-M02-151) nên mọi kiểm tra sau đó (bắt buộc, độ dài, trùng) chạy trên giá trị đã cắt — kể cả khi gọi thẳng API. Mã KHÔNG có luật tập ký tự (R-02-04-2).</para>
/// <para>[Rule] <see cref="GuestNumber"/> và <see cref="Order"/> khai kiểu CHO PHÉP «chưa nhập» (<c>int?</c> + <c>[Required]</c> + <c>[Range]</c>), KHÔNG <c>required</c> và KHÔNG mặc định: host dùng Newtonsoft nên client bỏ trường mà kiểu không-null lặng lẽ cho 0 (R-02-04-7/8, PRD §10) —
/// với <c>int?</c> thì bỏ trường bị TỪ CHỐI đúng trường, giá trị ngoài miền cũng bị từ chối ở máy chủ. Mặc định 2 của Sức chứa chỉ là giá trị điền sẵn của giao diện / nhập Excel; Thứ tự điền sẵn qua <c>GetNextOrder</c> (R-02-04-9).</para>
/// </summary>
public class CreateRoomTypeCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã loại phòng — bắt buộc, ≤ 50 (sau khi cắt khoảng trắng đầu / cuối); duy nhất THEO KHÁCH SẠN (R-02-04-2/4/6, BR-M02-005/151).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên loại phòng — bắt buộc, ≤ 200 tính SAU khi cắt khoảng trắng; duy nhất THEO KHÁCH SẠN (R-02-04-3/4/6, BR-M02-006/151).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Sức chứa — BẮT BUỘC, số nguyên 1..20, KHÔNG mặc định ngầm ở máy chủ (R-02-04-7, BR-M02-030/151); <c>null</c> = chưa nhập ⇒ bị từ chối.</summary>
    [Required(ErrorMessage = "Sức chứa phải là số nguyên từ 1 đến 20")]
    [Range(1, 20, ErrorMessage = "Sức chứa phải là số nguyên từ 1 đến 20")]
    public int? GuestNumber { get; set; }

    /// <summary>Thứ tự — BẮT BUỘC, số nguyên 0..9999, KHÔNG bắt buộc duy nhất, KHÔNG tự tăng khi lưu (R-02-04-8/9, BR-M02-031/151); <c>null</c> = chưa nhập ⇒ bị từ chối.</summary>
    [Required(ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    public int? Order { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng — mặc định bật khi THÊM (R-02-04-14).</summary>
    public bool Status { get; set; } = true;

    /// <summary>«Không lưu trú» (R-02-04-22) — mặc định Tắt; thêm mới đặt tự do.</summary>
    public bool IsNonLodging { get; set; }
}
