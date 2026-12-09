using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Xuất Excel giả cho Rà soát: ghi lại các dòng, thư mục cấu hình và SỐ DÒNG nhật ký lõi lúc được gọi (chứng minh ghi nhật ký TRƯỚC khi dựng tệp — R-11-06-30).</summary>
public sealed class FakeScanExport : IExportService
{
    private readonly Func<long> _logCount;

    /// <summary>Tạo xuất giả.</summary>
    /// <param name="logCount">Đếm dòng nhật ký lõi.</param>
    public FakeScanExport(Func<long> logCount) => _logCount = logCount;

    /// <summary>Các dòng của lần xuất gần nhất.</summary>
    public List<object> Rows { get; } = [];

    /// <summary>Thư mục cấu hình cột của lần xuất gần nhất.</summary>
    public string? Module { get; private set; }

    /// <summary>Số dòng nhật ký lõi lúc được gọi (null = chưa gọi).</summary>
    public long? LogsAtCall { get; private set; }

    /// <inheritdoc />
    public Task<APIResponse<ExportFileDto>> ExportAsync<TEntity, TDTO, TSearch>(ExportRequest<TSearch> request, ISearchPagedService<TDTO, TSearch> searchService, string? module = null, string action = "export", CancellationToken ct = default)
        where TEntity : class, IAggregateRoot, new()
        where TDTO : class
        where TSearch : BaseSearchPagedCommand, new()
        => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<APIResponse<ExportFileDto>> ExportRowsAsync<TDTO>(IReadOnlyList<TDTO> rows, string module, string action = "export", CancellationToken ct = default) where TDTO : class
    {
        LogsAtCall = _logCount();
        Module = module;
        Rows.Clear();
        Rows.AddRange(rows);
        return Task.FromResult(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "RaSoat.xlsx", Content = [1] }));
    }
}
