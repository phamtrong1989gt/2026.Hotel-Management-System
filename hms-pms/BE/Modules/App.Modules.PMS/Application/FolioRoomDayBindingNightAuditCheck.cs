using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-24 <c>THIEU_GAN_ROOM_DAY</c> (Cảnh báo cần lý do) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-62). CHỈ ĐỌC, chỉ ở Đóng ngày. Khách sạn chưa gán dịch vụ cho mã <c>ROOM_DAY</c>
/// (hoặc dịch vụ gán đã ngừng sử dụng) mà còn đêm phải ghi tiền phòng ⇒ MỘT phát hiện chỉ đúng gốc lỗi (đứng cạnh NA-06).
/// </summary>
public sealed class FolioRoomDayBindingNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "THIEU_GAN_ROOM_DAY";

    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IServiceRepository _services;
    private readonly IReservationRoomRepository _stays;
    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomPriceRepository _prices;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: cấu hình gán dịch vụ, dịch vụ; phòng-đơn, giao dịch, giá chốt (cho phép đếm đêm thiếu tiền). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="bindings">Repository cấu hình gán dịch vụ.</param>
    /// <param name="services">Repository dịch vụ.</param>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="prices">Repository giá chốt.</param>
    public FolioRoomDayBindingNightAuditCheck(IHotelServiceBindingRepository bindings, IServiceRepository services, IReservationRoomRepository stays, ITransactionRepository transactions,
        IReservationRoomPriceRepository prices)
    {
        _bindings = bindings;
        _services = services;
        _stays = stays;
        _transactions = transactions;
        _prices = prices;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-24", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var bound = (await _bindings.SearchAsync(predicate: x => x.BindingCode == FolioRules.BindingRoomDay, select: x => x.ServiceId, cancellationToken: ct)).ToList();
        if (bound.Count > 0)
        {
            var serviceId = bound[0];
            var active = (await _services.SearchAsync(predicate: x => x.Id == serviceId && x.Status, select: x => x.Id, cancellationToken: ct)).Any();
            if (active)
                return NightAuditCheckResult.Pass();
        }

        // Chỉ chặn đường khi THẬT SỰ còn đêm phải ghi tiền — dùng đúng phép đếm của NA-06 (một nguồn định nghĩa «đêm thiếu tiền»).
        var missing = await new FolioRoomChargeNightAuditCheck(_stays, _transactions, _prices).RunAsync(context, ct);
        if (missing.Total == 0)
            return NightAuditCheckResult.Pass();

        var message = bound.Count == 0
            ? "Khách sạn chưa gán dịch vụ tiền phòng theo ngày, nên không ghi được tiền phòng; hãy gán ở cấu hình dịch vụ"
            : "Dịch vụ gán cho tiền phòng theo ngày đã ngừng sử dụng, nên không ghi được tiền phòng; hãy gán lại ở cấu hình dịch vụ";
        return NightAuditCheckResult.From([new NightAuditIssue(IssueCode, message, NightAuditIssueLevel.ReasonWarning, FixLink: "/main/hotel-service-binding")]);
    }
}
