using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SỬA dịch vụ (R-02-10-2…8, 19…32, 35, 36). KHÔNG mang <c>HotelId</c> (bất biến — R-02-10-1), KHÔNG mang <c>ServiceTypeId</c> (bất biến — R-02-10-5) và KHÔNG mang <c>Price</c> / <c>TaxRate</c> / <c>ServiceCharge</c> / <c>IsNET</c>
/// (chỉ đổi qua hành động <c>ChangePricing</c> — R-02-10-15). <c>IsCash</c> / <c>RequirePaymentRef</c> là <c>bool?</c>: không gửi ⇒ giữ giá trị đang lưu (R-02-10-24/28). <c>Status</c> · <c>BillType</c> · <c>IsAllowEditPrice</c> · <c>IsDiscountTrans</c> là nullable + <c>[Required]</c> (không mặc định — bỏ trường sẽ lặng lẽ BẬT LẠI dịch vụ đang Ngừng sử dụng, TẮT cờ hoặc đổi BillItems → Default).
/// </summary>
public class EditServiceCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id dịch vụ cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id dịch vụ không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã dịch vụ — bắt buộc, ≤ 50 ký tự; bỏ khoảng trắng đầu / cuối ngay khi gán.</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên dịch vụ — bắt buộc, ≤ 200 ký tự; bỏ khoảng trắng đầu / cuối ngay khi gán.</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Đơn vị tính — bắt buộc ở Revenue, bỏ qua ở Payment (R-02-10-8).</summary>
    public int? UnitId { get; set; }

    /// <summary>Cách ghi bill (R-02-10-19/20); bỏ qua ở Payment. <c>EBillType?</c> + <c>[Required]</c> (KHÔNG mặc định): client bỏ trường mà là kiểu không-null sẽ lặng lẽ đổi BillItems → Default.</summary>
    [Required(ErrorMessage = "Cách ghi bill không được để trống")]
    public EBillType? BillType { get; set; }

    /// <summary>Cho sửa giá tay khi ghi giao dịch (R-02-10-21; đổi ⇒ nhật ký). <c>bool?</c> + <c>[Required]</c>: bỏ trường KHÔNG được lặng lẽ TẮT cờ.</summary>
    [Required(ErrorMessage = "Cho sửa giá không được để trống")]
    public bool? IsAllowEditPrice { get; set; }

    /// <summary>Dịch vụ giảm giá toàn đơn (R-02-10-22/23; đổi ⇒ nhật ký). <c>bool?</c> + <c>[Required]</c>: bỏ trường KHÔNG được lặng lẽ TẮT cờ.</summary>
    [Required(ErrorMessage = "Giao dịch Discount không được để trống")]
    public bool? IsDiscountTrans { get; set; }

    /// <summary>Vào tiền mặt của ca — không gửi ⇒ giữ giá trị đang lưu; thuộc tính KHOÁ khi đã có tham chiếu (R-02-10-26).</summary>
    public bool? IsCash { get; set; }

    /// <summary>Bắt buộc mã tham chiếu thanh toán — không gửi ⇒ giữ giá trị đang lưu (R-02-10-28).</summary>
    public bool? RequirePaymentRef { get; set; }

    /// <summary>Kho xuất khi bán — chỉ khi <c>BillType</c> = BillItems (R-02-10-30/31).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Có hiệu lực từ ngày — chỉ khi <c>IsDiscountTrans</c>.</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Có hiệu lực đến ngày — chỉ khi <c>IsDiscountTrans</c>, không nhỏ hơn <see cref="ValidFrom"/>.</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — BẮT BUỘC (không mặc định).</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Mốc của dịch vụ lúc người dùng mở hộp (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi (A-140 C2 / A-141; dev chốt theo đề xuất reviewer 2026-12-03, A-142).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (lessons #13, không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
