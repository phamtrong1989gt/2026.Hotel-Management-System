using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc phần Folio của các dòng danh sách đơn (GET GetOrderSummaries): mã phòng và Folio còn nợ mà số dư gộp cả đơn che mất. Một trang danh sách ⇒ tối đa 100 đơn.</summary>
public class FolioOrderSummaryQuery
{
    /// <summary>Id các đơn đang hiện (<c>reservationIds=1,2</c> hoặc lặp tham số); quá 100 Id chỉ lấy 100 Id đầu.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ReservationIds { get; set; } = [];
}
