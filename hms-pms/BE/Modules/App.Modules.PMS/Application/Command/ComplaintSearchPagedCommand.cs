using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm danh sách khiếu nại (GET SearchPaged / Count; F-13-04 R-13-04-3…15). Mọi bộ lọc kết hợp bằng VÀ; KHÔNG có <c>HotelId</c> (máy chủ lọc theo khách sạn của vai trò — A-83).
/// </summary>
public class ComplaintSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Trạng thái (chip chọn NHIỀU; rỗng = Tất cả; «Chưa xử lý xong» = Open + InProgress — R-13-04-4). Count bỏ qua ô này. FE gửi «0,2» hoặc lặp khoá (<c>Status=0&amp;Status=2</c>) — bộ ghép của lõi nhận cả hai (R87).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EComplaintStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    [SearchIgnore]
    public List<EComplaintStatus> Status { get; set; } = [];

    /// <summary>Mức độ (trống = Tất cả).</summary>
    public EComplaintSeverity? Severity { get; set; }

    /// <summary>Loại khiếu nại (trống = Tất cả; kể cả loại đã Ngừng — R-13-04-5).</summary>
    public int? ComplaintCategoryId { get; set; }

    /// <summary>Người phụ trách: trống = Tất cả · 0 = Chưa phân công · mã người dùng (R-13-04-6).</summary>
    public int? AssignedUserId { get; set; }

    /// <summary>Từ ngày ghi nhận (ngày UTC+7 của <c>CreatedDate</c>, gồm đầu mút — R-13-04-7).</summary>
    public DateOnly? CreatedDateFrom { get; set; }

    /// <summary>Đến ngày ghi nhận (gồm đầu mút; nhỏ hơn Từ ngày ⇒ từ chối).</summary>
    public DateOnly? CreatedDateTo { get; set; }

    /// <summary>Có đền bù: trống = Tất cả · 0 Không · 1 Có · 2 Đã huỷ (R-13-04-8 / 9).</summary>
    [SearchIgnore]
    public EComplaintCompensationFilter? Compensation { get; set; }

    /// <summary>Chuỗi tìm nhanh ≤ 100 ký tự (R-13-04-10 / 11).</summary>
    [SearchIgnore]
    public string? Keyword { get; set; }
}
