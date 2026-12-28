using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="PartnerService"/>: SearchPaged · Count · GetById · SearchHotels · SearchGroups · GetDefaultStatus · FindDuplicates · CountReferences · CountReferencesBatch · điền cột tra cứu khi xuất. Không ghi CSDL, không nhật ký.
/// Mặc định chỉ thấy đối tác của khách sạn của vai trò; hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403. ĐỌC CHÉO (R-03-02-2): CHỈ SearchPaged / Count / GetDefaultStatus khi <c>HotelId</c> khác — qua đường tường minh <c>ICrossHotelReadRepository.GetAllFromHotelAsync</c>.
/// </summary>
public partial class PartnerService
{
    /// <summary>Tìm kiếm phân trang đối tác (Mã / MST, Tên, Điện thoại, Email, Địa chỉ, Trạng thái); <c>HotelId</c> khác khách sạn của vai trò ⇒ đọc chéo CHỈ-ĐỌC.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="PartnerDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] 50 dòng, tối đa 100 (R-03-02-31); mặc định <c>Id</c> giảm dần; KHÔNG lọc theo nhóm. Khách sạn khác ⇒ phải tồn tại + đang Sử dụng, đọc <c>GetAllFromHotelAsync</c> rồi sắp + cắt trang TRONG BỘ NHỚ (hàm đọc chéo không phân trang) [AI-PROPOSED],
    /// có TRẦN <see cref="MaxCrossHotelRows"/> như PartnerGroup (quá ⇒ lỗi rõ «hãy lọc hẹp hơn», field <c>HotelId</c>); các trang của cùng request (Xuất) dùng lại MỘT ảnh chụp (<see cref="LoadCrossHotelAsync"/>).
    /// GIỚI HẠN [chưa kiểm trên SQL Server thật]: nhánh đọc chéo lọc chuỗi trong CSDL cùng điều kiện nhưng SẮP chuỗi trong bộ nhớ nên thứ tự chữ có dấu có thể khác nhánh thường. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<PartnerDTO>>> SearchPagedAsync(PartnerSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(command.HotelId, ct);
            if (view.Error != null)
                return APIResponseWith<List<PartnerDTO>>.WithMessage(false, view.Error, nameof(PartnerSearchPagedCommand.HotelId));

