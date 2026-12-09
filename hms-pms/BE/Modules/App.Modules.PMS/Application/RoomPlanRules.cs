using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của Sơ đồ phòng (MOD-05 · F-05-01 / F-05-02 / F-05-04; module #29, A-119): trạng thái nền / hiển thị tính khi đọc (A-45), ô đếm, ghép hộp chọn, hiệu lực khoá (dùng ĐỊNH NGHĨA của #12
/// <see cref="RoomBlockRules"/> — MOD-02 là chủ duy nhất, R-05-01-5), khoảng xem, bảng màu. Không đọc CSDL, không ghi — test đơn vị trực tiếp.
/// </summary>
public static class RoomPlanRules
{
    /// <summary>Cỡ trang phòng của một nhóm tầng (DC-14, R-05-01-38).</summary>
    public const int PageSize = 50;

    /// <summary>Trần số phòng đọc cho MỘT nhóm tầng trước khi lọc trạng thái tính (decisions #8) [AI-PROPOSED].</summary>
    public const int MaxGroupScan = 1000;

    /// <summary>Trần CỨNG số phòng đọc cho ô đếm / nhóm của CẢ khách sạn (GetSummary — A-131(2)); vượt ⇒ lỗi rõ <see cref="CodeScanLimit"/>, KHÔNG cắt im lặng [AI-PROPOSED].</summary>
    public const int MaxSummaryScan = 10000;

    /// <summary>Khoảng xem mặc định (R-05-01-18).</summary>
    public const int DefaultDays = 31;

    /// <summary>Ngày đầu mặc định = D + giá trị này (R-05-01-18).</summary>
    public const int DefaultFromOffsetDays = -5;

    /// <summary>Ngày đầu chỉ được từ D − 366 đến D + 366 (R-05-01-18).</summary>
    public const int MaxShiftDays = 366;

    /// <summary>Chu kỳ tự nạp lại tối đa — hằng cố định giai đoạn 1 (R-05-01-17).</summary>
    public const int RefreshSeconds = 30;

    /// <summary>Mã đặt phòng: từ 2 ký tự mới lọc (R-05-02-29).</summary>
    public const int BookingReferenceMin = 2;

    /// <summary>Mã đặt phòng: tối đa 20 ký tự (R-05-02-29).</summary>
    public const int BookingReferenceMax = 20;

    /// <summary>Quá số đơn này ⇒ TOO_MANY_BOOKINGS (R-05-02-29).</summary>
    public const int BookingMatchCap = 100;

    /// <summary>Độ dài tối đa của ô Tìm phòng [AI-PROPOSED] (cột Room.Code nvarchar(50)).</summary>
    public const int KeywordMax = 50;

    /// <summary>Trần số phòng khớp đọc cho ô Tìm phòng trước khi sắp / phân trang [AI-PROPOSED].</summary>
    public const int SearchScanCap = 200;

    /// <summary>Số phòng tối đa của một lần kiểm ô (CheckRooms) [AI-PROPOSED] — trần chống lạm dụng, CF-10 vẫn là giới hạn nghiệp vụ.</summary>
    public const int MaxCheckRooms = 100;

    /// <summary>Khoảng xem hợp lệ (R-05-01-18).</summary>
    public static readonly IReadOnlyList<int> AllowedDays = [7, 15, 31];

    /// <summary>Tám màu của bảng màu <c>ColorVisitors</c> (R-05-04-18).</summary>
    public static readonly IReadOnlyList<RoomPlanColorDTO> Palette =
    [
        new() { Code = "#000000", Name = "Đen" }, new() { Code = "#D32F2F", Name = "Đỏ" }, new() { Code = "#F57C00", Name = "Cam" }, new() { Code = "#FBC02D", Name = "Vàng" },
        new() { Code = "#388E3C", Name = "Xanh lá" }, new() { Code = "#1976D2", Name = "Xanh dương" }, new() { Code = "#7B1FA2", Name = "Tím" }, new() { Code = "#5D4037", Name = "Nâu" },
    ];

    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";
    public const string CodeDateOutOfRange = "DATE_OUT_OF_RANGE";
    public const string CodeRangeInvalid = "RANGE_INVALID";
    public const string CodeNotFound = "NOT_FOUND";
    public const string CodeTooManyBookings = "TOO_MANY_BOOKINGS";
    public const string CodeNoBookingMatch = "NO_BOOKING_MATCH";
    public const string CodeCellNotBookable = "CELL_NOT_BOOKABLE";
    public const string CodeRoomLimit = "ROOM_LIMIT";
    public const string CodeRoomOutOfSet = "ROOM_OUT_OF_SET";
    public const string CodeInputInvalid = "INPUT_INVALID";

    /// <summary>Số phòng của phạm vi đọc vượt trần (một tầng &gt; <see cref="MaxGroupScan"/> · cả khách sạn &gt; <see cref="MaxSummaryScan"/>) — review #29, A-131(2).</summary>
    public const string CodeScanLimit = "SCAN_LIMIT";

    /// <summary>Thông điệp của <see cref="CodeScanLimit"/> ({0} = trần).</summary>
    public const string MsgScanLimit = "Phạm vi đang xem có hơn {0} phòng — hãy lọc thêm theo khu vực, tầng hoặc loại phòng";

    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";
    public const string MsgRangeInvalid = "Khoảng xem chỉ nhận 7, 15 hoặc 31 ngày";
    public const string MsgDateOutOfRange = "Ngày đầu phải từ {0} đến {1}";
    public const string MsgTooManyBookings = "Có quá 100 đơn khớp, hãy nhập thêm ký tự";
    public const string MsgNoBookingMatch = "Không có đơn khớp";
    public const string MsgBookingReferenceTooLong = "Mã đặt phòng tối đa 20 ký tự";
    public const string MsgKeywordInvalid = "Nhập từ 1 đến 50 ký tự của mã phòng";
    public const string MsgFloorRequired = "Hãy chọn nhóm tầng";
    public const string MsgNotFound = "Dữ liệu không tồn tại";
    public const string MsgCellNotBookable = "Phòng {0} không thể đặt trong khoảng ngày đã chọn: {1}";
    public const string ReasonPast = "ngày nhận nhỏ hơn ngày hệ thống";
    public const string ReasonBlocked = "phòng đang bị khoá";
    public const string ReasonTaken = "phòng đã có đơn";
    public const string ReasonOutOfSet = "phòng không thuộc tập phòng cho thuê";
    public const string MsgRoomLimit = "Một đơn tối đa {0} phòng. Hãy tạo thêm đơn cho các phòng còn lại.";
    public const string MsgRoomsRequired = "Hãy chọn ít nhất một phòng";
    public const string MsgTooManyRooms = "Mỗi lần kiểm tối đa 100 phòng";
    public const string MsgTimeRequired = "Hãy nhập giờ nhận và giờ trả";
    public const string MsgTimeOrder = "Giờ trả phải sau giờ nhận";
    public const string MsgColorInvalid = "Màu phải là một trong tám màu của bảng màu";
    public const string MsgOutOfSet = "Phòng {0} không thuộc tập phòng cho thuê (ngừng sử dụng hoặc khu vực không cho thuê) — không tạo đơn từ sơ đồ phòng được";

    private static readonly Regex HexColor = new("^#[0-9A-Fa-f]{6}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>Hàm làm gì: khoá có hiệu lực RỖNG (EffectiveTo không trống và không lớn hơn EffectiveFrom — R-05-01-6). Tham số: khoá; ngày hệ thống. Trả về: true khi rỗng. Tác dụng phụ: không.</summary>
    /// <param name="block">Khoá phòng.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Khoá rỗng hay không.</returns>
    public static bool IsEmpty(RoomBlock block, DateTime systemDate)
        => RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate) is { } to && to <= RoomBlockRules.EffectiveFrom(block.StartDate);

    /// <summary>Hàm làm gì: khoá hiệu lực tại ngày <paramref name="day"/> theo khoảng NỬA MỞ (R-05-01-5): EffectiveFrom ≤ d ∧ (EffectiveTo trống ∨ EffectiveTo > d), khoá rỗng không bao giờ hiệu lực. Tác dụng phụ: không.</summary>
    /// <param name="block">Khoá phòng.</param>
    /// <param name="day">Ngày cần xét.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Hiệu lực hay không.</returns>
    public static bool EffectiveAt(RoomBlock block, DateTime day, DateTime systemDate)
    {
        if (IsEmpty(block, systemDate))
            return false;
        var from = RoomBlockRules.EffectiveFrom(block.StartDate);
        var to = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate);
        return from <= day.Date && (to is null || to.Value > day.Date);
    }

    /// <summary>Hàm làm gì: khoá giao khoảng ngày NỬA MỞ [<paramref name="fromDay"/>, <paramref name="toDay"/>) (R-05-01-33, R-05-04-4): EffectiveFrom &lt; to ∧ (EffectiveTo trống ∨ EffectiveTo &gt; from). Tác dụng phụ: không.</summary>
    /// <param name="block">Khoá phòng.</param>
    /// <param name="fromDay">Ngày đầu.</param>
    /// <param name="toDay">Ngày cuối (không tính).</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Giao hay không.</returns>
    public static bool Overlaps(RoomBlock block, DateTime fromDay, DateTime toDay, DateTime systemDate)
    {
        if (IsEmpty(block, systemDate))
            return false;
        var from = RoomBlockRules.EffectiveFrom(block.StartDate);
        var to = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate);
        return from < toDay.Date && (to is null || to.Value > fromDay.Date);
    }

    /// <summary>Hàm làm gì: khoảng NGÀY mà phòng-đơn chiếm [ngày nhận, ngày trả) — thuê giờ cùng ngày chiếm đúng ngày nhận (R-05-01-29). Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <returns>(ngày đầu, ngày cuối không tính).</returns>
    public static (DateTime From, DateTime To) DaySpan(ReservationRoom stay)
    {
        var from = stay.CheckInTime.Date;
        var to = stay.CheckOutTime.Date;
        return (from, to > from ? to : from.AddDays(1));
    }

    /// <summary>Hàm làm gì: phòng-đơn Booked giữ đêm / ngày <paramref name="day"/> theo cách đếm của khối Chưa gán phòng và trạng thái Đã đặt: thuê ngày giữ đêm d khi ngày nhận ≤ d &lt; ngày trả; thuê giờ chỉ ở ngày nhận (R-05-01-9, 22). Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <param name="day">Ngày.</param>
    /// <returns>Giữ hay không.</returns>
    public static bool HoldsDay(ReservationRoom stay, DateTime day)
        => stay.RentalType == ERentalType.Hour
            ? stay.CheckInTime.Date == day.Date
            : stay.CheckInTime.Date <= day.Date && day.Date < stay.CheckOutTime.Date;

    /// <summary>
    /// Hàm làm gì: tính trạng thái một phòng tại D (R-05-01-4…13, 33, 34; R-05-02-19…21). Thứ tự ưu tiên: khoá hiệu lực → Sắp trả → Đang ở → Đã đặt → Trống (+ buồng phòng).
    /// Tham số: phòng; MỌI khoá của phòng (kể cả chưa bắt đầu — dùng cho «Cần xếp lại»); phòng-đơn Booked / Checkin có RoomId của phòng; ngày hệ thống D. Trả về: trạng thái. Tác dụng phụ: không.
    /// </summary>
    /// <param name="room">Phòng.</param>
    /// <param name="blocks">Khoá của phòng.</param>
    /// <param name="stays">Phòng-đơn Booked / Checkin của phòng.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Trạng thái tính.</returns>
    public static RoomPlanRoomState Evaluate(Room room, IReadOnlyCollection<RoomBlock> blocks, IReadOnlyCollection<ReservationRoom> stays, DateTime systemDate)
    {
        var d = systemDate.Date;
        var mine = stays.Where(x => x.RoomId == room.Id).ToList();
        var checkins = mine.Where(x => x.Status == EReservationRoomStatus.Checkin).OrderBy(x => x.CheckOutTime).ToList();
        var booked = mine.Where(x => x.Status == EReservationRoomStatus.Booked).OrderBy(x => x.CheckInTime).ToList();
        var ownBlocks = blocks.Where(x => x.RoomId == room.Id).ToList();
        var block = ownBlocks.Where(x => EffectiveAt(x, d, d)).OrderBy(x => x.StartDate).ThenBy(x => x.Id).FirstOrDefault();

        var dueOut = checkins.Where(x => x.CheckOutTime.Date <= d).ToList();
        var inHouse = checkins.Where(x => x.CheckOutTime.Date > d).ToList();
        var holding = booked.Where(x => HoldsDay(x, d) || (x.CheckInTime.Date <= d && d < x.CheckOutTime.Date)).ToList();
        var arriving = booked.Where(x => x.CheckInTime.Date == d).ToList();

        ERoomPlanStatus status;
        List<ReservationRoom> deciding;
        if (block is not null) { status = ERoomPlanStatus.OutOfOrder; deciding = checkins; }
        else if (dueOut.Count > 0) { status = ERoomPlanStatus.DueOut; deciding = [dueOut[0], .. arriving.Take(1)]; }
        else if (inHouse.Count > 0) { status = ERoomPlanStatus.Occupied; deciding = [inHouse[0]]; }
        else if (holding.Count > 0) { status = ERoomPlanStatus.Reserved; deciding = [holding[0]]; }
        else { status = ERoomPlanStatus.Vacant; deciding = []; }

        var outOfOrder = status == ERoomPlanStatus.OutOfOrder;
        var arrivalToday = !outOfOrder && arriving.Count > 0;
        return new RoomPlanRoomState
        {
            Room = room,
            Status = status,
            DisplayStatus = DisplayOf(status, room.HousekeepingStatus),
            Block = block,
            BlockOverdue = block is not null && RoomBlockRules.IsOverdue(block.PlannedEndDate, block.ActualEndDate, d),
            ArrivalToday = arrivalToday,
            UrgentClean = arrivalToday && (status == ERoomPlanStatus.DueOut || room.HousekeepingStatus == EHousekeepingStatus.Dirty),
            NeedsReassign = booked.Any(x => NeedsReassign(x, ownBlocks, d)),
            StillOccupiedUntil = outOfOrder && checkins.Count > 0 ? checkins.Max(x => x.CheckOutTime) : null,
            Deciding = deciding,
        };
    }

    /// <summary>Hàm làm gì: chỉ báo «Cần xếp lại» của MỘT phòng-đơn — chỉ Booked, khoảng [ngày nhận, ngày trả) giao khoảng hiệu lực nửa mở của một khoá (R-05-01-33). Tác dụng phụ: không.</summary>
    /// <param name="stay">Phòng-đơn.</param>
    /// <param name="blocks">Khoá của phòng.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Cần xếp lại hay không.</returns>
    public static bool NeedsReassign(ReservationRoom stay, IEnumerable<RoomBlock> blocks, DateTime systemDate)
    {
        if (stay.Status != EReservationRoomStatus.Booked || stay.RoomId is null)
            return false;
        var (from, to) = DaySpan(stay);
        return blocks.Any(b => b.RoomId == stay.RoomId && Overlaps(b, from, to, systemDate));
    }

    /// <summary>Hàm làm gì: trạng thái hiển thị từ trạng thái nền + buồng phòng (R-05-01-13). Tác dụng phụ: không.</summary>
    /// <param name="status">Trạng thái nền.</param>
    /// <param name="housekeeping">Trạng thái buồng phòng.</param>
    /// <returns>Một trong chín trạng thái hiển thị.</returns>
    public static ERoomPlanDisplayStatus DisplayOf(ERoomPlanStatus status, EHousekeepingStatus housekeeping) => status switch
    {
        ERoomPlanStatus.OutOfOrder => ERoomPlanDisplayStatus.OutOfOrder,
        ERoomPlanStatus.DueOut => ERoomPlanDisplayStatus.DueOut,
        ERoomPlanStatus.Occupied => ERoomPlanDisplayStatus.Occupied,
        ERoomPlanStatus.Reserved => ERoomPlanDisplayStatus.Reserved,
        _ => housekeeping switch
        {
            EHousekeepingStatus.Dirty => ERoomPlanDisplayStatus.Dirty,
            EHousekeepingStatus.Cleaning => ERoomPlanDisplayStatus.Cleaning,
            EHousekeepingStatus.Inspected => ERoomPlanDisplayStatus.Inspected,
            EHousekeepingStatus.DoNotDisturb => ERoomPlanDisplayStatus.DoNotDisturb,
            _ => ERoomPlanDisplayStatus.Clean,
        },
    };

    /// <summary>Hàm làm gì: mười hai ô đếm trên các phòng đã tính (R-05-01-11, 12, 25; R-05-02-17, 19). Tổng = không Hỏng; Trống là phần dư; buồng phòng chỉ đếm phòng không Hỏng. Tác dụng phụ: không.</summary>
    /// <param name="states">Trạng thái các phòng thuộc tập hiển thị sau bộ lọc.</param>
    /// <returns>Ô đếm.</returns>
    public static RoomPlanCountsDTO Count(IReadOnlyCollection<RoomPlanRoomState> states)
    {
        var usable = states.Where(x => x.Status != ERoomPlanStatus.OutOfOrder).ToList();
        var counts = new RoomPlanCountsDTO
        {
            OutOfOrder = states.Count - usable.Count,
            Total = usable.Count,
            Occupied = usable.Count(x => x.Status == ERoomPlanStatus.Occupied),
            Reserved = usable.Count(x => x.Status == ERoomPlanStatus.Reserved),
            DueOut = usable.Count(x => x.Status == ERoomPlanStatus.DueOut),
            Dirty = usable.Count(x => x.Room.HousekeepingStatus == EHousekeepingStatus.Dirty),
            Cleaning = usable.Count(x => x.Room.HousekeepingStatus == EHousekeepingStatus.Cleaning),
            Clean = usable.Count(x => x.Room.HousekeepingStatus == EHousekeepingStatus.Clean),
            Inspected = usable.Count(x => x.Room.HousekeepingStatus == EHousekeepingStatus.Inspected),
            DoNotDisturb = usable.Count(x => x.Room.HousekeepingStatus == EHousekeepingStatus.DoNotDisturb),
            UrgentClean = usable.Count(x => x.UrgentClean),
        };
        counts.Vacant = counts.Total - counts.Occupied - counts.Reserved - counts.DueOut;
        return counts;
    }

    /// <summary>
    /// Hàm làm gì: số phòng theo CHÍN trạng thái hiển thị (R-05-01-45) trên các phòng đã tính — luôn trả đủ chín phần tử theo thứ tự <see cref="ERoomPlanDisplayStatus"/> (0 phòng vẫn có dòng); phòng Hỏng
    /// chỉ vào dòng Hỏng (khớp ô Hỏng của <see cref="Count"/>), bốn dòng buồng phòng chỉ gồm phòng TRỐNG nên khác ô buồng phòng (tính chéo) của <see cref="Count"/>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="states">Trạng thái các phòng thuộc tập hiển thị sau bộ lọc (không gồm phòng ngoài tập cho thuê).</param>
    /// <returns>Chín dòng đếm.</returns>
    public static List<RoomPlanDisplayCountDTO> CountByDisplay(IReadOnlyCollection<RoomPlanRoomState> states)
        => Enum.GetValues<ERoomPlanDisplayStatus>().OrderBy(x => (byte)x)
            .Select(status => new RoomPlanDisplayCountDTO { DisplayStatus = status, Count = states.Count(x => x.DisplayStatus == status) }).ToList();

    /// <summary>
    /// Hàm làm gì: ghép hộp chọn (R-05-02-18, R-05-01-26): nhóm nền lấy hợp (null / RỖNG = cả năm ô — binder dấu phẩy trả [] khi vắng khoá; FE không gọi khi tắt cả năm) ∩ nhóm buồng phòng lấy hợp trên phòng KHÔNG Hỏng (rỗng = không hạn chế) ∩ Cần dọn gấp (nếu bật).
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="state">Trạng thái phòng.</param>
    /// <param name="baseStatuses">Ô nền đang bật.</param>
    /// <param name="housekeeping">Ô buồng phòng đang bật.</param>
    /// <param name="urgentOnly">Hộp Cần dọn gấp.</param>
    /// <returns>Phòng có hiện hay không.</returns>
    public static bool Matches(RoomPlanRoomState state, IReadOnlyCollection<ERoomPlanStatus>? baseStatuses, IReadOnlyCollection<EHousekeepingStatus> housekeeping, bool urgentOnly)
    {
        if (baseStatuses is { Count: > 0 } && !baseStatuses.Contains(state.Status))
            return false;
        if (housekeeping.Count > 0 && (state.Status == ERoomPlanStatus.OutOfOrder || !housekeeping.Contains(state.Room.HousekeepingStatus)))
            return false;
        return !urgentOnly || state.UrgentClean;
    }

    /// <summary>Hàm làm gì: màu thanh đơn — mã <c>#RRGGBB</c> hợp lệ giữ nguyên, trống / sai dạng ⇒ null (FE vẽ màu đen, không báo lỗi — R-05-01-28). Tác dụng phụ: không.</summary>
    /// <param name="color">Giá trị <c>Reservation.ColorVisitors</c>.</param>
    /// <returns>Màu hoặc null.</returns>
    public static string? NormalizeColor(string? color)
        => color is { Length: 7 } value && HexColor.IsMatch(value) ? value : null;

    /// <summary>Hàm làm gì: màu thuộc tám màu của bảng màu (so không phân biệt hoa thường — R-05-04-18); trống = hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="color">Màu gửi lên.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool IsPaletteColor(string? color)
        => string.IsNullOrWhiteSpace(color) || Palette.Any(x => string.Equals(x.Code, color.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Hàm làm gì: kiểm khoảng xem (R-05-01-18). Tham số: ngày đầu; số ngày; D. Trả về: (mã lỗi, câu) hoặc null khi hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="fromDate">Ngày đầu.</param>
    /// <param name="days">Số ngày.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static (string Code, string Message)? CheckRange(DateTime fromDate, int days, DateTime systemDate)
    {
        if (!AllowedDays.Contains(days))
            return (CodeRangeInvalid, MsgRangeInvalid);
        var min = systemDate.Date.AddDays(-MaxShiftDays);
        var max = systemDate.Date.AddDays(MaxShiftDays);
        if (fromDate.Date < min || fromDate.Date > max)
            return (CodeDateOutOfRange, string.Format(CultureInfo.InvariantCulture, MsgDateOutOfRange, Day(min), Day(max)));
        return null;
    }

    /// <summary>Hàm làm gì: phần trăm công suất Giữ / Tổng × 100 làm tròn một chữ số (có thể > 100); Tổng 0 hoặc ngày trước D ⇒ null («-») (R-05-01-23). Tác dụng phụ: không.</summary>
    /// <param name="held">Giữ.</param>
    /// <param name="total">Tổng.</param>
    /// <param name="day">Ngày.</param>
    /// <param name="systemDate">Ngày hệ thống D.</param>
    /// <returns>Phần trăm hoặc null.</returns>
    public static decimal? Percent(int held, int total, DateTime day, DateTime systemDate)
        => total <= 0 || day.Date < systemDate.Date ? null : Math.Round(held * 100m / total, 1, MidpointRounding.AwayFromZero);

    /// <summary>Hàm làm gì: định dạng ngày dd/MM/yyyy (UTC+7 — D28). Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chuỗi.</returns>
    public static string Day(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
