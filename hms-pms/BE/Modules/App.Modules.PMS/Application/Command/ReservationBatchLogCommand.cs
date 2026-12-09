using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn tab «Nhật ký thao tác hàng loạt» của MỘT đơn (M06-F11-VIEW_LOG, R-06-11-39): lọc trạng thái lô, mới nhất trước, phân trang ở máy chủ.</summary>
public class ReservationBatchLogCommand : BaseSearchPagedCommand
{
    /// <summary>Đơn đặt phòng.</summary>
    public int ReservationId { get; set; }

    /// <summary>Trạng thái lô (nhiều; rỗng = Tất cả). FE gửi «2,3» hoặc lặp khoá — binder dấu phẩy của lõi (A-131).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EBatchStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EBatchStatus> Status { get; set; } = [];
}
