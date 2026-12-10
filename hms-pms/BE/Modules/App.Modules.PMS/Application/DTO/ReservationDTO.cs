using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng danh sách đơn (F-06-01 R-06-01-9): mã đặt phòng, đối tác, người đặt, trạng thái, người tạo / sửa. <c>Id</c> là mã kỹ thuật (giao diện KHÔNG hiện cho người dùng).</summary>
public class ReservationDTO
{
    public int Id { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public EReservationRoomStatus Status { get; set; }
    public int PartnerId { get; set; }
    public string? PartnerName { get; set; }
    public string? PartnerGroupName { get; set; }
    public string OrdererFullName { get; set; } = string.Empty;
    public string? OrdererPhone { get; set; }
    public string? OrdererEmail { get; set; }
    public string? BookingName { get; set; }
    public string? OnlineCode { get; set; }
    public ERentalType RentalType { get; set; }
    public bool IsVisitors { get; set; }
    public bool IsHold { get; set; }
    public DateTime? HoldUntil { get; set; }
    public bool IsHoldOverdue { get; set; }
    public DateTime? Arrival { get; set; }
    public DateTime? Departure { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedDate { get; set; }
    public int CreatedUser { get; set; }
    public MinApplicationUserDTO? CreatedUserObject { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public int? UpdatedUser { get; set; }
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }

    // ── Cột thêm của DANH SÁCH đơn (dev 2026-12-03, R-06-01-9; chỉ SearchPaged điền — GetById để mặc định) ──

    /// <summary>Tên Nguồn đặt phòng (<c>BookingStatus</c>) của đơn; null khi đơn không có nguồn.</summary>
    public string? BookingStatusName { get; set; }

    /// <summary>Số phòng-đơn CÒN HIỆU LỰC (Booked / Checkin / Checkout); đơn đã Huỷ / NoShow hết ⇒ đếm mọi phòng-đơn của đơn.</summary>
    public int RoomCount { get; set; }

    /// <summary>Tổng khách DỰ KIẾN (người lớn + trẻ em) của các phòng-đơn được đếm ở <see cref="RoomCount"/>.</summary>
    public int GuestCount { get; set; }

    /// <summary>
    /// Mã phòng thật của các phòng-đơn ĐÃ gán phòng, CÙNG phạm vi với <see cref="RoomCount"/> (Huỷ / NoShow hết ⇒ mọi phòng-đơn), sắp theo mã tự nhiên rồi Id phòng-đơn, CẮT tối đa
    /// <see cref="ReservationListRooms.MaxCodes"/> mã (dev chốt 2026-12-10, decisions #130 — đơn đoàn hàng trăm phòng không phình dữ liệu). Chỉ SearchPaged điền (danh sách rỗng khi chưa phòng nào có mã);
    /// GetById để null; bản API cũ không có trường này.
    /// </summary>
    public List<string>? RoomCodes { get; set; }

    /// <summary>Số phòng-đơn CÒN HIỆU LỰC (Booked / Checkin / Checkout) CHƯA gán phòng; đơn không còn phòng-đơn hiệu lực nào ⇒ 0 (dòng «N chưa xếp» ở cột Lưu trú — decisions #130).</summary>
    public int UnassignedRoomCount { get; set; }

    /// <summary>Tổng tiền dịch vụ = Σ Total mọi giao dịch PHÍ (Nature 0) chưa huỷ — gồm tiền phòng đã ghi, dịch vụ, phí huỷ, phụ thu, giảm giá / điều chỉnh (decisions #94.6, VW-06 GetListMoneyAsync).</summary>
    public decimal ServiceAmount { get; set; }

    /// <summary>Phần tiền phòng đã ghi trong <see cref="ServiceAmount"/> (tooltip «gồm tiền phòng đã ghi x»).</summary>
    public decimal RoomPostedAmount { get; set; }

    /// <summary>Tổng tiền đã thu = Σ Total mọi giao dịch THANH TOÁN (Nature 1: thanh toán, cọc, hoàn, công nợ đối tác), GIỮ DẤU sổ (thu âm, hoàn dương).</summary>
    public decimal PaidAmount { get; set; }

    /// <summary>Phần đặt cọc trong <see cref="PaidAmount"/> (giữ dấu).</summary>
    public decimal DepositAmount { get; set; }

    /// <summary>Phần công nợ đối tác trong <see cref="PaidAmount"/> (giữ dấu).</summary>
    public decimal ReceivableAmount { get; set; }

    /// <summary>Tổng = Tổng tiền dịch vụ + Tổng tiền đã thu = số dư Folio toàn đơn (&gt; 0 khách còn phải trả, &lt; 0 khách đang dư). Tiền phòng dự kiến đã BỎ khỏi danh sách theo dev 2026-12-04.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Số dư Folio của đơn (VW-06 <c>Balance</c>, như GetMoneySummary B3); &gt; 0 = còn phải thu.</summary>
    public decimal FolioBalance { get; set; }

    /// <summary>Có phòng-đơn Booked nhận trong NGÀY HỆ THỐNG — dấu «Đến hôm nay» dưới mã (decisions #94.2).</summary>
    public bool IsArrivalToday { get; set; }

    /// <summary>Có phòng-đơn Checkin trả trong NGÀY HỆ THỐNG — dấu «Đi hôm nay» dưới mã.</summary>
    public bool IsDepartureToday { get; set; }

    /// <summary>Tên trạng thái (SRS, R-06-01-4) cho tệp xuất Excel danh sách.</summary>
    public string? StatusName { get; set; }
}
