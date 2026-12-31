using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một việc hôm nay của đơn: MỘT loại trên các phòng cùng cảnh (F-06-01 R-06-01-30).</summary>
public class ReservationTodayWorkItemDTO
{
    /// <summary>Loại việc.</summary>
    public EReservationTodayWork Kind { get; set; }

    /// <summary>Còn việc này thì chưa Đóng ngày được (NA-02, NA-03, NA-06, NA-07, NA-19).</summary>
    public bool Required { get; set; }

    /// <summary>
    /// Tiền của việc: <see cref="EReservationTodayWork.RoomCharge"/> = tổng giá đêm nay của các phòng (giá chốt, cùng số với cột «Hôm nay» của lưới giá); <see cref="EReservationTodayWork.Overdue"/> /
    /// <see cref="EReservationTodayWork.CheckOut"/> = tổng khách còn nợ ở Folio các phòng (dương), hoặc khi không bill nào còn nợ thì tiền dư phải hoàn cho khách (âm), gồm cả sổ quỹ chung khi <see cref="SharedFolio"/>;
    /// <see cref="EReservationTodayWork.Unsettled"/> = tổng khách còn nợ (dương), hoặc khi không bill nào còn nợ thì tổng tiền dư của khách (âm). Trống khi không có số hoặc loại việc không có tiền; <see cref="EReservationTodayWork.RoomMoney"/> cũng trống, số lệch nằm ở từng phòng (phòng thiếu và phòng thừa không cộng lẫn).
    /// </summary>
    public decimal? Amount { get; set; }

    /// <summary>Mốc của việc quá hạn: ngày trả / ngày nhận sớm nhất của các phòng, hoặc hạn giữ phòng của đơn; <see cref="EReservationTodayWork.Declaration"/> = hạn khai báo sớm nhất (có thể CHƯA qua, xem <see cref="Late"/>). Trống ở việc khác hoặc khi không có mốc.</summary>
    public DateTime? Since { get; set; }

    /// <summary>Đã quá hạn khai báo theo giờ nghiệp vụ (chỉ loại <see cref="EReservationTodayWork.Declaration"/>).</summary>
    public bool Late { get; set; }

    /// <summary>Số khách còn phải khai báo, kể cả khách chưa có hồ sơ (chỉ loại <see cref="EReservationTodayWork.Declaration"/>).</summary>
    public int GuestCount { get; set; }

    /// <summary>Có khách chưa có hồ sơ khai báo: phải bấm «Làm mới dữ liệu» ở màn Khai báo lưu trú trước thì mới có hồ sơ để khai (chỉ loại <see cref="EReservationTodayWork.Declaration"/>).</summary>
    public bool NeedsRefresh { get; set; }

    /// <summary>Các phòng của việc, theo thứ tự phòng trong đơn; rỗng khi việc là của cả đơn (quá hạn giữ phòng). Loại <see cref="EReservationTodayWork.Unsettled"/>: phòng có bill chưa về 0 (còn hoàn tác được hay không xem <see cref="ReservationTodayWorkRoomDTO.StatusDateSystem"/>); rỗng khi chỉ sổ quỹ chung chưa về 0 mà nhiều phòng cùng đóng hôm nay.</summary>
    public List<ReservationTodayWorkRoomDTO> Rooms { get; set; } = [];

    /// <summary>
    /// Tiền của việc có cả sổ quỹ chung của đơn: loại <see cref="EReservationTodayWork.Unsettled"/> khi cả đơn đã đóng; việc trả phòng khi <see cref="ClosesOrder"/> và sổ quỹ chung còn nợ, hoặc không nơi nào nợ mà sổ quỹ chung còn dư (chỉ ở việc trả phòng đứng trước, để không cộng hai lần).
    /// </summary>
    public bool SharedFolio { get; set; }

    /// <summary>
    /// Việc trả phòng còn dư tiền khách (<see cref="Amount"/> âm) và hoàn thẳng đúng số đó là xong. False khi phòng quá hạn trả (gia hạn trước), khi phần dư là công nợ đối tác, hoặc khi hoàn theo mặc định của hộp Hoàn tiền xong mà tiền đính phòng chưa về 0: người dùng phải xem Folio trước.
    /// </summary>
    public bool Refundable { get; set; }

    /// <summary>Các phòng phải trả (quá hạn và đến hạn) là những phòng còn mở cuối cùng của đơn: trả xong là đơn kết thúc nên mọi bill của đơn phải về 0 (R-06-07-14). Chỉ ở việc trả phòng và <see cref="EReservationTodayWork.RoomMoney"/>.</summary>
    public bool ClosesOrder { get; set; }

    /// <summary>
    /// Tiền của khách đơn đang giữ ở bill khác khi việc trả phòng còn nợ: các bill đang dư của sổ quỹ chung (vd tiền cọc) và của chính Folio các phòng còn nợ (thu nhầm trang); đơn chỉ còn một phòng mở thì gồm cả Folio phòng đó khi nợ nằm ở sổ quỹ chung. Số dương. Phải chuyển / chia sang nơi còn nợ trước, không thì thu hai lần. Trống khi không nợ hoặc không giữ.
    /// </summary>
    public decimal? Held { get; set; }

    /// <summary>Nơi đang giữ <see cref="Held"/>: phòng-đơn của Folio; trống = sổ quỹ chung (đứng trước khi có cả hai).</summary>
    public int? HeldFolioReservationRoomId { get; set; }

    /// <summary>Folio nên mở để xử lý (chỉ loại <see cref="EReservationTodayWork.RoomMoney"/>): nơi chứa phần lớn nhất của chênh lệch ở phòng đứng đầu <see cref="Rooms"/>; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }
}
