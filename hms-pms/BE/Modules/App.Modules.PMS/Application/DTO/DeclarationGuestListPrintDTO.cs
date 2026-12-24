namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu bản in danh sách khách lưu trú (M16 — R-07-07-29): đầu in + mọi dòng; trình duyệt in, máy chủ KHÔNG dựng PDF.</summary>
public class DeclarationGuestListPrintDTO
{
    /// <summary>Tên khách sạn.</summary>
    public string? HotelName { get; set; }

    /// <summary>Địa chỉ khách sạn.</summary>
    public string? HotelAddress { get; set; }

    /// <summary>Mã số thuế.</summary>
    public string? HotelTaxCode { get; set; }

    /// <summary>Từ ngày.</summary>
    public DateOnly FromDate { get; set; }

    /// <summary>Đến ngày.</summary>
    public DateOnly ToDate { get; set; }

    /// <summary>Thời điểm lập.</summary>
    public DateTime PrintedAt { get; set; }

    /// <summary>Người lập bản in = người đang đăng nhập.</summary>
    public string? PreparedBy { get; set; }

    /// <summary>Mọi dòng theo thứ tự R-07-07-9.</summary>
    public List<DeclarationGuestListRowDTO> Rows { get; set; } = [];
}
