using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SỬA sản phẩm (F-02-11, R-02-11-2…8, 12…15, 21). KHÔNG mang <c>Price</c> / <c>ImportPrice</c> / <c>UseWarehouse</c> — chỉ đổi bằng <see cref="EditProductPricingCommand"/> (R-02-11-16); không mang <c>HotelId</c> (bất biến).
/// <c>Status</c> là <c>bool?</c> + <c>[Required]</c>: client bỏ trường ⇒ từ chối, không lặng lẽ tắt sản phẩm (bài học #13). Hai ngưỡng tồn gửi <c>null</c> = xoá ngưỡng.
/// </summary>
public class EditProductCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Id sản phẩm.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id sản phẩm không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Mã sản phẩm (R-02-11-2 / 4).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Tên sản phẩm (R-02-11-2 / 4).</summary>
    [Required(ErrorMessage = "Tên không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên tối đa 200 ký tự")]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Đơn vị tính — khoá khi sản phẩm còn tham chiếu (R-02-11-6).</summary>
    [Required(ErrorMessage = "Đơn vị tính không được để trống")]
    public int? UnitId { get; set; }

    /// <summary>Tồn tối thiểu (tuỳ chọn) — R-02-11-8.</summary>
    public decimal? MinimumInventory { get; set; }

    /// <summary>Tồn tối đa (tuỳ chọn) — R-02-11-8.</summary>
    public decimal? MaximumInventory { get; set; }

    /// <summary>Toàn bộ dịch vụ liên kết sau khi sửa (thay thế danh sách cũ; ≥ 1 — R-02-11-12 / 14).</summary>
    public List<int> ServiceIds { get; set; } = [];

    /// <summary>Sử dụng / Ngừng sử dụng — BẮT BUỘC gửi (R-02-11-15 / 20).</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>
    /// Mốc của sản phẩm lúc người dùng mở hộp (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi (A-140 C2 / A-141; dev chốt theo đề xuất reviewer 2026-12-03, A-142).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (lessons #13, không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
