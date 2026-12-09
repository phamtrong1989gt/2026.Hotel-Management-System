namespace App.Modules.PMS.Application;

/// <summary>
/// Chỗ ĐĂNG KÝ vào GATE-11 (MOD-03 làm chủ — R-03-05-5, EP-12): module chủ dữ liệu (MOD-06 phòng-đơn, MOD-07 khai báo lưu trú, MOD-09 hoá đơn nháp, MOD-13 khiếu nại) cài giao diện này TRONG module của mình
/// và đăng ký DI (<c>AddScoped&lt;ICustomerGateCheck, …&gt;()</c>) — thêm kiểm KHÔNG sửa luồng của MOD-03. Kiểm CHỈ ĐỌC, chỉ truy vấn theo mã khách kèm <see cref="CustomerGateRequest.HotelId"/>;
/// vướng KHÔNG chứa dữ liệu cá nhân (họ tên, giấy tờ…) — chỉ mã, câu cố định và mã bản ghi.
/// </summary>
public interface ICustomerGateCheck
{
    /// <summary>Mã nguồn (vd «MOD-13») — dùng cho cờ cắt và thứ tự chạy.</summary>
    string Source { get; }

    /// <summary>
    /// Hàm làm gì: kiểm điều kiện của module mình cho (các) khách của lời gọi. Tham số: <paramref name="request"/> — thao tác, khách sạn, mã khách; <paramref name="ct"/> — token huỷ (cổng huỷ khi quá CF-31).
    /// Trả về: vướng + cờ cắt. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="request">Lời gọi cổng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả kiểm.</returns>
    Task<CustomerGateCheckResult> CheckAsync(CustomerGateRequest request, CancellationToken ct);
}
