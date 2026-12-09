using System.Globalization;
using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="ServiceService"/>: SearchPaged · Count (hàng chip) · GetById · CountReferences · CountReferencesBatch · các ô chọn (loại dịch vụ, kho, mức thuế, mức phí) · mức mặc định của khách sạn. Không ghi CSDL, không nhật ký.
/// </summary>
public partial class ServiceService
{
    /// <summary>Thứ tự tên của ô chọn đơn vị tính — tăng dần theo bảng so sánh tiếng Việt (R-01-03-18).</summary>
    private static readonly StringComparer _unitNameOrder = StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);

    /// <summary>Tìm kiếm / lọc / sắp xếp / phân trang dịch vụ của khách sạn đang làm việc (cũng là nguồn dữ liệu của Export).</summary>
    /// <param name="command">Bộ lọc ở tiêu đề cột + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="ServiceDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Chỉ dịch vụ của khách sạn đang làm việc (R-02-10-1), kể cả Ngừng sử dụng. Cỡ trang mặc định 50, tối đa 100 (<c>ListStandard.ClampPageSize</c> — R-02-10-40); thứ tự mặc định Mã tăng dần khi client không gửi cột sắp (hoặc gửi cột ngoài danh sách cho phép).
    /// Lọc Đơn vị chọn nhiều dựng riêng (cột <c>UnitId</c> cho phép NULL). Mỗi dòng gắn tên loại / đơn vị / kho + nhãn theo lô (không N+1). [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<ServiceDTO>>> SearchPagedAsync(ServiceSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = BuildPredicate(command);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            if (sortBy.Length == 0)
            {
                sortBy = nameof(Service.Code);   // thứ tự mặc định R-02-10-40: Mã tăng dần (Mã duy nhất trong khách sạn nên thứ tự ổn định)
                ascending = true;
            }

            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Service, ServiceDTO>(data);
            await HydrateAsync(result.Data, ct);
            await _userMapping.MapUserObjectsAsync<ServiceDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceDTO>>(ex); }
    }

    /// <summary>Đếm số dịch vụ theo Sử dụng / Ngừng sử dụng cho hàng chip trạng thái (M1).</summary>
    /// <param name="command">Bộ lọc (bỏ qua cột chip Status).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>«Tất cả · Sử dụng · Ngừng sử dụng» kèm số đếm.</returns>
    /// <remarks>[Rule] Cùng bộ lọc với SearchPaged NHƯNG bỏ cột chip: nếu không số đếm co về đúng chip đang chọn. Một câu GROUP BY ở CSDL, trong khách sạn của vai trò; nhóm trống do <c>StatusCountBuilder</c> điền 0.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ServiceCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var raw = await _repository.CountByStatusAsync(BuildPredicate(command), ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Nạp một dịch vụ theo Id (mở hộp Sửa).</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi MỚI NHẤT; "Dữ liệu không tồn tại" khi không còn.</returns>
    /// <remarks>[Rule] Dịch vụ của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, không trả dữ liệu (R-02-10-1). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<ServiceDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại".
            if (entity == null)
                return Fail(ResponseMessages.NotFound);
            return APIResponseWith<ServiceDTO>.StatusOk(await ToDtoAsync(entity, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceDTO>(ex); }
    }

    /// <summary>Đếm tham chiếu của MỘT dịch vụ theo từng bảng (xoá chặn · cảnh báo ngừng sử dụng · chặn khi đang gán).</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các bảng có tổng &gt; 0 (Transaction · PartnerReceipt · HotelServiceBinding); rỗng khi dịch vụ không còn.</returns>
    /// <remarks>
    /// [Rule] PHẠM VI TRƯỚC, TÍNH SAU (A-84 mục 2/3): dịch vụ của khách sạn KHÁC ⇒ <c>ExistsAsync</c> ném <c>HotelAccessDeniedException</c> ⇒ 403, không đếm; không còn ⇒ danh sách rỗng. Đếm CHỈ trong khách sạn của vai trò, mọi trạng thái; ProductsService KHÔNG tính (R-02-10-37).
    /// [Side-effect] Ba truy vấn đọc (mỗi bảng MỘT), không ghi.
    /// </remarks>
    public async Task<APIResponse<List<ServiceReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<ServiceReferenceCountDTO>>.StatusOk([]);
            var counts = await CountAllReferencesAsync([id], ct);
            return APIResponseWith<List<ServiceReferenceCountDTO>>.StatusOk(counts.ToItems(id));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp xác nhận «Đặt Ngừng sử dụng» hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn (chỉ dùng SelectedIds).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng ĐANG Sử dụng có số tham chiếu &gt; 0 (kèm ActiveCount chặn); rỗng ⇒ giao diện gọi thẳng BatchDeactivate.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua); Id không còn bị bỏ qua. Có Id của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 cả lô, không trả một phần. Không chọn / vượt 100 dòng ⇒ từ chối như hàm lô khác (R53.G).
    /// [Side-effect] Tải dòng theo Id + MỘT truy vấn đếm mỗi bảng; không ghi.
    /// </remarks>
    public async Task<APIResponse<List<ServiceBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<ServiceBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<ServiceBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.Status).ToList();
            if (active.Count == 0)
                return APIResponseWith<List<ServiceBatchReferenceCountDTO>>.StatusOk([]);

            var counts = await CountAllReferencesAsync(active.Select(x => x.Id).ToList(), ct);
            var items = active
                .Select(x => new ServiceBatchReferenceCountDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Count = counts.Total(x.Id),
                    ActiveCount = counts.Blocking(x.Id),
                    BindingCode = counts.BindingCode(x.Id),
                })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<ServiceBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceBatchReferenceCountDTO>>(ex); }
    }

    /// <summary>Ô chọn loại dịch vụ của khách sạn đang mở (ô lọc ở tiêu đề cột + ô chọn của hộp THÊM).</summary>
    /// <param name="command">Từ khoá + cờ chỉ loại đang Sử dụng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 loại theo Mã tăng dần, kèm Nature / PaymentKind / RequireRoom.</returns>
    /// <remarks>[Rule] CHỈ loại của khách sạn đang mở (repository có phạm vi); <c>ActiveOnly</c> = true cho hộp THÊM (R-02-10-5/6) — máy chủ vẫn kiểm lại ở Create, không tin ô chọn. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<ServiceTypeOptionDTO>>> SearchServiceTypes(ServiceTypeLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var activeOnly = command.ActiveOnly;
            var types = await _serviceTypeRepository.SearchTopAsync(
                MaxLookupItems,
                x => (!activeOnly || x.Status) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            var options = types
                .Select(x => new ServiceTypeOptionDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    DisplayName = $"{x.Code} - {x.Name}",
                    Nature = x.Nature,
                    PaymentKind = x.PaymentKind,
                    RequireRoom = x.RequireRoom,
                    Status = x.Status,
                })
                .ToList();
            return APIResponseWith<List<ServiceTypeOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceTypeOptionDTO>>(ex); }
    }

    /// <summary>Ô chọn kho xuất — kho ĐANG Sử dụng của khách sạn đang mở.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 kho theo Mã tăng dần (mục «Mặc định: Kho chính» do giao diện thêm — R-02-10-30).</returns>
    /// <remarks>[Rule] CHỈ kho của khách sạn đang mở, <c>IsActive</c> = true (R-02-10-30); máy chủ vẫn kiểm lại ở Create / Edit. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<ServiceWarehouseOptionDTO>>> SearchWarehouses(ServiceWarehouseLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var warehouses = await _warehouseRepository.SearchTopAsync(
                MaxLookupItems,
                x => x.IsActive && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            var options = warehouses
                .Select(x => new ServiceWarehouseOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}" })
                .ToList();
            return APIResponseWith<List<ServiceWarehouseOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceWarehouseOptionDTO>>(ex); }
    }

    /// <summary>Đơn vị tính cho ô chọn «Đơn vị tính» và ô lọc cột Đơn vị.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>MỌI đơn vị của khách sạn (kể cả Ngừng sử dụng, kèm <c>Status</c> — bên dùng tự ẩn khỏi ô chọn mới), Tên tăng dần theo bảng so sánh tiếng Việt (R-01-03-18).</returns>
    /// <remarks>[Rule] Danh mục theo khách sạn (A-97, R-02-10-8): đọc theo yêu cầu qua repository CÓ PHẠM VI, KHÔNG cache dùng chung (A-84 mục 4); đơn vị chưa gán khách sạn ⇒ bị chặn. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<MinUnitDTO>>> SearchUnits(CancellationToken ct = default)
    {
        // Trần của ô chọn (A-140 «SearchUnits có trần»): đơn vị của MỘT khách sạn — 1000 là giới hạn an toàn bộ nhớ, không phải luật nghiệp vụ [AI-PROPOSED].
        const int maxUnits = 1000;
        try
        {
            // Chỉ chiếu 4 cột của MinUnitDTO; CSDL sắp theo Id để Take lặp lại được, thứ tự Tên tiếng Việt vẫn sắp trong bộ nhớ như cũ.
            var units = await _unitRepository.SearchTopAsync(maxUnits, orderBy: q => q.OrderBy(x => x.Id),
                select: x => new Unit { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }, cancellationToken: ct);
            var ordered = units.OrderBy(x => x.Name, _unitNameOrder).ThenBy(x => x.Id).ToList();
            return APIResponseWith<List<MinUnitDTO>>.StatusOk(_mapper.Map<List<MinUnitDTO>>(ordered));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<MinUnitDTO>>(ex); }
    }

    /// <summary>Mức thuế (Tax) đang Sử dụng của khách sạn — chỉ GIÁ TRỊ, không Id (prep-prompt mục 5).</summary>
    /// <param name="command">Từ khoá theo giá trị hiển thị.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mức theo Percentage tăng dần.</returns>
    /// <remarks>[Rule] Nuôi ô «Chọn từ danh mục» của Thuế suất và cảnh báo mềm M7 «mức thuế chưa có trong danh mục» (R-02-10-13; máy chủ KHÔNG đòi mức nằm trong danh mục). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<ServiceRateLevelDTO>>> SearchTaxLevels(ServiceRateLookupCommand command, CancellationToken ct = default)
        => await SearchRateLevelsAsync(ETaxServiceChargeType.Tax, command, ct);

    /// <summary>Mức phí dịch vụ (ServiceCharge) đang Sử dụng của khách sạn — chỉ GIÁ TRỊ, không Id.</summary>
    /// <param name="command">Từ khoá theo giá trị hiển thị.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mức theo Percentage tăng dần.</returns>
    /// <remarks>[Rule] Nuôi ô «Chọn từ danh mục» của Phí dịch vụ. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<ServiceRateLevelDTO>>> SearchChargeLevels(ServiceRateLookupCommand command, CancellationToken ct = default)
        => await SearchRateLevelsAsync(ETaxServiceChargeType.ServiceCharge, command, ct);

    /// <summary>Mức thuế / phí mặc định của khách sạn đang làm việc để điền sẵn lúc mở hộp THÊM dịch vụ Revenue.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>Hotel.DefaultTaxRate</c> / <c>DefaultServiceCharge</c> (null khi cột trống ⇒ ô để trống).</returns>
    /// <remarks>[Rule] R-02-10-12: điền sẵn chỉ lúc mở form THÊM — KHÔNG sửa dịch vụ đã có, KHÔNG hồi tố. Khách sạn lấy từ ngữ cảnh của request (đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c>, fail-closed). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<ServiceCreateDefaultsDTO>> GetCreateDefaults(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotelRepository.GetByIdAsync(hotelId, cancellationToken: ct);
            return APIResponseWith<ServiceCreateDefaultsDTO>.StatusOk(new ServiceCreateDefaultsDTO
            {
                DefaultTaxRate = hotel?.DefaultTaxRate,
                DefaultServiceCharge = hotel?.DefaultServiceCharge,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceCreateDefaultsDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì (R47.K — <see cref="IExportRowsEnricher{TDTO}"/>): điền tên loại dịch vụ / đơn vị / kho (+ Nature, nhãn hiệu lực…) cho dòng Xuất Excel ở chế độ «dòng đã chọn» (<c>SelectedIds</c>) — chế độ đó chỉ map entity → DTO nên ba cột tra cứu của <c>export.json</c> ra TRỐNG nếu không có hàm này.
    /// Tham số: <paramref name="rows"/> — các DTO chưa điền (sửa tại chỗ); <paramref name="ct"/> — token huỷ. Trả về: không. Tác dụng phụ: chỉ ĐỌC (đúng <see cref="HydrateAsync"/> mà <see cref="SearchPagedAsync"/> dùng — một truy vấn mỗi bảng, không ghi).
    /// </summary>
    public async Task EnrichExportRowsAsync(List<ServiceDTO> rows, CancellationToken ct = default)
        => await HydrateAsync(rows, ct);

    /// <summary>Hàm làm gì: chung cho <see cref="SearchTaxLevels"/> và <see cref="SearchChargeLevels"/> — mức đang Sử dụng của khách sạn theo loại, Percentage tăng dần, lọc theo từ khoá trên giá trị hiển thị. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<APIResponse<List<ServiceRateLevelDTO>>> SearchRateLevelsAsync(ETaxServiceChargeType type, ServiceRateLookupCommand command, CancellationToken ct)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim();
            var rows = await _taxRepository.GetAllAsync(x => x.Type == type && x.Status, ct);
            var levels = rows
                .OrderBy(x => x.Percentage)
                .Select(x => new ServiceRateLevelDTO { Percentage = x.Percentage, DisplayName = $"{x.Percentage.ToString("0.##", CultureInfo.InvariantCulture)}%" })
                .Where(x => key.Length == 0 || x.DisplayName.Contains(key, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return APIResponseWith<List<ServiceRateLevelDTO>>.StatusOk(levels);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceRateLevelDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: dựng điều kiện lọc từ bộ lọc ở tiêu đề cột — <c>SearchBuilder</c> lo Loại dịch vụ / Mã / Tên / Trạng thái; lọc Đơn vị CHỌN NHIỀU dựng riêng vì cột <c>UnitId</c> cho phép NULL (hàng NULL không khớp).
    /// Tham số: <paramref name="command"/> — bộ lọc. Trả về: biểu thức lọc. Tác dụng phụ: không.
    /// </summary>
    private static Expression<Func<Service, bool>> BuildPredicate(ServiceSearchPagedCommand command)
    {
        var predicate = SearchBuilder.BuildPredicate<Service, ServiceSearchPagedCommand>(command);
        var unitIds = command.UnitIds is { Count: > 0 } ? command.UnitIds.Distinct().ToList() : null;
        if (unitIds == null)
            return predicate;
        Expression<Func<Service, bool>> byUnit = x => x.UnitId != null && unitIds.Contains(x.UnitId.Value);
        return SearchBuilder.Combine(predicate, byUnit);
    }
}
