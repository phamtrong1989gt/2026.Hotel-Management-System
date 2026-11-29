using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang mẫu thông báo (GET SearchPaged) — ô tìm ở TIÊU ĐỀ CỘT Mã, Tên, Tiêu đề; Loại thông báo, Kênh chọn nhiều; Trạng thái (R-14-01-32). Tên thuộc tính = tên cột entity để <c>SearchBuilder</c> tự dựng điều kiện.
/// KHÔNG có tham số <c>HotelId</c> — chỉ mẫu của khách sạn đang mở (R-14-01-1). Cỡ trang mặc định 50, tối đa 100 do dịch vụ chuẩn hoá.
/// </summary>
public class NotificationTemplateSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Tìm chứa chuỗi trong Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tìm chứa chuỗi trong Tiêu đề.</summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>Lọc Loại thông báo — chọn nhiều, giao diện gửi <c>"1,3"</c>; rỗng = không lọc.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<ENotificationTriggerCode>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<ENotificationTriggerCode> TriggerCode { get; set; } = [];

    /// <summary>Lọc Kênh — chọn nhiều; rỗng = không lọc.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<ENotificationChannel>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<ENotificationChannel> Channel { get; set; } = [];

    /// <summary>Lọc Hoạt động (true) / Ngừng hoạt động (false); null = Tất cả. Cũng là cột của hàng chip nên <c>Count</c> bỏ qua.</summary>
    public bool? IsActive { get; set; }
}
