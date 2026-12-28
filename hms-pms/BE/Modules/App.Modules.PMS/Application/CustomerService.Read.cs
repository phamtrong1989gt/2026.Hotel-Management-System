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
/// Phần ĐỌC của <see cref="CustomerService"/>: SearchPaged · Count · GetById · SearchHotels · SearchCareStaff · SearchGuestClasses · FindDuplicates · CountReferences. Không ghi CSDL, không nhật ký.
/// Mặc định chỉ thấy khách của khách sạn của vai trò; hàm THEO ID gặp bản ghi khách sạn khác ⇒ 403. ĐỌC CHÉO (R-03-03-4/5/16) CHỈ ở SearchPaged / GetById (kèm tên hạng khách) và SearchGuestClasses khi <c>HotelId</c> khác — qua <c>GetAllFromHotelAsync</c>.
/// </summary>
public partial class CustomerService
{
    /// <summary>Tìm kiếm phân trang khách; <c>HotelId</c> khác khách sạn của vai trò ⇒ đọc chéo CHỈ-ĐỌC.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="CustomerDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] 50 dòng, tối đa 100 (R-03-03-43), mặc định <c>Id</c> giảm dần. Đọc chéo: tải theo điều kiện từ khách sạn nguồn rồi sắp + cắt trang TRONG BỘ NHỚ (đường đọc chéo của H1 chưa phân trang ở CSDL),
    /// có TRẦN <see cref="MaxCrossHotelRows"/> như PartnerGroup (A-140, A-131(2)) — quá trần ⇒ lỗi rõ «hãy lọc hẹp hơn» (Field = HotelId), không trả trang từ một tập không giới hạn. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<CustomerDTO>>> SearchPagedAsync(CustomerSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(command.HotelId, ct);
            if (view.Error != null)
                return APIResponseWith<List<CustomerDTO>>.WithMessage(false, view.Error, nameof(CustomerSearchPagedCommand.HotelId));
            int? crossHotelId = view.IsCrossHotel ? view.HotelId : null;

