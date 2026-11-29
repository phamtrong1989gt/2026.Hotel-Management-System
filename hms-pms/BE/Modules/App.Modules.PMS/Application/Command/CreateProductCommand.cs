using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh THÊM sản phẩm (F-02-11, R-02-11-2…12, 15) — cũng là đường ghi MỖI DÒNG của Nhập Excel (R-02-11-26). KHÔNG mang <c>HotelId</c> (máy chủ gán từ vai trò — A-83).
/// Ô đơn vị / giá / cờ kho là kiểu «chưa chọn» (<c>?</c> + <c>[Required]</c>): bỏ trống ⇒ từ chối, KHÔNG mặc định lặng lẽ (R-02-11-9). Mã / Tên được cắt khoảng trắng đầu-cuối trước khi kiểm (R-02-11-2).
/// </summary>
public class CreateProductCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã sản phẩm — bắt buộc, ≤ 50, duy nhất trong khách sạn (R-02-11-2 / 3).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên sản phẩm — bắt buộc, ≤ 200, duy nhất trong khách sạn (R-02-11-2 / 3).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Đơn vị tính đang Sử dụng (R-02-11-5).</summary>
    [Required(ErrorMessage = "Đơn vị tính không được để trống")]
    public int? UnitId { get; set; }

    /// <summary>Giá bán, số nguyên đồng 0 … 9,999,999,999,999 (R-02-11-7).</summary>
    [Required(ErrorMessage = "Giá bán không được để trống")]
    public decimal? Price { get; set; }

    /// <summary>Giá nhập tham khảo, số nguyên đồng (R-02-11-7).</summary>
    [Required(ErrorMessage = "Giá nhập không được để trống")]
    public decimal? ImportPrice { get; set; }

    /// <summary>Tồn tối thiểu (tuỳ chọn), ≥ 0, tối đa 2 chữ số thập phân (R-02-11-8).</summary>
    public decimal? MinimumInventory { get; set; }

    /// <summary>Tồn tối đa (tuỳ chọn), không nhỏ hơn tồn tối thiểu (R-02-11-8).</summary>
    public decimal? MaximumInventory { get; set; }

    /// <summary>Theo dõi tồn kho — BẮT BUỘC chọn, không có giá trị điền sẵn (R-02-11-9).</summary>
    [Required(ErrorMessage = "Chọn Có hoặc Không cho ô Theo dõi tồn kho")]
    public bool? UseWarehouse { get; set; }

    /// <summary>Dịch vụ liên kết (≥ 1; <c>BillType</c> 1, đang Sử dụng, cùng khách sạn — R-02-11-12). Kiểm ở dịch vụ để giữ thông điệp riêng.</summary>
    public List<int> ServiceIds { get; set; } = [];

    /// <summary>Sử dụng / Ngừng sử dụng; Thêm mặc định bật (R-02-11-15).</summary>
    public bool Status { get; set; } = true;
}
