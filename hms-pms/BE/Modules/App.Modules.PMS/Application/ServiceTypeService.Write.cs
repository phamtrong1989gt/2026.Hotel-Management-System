using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI của <see cref="ServiceTypeService"/> — Create · Edit · Delete + 8 hook mở rộng (Tier 2). Mọi lần ghi: <c>HotelId</c> do repository có phạm vi đặt từ ngữ cảnh khách sạn (A-83, client KHÔNG gửi), nhật ký TRƯỚC lần lưu cuối và CÙNG giao dịch với bản ghi (A-67, R-02-09-21).
/// </summary>
public partial class ServiceTypeService
{
    /// <summary>Thêm loại dịch vụ mới (cũng là đường ghi mỗi dòng của Nhập Excel — đi QUA lớp H1).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi thiếu / sai miền / trùng Mã, Tên (kèm khoá trường).</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: Bản chất + Gắn phòng đã chọn và luật chéo Bản chất ↔ Loại thanh toán (R-02-09-8…10; kiểm LẠI ở đây dù lệnh đã kiểm — người gọi trực tiếp) → trùng Mã rồi Tên với MỌI bản ghi CỦA KHÁCH SẠN (kể cả Ngừng sử dụng, không phân biệt hoa thường — R-02-09-4/5/7;
    /// repository có phạm vi chỉ so trong khách sạn đang làm việc, nên cùng Mã ở hai khách sạn là hợp lệ). <c>HotelId</c> do repository đặt từ ngữ cảnh; điền CreatedDate / CreatedUser = người đang đăng nhập (R-02-09-20, A-59).
    /// [Side-effect] Ghi <c>dbo.ServiceType</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu). Ngữ cảnh khách sạn rỗng ⇒ repository ném <c>HotelContextRequiredException</c> (HOTEL_NOT_ASSIGNED, 400 qua bộ lọc), không ghi gì.
    /// </remarks>
    public async Task<APIResponse<ServiceTypeDTO>> Create(CreateServiceTypeCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Bản chất / Gắn phòng chưa chọn, hoặc Loại thanh toán thiếu / thừa / ngoài 0..3 → từ chối, không ghi (R-02-09-8…10).
            var invalid = ValidateInput(model.Nature, model.RequireRoom, model.PaymentKind);
            if (invalid != null) return invalid;

            var dup = await DuplicateValidator.ValidateFields<ServiceType>(
                _repository,
                (x => x.Code, model.Code, "Mã loại dịch vụ", null),
                (x => x.Name, model.Name, "Tên loại dịch vụ", null));
            // [Guard] Trùng Mã / Tên trong khách sạn (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-02-09-7). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<ServiceTypeDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeCreateValidateAsync(model, ct);
            if (customError != null) return customError;

            var data = _mapper.Map<ServiceType>(model);   // HotelId = 0 ở đây — repository có phạm vi đặt từ ngữ cảnh khi AddAsync
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            await BeforeCreateMutateAsync(model, data, ct);

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-02-09-21).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            await AfterCreateAsync(data, ct);

