using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.Modules.CatalogStamp;
using App.Tests.PMS.Modules.Complaint;
using App.Tests.PMS.Modules.Zone;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Rig = App.Tests.PMS.Modules.GuestClass.GuestClassServiceRig;

namespace App.Tests.PMS.Modules.GuestClass;

/// <summary>
/// Đợt sửa A-145 (review toàn bộ danh mục 2026-12-03, Lô 1) cho hạng khách: (1) Xoá đơn bị chọn làm nạn nhân deadlock 1205 TRONG giao dịch SERIALIZABLE ⇒ «ghi cùng lúc», không xoá, không nhật ký;
/// (2) hai request cùng ghi trùng Tên / Mã, cả hai qua bước kiểm trước ⇒ chỉ mục duy nhất chặn và phong bì mang ĐÚNG khoá trường (<c>Name</c> / <c>Code</c>) để giao diện đặt lỗi dưới ô;
/// (3) hàm thuần <see cref="CatalogUniqueViolation.FieldOf"/> đọc trường từ TÊN chỉ mục SQL Server / danh sách cột SQLite, không đọc giá trị trùng.
/// </summary>
public sealed class GuestClassA145Tests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task XoaDon_Deadlock1205TrongGiaoDich_ConcurrentWrite_KhongXoa_KhongNhatKy()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        var logs = _rig.LogsOf(id).Count;
        var levels = new List<IsolationLevel>();
        var request = _rig.Request(Rig.Dept1, inner => new IsolationRecorder(inner, levels, () => throw new FakeDeadlockException()));

        var response = await request.Service.Delete(id);

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        levels.Should().Equal([IsolationLevel.Serializable], "bế tắc xảy ra TRONG giao dịch xoá SERIALIZABLE");
        _rig.Rows($"SELECT COUNT(*) FROM \"GuestClass\" WHERE Id = {id}").Should().Equal("1");
        _rig.LogsOf(id).Should().HaveCount(logs, "giao dịch đã huỷ ⇒ không dòng nhật ký xoá");
    }

    [Fact]
    public async Task Them_TrungTenKhiTranhChap_ChiMucChan_TraFieldName()
    {
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.CreateAsync(Rig.Dept1, "KHAC", "Khach VIP").GetAwaiter().GetResult();   // người khác thêm cùng Tên SAU bước kiểm trước

        var response = await request.Service.Create(new CreateGuestClassCommand { Code = "VIP", Name = "Khach VIP" });

        (response.Status, response.Message, response.Field).Should().Be((false, "Tên hạng khách 'Khach VIP' đã tồn tại", "Name"));
        _rig.Rows("SELECT Code FROM \"GuestClass\" ORDER BY Id").Should().Equal("KHAC");
    }

    [Fact]
    public async Task Sua_TrungTenKhiTranhChap_ChiMucChan_TraFieldName()
    {
        // Mã KHÔNG đổi được sau khi tạo (R-01-02-6) ⇒ cuộc đua khi Sửa chỉ còn ở Tên: đối thủ thêm cùng Tên SAU bước kiểm trước.
        var id = await _rig.CreateAsync(Rig.Dept1, "VIP", "Khach VIP");
        CatalogTransactionProbe? probe = null;
        var request = _rig.Request(Rig.Dept1, inner => probe = new CatalogTransactionProbe(inner));
        probe!.BeforeTransaction = () => _rig.CreateAsync(Rig.Dept1, "KHAC", "Khach VVIP").GetAwaiter().GetResult();

        var response = await request.Service.Edit(new EditGuestClassCommand { Id = id, Code = "VIP", Name = "Khach VVIP", IsHighlighted = false, Status = true, ExpectedUpdatedDate = _rig.StampOf(id) });

        (response.Status, response.Message, response.Field).Should().Be((false, "Tên hạng khách 'Khach VVIP' đã tồn tại", "Name"));
        _rig.Rows($"SELECT Code, Name FROM \"GuestClass\" WHERE Id = {id}").Should().Equal("VIP|Khach VIP");
    }

    [Theory]
    [InlineData("Cannot insert duplicate key row in object 'dbo.GuestClass' with unique index 'UX_GuestClass_HotelId_Code'. The duplicate key value is (1, A_Name).", "Code")]
    [InlineData("Cannot insert duplicate key row in object 'dbo.Unit' with unique index 'UX_Unit_HotelId_Name'. The duplicate key value is (1, B_Code).", "Name")]
    [InlineData("Violation of UNIQUE KEY constraint 'UQ_Payment_HotelId_Code'. Cannot insert duplicate key in object 'dbo.Payment'.", "Code")]
    [InlineData("SQLite Error 19: 'UNIQUE constraint failed: BookingStatus.HotelId, BookingStatus.Name'.", "Name")]
    [InlineData("SQLite Error 19: 'UNIQUE constraint failed: BookingStatus.HotelId, BookingStatus.Code'.", "Code")]
    [InlineData("Cannot insert duplicate key row in object 'dbo.X' with unique index 'IX_X_Other'.", null)]
    [InlineData("Lỗi lạ không có tên chỉ mục", null)]
    public void FieldOf_DocTenChiMuc_KhongDocGiaTri(string inner, string? expected)
        => CatalogUniqueViolation.FieldOf(new DbUpdateException("save failed", new InvalidOperationException(inner))).Should().Be(expected);
}
