using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="ICustomerDirectory"/> (VW-09, VW-18) trên repository có phạm vi: phạm vi cột theo người đọc, từ chối cả lệnh khi xin cột ngoài phạm vi / cột nội bộ (<c>Note</c>) hoặc thiếu danh sách cột.
/// KHÔNG ghi, KHÔNG lưu số giấy tờ của lô, KHÔNG ghi dữ liệu cá nhân vào log.
/// </summary>
public class CustomerDirectory : ICustomerDirectory
{
    /// <summary>Số dòng tối đa của tìm nhanh (R-03-03-50).</summary>
    private const int MaxSearchRows = 20;

    /// <summary>Số mã tối đa của VW-09 theo mã (R-03-03-53).</summary>
    private const int MaxViewIds = 100;

    /// <summary>Số mã tối đa của VW-18 (R-03-03-54).</summary>
    private const int MaxNumberIds = 5000;

    private const string ColumnConsents = "Consents";

    private const string MsgHotelRequired = "Thiếu khách sạn của lệnh";
    private const string MsgColumnsRequired = "Phải nêu danh sách cột cần đọc";
    private const string MsgReaderDenied = "Module này không được đọc hồ sơ khách";
    private const string MsgViewSize = "Mỗi lệnh từ 1 đến 100 khách";
    private const string MsgNumberSize = "Mỗi lệnh tối đa 5.000 khách";

    /// <summary>Câu VW-18 khi khách không còn số để xem.</summary>
    public const string MsgNoNumber = "Khách không có số giấy tờ để xem";

    /// <summary>Nhóm (b) nhận diện (R-03-03-51).</summary>
    private static readonly string[] _identityColumns = ["Id", "HotelId", "FullName", "NationalityId", "GuestClassId", "CareStaffId", "IdentificationType", "IsAnonymized", "MergedIntoId"];

    /// <summary>Nhóm (c) liên hệ và giấy tờ (R-03-03-51). <c>Note</c> không công bố.</summary>
    private static readonly string[] _contactColumns = ["Phone", "Email", "Address", "Birthday", "Sex", "IdDocRevision", "IdentificationCard", ColumnConsents];

    private static readonly Dictionary<string, Func<Customer, object?>> _readers = new(StringComparer.Ordinal)
    {
        ["Id"] = x => x.Id,
        ["HotelId"] = x => x.HotelId,
        ["FullName"] = x => x.FullName,
        ["NationalityId"] = x => x.NationalityId,
        ["GuestClassId"] = x => x.GuestClassId,
        ["CareStaffId"] = x => x.CareStaffId,
        ["IdentificationType"] = x => x.IdentificationType,
        ["IsAnonymized"] = x => x.IsAnonymized,
        ["MergedIntoId"] = x => x.MergedIntoId,
        ["Phone"] = x => x.Phone,
        ["Email"] = x => x.Email,
        ["Address"] = x => x.Address,
        ["Birthday"] = x => x.Birthday,
        ["Sex"] = x => x.Sex,
        ["IdDocRevision"] = x => x.IdDocRevision,
        ["IdentificationCard"] = x => x.IdentificationCard,
    };

    private readonly ILogger _logger;
    private readonly ICustomerRepository _repository;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly IHotelContext _hotelContext;
    private readonly ICustomerCardAccess _cardAccess;

    /// <summary>Hàm làm gì: khởi tạo hợp đồng đọc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository khách (có phạm vi).</param>
    /// <param name="consents">Repository đồng ý (có phạm vi).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="cardAccess">Quyền tìm theo một phần số giấy tờ.</param>
    public CustomerDirectory(ILogger<CustomerDirectory> logger, ICustomerRepository repository, ICustomerChannelConsentRepository consents, IHotelContext hotelContext, ICustomerCardAccess cardAccess)
    {
        _cardAccess = cardAccess;
        _logger = logger;
        _repository = repository;
        _consents = consents;
        _hotelContext = hotelContext;
    }

