using System.Linq.Expressions;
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
/// Phần ĐỌC của <see cref="TicketPriceForHourService"/>: danh sách phân trang ở máy chủ (R-04-02-24/25), hàng chip, GetById kèm cảnh báo thiếu mốc, bốn ô chọn (R-04-02-2/29). Mọi truy vấn chỉ thấy khách sạn đang mở (R-04-02-1).
/// </summary>
public partial class TicketPriceForHourService
{
    /// <summary>Danh sách tiêu đề giá giờ của khách sạn đang mở.</summary>
    /// <param name="command">Bộ lọc, phân trang, sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang kèm tổng số dòng khớp, có tên loại phòng và nhóm.</returns>
    /// <remarks>[Rule] Mặc định 50 dòng, tối đa 100, Id giảm dần (R-04-02-24); sắp theo cột ngoài danh sách rơi về mặc định; sắp cột trùng giá trị thì phá hoà bằng Id giảm dần. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<TicketPriceForHourDTO>>> SearchPagedAsync(TicketPriceForHourSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = BuildListPredicate(command);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields).Split(',')[0].Trim();
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => sortBy.Length == 0 ? q.OrderByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<TicketPriceForHour, TicketPriceForHourDTO>(data);
            var (roomTypes, partnerGroups) = await LoadNamesAsync(data.Data ?? [], ct);
            var rows = result.Data ?? [];
            foreach (var dto in rows)
            {
                dto.RoomTypeName = roomTypes.GetValueOrDefault(dto.RoomTypeId);
                dto.PartnerGroupName = partnerGroups.GetValueOrDefault(dto.PartnerGroupId);
            }

            await _userMapping.MapUserObjectsAsync<TicketPriceForHourDTO, MinApplicationUserDTO>(rows);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<TicketPriceForHourDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với danh sách; bỏ cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(TicketPriceForHourCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.IsActive = null;
            var raw = await _repository.CountByStatusAsync(BuildListPredicate(command), ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy bản ghi mới nhất của một tiêu đề, kèm số mốc, cách chọn mốc và cảnh báo thiếu mốc.</summary>
    /// <param name="id">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tiêu đề chi tiết, hoặc "Dữ liệu không tồn tại".</returns>
    /// <remarks>[Rule] Khách sạn khác ⇒ 403 (R-04-02-1). KHÔNG nhúng danh sách mốc (R88). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<TicketPriceForHourDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            if (entity == null)
                return Fail(ResponseMessages.NotFound);

            return APIResponseWith<TicketPriceForHourDTO>.StatusOk(await ToDetailDtoAsync(entity, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceForHourDTO>(ex); }
    }

    /// <inheritdoc />
    public Task<APIResponse<List<TicketPriceForHourRoomTypeOptionDTO>>> SearchRoomTypes(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default)
        => SearchRoomTypeOptionsAsync(command, activeOnly: false, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<TicketPriceForHourRoomTypeOptionDTO>>> SearchActiveRoomTypes(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default)
        => SearchRoomTypeOptionsAsync(command, activeOnly: true, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<TicketPriceForHourPartnerGroupOptionDTO>>> SearchPartnerGroups(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default)
        => SearchPartnerGroupOptionsAsync(command, activeOnly: false, ct);

    /// <inheritdoc />
    public Task<APIResponse<List<TicketPriceForHourPartnerGroupOptionDTO>>> SearchActivePartnerGroups(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default)
        => SearchPartnerGroupOptionsAsync(command, activeOnly: true, ct);

    /// <summary>
    /// Hàm làm gì: dựng điều kiện danh sách — bộ lọc chuẩn (<c>SearchBuilder</c>: loại phòng, nhóm, Hoạt động) ghép điều kiện tìm Tên của repository khi từ khoá khác rỗng sau khi cắt (R-04-02-25).
    /// Tham số: <paramref name="command"/>. Trả về: biểu thức lọc. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <returns>Điều kiện lọc.</returns>
    private Expression<Func<TicketPriceForHour, bool>> BuildListPredicate<TSearch>(TSearch command)
        where TSearch : TicketPriceForHourSearchPagedCommand
    {
        var keyword = (command.Name ?? string.Empty).Trim();
        return SearchBuilder.BuildPredicate<TicketPriceForHour, TSearch>(command, keyword.Length == 0 ? null : _repository.NameContains(keyword));
    }

    /// <summary>
    /// Hàm làm gì: ô chọn / ô lọc loại phòng — tối đa 20 mục của khách sạn đang mở theo Thứ tự rồi Mã, lọc Mã / Tên theo từ khoá, tuỳ chọn chỉ đang Sử dụng.
    /// Tham số: <paramref name="command"/>, <paramref name="activeOnly"/>, <paramref name="ct"/>. Trả về: danh sách. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="activeOnly">Chỉ đang Sử dụng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    private async Task<APIResponse<List<TicketPriceForHourRoomTypeOptionDTO>>> SearchRoomTypeOptionsAsync(TicketPriceForHourOptionLookupCommand command, bool activeOnly, CancellationToken ct)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var rows = await _roomTypeRepository.SearchTopAsync(
                MaxOptions,
                x => (!activeOnly || x.Status) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Order).ThenBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<TicketPriceForHourRoomTypeOptionDTO>>.StatusOk(rows
                .Select(x => new TicketPriceForHourRoomTypeOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}" })
                .ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<TicketPriceForHourRoomTypeOptionDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: ô chọn / ô lọc nhóm nguồn khách — tối đa 20 nhóm của khách sạn đang mở theo Tên; chỉ đọc Id, Tên, trạng thái, khách sạn (R-04-02-3); nhóm đang Sử dụng chưa có tiêu đề bật nào (mọi loại phòng) thêm « (chưa có giá giờ)» (R-04-02-29, không chặn).
    /// Tham số: <paramref name="command"/>, <paramref name="activeOnly"/>, <paramref name="ct"/>. Trả về: danh sách. Tác dụng phụ: hai lần đọc.
    /// </summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="activeOnly">Chỉ đang Sử dụng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    private async Task<APIResponse<List<TicketPriceForHourPartnerGroupOptionDTO>>> SearchPartnerGroupOptionsAsync(TicketPriceForHourOptionLookupCommand command, bool activeOnly, CancellationToken ct)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var groups = await _partnerGroupRepository.SearchTopAsync(
                MaxOptions,
                x => (!activeOnly || x.Status) && (key == "" || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Name).ThenBy(x => x.Id),
                x => new PartnerGroup { Id = x.Id, HotelId = x.HotelId, Name = x.Name, Status = x.Status },
                ct);
            var ids = groups.Select(x => x.Id).ToList();
            var priced = ids.Count == 0
                ? []
                : (await _repository.SearchAsync(x => x.IsActive && ids.Contains(x.PartnerGroupId), select: x => new { x.PartnerGroupId }, cancellationToken: ct)).Select(x => x.PartnerGroupId).ToHashSet();

            return APIResponseWith<List<TicketPriceForHourPartnerGroupOptionDTO>>.StatusOk(groups
                .Select(x => new TicketPriceForHourPartnerGroupOptionDTO
                {
                    Id = x.Id,
                    Name = x.Name,
                    HasActivePrice = priced.Contains(x.Id),
                    DisplayName = x.Status && !priced.Contains(x.Id) ? x.Name + TicketPriceForHourRules.NoActivePriceSuffix : x.Name,
                })
                .ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<TicketPriceForHourPartnerGroupOptionDTO>>(ex); }
    }
}
