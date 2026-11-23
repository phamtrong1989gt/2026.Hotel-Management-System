using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀNG LOẠT của <see cref="ServiceService"/> (R53; dòng nào đạt thì xử lý, lỗi từng dòng ở bảng kết quả hàng loạt; nhật ký lô = MỘT dòng tổng kết của executor):
/// BatchDelete (xoá THẬT, đối xứng Delete đơn — R57) · BatchActivate · BatchDeactivate · BatchSetTaxRate · BatchSetServiceCharge. Hai hàm cuối nhận MỘT giá trị cho cả lô — khung lõi chưa có preset «nhập một giá trị» (GAP G1) nên dùng
/// <see cref="ServiceBatchRateRequest"/> + <c>BatchActionConfig</c> tự viết (tầng 3). Mỗi hàm đếm / đọc theo LÔ: MỘT truy vấn mỗi bảng, không N+1.
/// </summary>
public partial class ServiceService
{
    private const string CodeBound = "BOUND_TO_CONFIG";
    private const string CodePaymentService = "PAYMENT_SERVICE";

    /// <summary>Xoá THẬT từng dòng dịch vụ (cùng luật Delete đơn — R-02-10-36/37).</summary>
    /// <param name="req">Lô dòng đã chọn; <c>ConfirmIrreversible</c> = true bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] <c>Validate</c> chạy TRƯỚC khi xoá, gom MỘT truy vấn mỗi bảng: đang gán cấu hình ⇒ BOUND_TO_CONFIG (R-02-10-36); còn giao dịch / phiếu thu tham chiếu ⇒ IN_USE «Không thể xoá vì đã có N bản ghi khác sử dụng» (R-02-10-37); dòng không còn / khách sạn khác ⇒ NOT_FOUND.
    /// Dòng hợp lệ vẫn xoá cùng các dòng <c>ProductsService</c> của nó (R-02-10-37). [Side-effect] Xoá <c>Service</c> + <c>ProductsService</c>; MỘT dòng <c>adm.Log</c> tổng kết cho cả lô.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        Dictionary<int, List<ProductsService>>? links = null;   // liên kết sản phẩm của CẢ LÔ — nạp MỘT lần ở Validate (một truy vấn), PerRow chỉ tra
        return await _batchExecutor.RunAsync<Service>(req,
            new BatchActionConfig<Service>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var failures = new Dictionary<int, BatchActionFailure>();
                    var counts = await CountAllReferencesAsync(entities.Select(e => e.Id).ToList(), c);   // MỘT truy vấn gom mỗi bảng cho cả lô
                    links = (await _productsServiceRepository.GetTrackedByServicesAsync(entities.Select(e => e.Id).ToList(), c)).GroupBy(x => x.ServiceId).ToDictionary(g => g.Key, g => g.ToList());
                    foreach (var entity in entities)
                    {
                        if (counts.BindingCode(entity.Id) is { } bindingCode)
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = BoundMessage(bindingCode), Code = CodeBound };
                        else if (counts.Total(entity.Id) > 0)
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = InUseMessage(counts.Total(entity.Id)), Code = "IN_USE" };
                    }
                    return failures;
                },
                PerRow = async (entity, ctx, c) =>
                {
                    var own = links is not null ? links.GetValueOrDefault(entity.Id) ?? [] : await _productsServiceRepository.GetTrackedByServiceAsync(entity.Id, c);   // dự phòng khi Validate không chạy
                    foreach (var link in own)
                        _productsServiceRepository.Delete(link);
                    _repository.Delete(entity);
                },
                AuditAction = "BatchDelete Service"
            }, ct);
    }

    /// <summary>Đặt Sử dụng hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Sử dụng ⇒ bỏ qua (idempotent). Dòng đang Ngừng sử dụng mà loại cha Ngừng sử dụng ⇒ PARENT_INACTIVE_REENABLE «Hãy dùng lại loại dịch vụ [Code] trước»; kho xuất Ngừng sử dụng ⇒ WAREHOUSE_INACTIVE_REENABLE «Hãy đổi kho xuất của dịch vụ trước» (R-02-10-6/31) — mỗi bảng MỘT truy vấn gom.
    /// KHÔNG cần xác nhận. Điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c>. [Side-effect] Ghi <c>Service</c>; MỘT dòng <c>adm.Log</c> tổng kết.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Service>(req,
            new BatchActionConfig<Service>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var failures = new Dictionary<int, BatchActionFailure>();
                    var inactive = entities.Where(e => !e.Status).ToList();   // dòng đã Sử dụng ⇒ coi là xong (bỏ qua ở IsAlreadyInTargetState), không chặn
                    if (inactive.Count == 0) return failures;

                    var types = (await _serviceTypeRepository.GetByIdsAsync(inactive.Select(e => e.ServiceTypeId).Distinct().ToList(), c)).ToDictionary(t => t.Id);
                    var warehouseIds = inactive.Where(e => e.WarehouseId is > 0).Select(e => e.WarehouseId!.Value).Distinct().ToList();
                    var warehouses = warehouseIds.Count == 0
                        ? new Dictionary<int, Warehouse>()
                        : (await _warehouseRepository.GetByIdsAsync(warehouseIds, c)).ToDictionary(w => w.Id);
                    foreach (var entity in inactive)
                    {
                        if (types.TryGetValue(entity.ServiceTypeId, out var type) && !type.Status)
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = ParentInactiveOnReenableMessage(type.Code), Code = "PARENT_INACTIVE_REENABLE" };
                        else if (entity.WarehouseId is > 0 && warehouses.TryGetValue(entity.WarehouseId.Value, out var warehouse) && !warehouse.IsActive)
                            failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = MSG_WAREHOUSE_INACTIVE_REENABLE, Code = "WAREHOUSE_INACTIVE_REENABLE" };
                    }
                    return failures;
                },
                IsAlreadyInTargetState = entity => entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = true;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchActivate Service"
            }, ct);
    }

    /// <summary>Đặt Ngừng sử dụng hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Ngừng sử dụng ⇒ bỏ qua; dòng ĐANG gán cấu hình ⇒ BOUND_TO_CONFIG «Dịch vụ đang được gán cho cấu hình [BindingCode]; hãy bỏ gán trước» (R-02-10-36, một truy vấn gom); các dòng khác vẫn xử lý.
    /// Bước cảnh báo «còn tham chiếu» (<c>CountReferencesBatch</c> + MỘT hộp chung — R-02-10-35, recipe B24) là của giao diện — máy chủ KHÔNG ép cờ xác nhận [AI-PROPOSED]. [Side-effect] Ghi <c>Service</c>; MỘT dòng <c>adm.Log</c> tổng kết.
    /// </remarks>
    public async Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
    {
        return await _batchExecutor.RunAsync<Service>(req,
            new BatchActionConfig<Service>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                Validate = async (entities, ctx, c) =>
                {
                    var failures = new Dictionary<int, BatchActionFailure>();
                    var activeRows = entities.Where(e => e.Status).ToList();   // dòng đã Ngừng sử dụng ⇒ coi là xong, không chặn
                    if (activeRows.Count == 0) return failures;
                    var bindings = (await _bindingRepository.GetByServiceIdsAsync(activeRows.Select(e => e.Id).ToList(), c)).ToDictionary(b => b.ServiceId, b => b.BindingCode);
                    foreach (var entity in activeRows.Where(e => bindings.ContainsKey(e.Id)))
                        failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = BoundMessage(bindings[entity.Id]), Code = CodeBound };
                    return failures;
                },
                IsAlreadyInTargetState = entity => !entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = ctx.Now;
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                AuditAction = "BatchDeactivate Service"
            }, ct);
    }

    /// <summary>Đổi THUẾ SUẤT hàng loạt — MỘT giá trị 0–100 cho mọi dòng chọn (quyền ChangePricing).</summary>
    /// <param name="req">Lô dòng đã chọn + <c>Value</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng; hoặc lỗi khi <c>Value</c> thiếu / ngoài miền (không ghi dòng nào).</returns>
    /// <remarks>[Rule] Xem <see cref="RunSetRateAsync"/>. Nhật ký lô = MỘT dòng tổng kết (executor).</remarks>
    public async Task<APIResponse<BatchActionResult>> BatchSetTaxRateAsync(ServiceBatchRateRequest req, CancellationToken ct = default)
        => await RunSetRateAsync(req, isTax: true, ct);

    /// <summary>Đổi PHÍ DỊCH VỤ hàng loạt — MỘT giá trị 0–100 cho mọi dòng chọn (quyền ChangePricing).</summary>
    /// <param name="req">Lô dòng đã chọn + <c>Value</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng; hoặc lỗi khi <c>Value</c> thiếu / ngoài miền (không ghi dòng nào).</returns>
    /// <remarks>[Rule] Xem <see cref="RunSetRateAsync"/>. Nhật ký lô = MỘT dòng tổng kết (executor).</remarks>
    public async Task<APIResponse<BatchActionResult>> BatchSetServiceChargeAsync(ServiceBatchRateRequest req, CancellationToken ct = default)
        => await RunSetRateAsync(req, isTax: false, ct);

    /// <summary>
    /// Hàm làm gì: đặt <c>TaxRate</c> hoặc <c>ServiceCharge</c> = <c>req.Value</c> cho mọi dòng chọn bằng <c>BatchActionExecutor</c> (không atomic — dòng nào đạt thì ghi).
    /// Tham số: <paramref name="req"/> — lô + giá trị; <paramref name="isTax"/> — true = thuế suất, false = phí dịch vụ; <paramref name="ct"/> — token huỷ. Trả về: kết quả hàng loạt hoặc lỗi giá trị. Tác dụng phụ: ghi <c>Service</c> + MỘT dòng <c>adm.Log</c> tổng kết.
    /// [Rule] Giá trị thiếu / ngoài 0…100 / quá 2 chữ số thập phân ⇒ TỪ CHỐI CẢ LÔ trước khi chạm dòng nào (TAX_RATE_INVALID «Thuế suất phải từ 0 đến 100» · SERVICE_CHARGE_RANGE). Dòng Payment ⇒ bỏ qua kèm lý do PAYMENT_SERVICE (R-02-10-7: thuế / phí = 0 cố định);
    /// dòng đã đúng giá trị ⇒ bỏ qua (idempotent). Dòng không còn / khách sạn khác ⇒ NOT_FOUND / 403 như hàm lô khác.
    /// </summary>
    private async Task<APIResponse<BatchActionResult>> RunSetRateAsync(ServiceBatchRateRequest req, bool isTax, CancellationToken ct)
    {
        try
        {
            // [Guard] Giá trị thiếu / sai miền ⇒ từ chối CẢ LÔ, không ghi (lỗi dưới ô nhập của hộp «Đổi thuế suất / phí dịch vụ»).
            if (req.Value is null)
                return APIResponseWith<BatchActionResult>.WithMessage(false, isTax ? "Thuế suất không được để trống" : "Phí dịch vụ không được để trống", nameof(ServiceBatchRateRequest.Value));
            var value = req.Value.Value;
            var error = isTax
                ? (ServiceRules.IsValidTaxRate(value) ? null : ServiceRules.MsgTaxRate)
                : ServiceRules.ServiceChargeError(value);
            if (error != null)
                return APIResponseWith<BatchActionResult>.WithMessage(false, error, nameof(ServiceBatchRateRequest.Value));

            // Lõi (BatchIdempotencyStore) băm thân CHỈ gồm SelectedIds + ConfirmIrreversible, KHÔNG gồm Value của lớp dẫn xuất: cùng IdempotencyKey + cùng Id + Value KHÁC trong cửa sổ hiệu lực sẽ bị PHÁT LẠI kết quả cũ mà không ghi.
            // Vòng trong module (không sửa lõi): ghép Value đã chuẩn hoá vào khoá hiệu lực (khoá trống ⇒ không idempotency, giữ nguyên).
            if (!string.IsNullOrEmpty(req.IdempotencyKey))
                req.IdempotencyKey = $"{req.IdempotencyKey}|v={value.ToString("F2", CultureInfo.InvariantCulture)}";

            return await _batchExecutor.RunAsync<Service>(req,
                new BatchActionConfig<Service>
                {
                    ActionName = isTax ? "BatchSetTaxRate" : "BatchSetServiceCharge",
                    Atomic = false,
                    Irreversible = false,
                    MaxSize = MaxBatchSize,
                    Validate = async (entities, ctx, c) =>
                    {
                        var failures = new Dictionary<int, BatchActionFailure>();
                        var types = (await _serviceTypeRepository.GetByIdsAsync(entities.Select(e => e.ServiceTypeId).Distinct().ToList(), c)).ToDictionary(t => t.Id);   // MỘT truy vấn gom cho cả lô
                        foreach (var entity in entities)
                        {
                            // Dòng Payment không có thuế suất / phí dịch vụ ⇒ bỏ qua kèm lý do (không phải lỗi của cả lô).
                            if (types.TryGetValue(entity.ServiceTypeId, out var type) && type.Nature == EServiceTypeNature.Payment)
                                failures[entity.Id] = new BatchActionFailure { Id = entity.Id, Message = MSG_PAYMENT_SERVICE, Code = CodePaymentService };
                        }
                        return failures;
                    },
                    IsAlreadyInTargetState = entity => isTax ? entity.TaxRate == value : entity.ServiceCharge == value,
                    PerRow = (entity, ctx, c) =>
                    {
                        if (isTax) entity.TaxRate = value;
                        else entity.ServiceCharge = value;
                        entity.UpdatedDate = ctx.Now;
                        entity.UpdatedUser = ctx.ActorId;
                        _repository.Update(entity);
                        return Task.CompletedTask;
                    },
                    AuditAction = (isTax ? "BatchSetTaxRate Service → " : "BatchSetServiceCharge Service → ") + FormatNumber(value) + "%"
                }, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BatchActionResult>(ex); }
    }
}