    /// <summary>
    /// Hàm làm gì: cột một module được đọc (R-03-03-52): MOD-06 / 07 / 09 cả hai nhóm; MOD-15 chỉ nhóm nhận diện; MOD-14 họ tên, ngày sinh, điện thoại, email, cờ ẩn danh, đồng ý; module khác không cột nào. Tác dụng phụ: không.
    /// </summary>
    /// <param name="reader">Module đọc.</param>
    /// <returns>Tập cột.</returns>
    public static IReadOnlyCollection<string> ScopeOf(ECustomerReader reader) => reader switch
    {
        ECustomerReader.Mod06 or ECustomerReader.Mod07 or ECustomerReader.Mod09 => [.. _identityColumns, .. _contactColumns],
        ECustomerReader.Mod15 => _identityColumns,
        ECustomerReader.Mod14 => ["Id", "HotelId", "FullName", "Birthday", "Phone", "Email", "IsAnonymized", ColumnConsents],
        _ => [],
    };

    /// <inheritdoc />
    public async Task<APIResponse<List<CustomerDirectoryRowDTO>>> SearchAsync(CustomerDirectoryQuery query, string? term, CancellationToken ct = default)
    {
        try
        {
            var refusal = await GuardColumnsAsync(query, ct);
            if (refusal != null)
                return Refused(refusal);

            System.Linq.Expressions.Expression<Func<Customer, bool>> predicate = x => !x.IsAnonymized && x.MergedIntoId == null;
            if (!string.IsNullOrWhiteSpace(term))
                predicate = CustomerQueries.And(predicate, CustomerQueries.QuickSearch(term, _cardAccess.CanSearchPartialNumber()));
            var rows = await _repository.SearchTopAsync(MaxSearchRows, predicate, q => q.OrderByDescending(x => x.Id), cancellationToken: ct);
            return APIResponseWith<List<CustomerDirectoryRowDTO>>.StatusOk(await ProjectAsync(rows, query.Columns, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerDirectoryRowDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] <c>IsAnonymized</c> (và <c>MergedIntoId</c> khi người đọc được đọc) luôn kèm theo để bên gọi biết hồ sơ chỉ đọc (R-03-03-53).</remarks>
    public async Task<APIResponse<List<CustomerDirectoryRowDTO>>> GetByIdsAsync(CustomerDirectoryQuery query, IReadOnlyCollection<int> customerIds, CancellationToken ct = default)
    {
        try
        {
            var refusal = await GuardColumnsAsync(query, ct);
            if (refusal != null)
                return Refused(refusal);
            var ids = (customerIds ?? []).Distinct().ToList();
            if (ids.Count == 0 || ids.Count > MaxViewIds)
                return Refused(MsgViewSize);

            var scope = ScopeOf(query.Reader);
            var columns = query.Columns.Concat(new[] { "IsAnonymized", "MergedIntoId" }.Where(scope.Contains)).Distinct(StringComparer.Ordinal).ToList();
            // Lọc theo điều kiện (không theo Id) nên mã của khách sạn khác chỉ đơn giản là không có trong kết quả — không lộ, không lỗi.
            var rows = await _repository.GetAllAsync(x => ids.Contains(x.Id), ct);
            return APIResponseWith<List<CustomerDirectoryRowDTO>>.StatusOk(await ProjectAsync(rows.OrderBy(x => x.Id).ToList(), columns, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerDirectoryRowDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<CustomerIdentityNumberDTO>>> GetIdentityNumbersAsync(int? hotelId, ECustomerReader reader, IReadOnlyCollection<int> customerIds, CancellationToken ct = default)
    {
        try
        {
            if (hotelId is not { } hotel || hotel <= 0)
                return NumberRefused(MsgHotelRequired);
            await EnsureHotelAsync(hotel, ct);
            if (reader is not (ECustomerReader.Mod07 or ECustomerReader.Mod09))
                return NumberRefused(MsgReaderDenied);
            var ids = (customerIds ?? []).Distinct().ToList();
            if (ids.Count == 0 || ids.Count > MaxNumberIds)
                return NumberRefused(MsgNumberSize);

            var rows = (await _repository.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var results = ids
                .Select(id =>
                {
                    if (!rows.TryGetValue(id, out var customer))
                        return new CustomerIdentityNumberDTO { CustomerId = id, Message = ResponseMessages.NotFound };
                    if (CustomerRules.IsReadOnly(customer) || customer.IdentificationCard == null)
                        return new CustomerIdentityNumberDTO { CustomerId = id, Message = MsgNoNumber };
                    return new CustomerIdentityNumberDTO { CustomerId = id, IdentificationCard = customer.IdentificationCard, IdentificationType = customer.IdentificationType };
                })
                .ToList();
            return APIResponseWith<List<CustomerIdentityNumberDTO>>.StatusOk(results);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerIdentityNumberDTO>>(ex); }
    }

    /// <summary>Hàm làm gì: kiểm khách sạn và danh sách cột của một lời gọi VW-09. Trả về: câu từ chối hoặc null.</summary>
    private async Task<string?> GuardColumnsAsync(CustomerDirectoryQuery query, CancellationToken ct)
    {
        if (query.HotelId is not { } hotelId || hotelId <= 0)
            return MsgHotelRequired;
        await EnsureHotelAsync(hotelId, ct);
        var scope = ScopeOf(query.Reader);
        if (scope.Count == 0)
            return MsgReaderDenied;
        if (query.Columns is not { Count: > 0 })
            return MsgColumnsRequired;
        var denied = query.Columns.Where(x => !scope.Contains(x)).ToList();
        return denied.Count == 0 ? null : $"Cột không được phép đọc: {string.Join(", ", denied)}";
    }

    private async Task EnsureHotelAsync(int hotelId, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (hotelId == current)
            return;
        var denied = new HotelAccessDeniedException($"Lời gọi đọc khách mang khách sạn #{hotelId} khác khách sạn của ngữ cảnh.");
        _hotelContext.RecordViolation(denied);
        throw denied;
    }

    private async Task<List<CustomerDirectoryRowDTO>> ProjectAsync(List<Customer> rows, IReadOnlyCollection<string> columns, CancellationToken ct)
    {
        Dictionary<int, List<CustomerChannelConsent>> consents = [];
        if (columns.Contains(ColumnConsents) && rows.Count > 0)
        {
            var ids = rows.Select(x => x.Id).ToList();
            consents = (await _consents.GetAllAsync(x => ids.Contains(x.CustomerId), ct)).GroupBy(x => x.CustomerId).ToDictionary(g => g.Key, g => g.ToList());
        }

        return rows
            .Select(customer =>
            {
                var row = new CustomerDirectoryRowDTO { Id = customer.Id, HotelId = customer.HotelId };
                foreach (var column in columns)
                    row.Columns[column] = column == ColumnConsents ? ConsentsOf(consents.GetValueOrDefault(customer.Id)) : _readers[column](customer);
                return row;
            })
            .ToList();
    }

    /// <summary>Mỗi kênh MOD-03 một phần tử; kênh chưa có dòng = không đồng ý (R-03-04-4).</summary>
    private static List<CustomerDirectoryConsentDTO> ConsentsOf(List<CustomerChannelConsent>? rows)
        => new[] { ENotificationChannel.Email, ENotificationChannel.Sms }
            .Select(channel =>
            {
                var row = rows?.FirstOrDefault(x => x.Channel == channel);
                return new CustomerDirectoryConsentDTO { Channel = channel, IsAllowed = row?.IsAllowed ?? false, ConsentSource = row?.ConsentSource };
            })
            .ToList();

    private static APIResponse<List<CustomerDirectoryRowDTO>> Refused(string message) => APIResponseWith<List<CustomerDirectoryRowDTO>>.WithMessage(false, message);

    private static APIResponse<List<CustomerIdentityNumberDTO>> NumberRefused(string message) => APIResponseWith<List<CustomerIdentityNumberDTO>>.WithMessage(false, message);
}
