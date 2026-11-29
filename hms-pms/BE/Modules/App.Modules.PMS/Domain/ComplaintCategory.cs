using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại khiếu nại (MOD-01 · F-01-06) — danh mục của MỘT khách sạn (A-97): loại khiếu nại cho Quản trị viên; <see cref="Complaint"/> của MOD-13 tham chiếu theo <c>Id</c> (<c>Complaint.ComplaintCategoryId</c>, R-01-06-6, BR-M01-008).
/// Entity THEO KHÁCH SẠN (A-84, A-97): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến sau khi tạo (R-01-06-14).
/// KHÔNG có dữ liệu khởi tạo (R-01-06-11, BR-M01-041): khách sạn chưa có loại Sử dụng nào thì MOD-13 chưa ghi được khiếu nại ở khách sạn đó.
/// <see cref="Status"/> ở đây là cờ phân loại Sử dụng / Ngừng sử dụng, KHÔNG phải trạng thái xử lý khiếu nại (<c>Complaint.Status</c> = <see cref="EComplaintStatus"/> thuộc MOD-13) — không có máy trạng thái.
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất vĩnh viễn TRONG khách sạn, không phân biệt hoa thường — R-01-06-3/4); xoá THẬT khi không còn <see cref="Complaint"/> của khách sạn tham chiếu (R-01-06-9, R-01-06-10); xuất / nhập Excel và thao tác hàng loạt (R-01-06-16…20).</para>
/// Phụ thuộc: <see cref="Complaint"/> (chỉ đọc, để đếm <c>ComplaintCategoryId</c> — DC-12). Nguồn DDL: <c>_architecture/sql-table/ComplaintCategory.sql</c>.
/// </summary>
public class ComplaintCategory : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY). Sắp mặc định giảm dần (R-01-06-15, BR-M01-040).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu bản ghi (A-97) — repository đặt từ ngữ cảnh khi thêm (client không gửi, A-83), bất biến sau khi tạo (R-01-06-14).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã loại khiếu nại — duy nhất vĩnh viễn theo khách sạn; chữ không dấu, chữ số, <c>_</c>, <c>-</c>; SỬA ĐƯỢC sau khi tạo (R-01-06-1/3/6, BR-M01-001/002/008/048).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại khiếu nại — duy nhất vĩnh viễn theo khách sạn, không phân biệt hoa thường (R-01-06-2/4, BR-M01-003/004); tối đa 200 ký tự.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-01-06-7, BR-M01-009, A-60); mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo; dữ liệu nạp khởi tạo ghi 0 (= Hệ thống; module này không có dữ liệu nạp).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-01-06-12).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-01-06-12).</summary>
    public int? UpdatedUser { get; set; }
}
