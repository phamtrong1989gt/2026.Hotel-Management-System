namespace App.Modules.PMS.Application;

/// <summary>Giao dịch đã chiếu cột ở CSDL (VW-05) — chỉ cột báo cáo vận hành cần (R-15-07-11…19, R-15-10-8, R-15-12-9…18).</summary>
public sealed class OperationsReportTxRow
{
    /// <summary>Id giao dịch.</summary>
    public int Id { get; init; }

    /// <summary>Ngày kinh doanh.</summary>
    public DateTime DateSystem { get; init; }

    /// <summary>Dịch vụ.</summary>
    public int ServiceId { get; init; }

    /// <summary>Mã gán đã chép lúc ghi.</summary>
    public string? BindingCode { get; init; }

    /// <summary>Giảm giá toàn đơn.</summary>
    public bool IsDiscountTrans { get; init; }

    /// <summary>0 Revenue · 1 Payment.</summary>
    public byte Nature { get; init; }

    /// <summary>Trang (100 = đã huỷ).</summary>
    public int Page { get; init; }

    /// <summary>Loại tham chiếu (2 = Edit).</summary>
    public byte? ReferentType { get; init; }

    /// <summary>Cách ghi (1 = Adjustment).</summary>
    public byte? PostMode { get; init; }

    /// <summary>Mức thuế (chữ ký đọc lặp).</summary>
    public decimal TaxRate { get; init; }

    /// <summary>Doanh thu thuần.</summary>
    public decimal TotalFirstTax { get; init; }

    /// <summary>Phí dịch vụ.</summary>
    public decimal TotalService { get; init; }

    /// <summary>Thuế.</summary>
    public decimal TotalTax { get; init; }

    /// <summary>Tổng cộng (số chính — D83).</summary>
    public decimal Total { get; init; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; init; }

    /// <summary>Phòng-đơn phát sinh dịch vụ.</summary>
    public int? UseReservationRoomId { get; init; }

    /// <summary>Tiền phòng của loại phòng Không lưu trú (A-238) — đứng ngoài Doanh thu phòng; lớp đọc gắn sau khi đọc (<see cref="NonLodgingRooms"/>).</summary>
    public bool IsNonLodging { get; set; }
}
