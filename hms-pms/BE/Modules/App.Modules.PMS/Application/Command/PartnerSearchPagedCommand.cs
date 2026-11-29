using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang đối tác (GET SearchPaged; cũng là bộ lọc của Export chế độ bộ lọc): ô «Mã / MST» khớp <c>Code</c> HOẶC <c>TaxCode</c>, Tên, Mã số thuế, Điện thoại, Email, Địa chỉ (chứa chuỗi), Trạng thái (R-03-02-31); KHÔNG lọc theo nhóm nguồn khách.
/// Thêm <see cref="HotelId"/> = ô lọc Khách sạn ĐỌC CHÉO CHỈ-ĐỌC (R-03-02-2). Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá bằng <c>ListStandard</c>; thứ tự mặc định <c>Id</c> giảm dần.
/// </summary>
public class PartnerSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Khách sạn cần XEM (chọn MỘT). Trống / = khách sạn của vai trò ⇒ đọc thường; khác ⇒ đọc chéo CHỈ-ĐỌC (khách sạn phải đang Sử dụng — VW-07). <c>[SearchIgnore]</c>: không là điều kiện cột.</summary>
    [SearchIgnore]
    public int? HotelId { get; set; }

    /// <summary>Ô «Mã / MST»: chứa chuỗi trong <c>Code</c> hoặc <c>TaxCode</c>.</summary>
    [SearchOrField("TaxCode")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Lọc theo Tên (chứa chuỗi).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc theo Mã số thuế (chứa chuỗi).</summary>
    public string TaxCode { get; set; } = string.Empty;

    /// <summary>Lọc theo Điện thoại (chứa chuỗi).</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Lọc theo Email (chứa chuỗi).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Lọc theo Địa chỉ (chứa chuỗi).</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Lọc theo Trạng thái: <c>true</c> = Sử dụng, <c>false</c> = Không sử dụng, <c>null</c> = tất cả (cũng là cột chip).</summary>
    public bool? Status { get; set; }
}
