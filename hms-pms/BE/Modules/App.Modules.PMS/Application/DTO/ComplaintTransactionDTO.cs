namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch đền bù / hoàn tiền đọc qua VW-05 (R-13-02-23 / 30, R-13-03-24): khối Đền bù / Hoàn tiền và danh sách để gắn.</summary>
public class ComplaintTransactionDTO
{
    /// <summary>Mã giao dịch.</summary>
    public int Id { get; set; }

    /// <summary>Tên dịch vụ.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Số tiền = giá trị tuyệt đối Total.</summary>
    public decimal Amount { get; set; }

    /// <summary>Folio (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill).</summary>
    public int Page { get; set; }

    /// <summary>Phòng-đơn phát sinh.</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Số phòng của phòng phát sinh.</summary>
    public string? UseRoomCode { get; set; }

    /// <summary>Ngày hệ thống ghi.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Ghi chú / lý do ghi.</summary>
    public string? Note { get; set; }

    /// <summary>Người ghi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người ghi.</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Đã huỷ (trang 100 có giao dịch đảo dấu).</summary>
    public bool IsCancelled { get; set; }
}
