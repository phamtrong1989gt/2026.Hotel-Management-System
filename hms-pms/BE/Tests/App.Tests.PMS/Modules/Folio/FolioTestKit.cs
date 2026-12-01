using App.Modules.PMS.Application.DTO;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using Entity = App.Modules.PMS.Domain.Transaction;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Hàm dùng chung của bộ test hành vi Folio: đọc sổ qua DbContext THẬT của yêu cầu, ghi nhanh một dịch vụ và lấy mã giao dịch.</summary>
public static class FolioTestKit
{
    /// <summary>Mọi giao dịch của khách sạn (qua bộ lọc H1) theo Id tăng dần, không theo dõi.</summary>
    public static async Task<List<Entity>> RowsAsync(this FolioRequest request)
    {
        request.Db.ChangeTracker.Clear();
        return await request.Db.Set<Entity>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();
    }

    /// <summary>Ghi MỘT dịch vụ doanh thu thành công và trả mã giao dịch (kiểm Status để lỗi hiện thông điệp).</summary>
    public static async Task<int> PostAsync(this FolioRig rig, FolioRequest request, int serviceId, decimal quantity, string requestId, int? folioRoom = -1, int page = 1, decimal? discountRate = null)
    {
        var response = await request.Service.PostService(rig.Service(serviceId, quantity, requestId, folioRoom: folioRoom, page: page, discountRate: discountRate));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.TransactionIds.Single();
    }

    /// <summary>Khẳng định phản hồi bị TỪ CHỐI với đúng mã kết quả và không ghi thêm giao dịch nào so với <paramref name="rowsBefore"/>.</summary>
    public static async Task AssertRejectedAsync(this FolioRig rig, FolioRequest request, APIResponse<FolioPostResultDTO> response, string code, long rowsBefore)
    {
        response.Status.Should().BeFalse("lệnh phải bị từ chối: " + response.Message);
        response.Data.ResultCode.Should().Be(code, response.Message + request.Errors);
        rig.Transactions().Should().Be(rowsBefore, "từ chối ⇒ không ghi gì");
        await Task.CompletedTask;
    }
}
