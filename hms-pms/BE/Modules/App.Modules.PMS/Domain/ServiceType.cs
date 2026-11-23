using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Loại dịch vụ của MỘT khách sạn (MOD-02 · F-02-09; module #13 ServiceType) — Phòng, Minibar, Thanh toán tiền, Đặt cọc, Hoàn tiền… Loại quyết định <see cref="Nature"/> (Doanh thu / Thanh toán), việc mọi dịch vụ thuộc loại có BẮT BUỘC gắn phòng hay không
/// (<see cref="RequireRoom"/>) và, với loại Thanh toán, dấu của số tiền (<see cref="PaymentKind"/>) (R-02-09-8…10). Ba thuộc tính đó KHOÁ khi <see cref="Service"/> đã tham chiếu loại (<c>Service.ServiceTypeId</c>, R-02-09-12/13, DC-12).
/// <para>Entity THEO KHÁCH SẠN (A-10): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c> (H1, A-84); KHÔNG <c>[CategorySql]</c> / cache danh mục (cache lõi theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo — A-84 mục 3).
/// <see cref="HotelId"/> do máy chủ đặt từ ngữ cảnh khách sạn của vai trò (A-83), bất biến sau khi tạo (R-02-09-1, BR-M02-002). Mã và Tên duy nhất VĨNH VIỄN theo <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c>, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (R-02-09-4/5/6).
/// KHÔNG có bảng nhóm dịch vụ (R-02-09-14) và KHÔNG có dữ liệu khởi tạo (R-02-09-23).</para>
/// Phụ thuộc: <see cref="Service"/> (chỉ đọc, để đếm <c>ServiceTypeId</c> — DC-12). Nguồn DDL: <c>_architecture/sql-table/ServiceType.sql</c> (CHECK <c>CK_ServiceType_Nature</c>, <c>CK_ServiceType_PaymentKind</c>).
/// </summary>
public class ServiceType : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn sở hữu (A-10, R-02-09-1) — repository đặt từ ngữ cảnh khách sạn, giá trị client bỏ; bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã loại dịch vụ — bắt buộc, ≤ 50, đã bỏ khoảng trắng đầu / cuối; duy nhất vĩnh viễn trong khách sạn, không phân biệt hoa thường (R-02-09-2/4, BR-M02-005/151); SỬA ĐƯỢC sau khi tạo. Sắp mặc định tăng dần (R-02-09-22).</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại dịch vụ — bắt buộc, ≤ 200; duy nhất vĩnh viễn trong khách sạn, không phân biệt hoa thường (R-02-09-3/5, BR-M02-006/151).</summary>
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Bản chất: Doanh thu (0) / Thanh toán (1) — bắt buộc, KHÔNG mặc định; KHOÁ khi đã có dịch vụ (R-02-09-8/12, BR-M02-056; CHECK <c>CK_ServiceType_Nature</c>).</summary>
    public EServiceTypeNature Nature { get; set; }

    /// <summary>Mọi giao dịch của loại này có BẮT BUỘC gắn phòng không — chọn Có / Không, KHÔNG điền sẵn ở máy chủ; KHOÁ khi đã có dịch vụ (R-02-09-9/12, BR-M02-056/154).</summary>
    public bool RequireRoom { get; set; }

    /// <summary>Dấu thanh toán của loại Thanh toán — BẮT BUỘC ∈ {0..3} khi <see cref="Nature"/> = Payment, PHẢI trống (NULL) khi Revenue (R-02-09-10, BR-M02-057, A-62; CHECK <c>CK_ServiceType_PaymentKind</c>); KHOÁ khi đã có dịch vụ (R-02-09-12).</summary>
    public EServiceTypePaymentKind? PaymentKind { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — phân loại, KHÔNG vòng đời; mặc định bật khi THÊM (R-02-09-15, BR-M02-009, A-60).</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59) — máy chủ điền khi tạo (R-02-09-20).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — người đang đăng nhập.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>
/// Bản chất loại dịch vụ (<c>tinyint</c>, DDL <c>ServiceType.Nature</c>; enums.md ghi <c>EServiceNature</c> — đổi tên theo spec-lint R5 «E{Entity}{Concept}», DEVIATION D1 của PRD). Khoá categoryData tự suy: <c>ServiceTypeNatures</c> (R63).
/// </summary>
[CategoryEnum]
public enum EServiceTypeNature : byte
{
    /// <summary>Dịch vụ khách dùng — ghi doanh thu (Phòng, Minibar…).</summary>
    [Display(Name = "Doanh thu")]
    Revenue = 0,

    /// <summary>Thanh toán — tiền khách trả / hoàn / cọc / ghi công nợ đối tác (kèm <see cref="EServiceTypePaymentKind"/>).</summary>
    [Display(Name = "Thanh toán")]
    Payment = 1,
}

/// <summary>
/// Dấu thanh toán của loại Thanh toán (<c>tinyint NULL</c>, DDL <c>ServiceType.PaymentKind</c>; enums.md ghi <c>EPaymentKind</c> — đổi tên theo R5, DEVIATION D1). Giá trị mới CHỈ thêm ở CUỐI, không đổi số cũ (R-02-09-11).
/// Khoá categoryData tự suy: <c>ServiceTypePaymentKinds</c> (R63).
/// </summary>
[CategoryEnum]
public enum EServiceTypePaymentKind : byte
{
    /// <summary>Thanh toán (khách trả tiền).</summary>
    [Display(Name = "Thanh toán")]
    Payment = 0,

    /// <summary>Đặt cọc.</summary>
    [Display(Name = "Đặt cọc")]
    Deposit = 1,

    /// <summary>Hoàn tiền.</summary>
    [Display(Name = "Hoàn tiền")]
    Refund = 2,

    /// <summary>Ghi công nợ đối tác.</summary>
    [Display(Name = "Ghi công nợ đối tác")]
    Receivable = 3,
}