            return APIResponseWith<ServiceTypeDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<ServiceTypeDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceTypeDTO>(ex); }
    }

    /// <summary>Sửa loại dịch vụ.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; lỗi trùng Mã / Tên; KEY_ATTRIBUTE_LOCKED; hoặc HAS_ACTIVE_CHILD.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: dữ liệu + luật chéo trường → trùng Mã / Tên LOẠI TRỪ chính bản ghi (R-02-09-7) → (TRONG giao dịch ghi, đếm lại <c>Service.ServiceTypeId</c> bằng MỘT câu GROUP BY — R-02-09-12 / PRD §9.11):
    /// (a) đổi <c>Nature</c> / <c>RequireRoom</c> / <c>PaymentKind</c> mà đã có dịch vụ (tổng &gt; 0, kể cả đã Ngừng sử dụng) ⇒ CHẶN KEY_ATTRIBUTE_LOCKED, Field = thuộc tính bị đổi, kể cả gọi thẳng API (R-02-09-12/13);
    /// (b) Status true → false mà còn dịch vụ ĐANG Sử dụng ⇒ CHẶN HAS_ACTIVE_CHILD, Field = Status, nêu số (R-02-09-16). Không còn dịch vụ đang Sử dụng nhưng tổng &gt; 0 ⇒ cảnh báo M4 là bước của giao diện — máy chủ KHÔNG đòi cờ xác nhận (R-02-09-17) [AI-PROPOSED]. Bật lại không điều kiện cha (R-02-09-18).
    /// Bản ghi thuộc khách sạn khác ⇒ repository ném <c>HotelAccessDeniedException</c> (403 qua bộ lọc), không ghi. Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"].
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-09-20) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu cuối.
    /// </remarks>
    public async Task<APIResponse<ServiceTypeDTO>> Edit(EditServiceTypeCommand model, CancellationToken ct = default)
    {
        try
        {
            // TRACKED + THEO ID: bản ghi khách sạn khác ⇒ HotelAccessDeniedException (403); không còn ⇒ null.
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);
            // [Guard] Không còn bản ghi để sửa → "Dữ liệu không tồn tại".
            if (existing == null)
                return APIResponseWith<ServiceTypeDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Bản chất / Gắn phòng / Trạng thái chưa có, hoặc luật chéo trường sai → từ chối, không ghi (R-02-09-8…10).
            var invalid = ValidateInput(model.Nature, model.RequireRoom, model.PaymentKind);
            if (invalid != null) return invalid;
            if (model.Status is null)
                return APIResponseWith<ServiceTypeDTO>.WithMessage(false, "Trạng thái không được để trống", ServiceTypeRules.StatusField);

            var dup = await DuplicateValidator.ValidateFields<ServiceType>(
                _repository,
                (x => x.Code, model.Code, "Mã loại dịch vụ", model.Id),
                (x => x.Name, model.Name, "Tên loại dịch vụ", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC của khách sạn (loại trừ chính nó) → từ chối, không ghi (R-02-09-7). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<ServiceTypeDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeEditValidateAsync(model, existing, ct);
            if (customError != null) return customError;

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới" và so ba thuộc tính khoá).
            var changeLines = BuildChangeLines(existing, model);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<ServiceTypeDTO>.StatusOk(await ToDtoAsync(existing));

            var lockedField = FirstChangedLockedAttribute(existing, model);
            var deactivating = existing.Status && model.Status == false;

            // Đếm lại + ghi trong MỘT giao dịch (PRD §9.11): có dịch vụ mới phát sinh giữa lúc người dùng mở hộp và lúc lưu vẫn bị bắt; bị chặn thì không ghi gì.
            APIResponse<ServiceTypeDTO>? blocked = null;
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (lockedField != null || deactivating)
                {
                    var (total, active) = await GetUsageAsync(existing.Id, ct);
                    // [Guard] Đã có dịch vụ (kể cả đã ngừng) mà đổi Bản chất / Gắn phòng / Loại thanh toán → CHẶN, KEY_ATTRIBUTE_LOCKED (R-02-09-12/13).
                    if (lockedField != null && total > 0)
                    {
                        blocked = APIResponseWith<ServiceTypeDTO>.WithMessage(false, LockedMessage(total, ReferenceTableService), lockedField);
                        return;
                    }
                    // [Guard] Còn dịch vụ ĐANG Sử dụng mà tắt công tắc → CHẶN, HAS_ACTIVE_CHILD (R-02-09-16).
                    if (deactivating && active > 0)
                    {
                        blocked = APIResponseWith<ServiceTypeDTO>.WithMessage(false, ActiveChildMessage(active), ServiceTypeRules.StatusField);
                        return;
                    }
                }

                _mapper.Map(model, existing);
                existing.UpdatedDate = AppClock.Now;
                existing.UpdatedUser = _currentUser.UserId;

                await BeforeEditMutateAsync(model, existing, ct);

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            if (blocked != null) return blocked;

            await AfterEditAsync(existing, ct);

            return APIResponseWith<ServiceTypeDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng bị xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ EF ném lỗi đồng thời (kể cả không có [Timestamp]) — với bảng này nghĩa là "không còn".
            _logger.LogInformation("Loại dịch vụ {ServiceTypeId} không còn khi lưu (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", model.Id);
            return APIResponseWith<ServiceTypeDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<ServiceTypeDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceTypeDTO>(ex); }
    }

    /// <summary>Xoá THẬT một loại dịch vụ khi không còn dịch vụ tham chiếu.</summary>
    /// <param name="id">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>Service.ServiceTypeId</c> (mọi dịch vụ, kể cả đã ngừng) NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; &gt; 0 ⇒ CHẶN IN_USE, giữ bản ghi (R-02-09-19, PRD §9.11). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-02-09-6).
    /// Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED]. Bản ghi thuộc khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403 qua bộ lọc), không xoá.
    /// [Side-effect] Xoá dòng <c>dbo.ServiceType</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<ServiceTypeDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            // TRACKED + THEO ID để xoá: khách sạn khác ⇒ HotelAccessDeniedException (403); không còn ⇒ null.
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại".
            if (entity == null)
                return APIResponseWith<ServiceTypeDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi xoá.
            var customError = await BeforeDeleteValidateAsync(id, entity, ct);
            if (customError != null) return customError;

            // Đếm lại + xoá trong MỘT giao dịch: còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceItemsAsync(id, ct)).Sum(x => x.Count);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa loại dịch vụ: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, cancellationToken: ct);

            // [Guard] Còn dịch vụ tham chiếu → chặn xoá, giữ bản ghi (R-02-09-19, IN_USE); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<ServiceTypeDTO>.WithMessage(false, InUseMessage(referenced));

            await AfterDeleteAsync(entity, ct);

            return APIResponseWith<ServiceTypeDTO>.StatusOk(_mapper.Map<ServiceTypeDTO>(entity));   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng bị xoá bởi người khác giữa lúc nạp và lúc xoá ⇒ DELETE chạm 0 dòng ⇒ EF ném lỗi đồng thời — mục tiêu đã đạt: "không còn".
            _logger.LogInformation("Loại dịch vụ {ServiceTypeId} không còn khi xoá (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", id);
            return APIResponseWith<ServiceTypeDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceTypeDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── HOOKS (Tier 2 — mặc định no-op; ghi đè ở lớp con)
    // ──────────────────────────────────────────

    /// <summary>Hook kiểm tra tuỳ biến trước khi thêm — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<ServiceTypeDTO>?> BeforeCreateValidateAsync(CreateServiceTypeCommand model, CancellationToken ct)
        => Task.FromResult<APIResponse<ServiceTypeDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi thêm.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="data">Entity sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeCreateMutateAsync(CreateServiceTypeCommand model, ServiceType data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi thêm thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterCreateAsync(ServiceType data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi sửa — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="existing">Entity hiện có (chưa đổi).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<ServiceTypeDTO>?> BeforeEditValidateAsync(EditServiceTypeCommand model, ServiceType existing, CancellationToken ct)
        => Task.FromResult<APIResponse<ServiceTypeDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="data">Entity đã ánh xạ, sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeEditMutateAsync(EditServiceTypeCommand model, ServiceType data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi sửa thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterEditAsync(ServiceType data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi xoá — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="id">Id cần xoá.</param>
    /// <param name="existing">Entity hiện có.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<ServiceTypeDTO>?> BeforeDeleteValidateAsync(int id, ServiceType existing, CancellationToken ct)
        => Task.FromResult<APIResponse<ServiceTypeDTO>?>(null);

    /// <summary>Hook sau khi xoá thành công.</summary>
    /// <param name="data">Entity đã xoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterDeleteAsync(ServiceType data, CancellationToken ct) => Task.CompletedTask;
}
