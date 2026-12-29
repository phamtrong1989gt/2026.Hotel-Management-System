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
    /// <see cref="EReservationTodayWork.CheckOut"/> = tổng còn thiếu ở Folio các phòng (chỉ cộng Folio còn nợ);
    /// <see cref="EReservationTodayWork.Unsettled"/> = tổng khách còn nợ (dương), hoặc khi không bill nào còn nợ thì tổng tiền dư của khách (âm). Trống khi không có số hoặc loại việc không có tiền.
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

    /// <summary>Việc có cả bill ở sổ quỹ chung của đơn (chỉ loại <see cref="EReservationTodayWork.Unsettled"/>, khi cả đơn đã đóng).</summary>
    public bool SharedFolio { get; set; }
}
