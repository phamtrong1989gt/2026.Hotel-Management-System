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
/// Phần ĐỌC của <see cref="NotificationRuleService"/>: SearchPaged · Count · GetById · Catalog · TemplateOptions. Không ghi CSDL, không nhật ký (R-14-02-28).
/// MỌI hàm chỉ thấy quy tắc / mẫu của khách sạn đang mở (R-14-02-1); hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403.
/// </summary>
public partial class NotificationRuleService
{
    /// <summary>Tìm kiếm phân trang quy tắc thông báo.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang kèm tổng số dòng; mỗi dòng kèm Mã / Tên / cờ hoạt động của mẫu.</returns>
    /// <remarks>[Rule] Mặc định 50, tối đa 100 dòng; không gửi cột sắp (hoặc cột ngoài danh sách) ⇒ loại, kênh rồi Id (<c>[SearchDefaultSort]</c> của entity) — R-14-02-29. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<NotificationRuleDTO>>> SearchPagedAsync(NotificationRuleSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = await BuildPredicateAsync(command, ct);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => sortBy.Length == 0 ? q.ApplyDefaultSort() : q.OrderByDynamic(sortBy, ascending).ThenBy(x => x.Id),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<NotificationRule, NotificationRuleDTO>(data);
            if (result.Data is { } items)
                await AttachTemplatesAsync(items, ct);
            await _userMapping.MapUserObjectsAsync<NotificationRuleDTO, MinApplicationUserDTO>(result.Data);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NotificationRuleDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip: Tất cả · Hoạt động · Ngừng hoạt động.</summary>
    /// <param name="command">Bộ lọc; <c>IsActive</c> và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip.</returns>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(NotificationRuleCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.IsActive = null;   // cột chip không tự lọc chính nó
            var predicate = await BuildPredicateAsync(command, ct);
            var raw = await _repository.CountByIsActiveAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Nạp quy tắc mới nhất theo Id trước khi mở hộp sửa.</summary>
    /// <param name="id">Id quy tắc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi; "Dữ liệu không tồn tại" khi không còn; khách sạn khác ⇒ 403 (R-14-02-1).</returns>
    public async Task<APIResponse<NotificationRuleDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            if (entity == null)
                return Fail<NotificationRuleDTO>(ResponseMessages.NotFound);

            return APIResponseWith<NotificationRuleDTO>.StatusOk(await ToDtoAsync(entity, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationRuleDTO>(ex); }
    }

    /// <summary>Danh mục cố định 14 loại thông báo: kênh cho phép, số nhắc, giờ gửi (R-14-02-4, -7, -8).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh mục theo thứ tự nhóm rồi thứ tự loại.</returns>
    public Task<APIResponse<List<NotificationRuleCatalogDTO>>> Catalog(CancellationToken ct = default)
    {
        var items = NotificationTriggerCatalog.All
            .OrderBy(x => x.Group)
            .ThenBy(x => x.Trigger)
            .Select(ToCatalogDto)
            .ToList();
        return Task.FromResult(APIResponseWith<List<NotificationRuleCatalogDTO>>.StatusOk(items));
    }

    /// <summary>Mẫu chọn được cho một loại + kênh của khách sạn đang mở.</summary>
    /// <param name="command">Loại, kênh, mẫu đang gắn của quy tắc đang sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mẫu đang hoạt động khớp loại + kênh (sắp theo Mã), kèm mẫu đang gắn dù đã ngừng nếu khớp; lỗi khi loại / kênh thiếu hoặc không cho phép.</returns>
    /// <remarks>[Rule] R-14-02-6, -72. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<NotificationRuleTemplateOptionDTO>>> TemplateOptions(NotificationRuleTemplateOptionsCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.TriggerCode is not { } trigger || !Enum.IsDefined(trigger))
                return Fail<List<NotificationRuleTemplateOptionDTO>>(NotificationRuleRules.TriggerMessage, nameof(command.TriggerCode));
            if (command.Channel is not { } channel)
                return Fail<List<NotificationRuleTemplateOptionDTO>>(NotificationRuleRules.ChannelRequiredMessage, nameof(command.Channel));
            var error = NotificationRuleRules.CheckChannel(trigger, channel);
            if (error != null)
                return Fail<List<NotificationRuleTemplateOptionDTO>>(error);

