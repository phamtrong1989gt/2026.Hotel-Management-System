namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phần (một trang / bill) của Phiếu thanh toán: thông tin khách riêng của trang (nếu có), dòng dịch vụ, dòng thanh toán và các số cuối của trang (R-08-07-7…9).</summary>
public class FolioReceiptSectionDTO
{
    /// <summary>Trang (bill).</summary>
    public int Page { get; set; }

    /// <summary>Thông tin khách nhập tay của bill; trống khi bill chưa nhập — KHÔNG in phần này (R-08-07-7).</summary>
    public FolioReceiptInfoDTO? Info { get; set; }

    /// <summary>Bảng «Dịch vụ đã sử dụng» theo ngày hệ thống. // R88-OK: các dòng của MỘT bill, tính để in.</summary>
    public List<FolioReceiptLineDTO> Lines { get; set; } = [];

    /// <summary>Bảng «Thanh toán» theo ngày hệ thống. // R88-OK: các dòng của MỘT bill, tính để in.</summary>
    public List<FolioReceiptPaymentDTO> Payments { get; set; } = [];

    /// <summary>Phần tổng của trang (dòng bằng 0 đã bỏ, trừ «Còn phải trả»). // R88-OK: tối đa tám dòng.</summary>
    public List<FolioReceiptTotalDTO> Totals { get; set; } = [];
}
