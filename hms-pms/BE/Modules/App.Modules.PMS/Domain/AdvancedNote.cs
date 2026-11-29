using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ghi chú nâng cao (MOD-01 · F-01-05, module #4 AdvancedNote) — danh mục của MỘT khách sạn (A-97) gồm nhãn ghi chú gắn vào phòng của khách sạn đó (ví dụ «Phòng hướng biển», «Cần dọn kỹ») cho Quản trị viên; <see cref="RoomAdvancedNote"/> của MOD-02 tham chiếu theo <c>Id</c>
/// (<c>RoomAdvancedNote.AdvancedNoteId</c>, R-01-05-6, BR-M01-008) và phòng chỉ gắn được nhãn CÙNG khách sạn (R-01-05-18).
/// Entity THEO KHÁCH SẠN (A-84, A-97): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến sau khi tạo (R-01-05-17).
/// <para>Luồng chính: thêm / sửa (Code, Name duy nhất vĩnh viễn TRONG khách sạn, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng — R-01-05-3/4; <see cref="Type"/> cho TRỐNG = «Chưa phân loại»); xoá THẬT khi không còn <see cref="RoomAdvancedNote"/> tham chiếu (R-01-05-9, R-01-05-11);
/// thao tác hàng loạt (R-01-05-21…23). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22), KHÔNG dữ liệu khởi tạo (R-01-05-14).</para>
/// Phụ thuộc: <see cref="RoomAdvancedNote"/> (chỉ đọc, để đếm <c>AdvancedNoteId</c> — DC-12). Nguồn DDL: <c>_architecture/sql-table/AdvancedNote.sql</c> (CHECK <c>CK_AdvancedNote_Type</c>, <c>CK_AdvancedNote_Code</c>, <c>CK_AdvancedNote_Name</c>).
/// </summary>
public class AdvancedNote : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY). Sắp mặc định giảm dần (R-01-05-18, BR-M01-040).</summary>
    [SearchDefaultSort(order: 1, direction: "desc")]
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu bản ghi (A-97) — repository đặt từ ngữ cảnh khi thêm (client không gửi, A-83), bất biến sau khi tạo (R-01-05-17).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã ghi chú nâng cao — duy nhất vĩnh viễn theo khách sạn; chữ không dấu, chữ số, <c>_</c>, <c>-</c>; SỬA ĐƯỢC sau khi tạo (R-01-05-1/3/6, BR-M01-001/002/008/048).</summary>
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên ghi chú nâng cao — duy nhất vĩnh viễn theo khách sạn, không phân biệt hoa thường (R-01-05-2/4, BR-M01-003/004); tối đa 200 ký tự.</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Loại ghi chú — KHÔNG bắt buộc, KHÔNG mặc định: <c>null</c> = «Chưa phân loại», 0 = Khách thấy được, 1 = Chỉ nhân viên thấy (R-01-05-10, BR-M01-026; CHECK <c>CK_AdvancedNote_Type</c>).
    /// Giai đoạn 1 MOD-01 chỉ LƯU và CÔNG BỐ Loại, không tự ẩn / hiện nhãn theo Loại.
    /// </summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời (R-01-05-7, BR-M01-009, A-60); mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập khi ứng dụng tạo; dữ liệu nạp ghi 0 (module này không có dữ liệu nạp).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (R-01-05-15).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu (R-01-05-15).</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>
/// Loại ghi chú nâng cao (<c>tinyint NULL</c>, DDL <c>AdvancedNote.Type</c>; enums.md ghi <c>EAdvancedNoteType</c>, tên đúng quy tắc R5). Giá trị TRỐNG (NULL) = «Chưa phân loại» KHÔNG phải thành viên enum (module.yaml notes.unclassified).
/// Giai đoạn 1 chưa có màn hình nào cho khách dùng giá trị này (R-01-05-10). Khoá categoryData tự suy: <c>AdvancedNoteTypes</c> (R63); giá trị mới chỉ thêm ở CUỐI, không đổi số cũ.
/// </summary>
[CategoryEnum]
public enum EAdvancedNoteType : byte
{
    /// <summary>Khách thấy được (0).</summary>
    [Display(Name = "Khách thấy được")]
    GuestFacing = 0,

    /// <summary>Chỉ nhân viên thấy (1).</summary>
    [Display(Name = "Chỉ nhân viên thấy")]
    InternalOnly = 1,
}
