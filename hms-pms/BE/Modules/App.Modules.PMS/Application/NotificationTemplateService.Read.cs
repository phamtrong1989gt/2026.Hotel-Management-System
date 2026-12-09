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
/// Phần ĐỌC của <see cref="NotificationTemplateService"/>: SearchPaged · Count · GetById · Catalog · Preview · CountReferences · CountReferencesBatch. Không ghi CSDL, không nhật ký.
/// MỌI hàm chỉ thấy mẫu / quy tắc / nhật ký gửi của khách sạn đang mở (R-14-01-1); hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403.
/// </summary>
public partial class NotificationTemplateService
{
    /// <summary>Cột lưới đọc từ SQL — KHÔNG có <c>BodyTemplate</c> (cột nội dung dài; A-140): một trang tới 100 dòng không kéo cả nội dung về máy chủ ứng dụng.</summary>
    private static readonly System.Linq.Expressions.Expression<Func<NotificationTemplate, NotificationTemplate>> ListColumns = x => new NotificationTemplate
    {
        Id = x.Id,
        HotelId = x.HotelId,
        Code = x.Code,
        Name = x.Name,
        TriggerCode = x.TriggerCode,
        Channel = x.Channel,
        Subject = x.Subject,
        IsActive = x.IsActive,
        RowVersion = x.RowVersion,
        CreatedDate = x.CreatedDate,
        CreatedUser = x.CreatedUser,
        UpdatedDate = x.UpdatedDate,
        UpdatedUser = x.UpdatedUser,
    };

    /// <summary>Tìm kiếm phân trang mẫu thông báo.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang kèm tổng số dòng.</returns>
    /// <remarks>[Rule] Không trả <c>BodyTemplate</c>. Mặc định 50, tối đa 100 dòng; không gửi cột sắp (hoặc cột ngoài danh sách) ⇒ ngày tạo mới nhất rồi Id giảm dần (<c>[SearchDefaultSort]</c> của entity) — R-14-01-32. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<NotificationTemplateDTO>>> SearchPagedAsync(NotificationTemplateSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<NotificationTemplate, NotificationTemplateSearchPagedCommand>(command);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);

            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => sortBy.Length == 0 ? q.ApplyDefaultSort() : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                ListColumns,
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<NotificationTemplate, NotificationTemplateDTO>(data);
            await _userMapping.MapUserObjectsAsync<NotificationTemplateDTO, MinApplicationUserDTO>(result.Data);
            // Lưới không hiện nội dung: SQL không đọc cột BodyTemplate (chiếu cột — A-140); phản hồi để trống, nơi cần nội dung nạp lại bằng GetById.
            result.Data?.ForEach(item => item.BodyTemplate = null);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NotificationTemplateDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip: Tất cả · Hoạt động · Ngừng hoạt động.</summary>
    /// <param name="command">Bộ lọc; <c>IsActive</c> và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip.</returns>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(NotificationTemplateCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.IsActive = null;   // cột chip không tự lọc chính nó
            var predicate = SearchBuilder.BuildPredicate<NotificationTemplate, NotificationTemplateCountCommand>(command);
            var raw = await _repository.CountByIsActiveAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Nạp mẫu mới nhất theo Id (kèm <c>RowVersion</c>) trước khi mở hộp sửa.</summary>
    /// <param name="id">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi; "Dữ liệu không tồn tại" khi không còn; khách sạn khác ⇒ 403 (R-14-01-1).</returns>
    public async Task<APIResponse<NotificationTemplateDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            if (entity == null)
                return Fail<NotificationTemplateDTO>(ResponseMessages.NotFound);

