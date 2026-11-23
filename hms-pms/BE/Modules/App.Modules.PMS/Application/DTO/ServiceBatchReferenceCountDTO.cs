namespace App.Modules.PMS.Application.DTO;

/// <summary>Số tham chiếu của MỘT dòng trong lô «Đặt Ngừng sử dụng» (hộp xác nhận hàng loạt — recipe B24) — chỉ dòng ĐANG Sử dụng có số đếm &gt; 0.</summary>
public class ServiceBatchReferenceCountDTO
{
    /// <summary>Id dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi tham chiếu (giao dịch + phiếu thu đối tác + dòng gán).</summary>
    public int Count { get; set; }

    /// <summary>Số tham chiếu CHẶN Ngừng sử dụng (dòng gán cấu hình; R-02-10-36) — &gt; 0 ⇒ dòng sẽ bị máy chủ chặn BOUND_TO_CONFIG.</summary>
    public int ActiveCount { get; set; }

    /// <summary>Mã cấu hình đang giữ dịch vụ (nếu có).</summary>
    public string? BindingCode { get; set; }
}
