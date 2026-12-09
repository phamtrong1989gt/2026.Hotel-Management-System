namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng xem trước tiền phòng (M17; R-08-06-11, 12, 15, 21): số tiền do máy chủ tính bằng hàm thuế phí duy nhất; <see cref="RowCode"/> trống = hợp lệ.</summary>
public class FolioRoomChargeRowDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Mã phòng hiện tại.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Tầng của phòng.</summary>
    public int? FloorId { get; set; }

    /// <summary>Loại thuê (0 ngày · 1 giờ).</summary>
    public byte RentalType { get; set; }

    /// <summary>Folio đích theo DC-17 (null = sổ quỹ chung khi đơn bật AutoMoveToMain).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Giờ vào thực (trống thì giờ nhận dự kiến).</summary>
    public DateTime InTime { get; set; }

    /// <summary>Giờ ra tính tiền (biến thể giờ / về muộn); trống với biến thể khác.</summary>
    public DateTime? ChargedToTime { get; set; }

    /// <summary>Số phút đã tính (cắt giây) — biến thể giờ / phụ phí.</summary>
    public int? Minutes { get; set; }

    /// <summary>Số giờ tính do VW-08 trả.</summary>
    public int? ChargedHours { get; set; }

    /// <summary>Đơn giá (Quantity 1).</summary>
    public decimal? Price { get; set; }

    /// <summary>Giá đã gồm thuế phí (snapshot sẽ ghi).</summary>
    public bool IsNET { get; set; }

    /// <summary>Thuế.</summary>
    public decimal TotalTax { get; set; }

    /// <summary>Trước thuế phí (trống khi chưa có giá) — khối tiền giống bill (dev 2026-12-03).</summary>
    public decimal? TotalFirstTax { get; set; }

    /// <summary>Phí phục vụ.</summary>
    public decimal TotalService { get; set; }

    /// <summary>Thành tiền (Total).</summary>
    public decimal? Total { get; set; }

    /// <summary>Cơ sở giá VW-08: Day · Hour · EAL (biến thể ngày: trống).</summary>
    public string? PriceBasis { get; set; }

    /// <summary>Lưu ý VW-08 (VUOT_MOC_CAO_NHAT).</summary>
    public string? Notice { get; set; }

    /// <summary>Mã dòng: trống = hợp lệ · THIEU_GIA · THIEU_MOC_GIO · TRUNG · CHUA_CO_GIO_RA · PHONG_KHONG_CON_CHECKIN.</summary>
    public string? RowCode { get; set; }

    /// <summary>Thông điệp của mã dòng.</summary>
    public string? RowMessage { get; set; }

    /// <summary>Chọn được để Commit (hợp lệ, không trùng, không chỉ xem).</summary>
    public bool Selectable { get; set; }
}
