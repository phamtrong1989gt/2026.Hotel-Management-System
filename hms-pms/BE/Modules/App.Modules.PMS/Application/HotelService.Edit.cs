using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI «Sửa» của <see cref="HotelService"/>: <c>Edit</c> (kể cả đổi Code, Ngừng sử dụng / bật lại, hai ô mức mặc định) và <c>ChannelSync</c> (công tắc kết nối kênh bán, quyền riêng). KHÔNG ghi bản ghi con (đó là K77 ở <c>HotelService.cs</c>).
/// </summary>
public partial class HotelService
{
    /// <summary>
    /// SỬA khách sạn (kể cả Ngừng sử dụng / bật lại) — R-02-01-5, 26, 36…38, 45, 46, 53.
    /// </summary>
    /// <param name="model">Lệnh sửa (Id + mọi trường tab 1; <c>Status</c> bắt buộc).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn đã lưu; «Dữ liệu không tồn tại»; lỗi dưới đúng ô; <c>Field = "ConfirmWarnings"</c> / <c>"ConfirmDeactivate"</c> kèm danh sách cần xác nhận.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: <c>Status</c> / <c>MinutesBlock</c> / <c>ResetHousekeepingOnDayClose</c> thiếu ⇒ từ chối (KHÔNG mặc định — khách sạn Ngừng sử dụng không bị bật lại lặng lẽ) → nạp bản ghi → mốc <c>ExpectedUpdatedDate</c> thiếu / lệch ⇒ ERR-STATE (A-142) → liên trường cứng (R-02-01-19) → trùng Mã / Tên LOẠI TRỪ chính nó (R-02-01-3) → ĐỔI Code ⇒ kiểm lại đơn vị như R-02-01-4 (loại trừ chính khách sạn) và cập nhật <c>DepartmentMappingId</c> (R-02-01-5)
    /// → hai ô mức mặc định (R-02-01-45, 46; đọc chéo khách sạn CHỈ khi giá trị ĐỔI — GAP G10, xem <c>CheckDefaultRatesAsync</c>; khi đổi, kiểm LẠI trong giao dịch ghi SERIALIZABLE ngay trước khi ghi — A-145) → Status true → false: CHẶN nếu <c>ChannelSyncEnabled</c> (R-02-01-38) → cảnh báo mềm (MST / email / điện thoại + đổi Code) cần <c>ConfirmWarnings</c> (R-02-01-53) → Ngừng sử dụng còn tham chiếu DC-12 cần <c>ConfirmDeactivate</c> (R-02-01-37, 53; lỗi đếm ⇒ KHÔNG ghi).
    /// KHÔNG bao giờ ghi <c>ChannelSyncEnabled</c> / <c>ChannelSyncChangedAt</c> (lệnh không có — R-02-01-40); KHÔNG phát sự kiện (R-02-01-36). Không trường nào đổi ⇒ không ghi CSDL / nhật ký (A-67) [AI-PROPOSED].
    /// [Side-effect] Điền <c>UpdatedDate</c> / <c>UpdatedUser</c> (R-02-01-49) + MỘT dòng <c>adm.Log</c> «trường: cũ → mới» cho MỖI trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu; đổi Code ⇒ xoá cache <c>IHotelResolver</c> của đơn vị cũ VÀ mới sau commit (PRD 9.7, 9.14).
    /// </remarks>
    public async Task<APIResponse<HotelDTO>> Edit(EditHotelCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Status là bool? BẮT BUỘC ở lệnh sửa (không mặc định true): thiếu ⇒ từ chối, KHÔNG ánh xạ null → true / false lặng lẽ. Đường API đã bị chặn bởi [Required]; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.Status is not { } newStatus)
                return APIResponseWith<HotelDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditHotelCommand.Status));
            // [Guard] Phút ân hạn cũng bắt buộc ở lệnh sửa (int? + [Required]) — cùng lý do; thiếu ⇒ từ chối thay vì lặng lẽ đặt 0.
            if (model.MinutesBlock is null)
                return APIResponseWith<HotelDTO>.WithMessage(false, "Phút ân hạn không được để trống", nameof(EditHotelCommand.MinutesBlock));
            // [Guard] CF-27 cũng bắt buộc ở lệnh sửa (bool? + [Required], lessons #13; A-142): thiếu ⇒ từ chối thay vì lặng lẽ bật lại «đặt lại buồng phòng khi chốt ngày».
            if (model.ResetHousekeepingOnDayClose is null)
                return APIResponseWith<HotelDTO>.WithMessage(false, "Đặt lại buồng phòng khi chốt ngày không được để trống", nameof(EditHotelCommand.ResetHousekeepingOnDayClose));

            var existing = await _repository.GetSingleAsync(false, x => x.Id == model.Id, ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking
            // [Guard] Không còn bản ghi để sửa → «Dữ liệu không tồn tại» (PRD 9.10).
            if (existing == null)
                return APIResponseWith<HotelDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2, A-142): PUT thay TOÀN PHẦN nên hộp mở từ trước phải không đè thay đổi của người khác (hai ô mức mặc định, bật lại khách sạn vừa Ngừng sử dụng, ChannelSync chen giữa).
            // Thiếu mốc / mốc lệch ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại bản ghi.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<HotelDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return CatalogEditStamp.StateChanged<HotelDTO>();

            var input = HotelInput.From(model);

            // [Guard] Liên trường cứng: thời hạn cả lần chạy không nhỏ hơn thời hạn mỗi kiểm tra (giá trị hiệu lực, kể cả khi chỉ sửa CF-12) — R-02-01-19.
            if (HotelRules.CrossCheck(input) is { } cross)
                return APIResponseWith<HotelDTO>.WithMessage(false, cross.Message, cross.Field);
            // [Guard] Ảnh logo nhúng (R-02-01-9): sai loại / chữ ký / quá cỡ ⇒ từ chối CỨNG dưới ô LogoImage, không ghi gì.
            if (HotelRules.LogoImageCheck(input) is { } logoError)
                return APIResponseWith<HotelDTO>.WithMessage(false, logoError.Message, logoError.Field);

            var dup = await DuplicateValidator.ValidateFields<Hotel>(
                _repository,
                (x => x.Code, input.Code, "Mã khách sạn", model.Id),
                (x => x.Name, input.Name, "Tên khách sạn", model.Id));
            // [Guard] Trùng Mã / Tên với khách sạn KHÁC (loại trừ chính nó; kể cả Ngừng sử dụng) → từ chối, không ghi (R-02-01-3). Mang khoá trường để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<HotelDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // Đổi Code (so từng ký tự — PRD 9.7) ⇒ kiểm lại đơn vị như R-02-01-4 rồi nối DepartmentMappingId sang đơn vị mới (R-02-01-5).
            var codeChanged = false;
            var canonicalCode = input.Code;   // Code sẽ LƯU: đúng chữ của đơn vị (R-02-01-4 «ghi Code = mã đơn vị») chứ không phải chữ client gõ
            var oldDepartmentId = existing.DepartmentMappingId;
            var newDepartmentId = oldDepartmentId;
            if (!string.Equals(existing.Code, input.Code, StringComparison.Ordinal))
            {
                var (department, departmentError) = await ResolveDepartmentAsync(input.Code, excludeHotelId: existing.Id, ct);
                if (department is null)
                    return APIResponseWith<HotelDTO>.WithMessage(false, departmentError!, nameof(EditHotelCommand.Code));
                canonicalCode = department.Code.Trim();
                newDepartmentId = department.Id;
                // Là ĐỔI CODE thật khi chữ của đơn vị khác chữ đang lưu, HOẶC khi khớp sang ĐƠN VỊ KHÁC (DepartmentMappingId đổi) dù chữ Code y nguyên — vd SSO đổi tên đơn vị 21 rồi tạo đơn vị 30 mang mã «KS01», người dùng gõ «ks01»:
                // vẫn phải cảnh báo (R-02-01-5) và xoá cache IHotelResolver của CẢ đơn vị cũ + mới (PRD 9.7). Chỉ khi cùng đơn vị VÀ chỉ khác hoa thường thì không đổi gì, không cần cảnh báo [AI-PROPOSED].
                codeChanged = !string.Equals(existing.Code, canonicalCode, StringComparison.Ordinal) || newDepartmentId != oldDepartmentId;
            }

            // Giá trị ĐANG LƯU của hai ô mặc định — chụp trước khi entity bị ghi đè, để kiểm lại TRONG giao dịch ghi (A-145).
            var currentServiceCharge = existing.DefaultServiceCharge;
            var currentTaxRate = existing.DefaultTaxRate;
            var rateError = await CheckDefaultRatesAsync(existing.Id, model.DefaultServiceCharge, model.DefaultTaxRate, currentServiceCharge, currentTaxRate, ct);
            // [Guard] Hai ô mức mặc định: ngoài danh sách mức Sử dụng của khách sạn này / thuế suất ngoài {0,5,8,10} → từ chối (R-02-01-45, 46). Bước này báo sớm; bước quyết định là lần kiểm lại TRONG giao dịch ghi bên dưới.
            if (rateError is { } rate)
                return APIResponseWith<HotelDTO>.WithMessage(false, rate.Message, rate.Field);
            var recheckRates = DefaultRatesNeedLookup(model.DefaultServiceCharge, model.DefaultTaxRate, currentServiceCharge, currentTaxRate);

            var deactivating = existing.Status && !newStatus;
            // [Guard] Ngừng sử dụng khi kết nối kênh bán đang bật ⇒ CHẶN, không ghi — phải tắt bằng ChannelSync trước (R-02-01-38).
            if (deactivating && existing.ChannelSyncEnabled == true)
                return APIResponseWith<HotelDTO>.WithMessage(false, HotelRules.ChannelSyncOnMessage, nameof(EditHotelCommand.Status));

            var warnings = HotelRules.SoftWarnings(input);
            if (codeChanged) warnings.Add(HotelRules.CodeChangeWarning);
            // [Guard] Cảnh báo mềm (MST / email / điện thoại / đổi Code) chưa xác nhận ⇒ TỪ CHỐI kèm danh sách, mỗi dòng một cảnh báo (R-02-01-5, 53).
            if (warnings.Count > 0 && !model.ConfirmWarnings)
                return APIResponseWith<HotelDTO>.WithMessage(false, HotelRules.JoinWarnings(warnings), nameof(EditHotelCommand.ConfirmWarnings));

            if (deactivating)
            {
                var references = await CountReferenceItemsAsync(existing.Id, ct);   // ném HotelReferenceCountException khi không đếm được ⇒ KHÔNG ghi (fail-closed)
                // [Guard] Còn bản ghi tham chiếu mà chưa xác nhận ⇒ TỪ CHỐI kèm số theo từng bảng (IN_USE_UNCONFIRMED — R-02-01-37, 53); có tham chiếu MỚI giữa lúc FE đếm và lúc ghi cũng rơi vào đây.
                if (references.Count > 0 && !model.ConfirmDeactivate)
                    return APIResponseWith<HotelDTO>.WithMessage(false, InUseMessage(references), nameof(EditHotelCommand.ConfirmDeactivate));
            }

            // Chụp giá trị TRƯỚC khi ghi đè (cần giá trị cũ để ghi «cũ → mới»); mọi kiểm đã xong nên ghi đè entity là an toàn.
            var before = HotelChangeLog.Capture(existing);
            var oldLogoImage = await _repository.GetLogoImageAsync(existing.Id, ct);   // đọc RIÊNG một cột (Hotel không kéo ảnh theo) — để biết «đã đặt / đã đổi / đã xoá»; Sửa là PUT toàn phần: ảnh trống = xoá logo
            HotelFieldMapper.Apply(input, existing);
            existing.Code = canonicalCode;
            existing.DepartmentMappingId = newDepartmentId;
            existing.DefaultServiceCharge = model.DefaultServiceCharge;
            existing.DefaultTaxRate = model.DefaultTaxRate;
            existing.Status = newStatus;
            var changeLines = HotelChangeLog.Diff(before, HotelChangeLog.Capture(existing));
            // Ảnh logo: nhật ký CHỈ «Logo: đã đặt / đã đổi / đã xoá», KHÔNG ghi nội dung ảnh (decisions #29).
            var logoLine = HotelChangeLog.LogoLine(oldLogoImage, input.LogoImage);
            if (logoLine is not null) changeLines.Add(logoLine);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 «một dòng mỗi trường đổi»).
            if (changeLines.Count == 0)
                return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(existing, oldLogoImage));
            if (logoLine is not null) _repository.SetLogoImage(existing, input.LogoImage);   // đánh dấu CHỈ cột ảnh đổi; ghi cùng câu UPDATE + cùng mốc UpdatedDate / khoá lạc quan với các cột khác

            // Mốc mới LUÔN lớn hơn mốc cũ (CatalogEditStamp.Next — đồng hồ lùi / trùng tick không để khoá lạc quan đứng yên). UpdatedDate là concurrency token (HotelConfiguration):
            // UPDATE … WHERE UpdatedDate = <mốc đã nạp> ⇒ người khác ghi chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ DbUpdateConcurrencyException ⇒ ERR-STATE (catch bên dưới).
            existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);
            existing.UpdatedUser = _currentUser.UserId;

            // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → bọc giao dịch; dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            // Phép đếm DC-12 (mọi bảng ở HotelReferenceTables, kết nối riêng) LUÔN chạy NGOÀI giao dịch này — dev chốt 2026-12-03 (decisions #17, A-142): khoá khoảng trên mọi bảng đó quá đắt; khe «tham chiếu mới giữa lúc đếm và lúc ghi» chấp nhận như PRD.
            // Hai ô mức mặc định ĐỔI sang một mức (A-145, dev chốt — ảnh hưởng TIỀN): đọc lại mức «còn, đang Sử dụng, đúng loại» TRONG giao dịch SERIALIZABLE ngay trước khi ghi ⇒ khoá khoảng các dòng TaxAndServiceCharge vừa đọc tới khi commit;
            // phía Tax (Sửa / Xoá / lô Xoá / lô Ngừng) cũng đọc Hotel trong giao dịch SERIALIZABLE ⇒ hai lượt chen nhau thì một bên chờ hoặc là nạn nhân bế tắc 1205 (⇒ ConcurrentWrite), không bao giờ «mặc định trỏ mức đã xoá / ngừng».
            // Không đổi mức ⇒ mức cô lập mặc định như cũ (không đọc gì trong giao dịch).
            var lateRateError = await _transaction.ExecuteInTransactionAsync<(string Field, string Message)?>(async () =>
            {
                if (recheckRates && await CheckDefaultRatesAsync(existing.Id, model.DefaultServiceCharge, model.DefaultTaxRate, currentServiceCharge, currentTaxRate, ct) is { } again)
                    return again;   // mức vừa bị tắt / xoá / đổi bởi người khác sau bước kiểm sớm ⇒ KHÔNG ghi gì (giao dịch trống)
                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, recheckRates ? System.Data.IsolationLevel.Serializable : System.Data.IsolationLevel.RepeatableRead, ct);
            // [Guard] Lần kiểm lại trong giao dịch thất bại ⇒ cùng câu / cùng ô như bước kiểm sớm (R-02-01-45, 46), không ghi.
            if (lateRateError is { } late)
                return APIResponseWith<HotelDTO>.WithMessage(false, late.Message, late.Field);

            if (codeChanged)
            {
                _resolverCache.Invalidate(oldDepartmentId);   // SAU commit: đơn vị cũ mất khách sạn, đơn vị mới được gán (PRD 9.7). KHÔNG truyền ct
                _resolverCache.Invalidate(newDepartmentId);
            }

            return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(existing, input.LogoImage));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch ghi hoặc phép đếm DC-12 — kể cả khi bộ đếm bọc lỗi trong HotelReferenceCountException): SQL Server ĐÃ rollback, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (A-142, decisions #17).
            _logger.LogInformation("Deadlock khi sửa khách sạn {HotelId} — giao dịch đã huỷ, báo người dùng thử lại.", model.Id);
            return APIResponseWith<HotelDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (HotelReferenceCountException ex)
        {
            _logger.LogError(ex, "Không đếm được số bản ghi tham chiếu của khách sạn khi Ngừng sử dụng (DC-12)");
            return APIResponseWith<HotelDTO>.WithMessage(false, MSG_COUNT_FAILED);
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (HotelConfiguration): người khác đã Sửa / đổi kết nối kênh bán giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ cùng ERR-STATE như mốc lệch (A-140 C2, A-142).
            // Khách sạn không bao giờ bị xoá (R-02-01-36) nên 0 dòng nghĩa là «đã đổi», không phải «không còn»; giao diện nạp lại bản ghi.
            _logger.LogInformation("Khách sạn {HotelId} đã đổi khi lưu — trả ERR-STATE.", model.Id);
            return CatalogEditStamp.StateChanged<HotelDTO>();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<HotelDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HotelDTO>(ex); }
    }

    /// <summary>
    /// BẬT / TẮT kết nối kênh bán kèm lý do (R-02-01-40…44) — quyền RIÊNG <c>Hotel/ChannelSync</c> (hành động nhạy cảm).
    /// </summary>
    /// <param name="model">Lệnh bật / tắt (Id, giá trị mới, lý do).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn mới nhất; «Dữ liệu không tồn tại»; hoặc lỗi lý do / giá trị.</returns>
    /// <remarks>
    /// [Rule] Giá trị mới thiếu (<c>bool?</c> null) ⇒ từ chối; lý do trống / quá 500 ký tự (sau khi bỏ khoảng trắng) ⇒ từ chối kể cả gọi thẳng API (REASON_REQUIRED, R-02-01-41); không còn bản ghi ⇒ «Dữ liệu không tồn tại»; <c>ExpectedUpdatedDate</c> thiếu / lệch ⇒ ERR-STATE kèm <c>Field</c> (A-142, A-143). Khách sạn Ngừng sử dụng: CHỈ được TẮT (OQ-M02-040, PRD 5.6) — BẬT ⇒ từ chối dưới ô <c>ChannelSyncEnabled</c> (A-145).
    /// Giá trị BẰNG giá trị hiện có (cột trống đọc là Tắt) ⇒ THÀNH CÔNG, không ghi, không nhật ký, không đổi <c>ChannelSyncChangedAt</c> (NO_CHANGE — R-02-01-42 [AI-PROPOSED: thành công, không phải lỗi]).
    /// KHÔNG gọi module nào, KHÔNG sửa / xoá / phát sự kiện về dữ liệu đã có, KHÔNG lưu thông tin kết nối nhà cung cấp (R-02-01-43).
    /// [Side-effect] Giá trị KHÁC: MỘT giao dịch ghi <c>ChannelSyncEnabled</c>, <c>ChannelSyncChangedAt</c> (giờ Việt Nam UTC+7, mỗi lần đổi một lần, cả bật lẫn tắt), <c>UpdatedDate</c>, <c>UpdatedUser</c> + MỘT dòng <c>adm.Log</c> cho MỖI trường đổi
    /// (<c>ChannelSyncEnabled</c> kèm lý do, <c>ChannelSyncChangedAt</c>) «trường: cũ → mới» (A-67).
    /// </remarks>
    public async Task<APIResponse<HotelDTO>> ChannelSync(HotelChannelSyncCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Giá trị mới BẮT BUỘC (bool? + [Required]) — thiếu ⇒ từ chối, KHÔNG mặc định Tắt (tắt kết nối nhầm là hành động nhạy cảm).
            if (model.ChannelSyncEnabled is not { } enabled)
                return APIResponseWith<HotelDTO>.WithMessage(false, "Giá trị kết nối kênh bán không được để trống", nameof(HotelChannelSyncCommand.ChannelSyncEnabled));

            var reason = (model.ChannelSyncReason ?? string.Empty).Trim();
            // [Guard] Lý do 1–500 ký tự sau khi bỏ khoảng trắng — kể cả gọi thẳng API (REASON_REQUIRED, R-02-01-41).
            if (reason.Length is 0 or > 500)
                return APIResponseWith<HotelDTO>.WithMessage(false, "Lý do phải từ 1 đến 500 ký tự", nameof(HotelChannelSyncCommand.ChannelSyncReason));

            var existing = await _repository.GetSingleAsync(false, x => x.Id == model.Id, ct);   // TRACKED
            // [Guard] Không còn bản ghi → «Dữ liệu không tồn tại» (PRD 9.10).
            if (existing == null)
                return APIResponseWith<HotelDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-142, A-143): công tắc nằm TRONG hộp Sửa — bản hộp đang hiện phải còn là bản mới nhất. Thiếu / lệch mốc ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi (kể cả NO_CHANGE);
            // giao diện nạp lại. Khớp mốc ⇒ bản trả về chỉ khác bản hộp đang hiện ở hai cột kênh bán (Lưu không ghi hai cột đó), nên hộp nhận mốc mới mà không vượt khoá lạc quan của Sửa.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<HotelDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return CatalogEditStamp.StateChanged<HotelDTO>();

            var current = existing.ChannelSyncEnabled ?? false;   // cột trống đọc là Tắt (R-02-01-40)
            // [Guard] Giá trị BẰNG giá trị hiện có ⇒ thành công, không ghi gì, không nhật ký, không đổi ChannelSyncChangedAt (NO_CHANGE).
            if (current == enabled)
                return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(existing, ct));

            // [Guard] Phần mềm chưa nối thật được với kênh ⇒ KHÔNG cho BẬT (A-251): bật lúc này chỉ làm hàng đợi ChannelChange dài ra mà không có gì đẩy đi. TẮT vẫn được, để gỡ khách sạn đã bật từ trước.
            if (enabled && !_channelAvailable)
                return APIResponseWith<HotelDTO>.WithMessage(false, HotelRules.ChannelSyncUnavailableMessage, nameof(HotelChannelSyncCommand.ChannelSyncEnabled));

            // [Guard] Khách sạn Ngừng sử dụng: ChannelSync CHỈ để TẮT (PRD 5.6 «dùng được cả khi Ngừng sử dụng — để tắt», R-02-01-38, OQ-M02-040; dev chốt 2026-12-03 A-145) ⇒ BẬT bị từ chối dưới ô công tắc, không ghi, không nhật ký.
            if (enabled && !existing.Status)
                return APIResponseWith<HotelDTO>.WithMessage(false, HotelRules.ChannelSyncInactiveMessage, nameof(HotelChannelSyncCommand.ChannelSyncEnabled));

            var oldChangedAt = existing.ChannelSyncChangedAt;
            existing.ChannelSyncEnabled = enabled;
            existing.ChannelSyncChangedAt = VietnamNow();   // giờ Việt Nam của lần đổi — một lần mỗi lần đổi, cả bật lẫn tắt (R-02-01-42)
            existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc LUÔN tăng — hộp Sửa đang mở với mốc cũ sẽ nhận ERR-STATE thay vì đè (A-142)
            existing.UpdatedUser = _currentUser.UserId;

            var lines = new List<string>
            {
                $"Kết nối kênh bán: {HotelChangeLog.Flag(current)} → {HotelChangeLog.Flag(enabled)}. Lý do: {reason}",
                $"Thời điểm đổi kết nối kênh bán: {ShowStamp(oldChangedAt)} → {ShowStamp(existing.ChannelSyncChangedAt)}",
            };

            // MỘT giao dịch: hai dòng nhật ký (mỗi AddLogAsync tự lưu) TRƯỚC SaveChanges cuối (luật L1, R-02-01-42).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                _repository.Update(existing);
                foreach (var line in lines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(existing, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token: một lượt Sửa chen giữa lúc nạp và lúc lưu ⇒ 0 dòng ⇒ «đã được người khác thay đổi — hãy tải lại» (khách sạn không bị xoá — R-02-01-36), KHÔNG ghi (A-142).
            _logger.LogInformation("Khách sạn {HotelId} đã đổi khi đổi kết nối kênh bán — trả ERR-STATE.", model.Id);
            return CatalogEditStamp.StateChanged<HotelDTO>();   // kèm Field = ExpectedUpdatedDate ⇒ giao diện nạp lại như mốc lệch
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogInformation("Deadlock khi đổi kết nối kênh bán của khách sạn {HotelId} — giao dịch đã huỷ, báo người dùng thử lại.", model.Id);
            return APIResponseWith<HotelDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HotelDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: dựng câu từ chối Ngừng sử dụng khi còn tham chiếu — nêu số bản ghi theo TỪNG bảng, mỗi dòng «bảng — số bản ghi» (IN_USE_UNCONFIRMED, R-02-01-37). Tham số: <paramref name="references"/> — các bảng có Count &gt; 0.
    /// Trả về: thông điệp nhiều dòng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="references">Số tham chiếu theo bảng (đã lọc &gt; 0).</param>
    /// <returns>Thông điệp nhiều dòng.</returns>
    private static string InUseMessage(List<HotelReferenceCountDTO> references)
        => "Khách sạn còn bản ghi tham chiếu, cần xác nhận Ngừng sử dụng:\n" + string.Join("\n", references.Select(r => $"{r.TableName} — {r.Count}"));

    /// <summary>Hàm làm gì: hiện một mốc thời gian trong dòng nhật ký (<c>dd/MM/yyyy HH:mm</c> bất biến văn hoá) hoặc «(trống)». Tham số: <paramref name="value"/> — mốc. Trả về: chuỗi.</summary>
    /// <param name="value">Mốc thời gian (có thể null).</param>
    /// <returns>Chuỗi hiển thị.</returns>
    private static string ShowStamp(DateTime? value)
        => value is null ? "(trống)" : value.Value.ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}
