using System.ComponentModel.DataAnnotations;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Nguồn đặt phòng (MOD-01 · F-01-04) — danh mục DÙNG CHUNG nguồn đặt phòng (Trực tiếp, Điện thoại, Website, OTA…) cho Quản trị viên; <see cref="Reservation"/> của MOD-06 tham chiếu theo <c>Id</c> (<c>Reservation.BookingStatusId</c>, R-01-04-6, BR-M01-008).
/// Bảng KHÔNG có <c>HotelId</c> (BR-M01-015, A-10). "BookingStatus" ở đây là NGUỒN đặt phòng (nhãn tham khảo, R-01-04-10), KHÔNG phải trạng thái đơn — không có máy trạng thái.
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất vĩnh viễn, không phân biệt hoa thường — R-01-04-3/4); xoá THẬT khi không còn <see cref="Reservation"/> tham chiếu (R-01-04-9, R-01-04-11); xuất / nhập Excel và thao tác hàng loạt (R-01-04-18…22).</para>
/// Phụ thuộc: <see cref="Reservation"/> (chỉ đọc, để đếm <c>BookingStatusId</c> — DC-12). Nguồn DDL: <c>_architecture/sql-table/BookingStatus.sql</c>.
/// </summary>
[CategorySql(DtoTypeName = "MinBookingStatusDTO")]   // categoryData.BookingStatuses (module.yaml categoryData.sqlCache — R-01-04-7: giữ MỌI bản ghi, bên dùng tự ẩn Status = false)
public class BookingStatus : IAggregateRoot
{
    /// <summary>Khoá chính (IDENTITY). Sắp mặc định giảm dần (R-01-04-16, BR-M01-040).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Mã nguồn đặt phòng — duy nhất vĩnh viễn; chữ không dấu, chữ số, <c>_</c>, <c>-</c>; SỬA ĐƯỢC sau khi tạo (R-01-04-1/3/6, BR-M01-001/002/008/048).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nguồn đặt phòng — duy nhất vĩnh viễn, không phân biệt hoa thường (R-01-04-2/4, BR-M01-003/004); tối đa 200 ký tự.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-01-04-7, BR-M01-009, A-60); mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo; dữ liệu nạp khởi tạo ghi 0 (= Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-01-04-13).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-01-04-13).</summary>
    public int? UpdatedUser { get; set; }
}
