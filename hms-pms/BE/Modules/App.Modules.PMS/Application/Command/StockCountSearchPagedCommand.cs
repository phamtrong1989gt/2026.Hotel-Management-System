using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm danh sách phiếu kiểm kê (GET SearchPaged / Count — M1; SearchReview / CountReview — M4; R-12-04-44, R-12-06-31). Mọi bộ lọc kết hợp bằng VÀ; KHÔNG có <c>HotelId</c> (máy chủ lọc theo khách sạn của vai trò — A-83).
/// Danh sách trên query gắn binder dấu phẩy của lõi (A-131): nhận «0,1» lẫn lặp khoá.
/// </summary>
public class StockCountSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Số phiếu (lọc đúng; trống = mọi phiếu).</summary>
    public int? Id { get; set; }

    /// <summary>Trạng thái (chip chọn NHIỀU; rỗng = Tất cả). Count / CountReview bỏ qua ô này.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EStockCountStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EStockCountStatus> Status { get; set; } = [];

    /// <summary>Kho (nhiều, ≤ 100; rỗng = mọi kho; kể cả kho đã ngừng).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> WarehouseId { get; set; } = [];

    /// <summary>Từ ngày đếm (gồm đầu mút).</summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>Đến ngày đếm (gồm đầu mút; nhỏ hơn Từ ngày ⇒ từ chối).</summary>
    public DateOnly? DateTo { get; set; }
}
