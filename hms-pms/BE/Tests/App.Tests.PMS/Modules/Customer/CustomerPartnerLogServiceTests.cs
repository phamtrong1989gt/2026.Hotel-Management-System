using App.Modules.PMS.Application;
using FluentAssertions;
using PTCore.Application;
using Xunit;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Lớp bọc nhật ký «Tạo đối tác từ khách này» (R-03-03-58/61): mọi đường ghi — kể cả ghi GỘP <c>ILogService.AddLogsAsync</c> — bỏ giá trị và ghi đối tượng <c>Partner</c> khi lời gọi không nêu đối tượng.
/// </summary>
public class CustomerPartnerLogServiceTests
{
    [Fact]
    public async Task GhiGop_TenDoiTuongTrongThanhPartner_BoGiaTri_GiuMotLanGhi()
    {
        var inner = new RecordingLogService();
        ILogService wrapper = new CustomerPartnerLogService(inner);

        await wrapper.AddLogsAsync(
        [
            new LogLine(string.Empty, "7", "Tên: (trống) → 'Nguyen Van Bimat'"),
            new LogLine("  ", "7", "Thêm đối tác 'Nguyen Van Bimat'", IsSuccess: false),
            new LogLine("Customer", "9", "Điện thoại: '0902000222' → ''"),
        ]);

        inner.Batches.Should().ContainSingle("một lệnh ghi gộp vẫn là MỘT lần ghi gộp ở bộ ghi thật").Which.Should().Equal(
            new LogLine("Partner", "7", "Tên: đã đổi"),
            new LogLine("Partner", "7", "Thông tin đối tác: đã đổi", IsSuccess: false),
            new LogLine("Customer", "9", "Điện thoại: đã đổi"));
        inner.Singles.Should().BeEmpty();
    }

    [Fact]
    public async Task GhiTungDong_KhongNeuDoiTuongThiPartner_BoGiaTri()
    {
        var inner = new RecordingLogService();
        var wrapper = new CustomerPartnerLogService(inner);

        await wrapper.AddLogAsync(7, "Mã: 'KH1' → 'KH2'");

        inner.Singles.Should().Equal("Partner|7|Mã: đã đổi");
    }

    /// <summary>Bộ ghi giả: nhớ từng lần ghi một dòng và từng lần ghi gộp.</summary>
    private sealed class RecordingLogService : ILogService
    {
        public List<string> Singles { get; } = [];
        public List<IReadOnlyCollection<LogLine>> Batches { get; } = [];

        public Task AddLogAsync(long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
            => Record(string.Empty, objectId.ToString(), action);

        public Task AddLogAsync(string objectName, long objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
            => Record(objectName, objectId.ToString(), action);

        public Task AddLogAsync(string objectName, string objectId, string action, LogType type = LogType.Other, bool isSuccess = true)
            => Record(objectName, objectId, action);

        public Task AddLogsAsync(IReadOnlyCollection<LogLine> lines)
        {
            Batches.Add(lines);
            return Task.CompletedTask;
        }

        private Task Record(string objectName, string objectId, string action)
        {
            Singles.Add($"{objectName}|{objectId}|{action}");
            return Task.CompletedTask;
        }
    }
}