            var current = command.CurrentTemplateId ?? 0;
            var rows = await _templates.SearchAsync(
                x => x.TriggerCode == trigger && x.Channel == channel && (x.IsActive || x.Id == current),
                q => q.OrderBy(x => x.Code).ThenBy(x => x.Id),
                x => new NotificationRuleTemplateOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive },
                cancellationToken: ct);
            return APIResponseWith<List<NotificationRuleTemplateOptionDTO>>.StatusOk(rows);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NotificationRuleTemplateOptionDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: dựng điều kiện lọc của danh sách và chip: lọc theo tên cột bằng <c>SearchBuilder</c>; Loại (cột lưu chuỗi mã) và ô chữ «Mẫu» (Mã hoặc Tên mẫu — hỏi repository mẫu CÓ PHẠM VI) dựng tay. Trả về: điều kiện. Tác dụng phụ: một truy vấn khi lọc theo mẫu.
    /// </summary>
    private async Task<Expression<Func<NotificationRule, bool>>> BuildPredicateAsync<TCommand>(TCommand command, CancellationToken ct)
        where TCommand : NotificationRuleSearchPagedCommand
    {
        Expression<Func<NotificationRule, bool>> custom = x => true;
        if (command.TriggerCode is { Count: > 0 } triggers)
        {
            var codes = triggers.Where(t => Enum.IsDefined(t)).Select(NotificationTriggerCodes.ToCode).ToList();
            custom = SearchBuilder.Combine(custom, x => codes.Contains(x.TriggerCode));
        }
        if (!string.IsNullOrWhiteSpace(command.TemplateText))
        {
            var text = command.TemplateText.Trim();
            // Có TRẦN (A-140): tối đa MaxTemplateFilterMatches mẫu khớp chữ (theo Mã) đưa vào IN — mẫu một khách sạn thực tế ít hơn nhiều; vượt trần thì phần dư không vào bộ lọc [AI-PROPOSED].
            // Đọc trần + 1 để BIẾT đã chạm trần: chạm ⇒ cắt về trần và ghi cảnh báo kỹ thuật (không lặng lẽ thiếu kết quả).
            var templateIds = (await _templates.SearchTopAsync(MaxTemplateFilterMatches + 1, x => x.Code.Contains(text) || x.Name.Contains(text),
                    q => q.OrderBy(x => x.Code).ThenBy(x => x.Id), x => new NotificationTemplate { Id = x.Id }, cancellationToken: ct))
                .Select(x => x.Id).ToList();
            if (templateIds.Count > MaxTemplateFilterMatches)
            {
                templateIds.RemoveRange(MaxTemplateFilterMatches, templateIds.Count - MaxTemplateFilterMatches);
                _logger.LogWarning("Ô lọc «Mẫu» của quy tắc thông báo khớp quá {Max} mẫu — chỉ {Max} mẫu đầu (theo Mã) vào bộ lọc; người dùng nên gõ cụ thể hơn.", MaxTemplateFilterMatches, MaxTemplateFilterMatches);
            }
            custom = SearchBuilder.Combine(custom, x => x.TemplateId != null && templateIds.Contains(x.TemplateId.Value));
        }
        return SearchBuilder.BuildPredicate<NotificationRule, TCommand>(command, custom);
    }

    private static NotificationRuleCatalogDTO ToCatalogDto(NotificationTriggerDefinition definition)
    {
        var lead = NotificationRuleRules.LeadRule(definition.Trigger);
        var sendAtRequired = NotificationRuleRules.RequiresSendAt(definition.Trigger);
        return new NotificationRuleCatalogDTO
        {
            TriggerCode = definition.Trigger,
            Code = NotificationTriggerCodes.ToCode(definition.Trigger),
            Name = definition.Trigger.ToDisplayName(),
            Group = definition.Group,
            GroupName = definition.Group.ToDisplayName(),
            Channels = [.. definition.Channels],
            LeadUnit = lead.Unit,
            LeadMin = lead.Min,
            LeadMax = lead.Max,
            LeadDefault = lead.Default,
            SendAtRequired = sendAtRequired,
            SendAtDefault = sendAtRequired ? NotificationRuleRules.DefaultSendAt : null,
        };
    }
}
