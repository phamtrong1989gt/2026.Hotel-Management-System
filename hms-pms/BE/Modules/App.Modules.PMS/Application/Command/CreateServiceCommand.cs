using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh THÊM dịch vụ (R-02-10-2…13, 22–32; cũng là đường ghi MỖI DÒNG của Nhập Excel). KHÔNG mang <c>HotelId</c> — máy chủ gán từ vai trò (A-83).
/// Ô theo Nature của loại cha (R-02-10-7): với Payment, máy chủ BỎ QUA <c>UnitId</c> / <c>Price</c> / <c>TaxRate</c> / <c>ServiceCharge</c> / <c>IsNET</c> / <c>BillType</c> / cờ giá / kho / ngày bất kể giá trị gửi lên và lưu giá trị cố định.
/// Các ô số / cờ là nullable ở lệnh: thiếu ở dịch vụ Revenue ⇒ báo REQUIRED dưới đúng ô (không mặc định lặng lẽ). <c>IsCash</c> KHÔNG có mặc định (D92, R-02-10-24).
/// </summary>
public class CreateServiceCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Loại dịch vụ (cùng khách sạn, đang Sử dụng) — bắt buộc, KHÔNG đổi khi sửa (R-02-10-5).</summary>
    [Required(ErrorMessage = "Loại dịch vụ không được để trống")]
    public int? ServiceTypeId { get; set; }

    /// <summary>Mã dịch vụ — bắt buộc, ≤ 50 ký tự; bỏ khoảng trắng đầu / cuối ngay khi gán (R-02-10-2).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên dịch vụ — bắt buộc, ≤ 200 ký tự; bỏ khoảng trắng đầu / cuối ngay khi gán (R-02-10-2).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Đơn vị tính (<c>Unit</c> đang Sử dụng) — bắt buộc ở Revenue, bỏ qua ở Payment (R-02-10-8).</summary>
    public int? UnitId { get; set; }

    /// <summary>Giá niêm yết, số nguyên đồng 0…9,999,999,999,999 (R-02-10-9) — bắt buộc ở Revenue.</summary>
    public decimal? Price { get; set; }

    /// <summary>Thuế suất (%), tự do 0…100, ≤ 2 chữ số thập phân (R-02-10-10, A-87) — bắt buộc ở Revenue.</summary>
    public decimal? TaxRate { get; set; }

    /// <summary>Phí dịch vụ (%), 0…100, ≤ 2 chữ số thập phân (R-02-10-11) — bắt buộc ở Revenue.</summary>
    public decimal? ServiceCharge { get; set; }

    /// <summary>true = giá nhập đã gồm thuế và phí (R-02-10-14) — bắt buộc ở Revenue.</summary>
    public bool? IsNET { get; set; }

    /// <summary>Cách ghi bill: mặc định / theo từng sản phẩm (R-02-10-19); mặc định Default.</summary>
    public EBillType BillType { get; set; } = EBillType.Default;

    /// <summary>Cho sửa giá tay khi ghi giao dịch (R-02-10-21); mặc định false.</summary>
    public bool IsAllowEditPrice { get; set; }

    /// <summary>Dịch vụ giảm giá toàn đơn (R-02-10-22); mặc định false.</summary>
    public bool IsDiscountTrans { get; set; }

    /// <summary>Vào tiền mặt của ca — KHÔNG mặc định, bắt buộc ở Payment loại Payment / Deposit / Refund (R-02-10-24).</summary>
    public bool? IsCash { get; set; }

    /// <summary>Bắt buộc mã tham chiếu thanh toán — chỉ có nghĩa khi Payment không tiền mặt; không gửi ⇒ true (R-02-10-28).</summary>
    public bool? RequirePaymentRef { get; set; }

    /// <summary>Kho xuất khi bán — chỉ khi <c>BillType</c> = BillItems; trống = Kho chính (R-02-10-30).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Có hiệu lực từ ngày — chỉ khi <c>IsDiscountTrans</c> (R-02-10-32).</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Có hiệu lực đến ngày — chỉ khi <c>IsDiscountTrans</c>, không nhỏ hơn <see cref="ValidFrom"/> (R-02-10-32).</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false); mặc định bật khi thêm (R-02-10-35).</summary>
    public bool Status { get; set; } = true;
}
