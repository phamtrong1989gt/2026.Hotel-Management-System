namespace App.Modules.PMS.Application.DTO;

/// <summary>Thông tin khách của một bill (M3; R-08-01-21): <c>HasRow</c> false = bill chưa có dòng (các ô trống, không tạo dòng khi chỉ xem); <c>Version</c> = <c>UpdatedDate ?? CreatedDate</c> làm <c>ExpectedUpdatedDate</c> (R-08-01-25).</summary>
public class FolioPageInfoDTO
{
    /// <summary>Bill đã có dòng.</summary>
    public bool HasRow { get; set; }

    /// <summary>Id đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn của Folio; trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang (bill).</summary>
    public int Page { get; set; }

    /// <summary>Tên người nhận.</summary>
    public string? ReceiverName { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? ReceiverAddress { get; set; }

    /// <summary>Mã số thuế.</summary>
    public string? ReceiverTaxCode { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? ReceiverPhone { get; set; }

    /// <summary>Email.</summary>
    public string? ReceiverEmail { get; set; }

    /// <summary>Ghi chú của bill.</summary>
    public string? Note { get; set; }

    /// <summary>Phiên bản so sánh: <c>UpdatedDate ?? CreatedDate</c>; trống khi chưa có dòng.</summary>
    public DateTime? Version { get; set; }

    /// <summary>Cảnh báo mềm mã số thuế không đủ 10 / 13 chữ số (R-08-01-23); vẫn lưu.</summary>
    public string? TaxCodeWarning { get; set; }

    /// <summary>Folio của bill đã đóng sổ (hộp chỉ xem — R-08-01-24).</summary>
    public bool IsReadOnly { get; set; }
}
