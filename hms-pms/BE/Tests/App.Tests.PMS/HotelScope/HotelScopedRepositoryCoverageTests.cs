using System.Reflection;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Điểm dễ thủng (c) của A-82: lõi có thể THÊM hàm mới vào <see cref="EntityBaseRepository{T}"/> (thường tự gọi <c>_context.Set&lt;T&gt;()</c>) mà <see cref="HotelScopedRepository{T, TRepo}"/> chưa xử lý ⇒ hàm đó đọc / ghi KHÔNG lọc khách sạn.
/// Test phản chiếu này liệt kê mọi hàm public + protected virtual của lớp nền và đòi lớp có phạm vi TỰ KHAI BÁO từng hàm (ghi đè, hoặc che bằng <c>new</c> khi lớp nền không virtual và cài lại giao diện) —
/// ngoại trừ <see cref="Allowed"/> có lý do. Lõi thêm hàm chưa xử lý ⇒ đỏ ở đây.
/// </summary>
public sealed class HotelScopedRepositoryCoverageTests
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly Type BaseType = typeof(EntityBaseRepository<TestHotelEntity>);
    private static readonly Type ScopedType = typeof(HotelScopedRepository<TestHotelEntity, ITestHotelRepository>);

    /// <summary>Hàm của lớp nền KHÔNG bắt buộc khai báo lại, kèm lý do (không thêm nếu chỉ vì ngại viết).</summary>
    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["get_UnitOfWork"] = "chỉ trả context ép sang IUnitOfWork (SaveEntitiesAsync) — không đọc / ghi bản ghi nào; việc lưu qua UnitOfWork nay được HotelScopedDbContext kiểm (A-84), gate cấm gọi trong repository / dịch vụ có phạm vi",
        ["StartTransaction"] = "điều khiển giao dịch của context — không chạm bản ghi",
        ["CommitTransaction"] = "điều khiển giao dịch của context — không chạm bản ghi",
        ["Database"] = "lộ DatabaseFacade cho SQL thô — không đi qua repository được; bị gate kiến trúc cấm trong lớp con (GAP d)",
        ["SetOriginalRowVersion"] = "chỉ đặt giá trị gốc cột RowVersion của thực thể ĐÃ được theo dõi — không chọn / ghi hàng khác",
    };

    private static bool IsGuarded(MethodInfo m)
        => m.IsPublic || (m.IsVirtual && (m.IsFamily || m.IsFamilyOrAssembly));

    private static List<MethodInfo> BaseSurface()
        => BaseType.GetMethods(Declared).Where(IsGuarded).ToList();

    private static List<MethodInfo> ScopedDeclared()
        => ScopedType.GetMethods(Declared).ToList();

    [Fact]
    public void BeMatLopNen_DuLon_ChongXanhGia()
    {
        BaseSurface().Count.Should().BeGreaterThanOrEqualTo(30, "lõi hiện có ~35 hàm public / protected virtual — ít hơn nghĩa là bộ quét hỏng");
    }

    [Fact]
    public void MoiHamCuaLopNen_PhaiDuocLopCoPhamViKhaiBaoLai_TruDanhSachChoPhep()
    {
        var declared = ScopedDeclared().Select(m => m.ToString()).ToHashSet();
        var missing = BaseSurface()
            .Where(m => !Allowed.ContainsKey(m.Name))
            .Where(m => !declared.Contains(m.ToString()))
            .Select(m => m.ToString())
            .ToList();

        missing.Should().BeEmpty("lõi thêm hàm vào EntityBaseRepository mà HotelScopedRepository chưa ghi đè / che ⇒ hàm đó bỏ qua phạm vi khách sạn (A-82 điểm dễ thủng c)");
    }

    [Fact]
    public void HamVirtual_PhaiLaGhiDeThat_KhongPhaiChe()
    {
        var wrong = new List<string>();
        // IsVirtual && !IsFinal = thật sự ghi đè được; hàm không virtual cài giao diện (GetSingleAsync ×2, Add) được trình biên dịch phát ra "virtual final" nên bị loại ở đây và xử lý ở test cài lại giao diện bên dưới.
        foreach (var baseMethod in BaseSurface().Where(m => m.IsVirtual && !m.IsFinal && !Allowed.ContainsKey(m.Name)))
        {
            var mine = ScopedDeclared().SingleOrDefault(m => m.ToString() == baseMethod.ToString());
            if (mine is null) continue;   // thiếu — test trên đã báo
            if (mine.GetBaseDefinition().DeclaringType != BaseType) wrong.Add($"{mine} không ghi đè hàm virtual của EntityBaseRepository (che bằng new sẽ bị gọi qua lớp nền / giao diện mà vượt phạm vi)");
        }

        wrong.Should().BeEmpty();
    }

    [Fact]
    public void HamKhongVirtual_PhaiDuocCheBangNew_VaGiaoDienTroVeBanCoPhamVi()
    {
        // GetSingleAsync ×2 và Add của lõi KHÔNG virtual: chỉ che (new) + cài lại IEntityBaseRepository<T> thì lời gọi qua giao diện / lớp con mới vào bản có phạm vi.
        var map = typeof(TestHotelRepository).GetInterfaceMap(typeof(IEntityBaseRepository<TestHotelEntity>));
        var leaks = new List<string>();
        for (var i = 0; i < map.InterfaceMethods.Length; i++)
        {
            var target = map.TargetMethods[i];
            if (Allowed.ContainsKey(target.Name)) continue;
            var owner = target.DeclaringType!;
            if (owner.IsGenericType && owner.GetGenericTypeDefinition() is var d && (d == typeof(EntityBaseRepository<>) || d == typeof(RoutedEntityRepository<,>)))
                leaks.Add($"{map.InterfaceMethods[i].Name} → {owner.Name}.{target.Name} (lớp nền, KHÔNG lọc khách sạn)");
        }

        leaks.Should().BeEmpty("mọi hàm của IEntityBaseRepository phải trỏ về bản của HotelScopedRepository (hoặc lớp con), trừ danh sách cho phép");
    }

    [Fact]
    public void DanhSachChoPhep_KhongCoMucThua()
    {
        var baseNames = BaseSurface().Select(m => m.Name).ToHashSet();
        var scopedNames = ScopedDeclared().Select(m => m.Name).ToHashSet();

        Allowed.Keys.Where(k => !baseNames.Contains(k)).Should().BeEmpty("mục cho phép phải còn là hàm có thật của lớp nền (hàm bị lõi đổi tên / gỡ ⇒ gỡ mục)");
        Allowed.Keys.Where(k => scopedNames.Contains(k)).Should().BeEmpty("hàm đã được lớp có phạm vi khai báo thì không cần nằm trong danh sách cho phép");
        Allowed.Values.Should().OnlyContain(reason => reason.Length > 20, "mỗi mục phải kèm lý do thật");
    }
}
