using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>VW-09 GIẢ: trả hồ sơ khách đã khai theo (khách sạn, Id); khách khác khách sạn KHÔNG có trong kết quả (như bản thật).</summary>
public sealed class FakeCustomerDirectory : ICustomerDirectory
{
    private readonly List<(int HotelId, int Id, string Name, string? Card, EIdentificationType? Type, bool Anonymized)> _rows = [];

    public void Add(int hotelId, int id, string name, string? card = "079123456789", EIdentificationType? type = EIdentificationType.CitizenId, bool anonymized = false)
        => _rows.Add((hotelId, id, name, card, type, anonymized));

    public Task<APIResponse<List<CustomerDirectoryRowDTO>>> SearchAsync(CustomerDirectoryQuery query, string? term, CancellationToken ct = default)
        => Task.FromResult(APIResponseWith<List<CustomerDirectoryRowDTO>>.StatusOk(_rows.Where(x => x.HotelId == query.HotelId).Select(ToRow).ToList()));

    public Task<APIResponse<List<CustomerDirectoryRowDTO>>> GetByIdsAsync(CustomerDirectoryQuery query, IReadOnlyCollection<int> customerIds, CancellationToken ct = default)
        => Task.FromResult(APIResponseWith<List<CustomerDirectoryRowDTO>>.StatusOk(_rows.Where(x => x.HotelId == query.HotelId && customerIds.Contains(x.Id)).Select(ToRow).ToList()));

    public Task<APIResponse<List<CustomerIdentityNumberDTO>>> GetIdentityNumbersAsync(int? hotelId, ECustomerReader reader, IReadOnlyCollection<int> customerIds, CancellationToken ct = default)
        => Task.FromResult(APIResponseWith<List<CustomerIdentityNumberDTO>>.StatusOk([]));

    private static CustomerDirectoryRowDTO ToRow((int HotelId, int Id, string Name, string? Card, EIdentificationType? Type, bool Anonymized) x) => new()
    {
        Id = x.Id, HotelId = x.HotelId,
        Columns = new Dictionary<string, object?>
        {
            ["Id"] = x.Id, ["FullName"] = x.Name, ["IdentificationCard"] = x.Card, ["IdentificationType"] = x.Type, ["IsAnonymized"] = x.Anonymized, ["MergedIntoId"] = null,
            ["Consents"] = new List<CustomerDirectoryConsentDTO>(),
        },
    };
}
