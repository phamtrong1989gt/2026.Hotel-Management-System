using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả đếm tham chiếu DC-12 của một lô nhóm đối tác ở NĂM bảng (R-03-01-13): <c>Partner</c>, <c>Reservation</c>, <c>TicketPriceForDay</c>, <c>TicketPriceForHour</c>, <c>TicketPriceEALCheckIn</c> — mỗi bảng MỘT truy vấn GROUP BY cho cả lô.
/// Danh sách tham chiếu logic chưa chốt nơi giữ (QP-5) nên thêm bảng mới là thêm MỘT khối ở <c>PartnerGroupService.CountReferencesAsync</c> và một trường ở đây. Chỉ dùng trong dịch vụ nên <c>internal</c>.
/// </summary>
internal sealed class PartnerGroupReferenceCounts
{
    /// <summary>Tên bảng hiện trong kết quả đếm — đối tác (<c>Partner.PartnerGroupId</c>).</summary>
    public const string TablePartner = "Partner";

    /// <summary>Tên bảng — đơn đặt phòng (<c>Reservation.PartnerGroupId</c>, MOD-06).</summary>
    public const string TableReservation = "Reservation";

    /// <summary>Tên bảng — giá theo ngày (<c>TicketPriceForDay.PartnerGroupId</c>, MOD-04).</summary>
    public const string TableTicketPriceForDay = "TicketPriceForDay";

    /// <summary>Tên bảng — giá theo giờ (<c>TicketPriceForHour.PartnerGroupId</c>, MOD-04).</summary>
    public const string TableTicketPriceForHour = "TicketPriceForHour";

    /// <summary>Tên bảng — phụ phí đến sớm / về muộn (<c>TicketPriceEALCheckIn.PartnerGroupId</c>, MOD-04).</summary>
    public const string TableTicketPriceEALCheckIn = "TicketPriceEALCheckIn";

    private readonly Dictionary<int, int> _partners;
    private readonly Dictionary<int, int> _reservations;
    private readonly Dictionary<int, int> _pricesPerDay;
    private readonly Dictionary<int, int> _pricesPerHour;
    private readonly Dictionary<int, int> _earlyLate;

    /// <summary>Hàm làm gì: gói năm kết quả đếm gom (PartnerGroupId → số dòng). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="partners">Số đối tác theo nhóm.</param>
    /// <param name="reservations">Số đơn đặt phòng theo nhóm.</param>
    /// <param name="pricesPerDay">Số dòng giá theo ngày theo nhóm.</param>
    /// <param name="pricesPerHour">Số tiêu đề giá theo giờ theo nhóm.</param>
    /// <param name="earlyLate">Số tiêu đề phụ phí đến sớm / về muộn theo nhóm.</param>
    public PartnerGroupReferenceCounts(
        Dictionary<int, int> partners,
        Dictionary<int, int> reservations,
        Dictionary<int, int> pricesPerDay,
        Dictionary<int, int> pricesPerHour,
        Dictionary<int, int> earlyLate)
    {
        _partners = partners;
        _reservations = reservations;
        _pricesPerDay = pricesPerDay;
        _pricesPerHour = pricesPerHour;
        _earlyLate = earlyLate;
    }

    /// <summary>Hàm làm gì: tổng số bản ghi (mọi trạng thái) tham chiếu một nhóm ở cả năm bảng. Trả về: 0 khi không có.</summary>
    /// <param name="partnerGroupId">Id nhóm đối tác.</param>
    /// <returns>Tổng tham chiếu.</returns>
    public int Total(int partnerGroupId)
        => Of(_partners, partnerGroupId) + Of(_reservations, partnerGroupId) + Of(_pricesPerDay, partnerGroupId) + Of(_pricesPerHour, partnerGroupId) + Of(_earlyLate, partnerGroupId);

    /// <summary>Hàm làm gì: danh sách (bảng, số dòng) của một nhóm — chỉ bảng có số dòng &gt; 0, theo thứ tự Partner, Reservation, TicketPriceForDay, TicketPriceForHour, TicketPriceEALCheckIn.</summary>
    /// <param name="partnerGroupId">Id nhóm đối tác.</param>
    /// <returns>Các dòng đếm theo bảng.</returns>
    public List<PartnerGroupReferenceCountDTO> Items(int partnerGroupId)
    {
        var items = new List<PartnerGroupReferenceCountDTO>();
        Add(items, TablePartner, Of(_partners, partnerGroupId));
        Add(items, TableReservation, Of(_reservations, partnerGroupId));
        Add(items, TableTicketPriceForDay, Of(_pricesPerDay, partnerGroupId));
        Add(items, TableTicketPriceForHour, Of(_pricesPerHour, partnerGroupId));
        Add(items, TableTicketPriceEALCheckIn, Of(_earlyLate, partnerGroupId));
        return items;
    }

    private static int Of(Dictionary<int, int> counts, int partnerGroupId) => counts.TryGetValue(partnerGroupId, out var n) ? n : 0;

    private static void Add(List<PartnerGroupReferenceCountDTO> items, string table, int count)
    {
        if (count > 0)
            items.Add(new PartnerGroupReferenceCountDTO { TableName = table, Count = count });
    }
}
