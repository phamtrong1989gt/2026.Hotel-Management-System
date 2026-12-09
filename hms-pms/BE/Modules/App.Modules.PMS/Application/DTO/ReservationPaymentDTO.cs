using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch thanh toán / đặt cọc / hoàn tiền / công nợ của đơn (bảng tab Thanh toán CHỈ XEM).</summary>
public class ReservationPaymentDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Ngày hệ thống ghi.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Giờ ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>PaymentKind: 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác.</summary>
    public byte Kind { get; set; }

    /// <summary>Phương thức (tên dịch vụ đã chép lúc ghi).</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Folio (trống = sổ quỹ chung MAIN).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Nhãn Folio: «Sổ quỹ chung» · «Phòng 301» · «Phòng-đơn 1021» (chưa xếp phòng).</summary>
    public string FolioLabel { get; set; } = string.Empty;

    /// <summary>Trang (bill); 100 = đã huỷ.</summary>
    public int Page { get; set; }

    /// <summary>Mã tham chiếu.</summary>
    public string? PaymentRef { get; set; }

    /// <summary>Số tiền DƯƠNG theo loại người dùng đã nhập (Hoàn tiền: giao diện hiện «−»).</summary>
    public decimal Amount { get; set; }

    /// <summary>Thành tiền CÓ DẤU như sổ (âm = giảm số dư).</summary>
    public decimal Total { get; set; }

    /// <summary>Đã huỷ (trang 100) — không vào tổng.</summary>
    public bool IsCancelled { get; set; }

    /// <summary>Người ghi (Id).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người ghi (tên — điền bằng IUserMappingService).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }
}
