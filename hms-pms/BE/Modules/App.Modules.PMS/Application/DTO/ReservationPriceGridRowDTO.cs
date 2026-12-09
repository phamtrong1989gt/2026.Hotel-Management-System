using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng (phòng-đơn) của lưới giá (<see cref="ReservationPriceGridDTO"/>).</summary>
public class ReservationPriceGridRowDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Phòng đã xếp (trống = chưa xếp).</summary>
    public int? RoomId { get; set; }

    /// <summary>Mã phòng đã xếp.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Trạng thái phòng-đơn (0 NoShow · 1 Booked · 2 Cancel · 3 Checkin · 4 Checkout).</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Hình thức thuê (0 ngày · 1 giờ).</summary>
    public ERentalType RentalType { get; set; }

    /// <summary>Giờ nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Giờ trả.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Nguồn giá cho đêm THÊM về sau (kéo dài / bù lúc Check-in): true = bảng giá, false = giá tay một giá của phòng-đơn (decisions #86).</summary>
    public bool IsDefaultPrice { get; set; }

    /// <summary>Có ít nhất một đêm hiệu lực giá nhập tay (pill «Giá tay» của dòng).</summary>
    public bool HasManualNights { get; set; }

    /// <summary>Số dư Folio của phòng-đơn (VW-06 — Folio có <c>FolioReservationRoomId</c> = phòng-đơn); null khi chưa đọc được.</summary>
    public decimal? FolioBalance { get; set; }

    /// <summary>(#113) «Tiền DV» của phòng-đơn — như <see cref="ReservationRoomDTO.FolioCharges"/>; null khi chưa đọc được.</summary>
    public decimal? FolioCharges { get; set; }

    /// <summary>(#113) «Đã TT» của phòng-đơn (số dương = đã thu ròng) — như <see cref="ReservationRoomDTO.FolioPaid"/>; null khi chưa đọc được.</summary>
    public decimal? FolioPaid { get; set; }

    /// <summary>(#113) Phần tiền phòng đã ghi trong <see cref="FolioCharges"/> — như <see cref="ReservationRoomDTO.FolioRoomPosted"/>; null khi chưa đọc được.</summary>
    public decimal? FolioRoomPosted { get; set; }

    /// <summary>Dấu phiên bản <c>UpdatedDate</c> — gửi lại ở <c>items[].expectedUpdatedDate</c> của EditRoomPrices.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Khoá CẢ dòng: <c>NONE</c> · <c>FINAL</c> (phòng-đơn nhóm cuối Checkout / Cancel / NoShow) · <c>HOURLY</c> (thuê giờ — giá tính khi Check-out, không có ô đêm).</summary>
    public string RowLockReason { get; set; } = "NONE";

    /// <summary>Có ít nhất một ô sửa được (<c>lockReason</c> = NONE).</summary>
    public bool Editable { get; set; }

    /// <summary>Ô từng đêm hiệu lực của phòng-đơn (ngày tăng dần; đêm bị cắt KHÔNG có — R-06-01-15).</summary>
    public List<ReservationPriceGridCellDTO> Cells { get; set; } = [];

    /// <summary>Tổng giá các đêm hiệu lực của dòng.</summary>
    public decimal RowTotal { get; set; }
}
