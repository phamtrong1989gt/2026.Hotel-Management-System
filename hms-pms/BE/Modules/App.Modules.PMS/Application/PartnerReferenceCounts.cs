using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả đếm tham chiếu DC-12 của một lô đối tác: <c>Reservation.PartnerId</c> (R-03-02-20), <c>PartnerReceipt.PartnerId</c> (chú thích DDL <c>IX_PartnerReceipt_PartnerId</c> [AI-PROPOSED]) và <c>EInvoice</c> (<c>BuyerSourceType</c> = 1 + <c>BuyerSourceId</c>, mọi trạng thái — dev 2026-12-09) — mỗi bảng một truy vấn gom. Danh sách tham chiếu logic chưa chốt nơi giữ (QP-5): thêm bảng là thêm một khối ở dịch vụ và một trường ở đây.
/// </summary>
internal sealed class PartnerReferenceCounts
{
    /// <summary>Tên bảng — đơn đặt phòng.</summary>
    public const string TableReservation = "Reservation";

    /// <summary>Tên bảng — phiếu thu công nợ đối tác.</summary>
    public const string TablePartnerReceipt = "PartnerReceipt";

    /// <summary>Tên bảng — hoá đơn điện tử có người mua là đối tác này (R-03-02-20, dev 2026-12-09).</summary>
    public const string TableEInvoice = "EInvoice";

    /// <summary>Tên bảng — cấu hình Hotel Link lấy đối tác này làm mặc định (R-16-02-9).</summary>
    public const string TableChannelConnection = "ChannelConnection";

    private readonly Dictionary<int, int> _reservations;
    private readonly Dictionary<int, int> _receipts;
    private readonly Dictionary<int, int> _eInvoices;
    private readonly Dictionary<int, int> _channel;

    /// <summary>Hàm làm gì: gói bốn kết quả đếm gom (PartnerId → số dòng). Tác dụng phụ: không.</summary>
    /// <param name="reservations">Số đơn theo đối tác.</param>
    /// <param name="receipts">Số phiếu thu theo đối tác.</param>
    /// <param name="eInvoices">Số hoá đơn điện tử theo đối tác (người mua).</param>
    public PartnerReferenceCounts(Dictionary<int, int> reservations, Dictionary<int, int> receipts, Dictionary<int, int> eInvoices, Dictionary<int, int> channel)
    {
        _reservations = reservations;
        _receipts = receipts;
        _eInvoices = eInvoices;
        _channel = channel;
    }

    /// <summary>Hàm làm gì: tổng số bản ghi tham chiếu một đối tác.</summary>
    /// <param name="partnerId">Id đối tác.</param>
    /// <returns>Tổng bốn bảng.</returns>
    public int Total(int partnerId) => _reservations.GetValueOrDefault(partnerId) + _receipts.GetValueOrDefault(partnerId) + _eInvoices.GetValueOrDefault(partnerId) + _channel.GetValueOrDefault(partnerId);

    /// <summary>Hàm làm gì: danh sách (bảng, số) chỉ gồm bảng có số &gt; 0 của một đối tác.</summary>
    /// <param name="partnerId">Id đối tác.</param>
    /// <returns>Danh sách theo thứ tự đơn, phiếu thu, hoá đơn điện tử.</returns>
    public List<PartnerReferenceCountDTO> Items(int partnerId)
        => new[]
        {
            new PartnerReferenceCountDTO { TableName = TableReservation, Count = _reservations.GetValueOrDefault(partnerId) },
            new PartnerReferenceCountDTO { TableName = TablePartnerReceipt, Count = _receipts.GetValueOrDefault(partnerId) },
            new PartnerReferenceCountDTO { TableName = TableEInvoice, Count = _eInvoices.GetValueOrDefault(partnerId) },
            new PartnerReferenceCountDTO { TableName = TableChannelConnection, Count = _channel.GetValueOrDefault(partnerId) },
        }.Where(x => x.Count > 0).ToList();
}
