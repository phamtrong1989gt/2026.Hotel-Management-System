using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang quy tắc thông báo (GET SearchPaged): lọc Loại thông báo và Kênh (chọn nhiều), Mẫu (chữ — Mã hoặc Tên mẫu), Trạng thái (R-14-02-29).
/// KHÔNG có tham số <c>HotelId</c> — chỉ quy tắc của khách sạn đang mở (R-14-02-1). Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá.
/// </summary>
public class NotificationRuleSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Lọc Loại thông báo — chọn nhiều, giao diện gửi <c>"1,3"</c>; rỗng = không lọc. Cột lưu CHUỖI mã nên dịch vụ tự dựng điều kiện.</summary>
    [SearchIgnore]
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<ENotificationTriggerCode>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<ENotificationTriggerCode> TriggerCode { get; set; } = [];

    /// <summary>Lọc Kênh — chọn nhiều; rỗng = không lọc (dòng đăng ký không có kênh nên không lọt bộ lọc này).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<ENotificationChannel>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<ENotificationChannel> Channel { get; set; } = [];

    /// <summary>Ô lọc chữ của cột «Mẫu»: chứa trong Mã hoặc Tên mẫu.</summary>
    [SearchIgnore]
    public string TemplateText { get; set; } = string.Empty;

    /// <summary>Lọc Hoạt động (true) / Ngừng hoạt động (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua.</summary>
    public bool? IsActive { get; set; }
}
