using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của đối tác (MOD-03 · F-03-02) — entity THEO KHÁCH SẠN: mọi thao tác GHI chỉ trong khách sạn của vai trò đang dùng (R-03-02-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>, KHÔNG cache danh mục (A-84 mục 4).
/// <para>Phần ghi (tệp này): Create (ĐƯỜNG THÊM DUY NHẤT: form · Nhập Excel · module Customer) / Edit / Delete — đối chiếu khách sạn của lệnh (403), bắt buộc / độ dài, email, nhóm cùng khách sạn, trùng Mã, đối tác mặc định «Khách lẻ», cảnh báo trùng mềm, nhật ký một dòng mỗi trường.
/// Phần đọc: <c>PartnerService.Read.cs</c>; thao tác hàng loạt: <c>PartnerService.Batch.cs</c>; hàm dùng chung: <c>PartnerService.Helpers.cs</c>. Export dùng <c>SearchPagedAsync</c> + <see cref="IExportRowsEnricher{TDTO}"/>.</para>
/// Phụ thuộc: <see cref="IPartnerRepository"/>, <see cref="IPartnerGroupRepository"/> (nhóm), <see cref="IReservationRepository"/> + <see cref="IPartnerReceiptRepository"/> (CHỈ ĐỌC để đếm), <see cref="IHotelRepository"/>, <see cref="IHotelContext"/>, <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class PartnerService : IPartnerService, IExportRowsEnricher<PartnerDTO>
{
    /// <summary>Cỡ trang mặc định (<c>model.yaml root.listStandard.pageSize.default</c>; R-03-02-31).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (<c>model.yaml root.listStandard.pageSize.max</c>; R-03-02-31).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô = cỡ trang tối đa (chỉ chọn trong trang hiện tại; R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Số mục tối đa của ô chọn khách sạn / nhóm (select-api của khung: ≤ 10 mục).</summary>
    private const int MaxOptions = 10;

    /// <summary>Số đối tác trùng tối đa trả cho hộp cảnh báo M4 [AI-PROPOSED trần].</summary>
    private const int MaxDuplicates = 100;

    /// <summary>Câu báo khi hai request cùng ghi và chỉ mục duy nhất của CSDL chặn (trùng Mã, hoặc khách sạn đã có đối tác mặc định — khe hở sau bước kiểm trước).</summary>
    private const string MSG_UNIQUE_RACE = "Mã đã tồn tại hoặc khách sạn đã có đối tác mặc định";

    /// <summary>Câu báo khi khách sạn cần xem không tồn tại hoặc đã Ngừng sử dụng (R-03-02-2).</summary>
    private const string MSG_HOTEL_INVALID = "Khách sạn không hợp lệ";

    /// <summary>Cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Id giảm dần).</summary>
    private static readonly string[] _sortableFields = ["Id", "Code", "Name", "TaxCode", "Phone", "Email", "Address", "Status", "CreatedDate", "UpdatedDate"];

    private readonly ILogger _logger;
    private readonly IPartnerRepository _repository;
    private readonly IPartnerGroupRepository _groupRepository;
    private readonly IReservationRepository _reservationRepository;
    private readonly IPartnerReceiptRepository _receiptRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ đối tác. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository đối tác (có phạm vi khách sạn).</param>
    /// <param name="groupRepository">Repository nhóm nguồn khách (có phạm vi) — kiểm nhóm, tên nhóm, ô chọn.</param>
    /// <param name="reservationRepository">Repository đơn đặt phòng — chỉ đọc để đếm <c>PartnerId</c>.</param>
    /// <param name="receiptRepository">Repository phiếu thu công nợ — chỉ đọc để đếm <c>PartnerId</c>.</param>
    /// <param name="hotelRepository">Repository khách sạn — ô lọc Khách sạn.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ ánh xạ phản hồi phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn người tạo / sửa.</param>
    public PartnerService(
        ILogger<PartnerService> logger,
        IPartnerRepository repository,
        IPartnerGroupRepository groupRepository,
        IReservationRepository reservationRepository,
        IPartnerReceiptRepository receiptRepository,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IBatchActionExecutor batchExecutor,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _groupRepository = groupRepository;
        _reservationRepository = reservationRepository;
        _receiptRepository = receiptRepository;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm đối tác mới — đường ghi DUY NHẤT (hộp thoại, mỗi dòng Nhập Excel, «Tạo đối tác từ khách» của module Customer).</summary>
    /// <param name="model">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; lỗi dưới đúng ô; hoặc cảnh báo trùng mềm (<c>Field = ConfirmWarnings</c>); khách sạn của lệnh khác vai trò ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Thứ tự: khách sạn của lệnh (403, R-03-02-1) → bắt buộc / độ dài (R-03-02-4/6/11) → email (R-03-02-12) → nhóm cùng khách sạn đang Sử dụng (R-03-02-3; nhóm khách sạn khác ⇒ 403) → trùng Mã trong khách sạn, không phân biệt hoa thường, kể cả Ngừng (R-03-02-5)
    /// → đối tác mặc định: Mã KHACH_LE ở khách sạn chưa có mặc định ⇒ <c>IsDefault</c> true, bắt buộc Sử dụng (R-03-02-22/24) → trùng mềm Tên / MST / Điện thoại khi chưa xác nhận ⇒ không ghi (R-03-02-8/9).
    /// [Side-effect] Ghi <c>dbo.Partner</c> + một dòng <c>adm.Log</c> mỗi trường có giá trị trong CÙNG giao dịch (R-03-02-30); <c>HotelId</c> do repository gán.
    /// </remarks>
    public async Task<APIResponse<PartnerDTO>> Create(CreatePartnerCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Lệnh ghi mang HotelId khác khách sạn của vai trò (đang xem khách sạn khác) → 403, không ghi (R-03-02-1/2).
            await EnsureWriteHotelAsync(model.HotelId, ct);

            // [Guard] Bắt buộc / độ dài ở máy chủ — che đường gọi trực tiếp dịch vụ (Nhập Excel, module Customer).
            var invalid = ValidateInput(model.PartnerGroupId, model.Code, model.Name, model.TaxCode, model.Phone, model.Email, model.Address);
            if (invalid != null)
                return invalid;

            // [Guard] Email có nhập phải đúng dạng (R-03-02-12).
            if (!PartnerRules.IsEmailAcceptable(model.Email))
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.EmailInvalidMessage, nameof(CreatePartnerCommand.Email));

            // [Guard] Nhóm phải cùng khách sạn (khác ⇒ 403) và đang Sử dụng (R-03-02-3).
            var group = await _groupRepository.GetByIdAsync(model.PartnerGroupId, cancellationToken: ct);
            if (group == null || !group.Status)
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.GroupInvalidMessage, nameof(CreatePartnerCommand.PartnerGroupId));

            // [Guard] Mã duy nhất trong khách sạn, kể cả Ngừng sử dụng (R-03-02-5).
            var dup = await CheckDuplicateCodeAsync(model.Code, null);
            if (dup != null)
                return dup;

            // Đối tác mặc định CHỈ do hệ thống đặt (R-03-02-22): mã KHACH_LE khi khách sạn chưa có.
            var isDefault = PartnerRules.IsDefaultCode(model.Code) && !await _repository.AnyAsync(x => x.IsDefault, ct);
            // [Guard] Đối tác mặc định không được Ngừng sử dụng (R-03-02-24; CHECK CK_Partner_IsDefault_Status).
            if (isDefault && !model.Status)
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.DefaultCannotDeactivateMessage, nameof(CreatePartnerCommand.Status));

            // [Guard] Trùng mềm mà người dùng chưa chọn «Vẫn tạo mới» → không ghi, trả cảnh báo (R-03-02-8/9).
            if (model.ConfirmWarnings != true)
            {
                var similar = await FindSoftDuplicatesAsync(model.Name, model.TaxCode, model.Phone, null, ct);
                if (similar.Count > 0)
                    return APIResponseWith<PartnerDTO>.WithMessage(false, DuplicateWarningMessage(similar.Count), nameof(CreatePartnerCommand.ConfirmWarnings));
            }

            var data = _mapper.Map<Partner>(model);
            data.IsDefault = isDefault;
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data, group.Name))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            return APIResponseWith<PartnerDTO>.StatusOk(await ToDtoAsync(data, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<PartnerDTO>.WithMessage(false, MSG_UNIQUE_RACE, nameof(CreatePartnerCommand.Code));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDTO>(ex); }
    }

    /// <summary>Sửa đối tác.</summary>
    /// <param name="model">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; «Dữ liệu không tồn tại»; lỗi dưới đúng ô; hoặc cảnh báo trùng mềm (<c>Field = ConfirmWarnings</c>).</returns>
    /// <remarks>
    /// [Rule] Thứ tự (api.yaml Edit): khách sạn của lệnh (403) → NOT_FOUND / bản ghi khách sạn khác (403) → Trạng thái bắt buộc → đối tác mặc định không tắt (R-03-02-24) → bắt buộc / độ dài → email CHỈ khi đổi (R-03-02-12) → nhóm cùng khách sạn, đổi nhóm thì nhóm mới phải Sử dụng (R-03-02-3;
    /// giữ nguyên nhóm đang gắn thì không đòi [AI-PROPOSED]) → trùng Mã loại trừ chính nó → trùng mềm CHỈ khi Tên / MST / Điện thoại đổi (R-03-02-10). Không đổi <c>HotelId</c> / <c>IsDefault</c>; đổi nhóm KHÔNG đụng đơn đã có (R-03-02-17). Không trường nào đổi ⇒ không ghi.
    /// [Side-effect] Điền UpdatedDate / UpdatedUser + một dòng <c>adm.Log</c> «trường: cũ → mới» mỗi trường đổi, cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<PartnerDTO>> Edit(EditPartnerCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Lệnh ghi mang HotelId khác khách sạn của vai trò → 403 (R-03-02-1/2).
            await EnsureWriteHotelAsync(model.HotelId, ct);

            // [Guard] NOT_FOUND / khách sạn khác (403) TRƯỚC mọi kiểm định dạng.
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);
            if (existing == null)
                return APIResponseWith<PartnerDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Status bắt buộc (không mặc định — lessons #13).
            if (model.Status is not { } status)
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.RequiredMessage, nameof(EditPartnerCommand.Status));
            // [Guard] Đối tác mặc định không ngừng sử dụng được (R-03-02-24).
            if (existing.IsDefault && !status)
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.DefaultCannotDeactivateMessage, nameof(EditPartnerCommand.Status));

            var invalid = ValidateInput(model.PartnerGroupId, model.Code, model.Name, model.TaxCode, model.Phone, model.Email, model.Address);
            if (invalid != null)
                return invalid;

            // [Guard] Email sai dạng chỉ chặn khi ĐỔI — email cũ sai dạng giữ nguyên vẫn lưu được (R-03-02-12).
            if (!string.Equals(model.Email, PartnerRules.Clean(existing.Email), StringComparison.Ordinal) && !PartnerRules.IsEmailAcceptable(model.Email))
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.EmailInvalidMessage, nameof(EditPartnerCommand.Email));

            // [Guard] Nhóm cùng khách sạn (khác ⇒ 403) và tồn tại; đổi sang nhóm khác thì nhóm mới phải đang Sử dụng (R-03-02-3).
            var groupChanged = model.PartnerGroupId != existing.PartnerGroupId;
            var group = await _groupRepository.GetByIdAsync(model.PartnerGroupId, cancellationToken: ct);
            if (group == null || (groupChanged && !group.Status))
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.GroupInvalidMessage, nameof(EditPartnerCommand.PartnerGroupId));

            // [Guard] Trùng Mã với đối tác KHÁC (loại trừ chính nó — R-03-02-5).
            var dup = await CheckDuplicateCodeAsync(model.Code, model.Id);
            if (dup != null)
                return dup;

            // [Guard] Trùng mềm chỉ kiểm khi Tên / MST / Điện thoại đổi so với giá trị đang lưu; chưa chọn «Vẫn lưu» → không ghi (R-03-02-10).
            if (model.ConfirmWarnings != true && SoftKeysChanged(existing, model.Name, model.TaxCode, model.Phone))
            {
                var similar = await FindSoftDuplicatesAsync(model.Name, model.TaxCode, model.Phone, model.Id, ct);
                if (similar.Count > 0)
                    return APIResponseWith<PartnerDTO>.WithMessage(false, DuplicateWarningMessage(similar.Count), nameof(EditPartnerCommand.ConfirmWarnings));
            }

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity.
            var oldGroupName = groupChanged ? await GroupNameAsync(existing.PartnerGroupId, ct) : group.Name;
            var changeLines = BuildChangeLines(existing, model, oldGroupName, group.Name);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký.
            if (changeLines.Count == 0)
                return APIResponseWith<PartnerDTO>.StatusOk(await ToDtoAsync(existing, ct));

            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                _mapper.Map(model, existing);
                existing.UpdatedDate = AppClock.Now;
                existing.UpdatedUser = _currentUser.UserId;

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            return APIResponseWith<PartnerDTO>.StatusOk(await ToDtoAsync(existing, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng bị xoá giữa lúc nạp và lúc lưu ⇒ «Dữ liệu không tồn tại» (PRD 9.8).
            _logger.LogInformation("Đối tác {PartnerId} không còn khi lưu (đã bị xoá bởi người khác).", model.Id);
            return APIResponseWith<PartnerDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.DuplicateCodeMessage, nameof(EditPartnerCommand.Code));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDTO>(ex); }
    }

    /// <summary>Xoá THẬT một đối tác không phải mặc định và không còn được tham chiếu.</summary>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; «Dữ liệu không tồn tại»; đối tác mặc định; hoặc «Không thể xoá vì đã có N bản ghi khác sử dụng».</returns>
    /// <remarks>
    /// [Rule] Đối tác mặc định không xoá được (R-03-02-24). Đếm lại <c>Reservation</c> + <c>PartnerReceipt</c> (DC-12) trong CÙNG giao dịch xoá; tổng &gt; 0 ⇒ chặn (R-03-02-20; PartnerReceipt thêm theo DDL [AI-PROPOSED]). Hộp xác nhận ở giao diện (R-03-02-21).
    /// [Side-effect] Xoá một dòng <c>dbo.Partner</c> + một dòng <c>adm.Log</c> cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<PartnerDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi → «Dữ liệu không tồn tại».
            if (entity == null)
                return APIResponseWith<PartnerDTO>.WithMessage(false, ResponseMessages.NotFound);
            // [Guard] Đối tác mặc định «Khách lẻ» được bảo vệ (R-03-02-24).
            if (entity.IsDefault)
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.DefaultCannotDeleteMessage);

            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferencesAsync([id], ct)).Total(id);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa đối tác: {ChangeLogText.Quote(entity.Name)} (mã {ChangeLogText.Quote(entity.Code)})");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, cancellationToken: ct);

            // [Guard] Còn đơn / phiếu thu tham chiếu → giữ bản ghi (R-03-02-20).
            if (referenced > 0)
                return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerRules.InUseMessage(referenced));

            return _response.StatusOk<PartnerDTO>(entity);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Đối tác {PartnerId} không còn khi xoá (đã bị xoá bởi người khác).", id);
            return APIResponseWith<PartnerDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDTO>(ex); }
    }
}