            var predicate = SearchBuilder.BuildPredicate<Partner, PartnerSearchPagedCommand>(command);
            var size = ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            APIResponse<List<Partner>> data;
            if (!view.IsCrossHotel)
            {
                data = await _repository.SearchPagedAsync(command.PageIndex, size, predicate, q => q.OrderByDynamic(sortBy, ascending), cancellationToken: ct);
            }
            else
            {
                // ĐỌC CHÉO tường minh, CHỈ ĐỌC: sắp rồi cắt trang trong bộ nhớ; khoá phụ Id giảm dần để thứ tự tất định. Quá trần ⇒ lỗi rõ (A-140, A-131(2); như PartnerGroup).
                var rows = await LoadCrossHotelAsync(view.HotelId, predicate, CrossHotelKey(view.HotelId, command), ct);
                if (rows is null)
                    return APIResponseWith<List<PartnerDTO>>.WithMessage(false, CrossHotelTooManyMessage, nameof(PartnerSearchPagedCommand.HotelId));
                var page = Math.Max(command.PageIndex, 1);
                var items = rows.AsQueryable().OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id).Skip((page - 1) * size).Take(size).ToList();
                data = APIResponseWith<List<Partner>>.WithData(items, rows.Count, size, page);
            }

            var result = await _response.WithSearchPaged<Partner, PartnerDTO>(data);
            await _userMapping.MapUserObjectsAsync<PartnerDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu Min (R30)
            await HydrateAsync(result.Data, ct);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc; cột Trạng thái và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip.</returns>
    /// <remarks>[Rule] Cùng hàm dựng điều kiện với SearchPaged, bỏ cột chip (Rule 16); khách sạn khác ⇒ đếm trên kết quả đọc chéo, cùng trần <see cref="MaxCrossHotelRows"/>. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(PartnerCountCommand command, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(command.HotelId, ct);
            if (view.Error != null)
                return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.WithMessage(false, view.Error, nameof(PartnerCountCommand.HotelId));

            command.Status = null;
            var predicate = SearchBuilder.BuildPredicate<Partner, PartnerCountCommand>(command);

            Dictionary<bool, int> raw;
            if (!view.IsCrossHotel)
            {
                raw = await _repository.CountByStatusAsync(predicate, ct);
            }
            else
            {
                var rows = await LoadCrossHotelAsync(view.HotelId, predicate, CrossHotelKey(view.HotelId, command), ct);
                if (rows is null)
                    return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.WithMessage(false, CrossHotelTooManyMessage, nameof(PartnerCountCommand.HotelId));
                raw = rows.GroupBy(x => x.Status).ToDictionary(g => g.Key, g => g.Count());
            }
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Nạp đối tác mới nhất theo Id trước khi mở hộp sửa.</summary>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc «Dữ liệu không tồn tại»; khách sạn khác ⇒ 403.</returns>
    public async Task<APIResponse<PartnerDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi → «Dữ liệu không tồn tại».
            if (entity == null)
                return APIResponseWith<PartnerDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<PartnerDTO>.StatusOk(await ToDtoAsync(entity, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDTO>(ex); }
    }

    /// <summary>Khách sạn cho ô lọc Khách sạn (VW-07).</summary>
    /// <param name="key">Từ khoá Mã / Tên.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 10 khách sạn, khách sạn của vai trò xếp đầu.</returns>
    /// <remarks>[Rule] Chỉ khách sạn đang Sử dụng (R-03-02-2), trừ khách sạn của vai trò. Giai đoạn 1 danh sách gồm mọi khách sạn Sử dụng (A-10, D12); nợ lõi: chưa kiểm vai trò ở khách sạn nguồn (A-84).</remarks>
    public async Task<APIResponse<List<PartnerHotelOptionDTO>>> SearchHotels(string? key, CancellationToken ct = default)
    {
        try
        {
            var current = await _hotelContext.RequireHotelIdAsync(ct);
            var keyword = (key ?? string.Empty).Trim().ToLower();

            var readable = (await _crossHotel.ReadableHotelIdsAsync(ct)).ToList();   // A-243: chỉ khách sạn người dùng được xem
            var hotels = await _hotelRepository.SearchTopAsync(
                MaxOptions,
                x => (x.Id == current || readable.Contains(x.Id)) && (keyword == "" || x.Code.ToLower().Contains(keyword) || x.Name.ToLower().Contains(keyword)),
                q => q.OrderBy(x => x.Id == current ? 0 : 1).ThenBy(x => x.Code),
                cancellationToken: ct);

            var options = hotels
                .Select(x => new PartnerHotelOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}", IsCurrent = x.Id == current })
                .ToList();
            return APIResponseWith<List<PartnerHotelOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerHotelOptionDTO>>(ex); }
    }

    /// <summary>Nhóm nguồn khách đang Sử dụng của khách sạn của vai trò cho ô chọn (R-03-02-3).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 10 nhóm theo Mã.</returns>
    public async Task<APIResponse<List<PartnerSourceGroupOptionDTO>>> SearchGroups(PartnerLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var keyword = (command.Key ?? string.Empty).Trim().ToLower();
            var groups = await _groupRepository.SearchTopAsync(
                MaxOptions,
                x => x.Status && (keyword == "" || x.Code.ToLower().Contains(keyword) || x.Name.ToLower().Contains(keyword)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);

            var options = groups
                .Select(x => new PartnerSourceGroupOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}" })
                .ToList();
            return APIResponseWith<List<PartnerSourceGroupOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerSourceGroupOptionDTO>>(ex); }
    }

    /// <summary>Khách sạn đang xem đã có đối tác mặc định chưa (R-03-02-27).</summary>
    /// <param name="hotelId">Khách sạn đang xem.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cờ có / chưa; khách sạn không hợp lệ ⇒ từ chối.</returns>
    /// <remarks>[Rule] Khách sạn khác ⇒ đọc chéo CHỈ-ĐỌC (phải đang Sử dụng); chỉ trả cờ, không trả dữ liệu đối tác. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<PartnerDefaultStatusDTO>> GetDefaultStatus(int? hotelId, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(hotelId, ct);
            if (view.Error != null)
                return APIResponseWith<PartnerDefaultStatusDTO>.WithMessage(false, view.Error, nameof(PartnerSearchPagedCommand.HotelId));

            var hasDefault = view.IsCrossHotel
                ? (await _repository.GetAllFromHotelAsync(view.HotelId, x => x.IsDefault, ct)).Count > 0   // tối đa MỘT dòng (UX_Partner_HotelId_IsDefault) — không cần trần
                : await _repository.AnyAsync(x => x.IsDefault, ct);
            return APIResponseWith<PartnerDefaultStatusDTO>.StatusOk(new PartnerDefaultStatusDTO { HotelId = view.HotelId, HasDefault = hasDefault });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDefaultStatusDTO>(ex); }
    }

    /// <summary>Đối tác trùng mềm cho hộp cảnh báo M4 (R-03-02-8…10).</summary>
    /// <param name="command">Ba giá trị đang nhập + Id khi sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các đối tác trùng kèm cờ cột trùng.</returns>
    /// <remarks>[Rule] Khi có Id: bản ghi khách sạn khác ⇒ 403, không còn ⇒ «Dữ liệu không tồn tại»; ba giá trị không đổi ⇒ rỗng (R-03-02-10). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<PartnerDuplicateDTO>>> FindDuplicates(FindPartnerDuplicatesCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.Id is { } id)
            {
                var existing = await _repository.GetByIdAsync(id, cancellationToken: ct);
                // [Guard] Đang sửa một bản ghi không còn.
                if (existing == null)
                    return APIResponseWith<List<PartnerDuplicateDTO>>.WithMessage(false, ResponseMessages.NotFound);
                // [Guard] Không đổi Tên / MST / Điện thoại ⇒ không cảnh báo.
                if (!SoftKeysChanged(existing, command.Name, command.TaxCode, command.Phone))
                    return APIResponseWith<List<PartnerDuplicateDTO>>.StatusOk([]);
            }

            var similar = await FindSoftDuplicatesAsync(command.Name, command.TaxCode, command.Phone, command.Id, ct);
            var items = similar
                .Select(x => new PartnerDuplicateDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    TaxCode = x.TaxCode,
                    Phone = x.Phone,
                    CreatedDate = x.CreatedDate,
                    MatchName = command.Name != null && string.Equals(x.Name, command.Name, StringComparison.OrdinalIgnoreCase),
                    MatchTaxCode = command.TaxCode != null && string.Equals(x.TaxCode, command.TaxCode, StringComparison.OrdinalIgnoreCase),
                    MatchPhone = command.Phone != null && string.Equals(x.Phone, command.Phone, StringComparison.Ordinal),
                })
                .ToList();
            return APIResponseWith<List<PartnerDuplicateDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerDuplicateDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu một đối tác theo từng bảng (hộp xoá M3).</summary>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Bảng, số) có số &gt; 0; Id không còn ⇒ rỗng.</returns>
    /// <remarks>[Rule] Id khách sạn khác ⇒ 403 (hàm THEO ID — A-84 mục 5). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<PartnerReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Khách sạn khác ⇒ 403; không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<PartnerReferenceCountDTO>>.StatusOk([]);

            var items = (await CountReferencesAsync([id], ct)).Items(id);
            var orders = items.Find(x => x.TableName == PartnerReferenceCounts.TableReservation);
            if (orders != null)   // phần ĐANG MỞ cho hộp cảnh báo Ngừng sử dụng (A-241)
                orders.OpenCount = (await _reservationRepository.CountOpenByPartnerAsync([id], ct)).GetValueOrDefault(id);
            return APIResponseWith<List<PartnerReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu theo lô cho hộp đếm-trước của «Xoá hàng loạt».</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng) có tổng &gt; 0, sắp theo Id.</returns>
    /// <remarks>[Rule] Id không còn bị bỏ qua; có Id khách sạn khác ⇒ 403 cả lô; rỗng / quá trần ⇒ từ chối. [Side-effect] Một truy vấn dòng + một GROUP BY mỗi bảng; không ghi.</remarks>
    public async Task<APIResponse<List<PartnerBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor).
            if (ids.Count == 0)
                return APIResponseWith<List<PartnerBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<PartnerBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var partners = await _repository.GetByIdsAsync(ids, ct);
            var counts = await CountReferencesAsync(partners.Select(x => x.Id).ToList(), ct);
            var open = await _reservationRepository.CountOpenByPartnerAsync(partners.Where(x => x.Status).Select(x => x.Id).ToList(), ct);   // A-241: dòng đã Ngừng ⇒ 0 (không còn gì để cảnh báo)

            var items = partners
                .Select(x => new PartnerBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts.Total(x.Id), OpenCount = open.GetValueOrDefault(x.Id) })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<PartnerBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerBatchReferenceCountDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] «Xuất đã chọn» chỉ ánh xạ thẳng entity nên người tạo / sửa và tên nhóm nguồn khách (cột của tệp, R-03-02-33) phải điền ở đây bằng CÙNG hai hàm với lưới (<c>SearchPagedAsync</c> — lessons #11). [Side-effect] Chỉ đọc, sửa tại chỗ.</remarks>
    public async Task EnrichExportRowsAsync(List<PartnerDTO> rows, CancellationToken ct = default)
    {
        await _userMapping.MapUserObjectsAsync<PartnerDTO, MinApplicationUserDTO>(rows);
        await HydrateAsync(rows, ct);
    }

    /// <inheritdoc />
    public Task EnsureExportHotelAsync(int? hotelId, CancellationToken ct = default) => EnsureWriteHotelAsync(hotelId, ct);

    /// <summary>
    /// Trần CỨNG số đối tác khớp bộ lọc khi ĐỌC CHÉO khách sạn khác (dev chốt 2026-12-03 — Q5 đợt rà danh mục 2, «như PartnerGroup»; A-131(2)). Hàm đọc chéo <c>GetAllFromHotelAsync</c> không phân trang ở CSDL nên nhánh đọc chéo
    /// sắp + cắt trang trong bộ nhớ; quá trần ⇒ lỗi rõ «hãy lọc hẹp hơn» thay vì trả trang từ một tập không giới hạn. Phân trang ở CSDL cần thêm hàm vào lớp nền HotelScope (ngoài module — backlog).
    /// </summary>
    public const int MaxCrossHotelRows = 1000;

    /// <summary>Câu báo khi đọc chéo vượt <see cref="MaxCrossHotelRows"/>.</summary>
    private static readonly string CrossHotelTooManyMessage = $"Khách sạn đang xem có hơn {MaxCrossHotelRows} đối tác khớp bộ lọc — hãy lọc hẹp hơn theo Mã / MST, Tên, Điện thoại, Email hoặc Địa chỉ";

    /// <summary>
    /// Ảnh chụp lượt đọc chéo gần nhất TRONG request này (dịch vụ có vòng đời theo request): Xuất / các trang gọi lại <see cref="SearchPagedAsync"/> với CÙNG bộ lọc ⇒ đọc CSDL MỘT lần. Khoá = khách sạn + bộ lọc (không gồm trang / sắp xếp).
    /// </summary>
    private (string Key, List<Partner> Rows)? _crossHotelSnapshot;

    /// <summary>Hàm làm gì: dựng khoá ảnh chụp đọc chéo từ khách sạn + các ô lọc. Tham số: khách sạn xem và lệnh lọc (Count đã đặt <c>Status = null</c>). Trả về: chuỗi khoá. Tác dụng phụ: không.</summary>
    /// <param name="hotelId">Khách sạn đang xem.</param>
    /// <param name="command">Lệnh lọc.</param>
    /// <returns>Khoá.</returns>
    private static string CrossHotelKey(int hotelId, PartnerSearchPagedCommand command)
        => string.Join('\u001F', hotelId, command.Code, command.Name, command.TaxCode, command.Phone, command.Email, command.Address, command.Status?.ToString() ?? "-");

    /// <summary>
    /// Hàm làm gì: đọc chéo CHỈ-ĐỌC các đối tác của khách sạn <paramref name="hotelId"/> khớp <paramref name="predicate"/>, dùng lại ảnh chụp khi cùng khoá; vượt <see cref="MaxCrossHotelRows"/> ⇒ null (nơi gọi báo lỗi rõ).
    /// Tham số: khách sạn xem, điều kiện lọc, khoá ảnh chụp, token huỷ. Trả về: danh sách (không theo dõi) hoặc null khi quá trần. Tác dụng phụ: tối đa MỘT lần đọc CSDL cho mỗi khoá trong request.
    /// </summary>
    /// <param name="hotelId">Khách sạn đang xem (khác khách sạn của vai trò).</param>
    /// <param name="predicate">Điều kiện lọc của lưới.</param>
    /// <param name="key">Khoá ảnh chụp (<see cref="CrossHotelKey"/>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các đối tác, hoặc null khi quá trần.</returns>
    private async Task<List<Partner>?> LoadCrossHotelAsync(int hotelId, System.Linq.Expressions.Expression<Func<Partner, bool>> predicate, string key, CancellationToken ct)
    {
        if (_crossHotelSnapshot is not { } snapshot || snapshot.Key != key)
        {
            snapshot = (key, await _repository.GetAllFromHotelAsync(hotelId, predicate, ct));
            _crossHotelSnapshot = snapshot;
        }
        return snapshot.Rows.Count > MaxCrossHotelRows ? null : snapshot.Rows;
    }
}
