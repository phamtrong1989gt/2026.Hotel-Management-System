using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Báo cáo thanh toán của khách (F-15-18, M5): Hình thức, Loại, Ca, chỉ không gắn ca, Mã đơn hoặc số phòng, hộp huỷ, mốc đọc khi lật trang (R-15-18-8…15). KHÔNG ô Người ghi (DEV CHỐT 5).</summary>
public class GuestReportPaymentQuery : GuestReportRangeQuery
{
    /// <summary>Hình thức thanh toán = dịch vụ Nature Payment (rỗng = mọi hình thức).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> ServiceIds { get; set; } = [];

    /// <summary>Loại (PaymentKind 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Ghi công nợ; ≥ 1 giá trị).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> PaymentKinds { get; set; } = [0, 1, 2, 3];

    /// <summary>Mã ca (số nguyên dương — D89 phương án A).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Chỉ giao dịch không gắn ca (bật ⇒ bỏ ô Ca).</summary>
    public bool UnassignedShiftOnly { get; set; }

    /// <summary>Mã đơn hoặc số phòng (≤ 50 ký tự).</summary>
    public string? Keyword { get; set; }

    /// <summary>Gồm giao dịch đã huỷ và dòng đảo dấu (bảng giao dịch + bảng theo hình thức).</summary>
    public bool IncludeCancelled { get; set; }

    /// <summary>Mốc đọc của lần Xem (lật trang); trống ⇒ lần gọi đầu.</summary>
    public int? ReadMark { get; set; }
}
