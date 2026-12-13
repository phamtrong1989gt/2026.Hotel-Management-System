using System.Globalization;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Hàm phụ DÙNG CHUNG của các kiểm MOD-08 đăng ký vào GATE-05 (NA-15…NA-24; F-08-09 R-08-09-44…63): lối mở Folio, chữ tiền / mã giao dịch, nhãn phòng và đọc bill theo lô. CHỈ ĐỌC.</summary>
public static class FolioNightAuditText
{
    /// <summary>Số đơn tối đa một lần hỏi VW-22 (<see cref="FolioRules.MaxViewReservations"/>) — nhiều hơn thì chia lô.</summary>
    private const int BillPageSize = 100;

    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Hàm làm gì: lối mở Folio của đơn (màn Đóng ngày nhận <c>?reservationId=</c>). Tham số: mã đơn. Trả về: đường dẫn. Tác dụng phụ: không.</summary>
    /// <param name="reservationId">Mã đơn.</param>
    /// <returns>Đường dẫn tương đối.</returns>
    public static string FolioLink(int reservationId) => $"/main/folio?reservationId={Number(reservationId)}";

    /// <summary>Hàm làm gì: số nguyên viết bất biến. Tham số: số. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Số.</param>
    /// <returns>Chuỗi.</returns>
    public static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: số tiền đồng, có ngăn nghìn kiểu Việt (cùng cách NA-07). Tham số: số tiền. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Số tiền.</param>
    /// <returns>Chuỗi.</returns>
    public static string Money(decimal value) => value.ToString("N0", Vietnamese);

    /// <summary>
    /// Hàm làm gì: ngày đang xét đã đóng chưa — chỉ Rà soát dữ liệu mới xét ngày đã đóng (<c>LatestOpenClose</c> là dòng Close của D); ngày đã đóng thì lối sửa cùng ngày không còn (R-11-06-21).
    /// Tham số: ngữ cảnh cổng. Trả về: <c>true</c> khi ngày đã đóng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="context">Ngữ cảnh cổng.</param>
    /// <returns>Ngày đã đóng hay chưa.</returns>
    public static bool DayClosed(NightAuditCheckContext context) => context.Mode == NightAuditCheckMode.Scan && context.LatestOpenClose is not null;

    /// <summary>Hàm làm gì: tên mã tiền phòng bằng chữ. Tham số: mã gán. Trả về: chữ. Tác dụng phụ: không.</summary>
    /// <param name="bindingCode">Mã gán (<c>ROOM_DAY</c>…).</param>
    /// <returns>Chữ.</returns>
    public static string BindingName(string? bindingCode) => bindingCode switch
    {
        FolioRules.BindingRoomDay => "Tiền phòng theo ngày",
        FolioRules.BindingRoomHour => "Tiền phòng theo giờ",
        FolioRules.BindingEarlyIn => "Phụ phí đến sớm",
        FolioRules.BindingLateOut => "Phụ phí về muộn",
        _ => bindingCode ?? "Tiền phòng",
    };

    /// <summary>
    /// Hàm làm gì: nhãn «Phòng [mã]» của các phòng-đơn (chưa gán phòng ⇒ «Phòng chưa xếp») — hai lần đọc theo danh sách Id. Tham số: repository phòng-đơn, phòng; các Id phòng-đơn; token huỷ.
    /// Trả về: từ điển Id phòng-đơn → nhãn. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="stays">Repository phòng-đơn.</param>
    /// <param name="rooms">Repository phòng.</param>
    /// <param name="stayIds">Các Id phòng-đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id → nhãn.</returns>
    public static async Task<Dictionary<int, string>> StayLabelsAsync(IReservationRoomRepository stays, IRoomRepository rooms, IReadOnlyCollection<int> stayIds, CancellationToken ct)
    {
        if (stayIds.Count == 0)
            return [];
        var list = stayIds.Distinct().ToList();
        var rows = await stays.SearchAsync(predicate: x => list.Contains(x.Id), select: x => new { x.Id, x.RoomId }, cancellationToken: ct);
        var codes = await ReservationNightAuditText.RoomCodesAsync(rooms, rows.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        return rows.ToDictionary(x => x.Id, x => ReservationNightAuditText.RoomLabel(x.RoomId, codes));
    }

    /// <summary>Hàm làm gì: tên Folio trong thông điệp kiểm — «sổ quỹ chung» hoặc «Folio Phòng [mã]», không hiện Id phòng-đơn. Tham số: phòng-đơn của Folio (null = sổ quỹ chung), nhãn từ <see cref="StayLabelsAsync"/>. Trả về: tên. Tác dụng phụ: không.</summary>
    /// <param name="folioStayId">Phòng-đơn của Folio.</param>
    /// <param name="stayLabels">Id phòng-đơn → nhãn.</param>
    /// <returns>Tên Folio.</returns>
    public static string FolioLabel(int? folioStayId, IReadOnlyDictionary<int, string> stayLabels)
        => folioStayId is { } id ? $"Folio {stayLabels.GetValueOrDefault(id, ReservationNightAuditText.NoRoom)}" : "sổ quỹ chung";

    /// <summary>
    /// Hàm làm gì: MỌI bill (VW-22, không trang 100) của các đơn — chia lô 100 đơn (trần của VW-22) và đi hết các trang, nên ngày có hơn 100 đơn không làm kiểm lỗi.
    /// Tham số: VW-22, các mã đơn, token huỷ. Trả về: danh sách bill. Tác dụng phụ: chỉ đọc; VW-22 từ chối ⇒ ném.
    /// </summary>
    /// <param name="balances">VW-06 / VW-22.</param>
    /// <param name="reservationIds">Các mã đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các bill.</returns>
    public static async Task<List<FolioBillBalance>> BillsAsync(IFolioBalanceView balances, IReadOnlyCollection<int> reservationIds, CancellationToken ct)
    {
        var result = new List<FolioBillBalance>();
        foreach (var batch in reservationIds.Distinct().Order().Chunk(FolioRules.MaxViewReservations))
        {
            for (var page = 1; ; page++)
            {
                var bills = await balances.GetBillsAsync(new FolioBillQuery(batch, null, page, BillPageSize), ct);
                if (!bills.IsAccepted)
                    throw new InvalidOperationException(bills.ErrorMessage ?? "VW-22 từ chối truy vấn bill.");
                result.AddRange(bills.Items);
                if (page * BillPageSize >= bills.Total || bills.Items.Count == 0)
                    break;
            }
        }

        return result;
    }
}
