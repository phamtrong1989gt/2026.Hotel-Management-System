using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-11 — bên đăng ký của MOD-09 (R-09-01-43; EP-12: module chủ dữ liệu tự thêm): MOD-03 hỏi trước khi ẩn danh hoá / gộp khách; có hoá đơn Draft cùng khách sạn lấy khách làm người mua ⇒ vướng Chặn
/// <c>HOA_DON_NHAP_CAN_NGUOI_MUA</c> «… hoá đơn nháp số [mã nháp] của khách sạn [mã khách sạn] …» (liệt kê tối đa 20 nháp kèm tổng số). Hoá đơn từ Signed KHÔNG chặn. Vướng <c>CON_THOI_HAN_LUU</c> (lô hết thời hạn lưu XF-24) chưa làm — backlog. CHỈ ĐỌC.
/// </summary>
public sealed class EInvoiceCustomerGateCheck : ICustomerGateCheck
{
    private readonly IEInvoiceRepository _invoices;
    private readonly IHotelRepository _hotels;

    /// <summary>Hàm làm gì: dựng bên kiểm. Tham số: <paramref name="invoices"/> — repository hoá đơn (có phạm vi khách sạn); <paramref name="hotels"/> — đọc mã khách sạn cho câu báo. Trả về: không.</summary>
    /// <param name="invoices">Hoá đơn.</param>
    /// <param name="hotels">Khách sạn (chỉ đọc <c>Code</c> — R-09-01-43).</param>
    public EInvoiceCustomerGateCheck(IEInvoiceRepository invoices, IHotelRepository hotels)
    {
        _invoices = invoices;
        _hotels = hotels;
    }

    /// <inheritdoc />
    public string Source => "MOD-09";

    /// <inheritdoc />
    public async Task<CustomerGateCheckResult> CheckAsync(CustomerGateRequest request, CancellationToken ct)
    {
        var customerIds = request.CustomerIds.Distinct().ToList();
        if (customerIds.Count == 0)
            return new CustomerGateCheckResult();
        var hotelId = request.HotelId;
        var drafts = await _invoices.SearchAsync(
            x => x.HotelId == hotelId && x.Status == EInvoiceStatus.Draft && x.BuyerSourceType == (byte)EInvoiceBuyerSourceType.Customer && x.BuyerSourceId != null && customerIds.Contains(x.BuyerSourceId.Value),
            q => q.OrderBy(x => x.Id),
            select: x => new { x.Id, x.BuyerSourceId },
            cancellationToken: ct);
        if (drafts.Count == 0)
            return new CustomerGateCheckResult();
        // R-09-01-43: câu báo nêu mã khách sạn của nháp (= khách sạn của lời gọi); không đọc được ⇒ dùng số HotelId [AI-PROPOSED].
        var hotel = await _hotels.GetByIdAsync(hotelId, cancellationToken: ct);
        var hotelCode = string.IsNullOrWhiteSpace(hotel?.Code) ? hotelId.ToString(System.Globalization.CultureInfo.InvariantCulture) : hotel.Code;
        var issues = drafts.GroupBy(x => x.BuyerSourceId!.Value).Select(g =>
        {
            var shown = g.Take(EInvoiceRules.MaxGateInvoices).Select(x => x.Id).ToList();
            var more = g.Count() > shown.Count ? $" (và {g.Count() - shown.Count} nháp khác; tổng {g.Count()})" : string.Empty;
            return new CustomerGateIssueDTO
            {
                CustomerId = g.Key,
                Source = Source,
                Code = EInvoiceRules.CodeDraftNeedsCustomer,
                Message = $"Khách là người mua của hoá đơn nháp số {string.Join(", ", shown)}{more} của khách sạn {hotelCode}, hãy xoá nháp hoặc đổi người mua rồi thực hiện lại",
                Level = ECustomerGateLevel.Block,
            };
        }).ToList();
        return new CustomerGateCheckResult { Issues = issues };
    }
}
