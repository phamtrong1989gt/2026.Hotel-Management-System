using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang nhóm đối tác (GET SearchPaged; cũng là bộ lọc của Export chế độ bộ lọc). Cột lọc: Mã / Tên (chứa, không phân biệt hoa thường — R-03-01-20), Nhóm OTA (có / không), Trạng thái; thêm <see cref="HotelId"/> = ô lọc Khách sạn ĐỌC CHÉO CHỈ-ĐỌC (R-03-01-2).
/// Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá bằng <c>ListStandard</c> theo <c>model.yaml root.listStandard.pageSize</c> (R-03-01-20) — khung mặc định 20 / 1000. Thứ tự mặc định <c>Id</c> giảm dần (fallback của lõi).
/// </summary>
public class PartnerGroupSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>
    /// Khách sạn cần XEM (ô lọc Khách sạn, chọn MỘT). Trống / = khách sạn của vai trò ⇒ đọc thường có phạm vi; khác ⇒ đọc chéo tường minh CHỈ-ĐỌC (khách sạn phải đang Sử dụng — VW-07).
    /// <c>[SearchIgnore]</c>: KHÔNG là điều kiện cột — dịch vụ xử lý riêng (<c>SearchBuilder</c> sẽ không so với <c>PartnerGroup.HotelId</c>).
    /// </summary>
    [SearchIgnore]
    public int? HotelId { get; set; }

    /// <summary>Lọc theo Mã (chứa chuỗi, không phân biệt hoa thường).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Lọc theo Tên (chứa chuỗi, không phân biệt hoa thường).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Lọc theo Nhóm OTA: <c>true</c> = chỉ nhóm OTA, <c>false</c> = chỉ nhóm thường, <c>null</c> = tất cả.</summary>
    public bool? IsOta { get; set; }

    /// <summary>Lọc theo Trạng thái: <c>true</c> = Sử dụng, <c>false</c> = Ngừng sử dụng, <c>null</c> = tất cả (cũng là cột chip).</summary>
    public bool? Status { get; set; }
}
