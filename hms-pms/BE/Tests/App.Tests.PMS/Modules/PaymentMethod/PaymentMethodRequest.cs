using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using PTCore.Application;

namespace App.Tests.PMS.Modules.PaymentMethod;

/// <summary>Một «request» của giàn thử hình thức thanh toán: ngữ cảnh khách sạn đã phân giải + dịch vụ + bộ nhập Excel thật + repository có phạm vi + log kỹ thuật thu được.</summary>
/// <param name="Hotel">Ngữ cảnh khách sạn của request (đọc <c>Violation</c> — bộ lọc action đổi vi phạm thành 403 / 400).</param>
/// <param name="Service">Dịch vụ hình thức thanh toán.</param>
/// <param name="Import">Bộ nhập Excel hình thức thanh toán.</param>
/// <param name="Repository">Repository hình thức thanh toán của request.</param>
/// <param name="Response">Bộ dựng phản hồi của request (dịch vụ xuất Excel cần).</param>
/// <param name="Log">Nhật ký thao tác của request (dịch vụ xuất Excel cần).</param>
/// <param name="Logs">Log kỹ thuật của dịch vụ.</param>
public sealed record PaymentMethodRequest(
    HotelContext Hotel,
    PaymentService Service,
    PaymentImportService Import,
    PaymentRepository Repository,
    IResponseService Response,
    ILogService Log,
    ListLogger<PaymentService> Logs)
{
    /// <summary>Lỗi kỹ thuật đã ghi (để thông báo của ca đỏ nói rõ nguyên nhân).</summary>
    public string Errors => string.Join(" | ", Logs.Entries.Select(x => $"{x.Message} {x.Exception?.Message}"));
}
