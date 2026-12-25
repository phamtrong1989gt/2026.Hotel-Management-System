using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần XOÁ BẢNG của <see cref="TicketPriceEALCheckInService"/>: một lần xác nhận xoá cả bảng lẫn mọi mốc trong một giao dịch.</summary>
public partial class TicketPriceEALCheckInService
{
    /// <summary>Xoá THẬT một bảng phụ phí cùng mọi mốc.</summary>
    /// <param name="model">Id bảng + mốc khoá lạc quan lúc bấm xoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng vừa xoá; người khác vừa sửa / xoá; hoặc còn bản ghi tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Trong MỘT giao dịch Serializable: bảng thuộc khách sạn đang mở (khác ⇒ 403) → mốc thời gian khớp (không xoá thứ người khác vừa sửa) → đếm tham chiếu DC-12 của bảng và từng mốc (R-04-03-23) → xoá cả bảng lẫn mốc (R-04-03-22). Tên dùng lại được.
    /// [Side-effect] DELETE + một dòng nhật ký mỗi trường của mốc và của bảng (R-04-03-41) + EV-22 (R-04-03-40).
    /// </remarks>
    public async Task<APIResponse<TicketPriceEALTableDTO>> DeleteTableAsync(DeleteTicketPriceEALTableCommand model, CancellationToken ct = default)
    {
        try
        {
            TicketPriceEALTableDTO? deleted = null;
            var failure = await DeadlockRetry.RunAsync(() => _transaction.ExecuteInTransactionAsync<APIResponse<TicketPriceEALTableDTO>?>(async () =>
            {
                var header = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
                if (header == null)
                    return CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();   // người khác đã xoá trước ⇒ màn nạp lại
                if (model.ExpectedUpdatedDate is null)
                    return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
                if (!CatalogEditStamp.Matches(header.UpdatedDate, header.CreatedDate, model.ExpectedUpdatedDate.Value))
                    return CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();

                var items = await _itemRepository.SearchAsync(false, x => x.TicketPriceEALCheckInId == header.Id, q => q.OrderBy(x => x.Type).ThenBy(x => x.Hour), cancellationToken: ct);
                var found = (await _referenceCounter.CountHeaderAsync(header.Id, ct)).ToList();
                foreach (var item in items)
                    found.AddRange(await _referenceCounter.CountItemAsync(item.Id, ct));
                // Mỗi mốc đếm riêng nên gộp theo tên bảng trước khi báo.
                var references = found.GroupBy(x => x.TableName).Select(x => new TicketPriceEALReferenceCount(x.Key, x.Sum(y => y.Count))).Where(x => x.Count > 0).ToList();
                if (references.Count > 0)
                    return Fail(TicketPriceEALRules.InUseMessage(references));

                var (roomTypeNames, partnerGroupNames) = await LoadNamesAsync([header], ct);
                deleted = ToTableDto(header, items);

                _repository.Delete(header);
                foreach (var item in items)
                    _itemRepository.Delete(item);
                await _repository.SaveChangesAsync(ct);

                await WriteLogAsync(header, items.SelectMany(TicketPriceEALChangeLog.ItemDeleted));
                await WriteLogAsync(header, TicketPriceEALChangeLog.HeaderDeleted(header, roomTypeNames.GetValueOrDefault(header.RoomTypeId), partnerGroupNames.GetValueOrDefault(header.PartnerGroupId)));
                await _repository.SaveChangesAsync(ct);
                await PublishPriceChangedAsync(header, ct);
                return null;
            }, IsolationLevel.Serializable, ct), _logger, ct);

            return failure ?? APIResponseWith<TicketPriceEALTableDTO>.StatusOk(deleted!);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Bảng phụ phí {HeaderId} đã đổi / không còn khi xoá — trả ERR-STATE.", model.Id);
            return CatalogEditStamp.StateChanged<TicketPriceEALTableDTO>();
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogInformation("Deadlock khi xoá bảng phụ phí {HeaderId} — hết lượt chạy lại, giao dịch đã huỷ.", model.Id);
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceEALTableDTO>(ex); }
    }
}
