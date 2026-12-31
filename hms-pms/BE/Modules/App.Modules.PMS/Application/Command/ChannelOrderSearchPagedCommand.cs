using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm Đơn kênh phân trang (GET SearchPaged; R-16-07-20). Không chọn trạng thái ⇒ ẩn đơn «Đã có bản mới hơn».</summary>
public class ChannelOrderSearchPagedCommand : BaseSearchPagedCommand
{
    [SearchIgnore]
    public string? Code { get; set; }

    [SearchIgnore]
    public string? GuestName { get; set; }

    [SearchIgnore]
    public string? Source { get; set; }

    [SearchIgnore]
    public string? ReservationCode { get; set; }

    [SearchIgnore]
    public DateTime? ArrivalFrom { get; set; }

    [SearchIgnore]
    public DateTime? ArrivalTo { get; set; }

    [SearchIgnore]
    public EChannelNotificationType? Type { get; set; }

    [SearchIgnore]
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EChannelOrderStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EChannelOrderStatus>? Status { get; set; }
}
