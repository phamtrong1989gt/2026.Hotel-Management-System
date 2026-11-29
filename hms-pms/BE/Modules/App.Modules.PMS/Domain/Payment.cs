using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hình thức thanh toán (MOD-01 · F-01-07, module <c>PaymentMethod</c> — D-02: tên module = controller ≠ entity gốc) — danh mục của MỘT khách sạn (A-97): các hình thức (Tiền mặt, Chuyển khoản, Thẻ…) chọn khi tạo đơn đặt phòng, chỉ là NHÃN tham khảo (R-01-07-10);
/// <see cref="Reservation"/> của MOD-06 tham chiếu theo <c>Id</c> (<c>Reservation.PaymentId</c>, R-01-07-6, BR-M01-008).
/// Entity THEO KHÁCH SẠN (A-84, A-97): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến sau khi tạo (R-01-07-16).
/// "Payment" ở đây là NHÃN hình thức thanh toán, KHÔNG phải giao dịch / công nợ — không có máy trạng thái.
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất vĩnh viễn TRONG khách sạn, không phân biệt hoa thường — R-01-07-3/4); xoá THẬT khi không còn <see cref="Reservation"/> của khách sạn tham chiếu (R-01-07-9, R-01-07-11); xuất / nhập Excel và thao tác hàng loạt (R-01-07-19…23).</para>
/// Phụ thuộc: <see cref="Reservation"/> (chỉ đọc, để đếm <c>PaymentId</c> — DC-12). Nguồn DDL: <c>_architecture/sql-table/Payment.sql</c>.
/// </summary>
public class Payment : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY). Sắp mặc định giảm dần (R-01-07-17, BR-M01-040).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu bản ghi (A-97) — repository đặt từ ngữ cảnh khi thêm (client không gửi, A-83), bất biến sau khi tạo (R-01-07-16).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã hình thức thanh toán — duy nhất vĩnh viễn theo khách sạn; chữ không dấu, chữ số, <c>_</c>, <c>-</c>; SỬA ĐƯỢC sau khi tạo (R-01-07-1/3/6, BR-M01-001/002/008/048).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên hình thức thanh toán — duy nhất vĩnh viễn theo khách sạn, không phân biệt hoa thường (R-01-07-2/4, BR-M01-003/004); tối đa 200 ký tự.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-01-07-7, BR-M01-009, A-60); mặc định bật. Giá trị KHÔNG điều khiển logic (R-01-07-10).</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo; dữ liệu nạp khởi tạo ghi 0 (= Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-01-07-14).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-01-07-14).</summary>
    public int? UpdatedUser { get; set; }
}
