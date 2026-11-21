using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Slice interface — bề mặt <c>DbSet</c> của module PMS (default impl — <c>OperationalContext</c> không phải khai DbSet). Mỗi entity một dòng dưới đây.
/// <para>Thêm entity mới: khai <c>DbSet&lt;X&gt; Xs =&gt; Set&lt;X&gt;();</c> ở đây và đặt lớp <c>IEntityTypeConfiguration&lt;X&gt;</c> trong <c>Persistence/Configurations</c>
/// (<c>OperationalContext</c> nạp cả assembly này; bảng của phần mềm nằm ở <c>dbo</c> — khai tường minh <c>ToTable("X", "dbo")</c>).</para>
/// </summary>
public interface IPmsDbContext : IDbContext
{
    /// <summary>Hạng khách (MOD-01 · F-01-02) — danh mục dùng chung, bảng <c>dbo.GuestClass</c>.</summary>
    DbSet<GuestClass> GuestClasses => Set<GuestClass>();

    /// <summary>Khách hàng (MOD-03) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>GuestClassId</c> (R-01-02-13, DC-12; luật B1–B2).</summary>
    DbSet<Customer> Customers => Set<Customer>();

    /// <summary>Đơn vị tính (MOD-01 · F-01-03) — danh mục dùng chung, bảng <c>dbo.Unit</c>.</summary>
    DbSet<Unit> Units => Set<Unit>();

    /// <summary>Sản phẩm (MOD-02 · F11) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>UnitId</c> (R-01-03-10, DC-12; luật B1–B2).</summary>
    DbSet<Product> Products => Set<Product>();

    /// <summary>Dịch vụ (MOD-02 · F10) — bảng của module khác, ở đây CHỈ ĐỌC để đếm <c>UnitId</c> (R-01-03-10, DC-12; luật B1–B2).</summary>
    DbSet<Service> Services => Set<Service>();
}
