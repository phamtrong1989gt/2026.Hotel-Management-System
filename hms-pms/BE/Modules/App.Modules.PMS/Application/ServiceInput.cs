using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Giá trị NGƯỜI DÙNG GỬI của một lần Thêm / Sửa dịch vụ, gom về MỘT dạng để Thêm và Sửa dùng chung bộ chuẩn hoá theo Nature của loại cha (R-02-10-7) — dịch vụ không tin giá trị nào ở đây cho tới khi qua <c>ApplyNatureRules</c>.
/// Sửa điền <see cref="Price"/> / <see cref="TaxRate"/> / <see cref="ServiceCharge"/> / <see cref="IsNET"/> bằng giá trị ĐANG LƯU (lệnh sửa không mang chúng — R-02-10-15).
/// </summary>
internal sealed class ServiceInput
{
    /// <summary>Đơn vị tính gửi lên.</summary>
    public int? UnitId { get; init; }

    /// <summary>Giá niêm yết gửi lên (null = thiếu).</summary>
    public decimal? Price { get; init; }

    /// <summary>Thuế suất gửi lên (null = thiếu).</summary>
    public decimal? TaxRate { get; init; }

    /// <summary>Phí dịch vụ gửi lên (null = thiếu).</summary>
    public decimal? ServiceCharge { get; init; }

    /// <summary>Giá đã gồm thuế phí gửi lên (null = thiếu).</summary>
    public bool? IsNET { get; init; }

    /// <summary>Cách ghi bill gửi lên.</summary>
    public EBillType BillType { get; init; }

    /// <summary>Cho sửa giá gửi lên.</summary>
    public bool IsAllowEditPrice { get; init; }

    /// <summary>Giao dịch Discount gửi lên.</summary>
    public bool IsDiscountTrans { get; init; }

    /// <summary>Vào tiền mặt gửi lên (null = không gửi).</summary>
    public bool? IsCash { get; init; }

    /// <summary>Bắt buộc mã tham chiếu gửi lên (null = không gửi).</summary>
    public bool? RequirePaymentRef { get; init; }

    /// <summary>Kho xuất gửi lên.</summary>
    public int? WarehouseId { get; init; }

    /// <summary>Hiệu lực từ ngày gửi lên.</summary>
    public DateOnly? ValidFrom { get; init; }

    /// <summary>Hiệu lực đến ngày gửi lên.</summary>
    public DateOnly? ValidTo { get; init; }
}
