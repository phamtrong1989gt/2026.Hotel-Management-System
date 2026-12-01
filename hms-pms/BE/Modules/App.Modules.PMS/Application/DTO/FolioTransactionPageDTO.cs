namespace App.Modules.PMS.Application.DTO;

/// <summary>Một trang của bảng giao dịch (R-08-01-10, 11): các dòng của trang hiện tại kèm TỔNG số dòng khớp bộ lọc và dòng tiêu đề nhóm theo loại dịch vụ tính trên MỌI giao dịch khớp bộ lọc (không chỉ trang đang xem).</summary>
public class FolioTransactionPageDTO
{
    /// <summary>Các dòng của trang (xếp theo loại dịch vụ rồi <c>Id</c> tăng dần).</summary>
    public List<FolioTransactionDTO> Rows { get; set; } = [];

    /// <summary>Tổng số dòng khớp bộ lọc.</summary>
    public int Total { get; set; }

    /// <summary>Trang hiện tại (từ 1).</summary>
    public int PageIndex { get; set; }

    /// <summary>Số dòng mỗi trang.</summary>
    public int PageSize { get; set; }

    /// <summary>Dòng tiêu đề nhóm: tên loại, số giao dịch, tổng <c>Total</c> trên toàn bộ tập khớp.</summary>
    public List<FolioServiceTypeTotalDTO> Groups { get; set; } = [];

    /// <summary>«Tổng giảm giá toàn đơn (bill đang chọn)» — R-08-01-14: tổng <c>Total</c> giao dịch <c>IsDiscountTrans</c> chưa huỷ, không ở trang 100, của Folio và trang đang chọn.</summary>
    public decimal DiscountTotal { get; set; }
}
