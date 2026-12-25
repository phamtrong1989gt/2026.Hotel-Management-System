using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch của đơn ở tab «Giao dịch» CHỈ XEM — số tiền CÓ DẤU như sổ (dịch vụ dương, thanh toán âm).</summary>
public class ReservationTransactionDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Folio: 0 = sổ quỹ chung, số khác = Id phòng-đơn.</summary>
    public int FolioKey { get; set; }

    /// <summary>Phòng-đơn được đính khoản tiền (trống = chưa gắn phòng).</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Trang (bill); 100 = đã huỷ.</summary>
    public int Page { get; set; }

    /// <summary>0 dịch vụ · 1 thanh toán.</summary>
    public byte Nature { get; set; }

    /// <summary>0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác (trống với dịch vụ).</summary>
    public byte? PaymentKind { get; set; }

    /// <summary>Tên dịch vụ / phương thức đã chép lúc ghi.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Mã tham chiếu.</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá.</summary>
    public decimal Price { get; set; }

    /// <summary>Chiết khấu thực áp dụng.</summary>
    public decimal Discount { get; set; }

    /// <summary>Phí phục vụ + thuế.</summary>
    public decimal TaxFee { get; set; }

    /// <summary>Thuế suất (%) đã chép lúc ghi — tab chỉ ghi phần trăm, số tiền xem ở Màn Folio (dev 2026-12-25).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Tỷ lệ phí phục vụ (%) đã chép lúc ghi.</summary>
    public decimal ServiceRate { get; set; }

    /// <summary>Thành tiền có dấu.</summary>
    public decimal Total { get; set; }

    /// <summary>Đã huỷ (trang 100) — không vào tổng.</summary>
    public bool IsCancelled { get; set; }

    /// <summary>Ngày hệ thống ghi.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Giờ ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người ghi (Id).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người ghi (tên — điền bằng IUserMappingService).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }
}
