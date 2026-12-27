namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng giao dịch CHIẾU CỘT mà báo cáo doanh thu đọc từ <c>Transaction</c> (VW-05 — lọc khách sạn + khoảng <c>DateSystem</c> ở CSDL, chỉ các cột báo cáo cần; R-15-02-20). Không lưu, không trả ra API.
/// </summary>
public sealed class RevenueReportTxRow
{
    public int Id { get; init; }
    public DateTime DateSystem { get; init; }
    public int ReservationId { get; init; }
    public int? FolioReservationRoomId { get; init; }
    public int? RoomId { get; init; }
    public int ServiceId { get; init; }
    public string? BindingCode { get; init; }
    public bool IsDiscountTrans { get; init; }
    public byte Nature { get; init; }
    public byte? PaymentKind { get; init; }
    public bool IsCash { get; init; }
    public bool HasRealCash { get; init; }
    public int Page { get; init; }
    public decimal Quantity { get; init; }
    public decimal TaxRate { get; init; }
    public decimal TotalFirstTax { get; init; }
    public decimal TotalService { get; init; }
    public decimal TotalTax { get; init; }
    public decimal Total { get; init; }
    public int? ShiftId { get; init; }
    public int CreatedUser { get; init; }
    public byte? ReferentType { get; init; }
    public byte? PostMode { get; init; }

    /// <summary>Phòng-đơn phát sinh dịch vụ.</summary>
    public int? UseReservationRoomId { get; init; }

    /// <summary>Tiền phòng của loại phòng Không lưu trú (A-238) — đứng ngoài Doanh thu phòng; lớp đọc gắn sau khi đọc (<see cref="NonLodgingRooms"/>).</summary>
    public bool IsNonLodging { get; set; }
}
