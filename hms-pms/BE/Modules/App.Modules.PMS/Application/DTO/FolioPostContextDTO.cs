namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh các hộp ghi (M5, M8, M9, M10): ngày hệ thống làm <c>ExpectedDate</c>, cấu hình, danh sách dịch vụ đúng loại hộp, điều kiện mở nút của đơn (R-08-01-18) và số dư từng bill để hộp hiện «số dư hiện tại / sau khi ghi».</summary>
public class FolioPostContextDTO
{
    /// <summary>Ngày hệ thống (VW-01) — giao diện gửi lại làm <c>ExpectedDate</c>; trống khi chưa có.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>CF-08: số trang tối đa.</summary>
    public int MaxPage { get; set; }

    /// <summary>CF-43: số lượng tối đa của một dòng.</summary>
    public decimal MaxQuantity { get; set; }

    /// <summary>Dịch vụ chọn được theo loại hộp.</summary>
    // R88-OK: dịch vụ Sử dụng của khách sạn theo một loại hộp — danh sách chọn / số dư của hộp ghi, số lượng nhỏ do cấu hình hoặc một đơn, không phải con 1-N tăng theo thời gian.
    public List<FolioServiceOptionDTO> Services { get; set; } = [];

    /// <summary>Dịch vụ ghi ở chỗ khác — chỉ điền cho hộp «Thêm dịch vụ» (loại <c>service</c>); không nằm trong <see cref="Services"/> và không ghi được từ hộp này.</summary>
    // R88-OK: dịch vụ Sử dụng của khách sạn mang mã gán riêng / giảm giá — vài dòng do cấu hình, không phải con 1-N tăng theo thời gian.
    public List<FolioElsewhereServiceDTO> ElsewhereServices { get; set; } = [];

    /// <summary>Phòng-đơn của đơn (chọn phòng phát sinh / Folio đích).</summary>
    // R88-OK: phòng-đơn của MỘT đơn — danh sách chọn / số dư của hộp ghi, số lượng nhỏ do cấu hình hoặc một đơn, không phải con 1-N tăng theo thời gian.
    public List<FolioCardDTO> Rooms { get; set; } = [];

    /// <summary>Số dư từng bill có giao dịch (kể cả trang 100) — R-08-03-11.</summary>
    // R88-OK: bill có giao dịch của MỘT đơn — danh sách chọn / số dư của hộp ghi, số lượng nhỏ do cấu hình hoặc một đơn, không phải con 1-N tăng theo thời gian.
    public List<FolioBillDTO> Bills { get; set; } = [];

    /// <summary>Nút / hộp mở được (R-08-01-18 e, f): đơn còn phòng-đơn Giữ chỗ hoặc Đang ở, đã gán dịch vụ cần dùng, CF-29 Tắt (đền bù).</summary>
    public bool CanOpen { get; set; }

    /// <summary>Lý do khoá nút khi <see cref="CanOpen"/> = false (ví dụ «Khách sạn chưa cấu hình dịch vụ đền bù»).</summary>
    public string? BlockedReason { get; set; }

    /// <summary>Id dịch vụ gán <c>COMPENSATION</c> (hộp M8).</summary>
    public int? CompensationServiceId { get; set; }

    /// <summary>Đơn có đối tác khác Khách lẻ (mới ghi được công nợ đối tác — R-08-03-15).</summary>
    public bool HasNonDefaultPartner { get; set; }
}