            return APIResponseWith<NotificationTemplateDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationTemplateDTO>(ex); }
    }

    /// <summary>Danh mục cố định 14 loại thông báo, kênh cho phép (kèm giới hạn nội dung) và biến (R-14-01-5, -6, -8, -9, -11).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh mục theo thứ tự nhóm rồi thứ tự loại.</returns>
    public Task<APIResponse<List<NotificationTriggerCatalogDTO>>> Catalog(CancellationToken ct = default)
    {
        var items = NotificationTriggerCatalog.All
            .OrderBy(x => x.Group)
            .ThenBy(x => x.Trigger)
            .Select(ToCatalogDto)
            .ToList();
        return Task.FromResult(APIResponseWith<List<NotificationTriggerCatalogDTO>>.StatusOk(items));
    }

    /// <summary>Dựng Tiêu đề và Nội dung đang nhập bằng giá trị xem trước cố định.</summary>
    /// <param name="command">Chữ đang nhập.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chữ đã dựng; hoặc lỗi kênh / tiêu đề / độ dài / biến như khi lưu (R-14-01-18).</returns>
    /// <remarks>[Rule] Không đòi Tiêu đề (nút Xem trước mở được khi chưa nhập); SMS có Tiêu đề ⇒ từ chối như khi lưu. KHÔNG đọc dữ liệu thật, KHÔNG gửi, KHÔNG ghi. [Side-effect] Không.</remarks>
    public Task<APIResponse<NotificationTemplatePreviewDTO>> Preview(PreviewNotificationTemplateCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.TriggerCode is not { } trigger || !Enum.IsDefined(trigger))
                return Task.FromResult(Fail<NotificationTemplatePreviewDTO>(NotificationTemplateRules.TriggerMessage, nameof(command.TriggerCode)));
            if (command.Channel is not { } channel)
                return Task.FromResult(Fail<NotificationTemplatePreviewDTO>(NotificationTemplateRules.ChannelMessage, nameof(command.Channel)));

            // Chưa nhập Tiêu đề thì không kiểm (nút Xem trước mở được); đã nhập thì kiểm NHƯ KHI LƯU, kể cả SMS có tiêu đề.
            var subject = string.IsNullOrEmpty(command.Subject) ? null : command.Subject;
            var error = NotificationTemplateRules.CheckChannel(trigger, channel)
                        ?? (subject is null ? null : NotificationTemplateRules.CheckSubject(channel, subject))
                        ?? NotificationTemplateRules.CheckBody(channel, command.BodyTemplate)
                        ?? NotificationTemplateRules.CheckVariables(trigger, channel, subject, command.BodyTemplate);
            if (error != null)
                return Task.FromResult(Fail<NotificationTemplatePreviewDTO>(error.Message, error.Field));
            if (!NotificationTemplateRules.HasSubject(channel))
                subject = null;

            return Task.FromResult(APIResponseWith<NotificationTemplatePreviewDTO>.StatusOk(new NotificationTemplatePreviewDTO
            {
                Subject = NotificationTemplateRenderer.Render(subject, NotificationTemplateRenderer.PreviewValues),
                Body = NotificationTemplateRenderer.Render(command.BodyTemplate, NotificationTemplateRenderer.PreviewValues)!,
            }));
        }
        catch (Exception ex) { return Task.FromResult(_logger.LogErrorAndReturn<NotificationTemplatePreviewDTO>(ex)); }
    }

    /// <summary>Đếm bản ghi trỏ tới một mẫu theo từng bảng (hộp xoá).</summary>
    /// <param name="id">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng có số &gt; 0 (quy tắc kèm số đang hoạt động, nhật ký gửi); rỗng khi không tham chiếu hoặc Id không còn; mẫu khách sạn khác ⇒ 403.</returns>
    public async Task<APIResponse<List<NotificationTemplateReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Mẫu khách sạn khác ⇒ ExistsAsync ném 403, không đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<NotificationTemplateReferenceCountDTO>>.StatusOk([]);

            var rules = (await _ruleRepository.CountByTemplateAsync([id], activeOnly: false, ct)).GetValueOrDefault(id);
            var activeRules = (await _ruleRepository.CountByTemplateAsync([id], activeOnly: true, ct)).GetValueOrDefault(id);
            var logs = (await _logRepository.CountByTemplateAsync([id], ct)).GetValueOrDefault(id);

            List<NotificationTemplateReferenceCountDTO> items =
            [
                new() { TableName = nameof(NotificationRule), Count = rules, ActiveCount = activeRules },
                new() { TableName = nameof(NotificationLog), Count = logs },
            ];
            return APIResponseWith<List<NotificationTemplateReferenceCountDTO>>.StatusOk(items.Where(x => x.Count > 0).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NotificationTemplateReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm quy tắc hoạt động theo từng mẫu ĐANG hoạt động đã chọn (hộp Tắt hàng loạt).</summary>
    /// <param name="req">Chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mẫu có ≥ 1 quy tắc hoạt động, sắp theo Mã; rỗng ⇒ tắt thẳng, không cần hộp (R-14-01-37).</returns>
    public async Task<APIResponse<List<NotificationTemplateBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối như BatchActionExecutor.
            if (ids.Count == 0)
                return Fail<List<NotificationTemplateBatchReferenceCountDTO>>("Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return Fail<List<NotificationTemplateBatchReferenceCountDTO>>($"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.IsActive).ToList();
            if (active.Count == 0)
                return APIResponseWith<List<NotificationTemplateBatchReferenceCountDTO>>.StatusOk([]);

            var counts = await _ruleRepository.CountByTemplateAsync(active.Select(x => x.Id).ToList(), activeOnly: true, ct);
            var items = active
                .Where(x => counts.GetValueOrDefault(x.Id) > 0)
                .OrderBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => new NotificationTemplateBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts[x.Id] })
                .ToList();
            return APIResponseWith<List<NotificationTemplateBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NotificationTemplateBatchReferenceCountDTO>>(ex); }
    }

    private static NotificationTriggerCatalogDTO ToCatalogDto(NotificationTriggerDefinition definition) => new()
    {
        TriggerCode = definition.Trigger,
        Code = NotificationTriggerCodes.ToCode(definition.Trigger),
        Name = definition.Trigger.ToDisplayName(),
        Group = definition.Group,
        GroupName = definition.Group.ToDisplayName(),
        Channels = definition.Channels
            .Select(channel => new NotificationChannelRuleDTO
            {
                Channel = channel,
                MaxBodyLength = NotificationTemplateRules.MaxBodyLength(channel),
                HasSubject = NotificationTemplateRules.HasSubject(channel),
            })
            .ToList(),
        Variables = definition.Variables
            .Select(name => NotificationVariables.All[name])
            .Select(variable => new NotificationVariableDTO
            {
                Name = variable.Name,
                Meaning = variable.Meaning,
                Channels = definition.Channels.Where(c => variable.OnlyChannel is null || variable.OnlyChannel == c).ToList(),
                BodyOnly = variable.BodyOnly,
            })
            .ToList(),
    };
}
