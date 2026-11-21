using System.ComponentModel.DataAnnotations;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Đơn vị tính (MOD-01 · F-01-03) — danh mục DÙNG CHUNG đơn vị đo (Cái, Chai, Lon, Đêm, Giờ, Phần…) cho Quản trị viên; <see cref="Service"/> và <see cref="Product"/> của MOD-02 tham chiếu theo <c>Id</c> (R-01-03-6, BR-M01-008).
/// Bảng KHÔNG có <c>HotelId</c> (BR-M01-015, A-10).
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất vĩnh viễn, không phân biệt hoa thường — R-01-03-3/4); đổi Name khi còn tham chiếu phải được xác nhận (R-01-03-11/12); xoá THẬT khi không còn <see cref="Service"/> / <see cref="Product"/> tham chiếu (R-01-03-9, R-01-03-10).</para>
/// Phụ thuộc: <see cref="Service"/>, <see cref="Product"/> (chỉ đọc, để đếm <c>UnitId</c> — DC-12). Nguồn DDL: <c>_architecture/sql-table/Unit.sql</c>.
/// </summary>
[CategorySql(DtoTypeName = "MinUnitDTO")]   // categoryData.Units (module.yaml categoryData.sqlCache — R-01-03-7: giữ MỌI bản ghi, bên dùng tự ẩn Status = false)
public class Unit : IAggregateRoot
{
    /// <summary>Khoá chính (IDENTITY). Sắp mặc định giảm dần (R-01-03-18, BR-M01-040).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Mã đơn vị tính — duy nhất vĩnh viễn; chữ không dấu, chữ số, <c>_</c>, <c>-</c>; SỬA ĐƯỢC sau khi tạo (R-01-03-1/3/6, BR-M01-001/002/008/048).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên đơn vị tính — duy nhất vĩnh viễn, không phân biệt hoa thường; đổi khi còn tham chiếu phải có xác nhận (R-01-03-2/4/11, BR-M01-003/004/056).</summary>
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-01-03-7, BR-M01-009, A-60); mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo; dữ liệu nạp khởi tạo ghi 0 (= Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-01-03-15).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-01-03-15).</summary>
    public int? UpdatedUser { get; set; }
}
