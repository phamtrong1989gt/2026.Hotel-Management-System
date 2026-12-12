using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm phân trang lưới buồng phòng (GET SearchPaged / Count / SelectAll; F-05-03 + decisions #1, #25). Ô lọc ở tiêu đề cột: Mã (chứa), Khu vực / Tầng / Loại phòng (chọn một),
/// Buồng phòng (chọn nhiều — cột của hàng chip), Ghi chú (chứa), Cập nhật lần cuối (khoảng ngày). Điều kiện dựng bằng bộ tìm CHUẨN của lõi (<c>SearchBuilder.BuildPredicate</c>) ⇒ có «Tra cứu nâng cao»
/// (<c>Filter</c> / <c>FilterMeta</c>): trường công bố = các thuộc tính dưới đây, theo THỨ TỰ khai. KHÔNG khai <c>HotelId</c>: phạm vi khách sạn do repository áp, tập hiển thị
/// (Sử dụng ∧ khu vực loại Hotel — R-05-03-6) do DỊCH VỤ áp, bộ lọc của client chỉ VÀ thêm vào.
/// </summary>
public class HousekeepingSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã phòng. Rỗng = không lọc.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Lọc theo khu vực; null = không lọc.</summary>
    public int? ZoneId { get; set; }

    /// <summary>Lọc theo tầng; null = không lọc.</summary>
    public int? FloorId { get; set; }

    /// <summary>Lọc theo loại phòng; null = không lọc.</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Lọc theo trạng thái buồng phòng — CHỌN NHIỀU (hàng chip; FE gửi «0,2»). Rỗng = không lọc. Count bỏ trường này.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EHousekeepingStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EHousekeepingStatus>? HousekeepingStatus { get; set; }

    /// <summary>Tìm chứa chuỗi trong Ghi chú buồng phòng. Rỗng = không lọc.</summary>
    public string? HousekeepingNote { get; set; }

    /// <summary>Cập nhật lần cuối từ ngày (gồm ngày); phòng chưa từng cập nhật không khớp.</summary>
    public DateOnly? HousekeepingUpdatedAtFrom { get; set; }

    /// <summary>Cập nhật lần cuối đến ngày (gồm ngày).</summary>
    public DateOnly? HousekeepingUpdatedAtTo { get; set; }
}