            var predicate = await CustomerListFilter.BuildAsync(command, _consents, crossHotelId, _cardAccess.CanSearchPartialNumber(), ct);
            var size = ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            APIResponse<List<Customer>> data;
            if (crossHotelId is not { } source)
            {
                data = await _repository.SearchPagedAsync(command.PageIndex, size, predicate, q => q.OrderByDynamic(sortBy, ascending), cancellationToken: ct);
            }
            else
            {
                var rows = await _repository.GetAllFromHotelAsync(source, predicate, ct);   // CHỈ ĐỌC
                // [Guard] Quá trần đọc chéo ⇒ lỗi rõ, không cắt trang trong bộ nhớ (A-142; khuôn PartnerGroupService.Read).
                if (rows.Count > MaxCrossHotelRows)
                    return APIResponseWith<List<CustomerDTO>>.WithMessage(false, CrossHotelTooManyMessage, nameof(CustomerSearchPagedCommand.HotelId));
                var page = Math.Max(command.PageIndex, 1);
                var items = rows.AsQueryable().OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id).Skip((page - 1) * size).Take(size).ToList();
                data = APIResponseWith<List<Customer>>.WithData(items, rows.Count, size, page);
            }

            var result = await _response.WithSearchPaged<Customer, CustomerDTO>(data);
            await _userMapping.MapUserObjectsAsync<CustomerDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu Min (R30)
            await HydrateAsync(result.Data, crossHotelId, ct);
            foreach (var row in result.Data ?? [])
                row.IdentificationCard = IdentityNumberMask.Apply(row.IdentificationCard);   // R-03-03-20: bảng nhiều dòng chỉ 4 ký tự cuối
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip hạng khách: «Tất cả» + từng hạng đang Sử dụng của khách sạn đang xem.</summary>
    /// <param name="command">Bộ lọc như SearchPaged; <c>GuestClassId</c> và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng đầu <c>Status = null</c> (tổng), sau đó mỗi hạng một dòng (không có khách = 0).</returns>
    /// <remarks>[Rule] Cùng phạm vi khách sạn và cùng hàm lọc với lưới (<see cref="CustomerListFilter"/>) nên số trên chip bằng số dòng khi bấm chip; đọc chéo có trần <see cref="MaxCrossHotelRows"/>. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<CustomerGuestClassCountDTO>>> Count(CustomerCountCommand command, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(command.HotelId, ct);
            if (view.Error != null)
                return APIResponseWith<List<CustomerGuestClassCountDTO>>.WithMessage(false, view.Error, nameof(CustomerSearchPagedCommand.HotelId));

            command.GuestClassId = null;   // chiều của chip: không lọc theo chính nó
            Dictionary<int, int> counts;
            if (view.IsCrossHotel)
            {
                var predicate = await CustomerListFilter.BuildAsync(command, _consents, view.HotelId, _cardAccess.CanSearchPartialNumber(), ct);
                var rows = await _repository.GetAllFromHotelAsync(view.HotelId, predicate, ct);   // CHỈ ĐỌC
                if (rows.Count > MaxCrossHotelRows)
                    return APIResponseWith<List<CustomerGuestClassCountDTO>>.WithMessage(false, CrossHotelTooManyMessage, nameof(CustomerSearchPagedCommand.HotelId));
                counts = rows.GroupBy(x => x.GuestClassId ?? 0).ToDictionary(g => g.Key, g => g.Count());
            }
            else
            {
                counts = await _repository.CountByGuestClassAsync(await CustomerListFilter.BuildAsync(command, _consents, null, _cardAccess.CanSearchPartialNumber(), ct), ct);
            }

            var classes = view.IsCrossHotel
                ? await _guestClasses.GetAllFromHotelAsync(view.HotelId, cancellationToken: ct)   // CHỈ ĐỌC
                : await _guestClasses.GetAllAsync(ct);
            var result = new List<CustomerGuestClassCountDTO> { new() { Status = null, Count = counts.Values.Sum() } };
            result.AddRange(classes.Where(x => x.Status).Select(x => new CustomerGuestClassCountDTO { Status = x.Id, Count = counts.GetValueOrDefault(x.Id) }));
            return APIResponseWith<List<CustomerGuestClassCountDTO>>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerGuestClassCountDTO>>(ex); }
    }

    /// <summary>Nạp hồ sơ mới nhất trước khi mở hộp.</summary>
    /// <param name="id">Id khách.</param>
    /// <param name="hotelId">Khách sạn đang xem (khác khách sạn của vai trò ⇒ chỉ đọc).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hồ sơ, hoặc «Dữ liệu không tồn tại»; <paramref name="hotelId"/> trống mà bản ghi khách sạn khác ⇒ 403.</returns>
    public async Task<APIResponse<CustomerDTO>> GetById(int id, int? hotelId, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(hotelId, ct);
            if (view.Error != null)
                return Invalid(view.Error, nameof(CustomerSearchPagedCommand.HotelId));
            int? crossHotelId = view.IsCrossHotel ? view.HotelId : null;

            var entity = crossHotelId is { } source
                ? (await _repository.GetAllFromHotelAsync(source, x => x.Id == id, ct)).FirstOrDefault()
                : await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi → «Dữ liệu không tồn tại».
            if (entity == null)
                return Invalid(ResponseMessages.NotFound, null);

            var dto = await ToDtoAsync(entity, crossHotelId, ct);
            await LogViewAsync(entity.Id);
            return APIResponseWith<CustomerDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerDTO>(ex); }
    }

    /// <summary>Khách sạn cho ô lọc Khách sạn.</summary>
    /// <param name="key">Từ khoá Mã / Tên.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 10 khách sạn đang Sử dụng, khách sạn của vai trò xếp đầu (R-03-03-4).</returns>
    public async Task<APIResponse<List<CustomerHotelOptionDTO>>> SearchHotels(string? key, CancellationToken ct = default)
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
                .Select(x => new CustomerHotelOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}", IsCurrent = x.Id == current })
                .ToList();
            return APIResponseWith<List<CustomerHotelOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerHotelOptionDTO>>(ex); }
    }

    /// <summary>Người dùng cho ô «Nhân viên chăm sóc».</summary>
    /// <param name="key">Từ khoá tên.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 10 người dùng chưa khoá — CHỈ Id và tên hiển thị.</returns>
    public async Task<APIResponse<List<CustomerCareStaffOptionDTO>>> SearchCareStaff(string? key, CancellationToken ct = default)
    {
        try
        {
            var keyword = (key ?? string.Empty).Trim().ToLower();
            var users = await _users.SearchTopAsync(
                MaxOptions,
                x => !x.IsLock && (keyword == "" || x.DisplayName.ToLower().Contains(keyword) || x.UserName!.ToLower().Contains(keyword)),
                q => q.OrderBy(x => x.DisplayName).ThenBy(x => x.Id),
                cancellationToken: ct);

            var options = users
                .Select(x => new CustomerCareStaffOptionDTO { Id = x.Id, DisplayName = string.IsNullOrWhiteSpace(x.DisplayName) ? x.UserName ?? string.Empty : x.DisplayName })
                .ToList();
            return APIResponseWith<List<CustomerCareStaffOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerCareStaffOptionDTO>>(ex); }
    }

    /// <summary>Hạng khách cho ô chọn / ô lọc «Hạng khách».</summary>
    /// <param name="hotelId">Khách sạn đang xem (trống = khách sạn của vai trò).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>MỌI hạng của khách sạn (kể cả Ngừng sử dụng, kèm <c>Status</c> — bên dùng tự ẩn khỏi ô chọn mới, R-01-02-7), sắp theo Tên tăng dần theo bảng so sánh tiếng Việt (R-01-02-18); khách sạn không hợp lệ ⇒ lỗi.</returns>
    /// <remarks>[Rule] Danh mục theo khách sạn (A-97): đọc theo yêu cầu, KHÔNG cache dùng chung (A-84 mục 4). Khách sạn khác ⇒ đọc chéo CHỈ ĐỌC (R-03-03-16) [AI-PROPOSED]. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<MinGuestClassDTO>>> SearchGuestClasses(int? hotelId, CancellationToken ct = default)
    {
        try
        {
            var view = await ResolveViewHotelAsync(hotelId, ct);
            if (view.Error != null)
                return APIResponseWith<List<MinGuestClassDTO>>.WithMessage(false, view.Error, nameof(CustomerSearchPagedCommand.HotelId));

            var rows = view.IsCrossHotel
                ? await _guestClasses.GetAllFromHotelAsync(view.HotelId, cancellationToken: ct)   // CHỈ ĐỌC
                : await _guestClasses.GetAllAsync(ct);
            var ordered = rows.OrderBy(x => x.Name, _vietnameseOrder).ThenBy(x => x.Id).ToList();
            return APIResponseWith<List<MinGuestClassDTO>>.StatusOk(_mapper.Map<List<MinGuestClassDTO>>(ordered));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<MinGuestClassDTO>>(ex); }
    }

    /// <summary>Khách trùng cho hộp cảnh báo.</summary>
    /// <param name="command">Giá trị đang nhập + Id khi sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách trùng của khách sạn của vai trò, dòng chặn xếp đầu.</returns>
    /// <remarks>
    /// [Rule] Nhãn đầu tiên theo thứ tự giấy tờ + quốc tịch → giấy tờ khác quốc tịch → điện thoại (R-03-03-24); thêm: dòng «giấy tờ + quốc tịch» là CHẶN (R-03-03-26); sửa: dòng đó cũng CHẶN khi cặp giấy tờ + quốc tịch đổi (A-142),
    /// trùng mềm chỉ khi giấy tờ / điện thoại đổi (R-03-03-31), luôn loại trừ chính hồ sơ. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<CustomerDuplicateDTO>>> FindDuplicates(FindCustomerDuplicatesCommand command, CancellationToken ct = default)
    {
        try
        {
            await EnsureWriteHotelAsync(command.HotelId, ct);
            // Thêm: luôn xét chặn + mềm. Sửa: chặn khi cặp giấy tờ + quốc tịch đổi (A-142, như Edit), mềm khi giấy tờ / điện thoại đổi (R-03-03-31) — cùng điều kiện với Edit để hộp hiện đúng lý do máy chủ từ chối.
            var checkBlocking = true;
            var checkSimilar = true;
            if (command.Id is { } id)
            {
                var existing = await _repository.GetByIdAsync(id, cancellationToken: ct);
                if (existing == null)
                    return APIResponseWith<List<CustomerDuplicateDTO>>.WithMessage(false, ResponseMessages.NotFound);
                checkBlocking = command.NationalityId is { } nationality && SameDocumentKeyChanged(existing, command.IdentificationCard, nationality);
                checkSimilar = DuplicateKeysChanged(existing, command.IdentificationCard, command.Phone);
                if (!checkBlocking && !checkSimilar)
                    return APIResponseWith<List<CustomerDuplicateDTO>>.StatusOk([]);
            }

            var rows = checkSimilar
                ? await CustomerQueries.FindDuplicatesAsync(_repository, command.IdentificationCard, CustomerRules.NormalizePhone(command.Phone), command.Id ?? 0, MaxDuplicates, ct)
                : [];
            // Hồ sơ chặn phải luôn hiện, kể cả khi nằm ngoài trần số dòng; loại trừ chính hồ sơ đang sửa.
            if (checkBlocking && command.NationalityId is { } nationalityId
                && await CustomerQueries.FindSameDocumentAsync(_repository, command.IdentificationCard, nationalityId, ct, excludeId: command.Id ?? 0) is { } blocking
                && rows.All(x => x.Id != blocking.Id))
                rows.Insert(0, blocking);

            var names = await CustomerLookups.NationalityNamesAsync(_nationalities, rows.Select(x => x.NationalityId), ct);
            var items = rows
                .Select(x =>
                {
                    var type = command.IdentificationCard != null && x.IdentificationCard == command.IdentificationCard
                        ? (x.NationalityId == command.NationalityId ? ECustomerDuplicateType.IdAndNationality : ECustomerDuplicateType.IdOtherNationality)
                        : ECustomerDuplicateType.Phone;
                    return new CustomerDuplicateDTO
                    {
                        Id = x.Id,
                        FullName = x.FullName,
                        // Khớp THEO SỐ = người dùng vừa gõ đúng số đó ⇒ giữ đủ (giao diện dùng số này tìm hồ sơ); khớp vì lý do khác ⇒ che.
                        IdentificationCard = type == ECustomerDuplicateType.Phone ? IdentityNumberMask.Apply(x.IdentificationCard) : x.IdentificationCard,
                        NationalityId = x.NationalityId,
                        NationalityName = names.GetValueOrDefault(x.NationalityId) ?? string.Empty,
                        Phone = x.Phone,
                        CreatedDate = x.CreatedDate,
                        MatchType = type,
                        MatchTypeName = type.ToDisplayName(),
                        IsBlocking = checkBlocking && type == ECustomerDuplicateType.IdAndNationality,
                    };
                })
                .OrderBy(x => x.MatchType)
                .ThenBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<CustomerDuplicateDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerDuplicateDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu một khách theo bảng.</summary>
    /// <param name="id">Id khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Bảng, số) có số &gt; 0; Id không còn ⇒ rỗng.</returns>
    public async Task<APIResponse<List<CustomerReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Khách sạn khác ⇒ 403; không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<CustomerReferenceCountDTO>>.StatusOk([]);

            return APIResponseWith<List<CustomerReferenceCountDTO>>.StatusOk(await _references.CountAsync(id, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerReferenceCountDTO>>(ex); }
    }

    /// <summary>
    /// Trần CỨNG số khách khớp bộ lọc khi ĐỌC CHÉO khách sạn khác (A-140 «PartnerGroup đọc chéo có trần»; A-131(2); Dev chốt theo đề xuất reviewer 2026-12-03, A-142). Hàm đọc chéo của H1 (<c>GetAllFromHotelAsync</c>) không phân trang ở CSDL
    /// nên nhánh đọc chéo sắp + cắt trang trong bộ nhớ; quá trần ⇒ lỗi rõ «hãy lọc hẹp hơn». [AI-PROPOSED: 1000 như PartnerGroup; phân trang / đếm ở CSDL cần thêm hàm vào lớp nền HotelScope (ngoài module — backlog).]
    /// </summary>
    public const int MaxCrossHotelRows = 1000;

    /// <summary>Câu báo khi đọc chéo vượt <see cref="MaxCrossHotelRows"/> (không chứa dữ liệu cá nhân — R-03-03-61).</summary>
    public static readonly string CrossHotelTooManyMessage = $"Khách sạn đang xem có hơn {MaxCrossHotelRows} khách khớp bộ lọc — hãy lọc hẹp hơn (Họ tên, Điện thoại, Quốc tịch…)";
}
