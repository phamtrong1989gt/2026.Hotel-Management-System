using System.Globalization;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Domain.Core;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Modules.PMS.Application;

/// <summary>Danh sách nguồn dữ liệu báo cáo của PMS và các ô lọc dùng chung.</summary>
public static partial class PmsReportSources
{
    /// <summary>Đăng ký nguồn dữ liệu của mọi báo cáo có bản In.</summary>
    public static IServiceCollection AddPmsReportSources(this IServiceCollection services)
    {
        services.AddScoped<PmsReportContexts>();
        foreach (var kind in Enum.GetValues<ERevenueReportKind>())
            services.AddScoped<IReportDataSource>(provider => Revenue(provider, kind));
        foreach (var kind in Enum.GetValues<EOperationsReportKind>().Where(x => x != EOperationsReportKind.InternalControl))   // không có In (R-15-12-34)
            services.AddScoped<IReportDataSource>(provider => Operations(provider, kind));
        foreach (var kind in Enum.GetValues<EGuestReportKind>())
            services.AddScoped<IReportDataSource>(provider => Guest(provider, kind));
        return services;
    }

    private static async Task<APIResponse<ReportDocument>> DocumentAsync<TPrint>(Task<APIResponse<TPrint>> print, Func<TPrint, ReportDocument> document) where TPrint : class
    {
        var result = await print;
        return result.Status && result.Data is { } data
            ? APIResponseWith<ReportDocument>.StatusOk(document(data))
            : APIResponseWith<ReportDocument>.WithMessage(false, result.Message);
    }

    private static string? Day(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static ReportParameter Range(DateTime? from, DateTime? to) => new("range", "Khoảng ngày", ReportParameterKind.DateRange)
    {
        Required = true,
        Default = from is null || to is null ? null : $"{Day(from)},{Day(to)}",
    };

    private static ReportParameter Date(string name, string label, DateTime? value, bool required = false)
        => new(name, label, ReportParameterKind.Date) { Default = Day(value), Required = required };

    private static ReportParameter Choice(string name, string label, params string[] options)
        => new(name, label, ReportParameterKind.Select)
        {
            Default = "0",
            Options = [.. options.Select((text, index) => new ReportOption(index.ToString(CultureInfo.InvariantCulture), text))],
        };

    private static ReportParameter Many(string name, string label, IEnumerable<(int Id, string Name)> options)
        => new(name, label, ReportParameterKind.MultiSelect)
        {
            Options = [.. options.Select(x => new ReportOption(x.Id.ToString(CultureInfo.InvariantCulture), x.Name))],
        };

    private static ReportParameter Flag(string name, string label) => new(name, label, ReportParameterKind.Checkbox);

    private static ReportParameter Keyword(string label = "Tìm kiếm") => new("keyword", label, ReportParameterKind.Text);
}
