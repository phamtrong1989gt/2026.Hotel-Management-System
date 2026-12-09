using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm phân trang lưới buồng phòng (GET SearchPaged / SelectAll; F-05-03 + decisions #1). Ô lọc ở tiêu đề cột: Mã (chứa), Khu vực / Tầng / Loại phòng (chọn một), Buồng phòng (chọn nhiều — cột của hàng chip).
/// Tập hiển thị (Sử dụng ∧ khu vực loại Hotel — R-05-03-6) do DỊCH VỤ áp, không do client chọn. Mọi trường <c>[SearchIgnore]</c>: dịch vụ dựng điều kiện bằng tay MỘT lần cho SearchPaged / Count / SelectAll.
/// </summary>
public class HousekeepingSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã phòng. Rỗng = không lọc.</summary>
    [SearchIgnore]
    public string Code { get; set; } = string.Empty;

    /// <summary>Lọc theo khu vực; null = không lọc.</summary>
    [SearchIgnore]
    public int? ZoneId { get; set; }

    /// <summary>Lọc theo tầng; null = không lọc.</summary>
    [SearchIgnore]
    public int? FloorId { get; set; }

    /// <summary>Lọc theo loại phòng; null = không lọc.</summary>
    [SearchIgnore]
    public int? RoomTypeId { get; set; }

    /// <summary>Lọc theo trạng thái buồng phòng — CHỌN NHIỀU (hàng chip; FE gửi «0,2»). Rỗng = không lọc. Count bỏ trường này.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EHousekeepingStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    [SearchIgnore]
    public List<EHousekeepingStatus> HousekeepingStatus { get; set; } = [];
}
