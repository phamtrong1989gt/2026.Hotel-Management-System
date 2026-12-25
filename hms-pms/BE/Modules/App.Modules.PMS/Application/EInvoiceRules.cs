namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số + thông điệp của module hoá đơn (#34 · F-09-01, 02, 03). Mã lỗi theo bảng «Ngoại lệ & mã lỗi» của từng tệp chức năng (mã có ghi [AI đề xuất tên mã] ở nguồn giữ nguyên tên gợi ý).
/// Số do module chọn (OQ-M09-011 — DEV CHỐT 5) dùng ĐÚNG như tệp chức năng.
/// </summary>
public static class EInvoiceRules
{
    // ── Số do module chọn (DEV CHỐT 5) ──
    /// <summary>Số mã đặt phòng tối đa mỗi lần tìm (R-09-01-6).</summary>
    public const int MaxBookingReferences = 50;

    /// <summary>Đoạn mã đặt phòng ngắn nhất được tìm gần đúng ở hộp chọn bill.</summary>
    public const int MinReferenceFragment = 3;

    /// <summary>Số đơn tối đa một đoạn mã được khớp.</summary>
    public const int MaxReferenceMatches = 200;

    /// <summary>Đoạn mã quá ngắn để lọc danh sách hoá đơn.</summary>
    public const string MsgBookingReferenceTooShort = "Nhập ít nhất 3 ký tự của mã đặt phòng để lọc";

    /// <summary>Đoạn mã đặt phòng khớp quá nhiều đơn.</summary>
    public const string MsgBookingReferenceTooBroad = "Nhiều đơn khớp đoạn mã này, hãy nhập thêm ký tự của mã đặt phòng";

    /// <summary>Số bill tối đa khi Chọn tất cả (R-09-01-8).</summary>
    public const int MaxSelectAllBills = 1000;

    /// <summary>Số dòng lý do tối đa (R-09-01-5).</summary>
    public const int MaxIssueLines = 200;

    /// <summary>Số kết quả tìm đối tác tối đa (R-09-01-19).</summary>
    public const int MaxPartnerResults = 20;

    /// <summary>Lô tra khách theo mã (R-09-01-22).</summary>
    public const int CustomerChunk = 100;

    /// <summary>Thời gian giữ <c>IssueStartedAt</c> (R-09-02-13).</summary>
    public static readonly TimeSpan IssueHold = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Hàm làm gì: lượt phát hành trước BỊ NGẮT GIỮA CHỪNG (R-09-02-45 — review độc lập 2026-12-25 mục G-2): còn <c>IssueStartedAt</c> đã cũ bằng / hơn <see cref="IssueHold"/> mà chưa ai xoá
    /// ⇒ lượt đó đã giữ chỗ nhưng không ghi được kết quả (có thể cả dòng log nhà cung cấp) trong khi yêu cầu có thể ĐÃ tới nhà cung cấp ⇒ phải coi là chưa rõ kết quả.
    /// Mốc còn trong thời gian giữ = lượt khác đang chạy (<c>ISSUE_IN_PROGRESS</c>), KHÔNG phải bị ngắt. Tham số: mốc bắt đầu phát hành; giờ hiện tại. Trả về: true khi bị ngắt. Tác dụng phụ: không.
    /// </summary>
    /// <param name="issueStartedAt">Mốc bắt đầu phát hành của hoá đơn (trống = không có lượt dở).</param>
    /// <param name="now">Giờ hiện tại (giờ thật).</param>
    /// <returns>Lượt trước bị ngắt giữa chừng.</returns>
    public static bool IssueInterrupted(DateTime? issueStartedAt, DateTime now) => issueStartedAt is { } started && now - started >= IssueHold;

    /// <summary>Thời gian chờ tối đa mỗi cuộc gọi nhà cung cấp (R-09-02-13, R-09-01-48).</summary>
    public static readonly TimeSpan ProviderTimeout = TimeSpan.FromSeconds(60);

    /// <summary>Kích thước tối đa file xem trước (10 MB — R-09-01-48).</summary>
    public const int MaxPreviewBytes = 10_485_760;

    /// <summary>Giá trị tuyệt đối tối đa của tổng hoá đơn (R-09-01-18).</summary>
    public const decimal MaxTotalAmount = 9_999_999_999_999m;

    /// <summary>Trang của giao dịch đã huỷ (R-09-01-4).</summary>
    public const int CancelledPage = 100;

    /// <summary>Độ dài thông điệp nhà cung cấp rút gọn (R-09-02-17).</summary>
    public const int ProviderMessageMax = 500;

    /// <summary>Lý do 5…500 ký tự (R-09-02-26, R-09-03-3).</summary>
    public const int ReasonMin = 5;

    /// <summary>Lý do tối đa.</summary>
    public const int ReasonMax = 500;

    /// <summary>Số Id tối đa một lệnh Xoá nháp [AI-PROPOSED].</summary>
    public const int MaxDeleteIds = 50;

    /// <summary>Cỡ trang mặc định / tối đa (DC-14: 10 / 20 / 50).</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Cỡ trang tối đa.</summary>
    public const int MaxPageSize = 50;

    /// <summary>Số nháp tối đa liệt kê ở GATE-11 (R-09-01-43).</summary>
    public const int MaxGateInvoices = 20;

    /// <summary>Đơn vị tính khi không đọc được tên đơn vị (R-09-01-11).</summary>
    public const string DefaultUnit = "Lần";

    /// <summary>Tên người mua sau khi che (EV-24 — R-09-01-42).</summary>
    public const string AnonymizedBuyerName = "ĐÃ ẨN DANH";

    /// <summary>Tên đối tượng nhật ký lõi.</summary>
    public const string LogObject = "EInvoice";

    // ── Người mua theo NĐ 254/2026 (quyết định #38) ──
    /// <summary>Tên ghi trên hoá đơn khi người mua là người tiêu dùng không lấy hoá đơn.</summary>
    public const string ConsumerBuyerName = "Bán cho người tiêu dùng";

    /// <summary>Người mua chưa chọn kiểu.</summary>
    public const string CodeBuyerKindMissing = "NGUOI_MUA_CHUA_CHON_KIEU";

    /// <summary>Người mua thiếu thông tin theo kiểu.</summary>
    public const string CodeBuyerInfoMissing = "NGUOI_MUA_THIEU_THONG_TIN";

    /// <summary>Chưa chọn kiểu người mua.</summary>
    public const string MsgBuyerKindRequired = "Hãy chọn kiểu người mua";

    /// <summary>Nháp cũ chưa có kiểu người mua (ký).</summary>
    public const string MsgBuyerKindMissingOnDraft = "Hãy mở hoá đơn và chọn kiểu người mua trước khi ký";

    /// <summary>Cá nhân thiếu địa chỉ.</summary>
    public const string MsgIndividualAddress = "Người mua là cá nhân phải có địa chỉ";

    /// <summary>Cá nhân thiếu số định danh.</summary>
    public const string MsgIndividualId = "Người mua là cá nhân phải có số định danh";

    /// <summary>Khách nước ngoài thiếu hộ chiếu.</summary>
    public const string MsgForeignerPassport = "Khách nước ngoài phải có số hộ chiếu";

    /// <summary>Khách nước ngoài thiếu quốc tịch.</summary>
    public const string MsgForeignerNationality = "Khách nước ngoài phải chọn quốc tịch";

    /// <summary>Quốc tịch không có trong danh mục.</summary>
    public const string MsgNationalityInvalid = "Quốc tịch không hợp lệ";

    /// <summary>Đơn vị thiếu địa chỉ.</summary>
    public const string MsgOrganizationAddress = "Đơn vị mua hàng phải có địa chỉ";

    /// <summary>Đơn vị thiếu mã số thuế / mã ngân sách.</summary>
    public const string MsgOrganizationIdentity = "Đơn vị phải có mã số thuế hoặc mã đơn vị quan hệ ngân sách";

    /// <summary>Đối tác phải là đơn vị.</summary>
    public const string MsgPartnerMustBeOrganization = "Người mua chọn từ đối tác thì chọn kiểu Đơn vị";

    // ── Gom tiền phòng (quyết định #37) ──
    /// <summary>Đơn vị tính của dòng tiền phòng đã gom.</summary>
    public const string RoomNightUnit = "đêm";

    /// <summary>Mô tả dòng tiền phòng gom.</summary>
    /// <param name="roomCode">Số phòng.</param>
    /// <param name="first">Đêm đầu.</param>
    /// <param name="until">Ngày rời (đêm cuối + 1).</param>
    /// <returns>Mô tả.</returns>
    public static string MsgRoomNights(string? roomCode, DateTime first, DateTime until)
        => $"Tiền phòng{(string.IsNullOrWhiteSpace(roomCode) ? string.Empty : $" {roomCode}")} từ ngày {first:dd/MM/yyyy} đến ngày {until:dd/MM/yyyy}";

    // ── Điều chỉnh tay (quyết định #39) ──
    /// <summary>Tổng dòng khác tổng giao dịch nguồn.</summary>
    public const string CodeTotalMismatch = "TONG_LECH_NGUON";

    /// <summary>Đã điều chỉnh dòng: khoá gom / gộp / đổi bill.</summary>
    public const string CodeLinesAdjustedLocked = "DA_DIEU_CHINH_DONG";

    /// <summary>Dòng điều chỉnh không hợp lệ.</summary>
    public const string CodeLineInvalid = "DONG_KHONG_HOP_LE";

    /// <summary>Đã điều chỉnh dòng.</summary>
    public const string MsgLinesAdjustedLocked = "Hoá đơn đã điều chỉnh dòng bằng tay: hãy bỏ điều chỉnh trước khi đổi bill hoặc đổi cách gom, gộp dòng";

    /// <summary>Không còn dòng nào.</summary>
    public const string MsgNoLines = "Hoá đơn phải có ít nhất một dòng";

    /// <summary>Tổng dòng lệch nguồn.</summary>
    /// <param name="total">Tổng các dòng.</param>
    /// <param name="source">Tổng giao dịch nguồn.</param>
    /// <returns>Câu báo.</returns>
    public static string MsgTotalMismatch(decimal total, decimal source)
        => $"Tổng các dòng {FolioRules.FormatMoney(total)} đ khác tổng giao dịch nguồn {FolioRules.FormatMoney(source)} đ (chênh {FolioRules.FormatMoney(total - source)} đ)";

    // ── Hành động nhật ký (tệp luồng §3) ──
    /// <summary>K37.</summary>
    public const string ActionCreateDraft = "CreateInvoiceDraft";

    /// <summary>K38.</summary>
    public const string ActionDeleteDraft = "DeleteInvoiceDraft";

    /// <summary>K39.</summary>
    public const string ActionSign = "SignInvoice";

    /// <summary>K40.</summary>
    public const string ActionIssue = "IssueInvoice";

    /// <summary>K41.</summary>
    public const string ActionCancelSigned = "CancelSignedInvoice";

    /// <summary>K42.</summary>
    public const string ActionCancelIssued = "CancelIssuedInvoice";

    // ── Mã kết quả / vướng ──
    /// <summary>Hệ thống bận (khoá TimeSystem quá hạn).</summary>
    public const string CodeErrBusy = "ERR-BUSY";

    /// <summary>Không tồn tại / khách sạn khác.</summary>
    public const string CodeNotFound = "NOT_FOUND";

    /// <summary>Bắt buộc.</summary>
    public const string CodeRequired = "REQUIRED";

    /// <summary>Độ dài.</summary>
    public const string CodeLength = "LENGTH";

    /// <summary>Lý do huỷ ghi nguyên nhân ERR-STATE.</summary>
    public const string ReasonStateChanged = "STATE_CHANGED";

    /// <summary>Bill khác khách sạn.</summary>
    public const string CodeOtherHotel = "KHAC_KHACH_SAN";

    /// <summary>Bill không có doanh thu.</summary>
    public const string CodeNoRevenue = "BILL_KHONG_CO_DOANH_THU";

    /// <summary>Bill trang 100.</summary>
    public const string CodeBillCancelled = "BILL_DA_HUY";

    /// <summary>Bill đã nằm trong hoá đơn còn hiệu lực.</summary>
    public const string CodeAlreadyInvoiced = "DA_TRONG_HOA_DON";

    /// <summary>Đơn chưa hoàn tất (kiểm của MOD-06 / MOD-08 — DC-16).</summary>
    public const string CodeOrderNotCompleted = "DON_CHUA_HOAN_TAT";

    /// <summary>Module đăng ký không trả lời được.</summary>
    public const string CodeGateUnavailable = "GATE_UNAVAILABLE";

    /// <summary>Mức thuế chưa ánh xạ.</summary>
    public const string CodeTaxUnmapped = "MUC_THUE_CHUA_ANH_XA";

    /// <summary>Đối tác thiếu MST / địa chỉ.</summary>
    public const string CodePartnerIncomplete = "NGUOI_MUA_DOI_TAC_THIEU_THONG_TIN";

    /// <summary>Có MST thiếu địa chỉ.</summary>
    public const string CodeTaxCodeNoAddress = "NGUOI_MUA_CO_MST_THIEU_DIA_CHI";

    /// <summary>MST đối tác dài.</summary>
    public const string CodeTaxCodeTooLong = "TAXCODE_TOO_LONG";

    /// <summary>Khách đã ẩn danh hoá.</summary>
    public const string CodeBuyerAnonymized = "BUYER_ANONYMIZED";

    /// <summary>Người mua không còn.</summary>
    public const string CodeBuyerNotFound = "BUYER_NOT_FOUND";

    /// <summary>Người mua khác khách sạn.</summary>
    public const string CodeHotelMismatch = "HOTEL_MISMATCH";

    /// <summary>Tổng không hợp lệ.</summary>
    public const string CodeTotalInvalid = "TOTAL_INVALID";

    /// <summary>Vượt trần dòng.</summary>
    public const string CodeLinesOverLimit = "LINES_OVER_LIMIT";

    /// <summary>Chọn tất cả vượt 1000.</summary>
    public const string CodeSelectOverLimit = "SELECT_OVER_LIMIT";

    /// <summary>Bill nằm trong nháp khác (cảnh báo).</summary>
    public const string CodeInOtherDraft = "BILL_TRONG_NHAP_KHAC";

    /// <summary>Dòng âm (cảnh báo).</summary>
    public const string CodeNegativeLines = "DONG_AM";

    /// <summary>Thiếu mã hàng (cảnh báo khi lập; chặn khi bộ chuyển đổi cần).</summary>
    public const string CodeMissingItemCode = "THIEU_MA_HANG";

    /// <summary>MST sai định dạng (cảnh báo).</summary>
    public const string CodeTaxCodeFormat = "MST_SAI_DINH_DANG";

    /// <summary>Lập chậm (cảnh báo CF-23).</summary>
    public const string CodeLateInvoice = "LAP_CHAM";

    /// <summary>Chưa cấu hình nhà cung cấp hiệu lực.</summary>
    public const string CodeProviderNotConfigured = "PROVIDER_NOT_CONFIGURED";

    /// <summary>Chưa có bộ chuyển đổi.</summary>
    public const string CodeAdapterMissing = "PROVIDER_ADAPTER_MISSING";

    /// <summary>Bộ giả lập trên cấu hình nhãn Thật — #34 DEV CHỐT 2 của A-144 (EInvoiceProvider decisions #29–#32): từ chối khi lưu cấu hình và khi ký / phát hành.</summary>
    public const string CodeSimulatorOnRealEnvironment = "SIMULATOR_REAL_ENVIRONMENT";

    /// <summary>Bill đã đổi từ lúc lập.</summary>
    public const string CodeBillChanged = "BILL_DA_THAY_DOI";

    /// <summary>Nhiều thuế suất hơn nhà cung cấp nhận.</summary>
    public const string CodeTooManyTaxRates = "NHIEU_THUE_SUAT";

    /// <summary>Vượt số dòng nhà cung cấp.</summary>
    public const string CodeProviderLineLimit = "VUOT_SO_DONG";

    /// <summary>Không hỗ trợ chiết khấu.</summary>
    public const string CodeNoDiscountSupport = "KHONG_HO_TRO_CHIET_KHAU";

    /// <summary>Loại thuế không hỗ trợ.</summary>
    public const string CodeTaxTypeUnsupported = "LOAI_THUE_KHONG_HO_TRO";

    /// <summary>Thao tác không hỗ trợ (điều chỉnh / thay thế ở bước ký).</summary>
    public const string CodeOperationUnsupportedAtSign = "THAO_TAC_KHONG_HO_TRO";

    /// <summary>Nhà cung cấp khác gốc.</summary>
    public const string CodeProviderDiffersFromOriginal = "NHA_CUNG_CAP_KHAC_GOC";

    /// <summary>Thiếu khoá cấu hình.</summary>
    public const string CodeMissingConfigKey = "THIEU_KHOA_CAU_HINH";

    /// <summary>Ký hiệu lệch loại mã.</summary>
    public const string CodeSeriesMismatch = "KY_HIEU_LECH_LOAI_MA";

    /// <summary>Người bán lệch tài khoản.</summary>
    public const string CodeSellerMismatch = "NGUOI_BAN_LECH_TAI_KHOAN";

    /// <summary>Đang phát hành.</summary>
    public const string CodeIssueInProgress = "ISSUE_IN_PROGRESS";

    /// <summary>Nhà cung cấp từ chối.</summary>
    public const string CodeProviderRejected = "PROVIDER_REJECTED";

    /// <summary>Chưa rõ kết quả.</summary>
    public const string CodeProviderUnknown = "PROVIDER_UNKNOWN";

    /// <summary>Từ chối vì ngày.</summary>
    public const string CodeIssueDateRejected = "NGAY_PHAT_HANH";

    /// <summary>Nhà cung cấp đang xử lý.</summary>
    public const string CodeProviderProcessing = "PROVIDER_PROCESSING";

    /// <summary>Đủ số lần thử.</summary>
    public const string CodeAttemptLimit = "ATTEMPT_LIMIT";

    /// <summary>Cần tick xác nhận đối soát tay.</summary>
    public const string CodeReconcileRequired = "RECONCILE_REQUIRED";

    /// <summary>Thiếu mã cơ quan thuế.</summary>
    public const string CodeTaxAuthorityMissing = "TAX_AUTHORITY_CODE_MISSING";

    /// <summary>Số hoá đơn trùng.</summary>
    public const string CodeInvoiceNumberDuplicate = "INVOICE_NUMBER_DUPLICATE";

    /// <summary>Huỷ đã ký mà nhà cung cấp đã phát hành.</summary>
    public const string CodeAlreadyIssued = "ALREADY_ISSUED";

    /// <summary>Lý do 5…500.</summary>
    public const string CodeReasonRequired = "REASON_REQUIRED";

    /// <summary>Xem trước không được.</summary>
    public const string CodePreviewNotAllowed = "PREVIEW_NOT_ALLOWED";

    /// <summary>Ngày văn bản sau ngày hệ thống.</summary>
    public const string CodeAgreementDateInvalid = "AGREEMENT_DATE_INVALID";

    /// <summary>Gốc đã có quan hệ đang mở.</summary>
    public const string CodeRelationOpenExists = "RELATION_OPEN_EXISTS";

    /// <summary>Huỷ khi có quan hệ đang mở.</summary>
    public const string CodeRelationOpenBlocksCancel = "RELATION_OPEN_BLOCKS_CANCEL";

    /// <summary>Nhà cung cấp không có thao tác.</summary>
    public const string CodeOperationNotSupported = "OPERATION_NOT_SUPPORTED";

    /// <summary>Chưa tick ghi nhận huỷ tay.</summary>
    public const string CodeManualCancelNotConfirmed = "MANUAL_CANCEL_NOT_CONFIRMED";

    /// <summary>Nhà cung cấp đòi văn bản thoả thuận.</summary>
    public const string CodeAgreementRequiredByProvider = "AGREEMENT_REQUIRED_BY_PROVIDER";

    /// <summary>Tổng sau điều chỉnh âm.</summary>
    public const string CodeTotalAfterAdjustNegative = "TOTAL_AFTER_ADJUST_NEGATIVE";

    /// <summary>Nháp điều chỉnh không có bill.</summary>
    public const string CodeNoAdjustmentBill = "NO_ADJUSTMENT_BILL";

    /// <summary>Thay thế vượt trần.</summary>
    public const string CodeReplacementOverLimit = "REPLACEMENT_OVER_LIMIT";

    /// <summary>Thuế suất dòng điều chỉnh khác gốc (cảnh báo).</summary>
    public const string CodeAdjustTaxDiffers = "THUE_SUAT_KHAC_GOC";

    /// <summary>Không có hoá đơn quan hệ / gốc hợp lệ [AI-PROPOSED].</summary>
    public const string CodeNotRelation = "NOT_RELATION";

    /// <summary>GATE-11: nháp cần khách làm người mua.</summary>
    public const string CodeDraftNeedsCustomer = "HOA_DON_NHAP_CAN_NGUOI_MUA";

    // ── Thông điệp ──
    /// <summary>ERR-STATE (R-09-01-51, R-09-02-37).</summary>
    public const string MsgStateChanged = "Trạng thái hoá đơn đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.";

    /// <summary>ERR-BUSY (R-09-02-36).</summary>
    public const string MsgErrBusy = "Hệ thống đang đóng ngày, thử lại sau ít phút";

    /// <summary>Không tồn tại.</summary>
    public const string MsgNotFound = "Dữ liệu không tồn tại";

    /// <summary>Thiếu ngày hệ thống [AI-PROPOSED — theo NO_SYSTEM_DATE của Folio].</summary>
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";

    /// <summary>Thiếu người mua.</summary>
    public const string MsgBuyerNameRequired = "Hoá đơn chưa có người mua";

    /// <summary>Nguồn người mua / loại giấy tờ ngoài miền giá trị.</summary>
    public const string MsgBuyerEnumInvalid = "Nguồn người mua hoặc loại giấy tờ không hợp lệ";

    /// <summary>Đối tác thiếu MST / địa chỉ.</summary>
    public const string MsgPartnerIncomplete = "Đối tác phải có mã số thuế và địa chỉ để xuất hoá đơn";

    /// <summary>Có MST thiếu địa chỉ.</summary>
    public const string MsgTaxCodeNoAddress = "Người mua có mã số thuế phải có địa chỉ";

    /// <summary>MST đối tác dài.</summary>
    public const string MsgPartnerTaxCodeTooLong = "Mã số thuế của đối tác dài hơn 20 ký tự, hãy nhập người mua thủ công";

    /// <summary>Số giấy tờ khách dài.</summary>
    public const string MsgCustomerIdTooLong = "Số giấy tờ của khách dài hơn 20 ký tự, hãy nhập người mua thủ công";

    /// <summary>Số giấy tờ tối đa 20.</summary>
    public const string MsgIdCardTooLong = "Số giấy tờ tối đa 20 ký tự";

    /// <summary>Số căn cước tối đa 12.</summary>
    public const string MsgCitizenIdTooLong = "Số căn cước tối đa 12 ký tự";

    /// <summary>Khách ẩn danh hoá (lập / sửa).</summary>
    public const string MsgBuyerAnonymized = "Khách đã ẩn danh hoá, hãy nhập người mua tay";

    /// <summary>Nháp đã che (ký).</summary>
    public const string MsgBuyerCleared = "Người mua của hoá đơn nháp đã ẩn danh hoá, hãy nhập lại người mua";

    /// <summary>Người mua không còn.</summary>
    public const string MsgBuyerNotFound = "Người mua không còn, hãy nhập lại người mua";

    /// <summary>Người mua khác khách sạn.</summary>
    public const string MsgBuyerHotelMismatch = "Người mua không thuộc khách sạn của hoá đơn";

    /// <summary>Tổng ≤ 0.</summary>
    public const string MsgTotalNotPositive = "Tổng tiền hoá đơn phải lớn hơn 0";

    /// <summary>Tổng vượt trần.</summary>
    public const string MsgTotalTooLarge = "Tổng tiền hoá đơn vượt 9.999.999.999.999 đồng, hãy bỏ bớt bill";

    /// <summary>Chưa cấu hình nhà cung cấp.</summary>
    public const string MsgProviderNotConfigured = "Khách sạn chưa cấu hình nhà cung cấp hoá đơn điện tử đang hiệu lực";

    /// <summary>Đang phát hành.</summary>
    public const string MsgIssueInProgress = "Hoá đơn đang được phát hành, vui lòng chờ";

    /// <summary>Chưa rõ kết quả.</summary>
    public const string MsgProviderUnknown = "Chưa biết kết quả phát hành, hãy đối soát với nhà cung cấp trước khi thử lại";

    /// <summary>Nhà cung cấp đang xử lý.</summary>
    public const string MsgProviderProcessing = "Nhà cung cấp đang xử lý hoá đơn, hãy đối soát sau";

    /// <summary>Nhà cung cấp đã phát hành (thử lại).</summary>
    public const string MsgProviderAlreadyIssued = "Nhà cung cấp đã phát hành hoá đơn này";

    /// <summary>Huỷ đã ký nhưng nhà cung cấp đã phát hành.</summary>
    public const string MsgAlreadyIssuedUseCancelIssued = "Nhà cung cấp đã phát hành hoá đơn này, hãy dùng Huỷ hoá đơn đã phát hành";

    /// <summary>Không có tra cứu.</summary>
    public const string MsgNoQuery = "Nhà cung cấp này không có tra cứu qua phần mềm, hãy kiểm tra trên cổng nhà cung cấp";

    /// <summary>Cần tick xác nhận đối soát.</summary>
    public const string MsgReconcileRequired = "Không đối soát được với nhà cung cấp, hãy kiểm tra trên cổng nhà cung cấp rồi tick xác nhận để thử lại hoặc dùng Huỷ hoá đơn đã ký";

    /// <summary>Đủ số lần thử [AI-PROPOSED câu chữ].</summary>
    public const string MsgAttemptLimit = "Đã đủ số lần phát hành tối đa, hãy đối soát hoặc huỷ hoá đơn đã ký";

    /// <summary>Thiếu mã cơ quan thuế.</summary>
    public const string MsgTaxAuthorityMissing = "Nhà cung cấp không trả mã của cơ quan thuế";

    /// <summary>Số hoá đơn trùng.</summary>
    public const string MsgInvoiceNumberDuplicate = "Số hoá đơn đã tồn tại";

    /// <summary>Lý do 5…500 [AI-PROPOSED câu chữ].</summary>
    public const string MsgReasonRequired = "Lý do từ 5 đến 500 ký tự";

    /// <summary>Ngày văn bản sau ngày hệ thống [AI-PROPOSED].</summary>
    public const string MsgAgreementDateInvalid = "Ngày văn bản không được sau ngày hệ thống";

    /// <summary>Gốc có quan hệ đang mở.</summary>
    public const string MsgRelationOpenExists = "Hoá đơn đã có hoá đơn điều chỉnh hoặc thay thế đang lập, hãy hoàn tất hoặc xoá hoá đơn đó trước";

    /// <summary>Huỷ khi có quan hệ đang mở.</summary>
    public const string MsgRelationOpenBlocksCancel = "Hoá đơn đang có hoá đơn thay thế hoặc điều chỉnh chưa hoàn tất, hãy huỷ hoặc xoá hoá đơn đó trước";

    /// <summary>Nhà cung cấp không có thao tác.</summary>
    public const string MsgOperationNotSupported = "Nhà cung cấp này chưa hỗ trợ thao tác qua phần mềm, xử lý trên cổng nhà cung cấp rồi ghi nhận";

    /// <summary>Chưa tick ghi nhận huỷ tay [AI-PROPOSED].</summary>
    public const string MsgManualCancelNotConfirmed = "Hãy xác nhận đã huỷ hoá đơn trên cổng của nhà cung cấp";

    /// <summary>Ghi nhận tay (R-09-03-5).</summary>
    public const string ManualCancelNote = "Ghi nhận tay: đã huỷ trên cổng nhà cung cấp";

    /// <summary>Ghi nhận tay khi huỷ đã ký không tra cứu được [AI-PROPOSED câu chữ — R-09-02-26].</summary>
    public const string ManualReconcileNote = "Đã kiểm tra trên cổng nhà cung cấp: hoá đơn chưa được phát hành";

    /// <summary>Tổng sau điều chỉnh âm.</summary>
    public const string MsgTotalAfterAdjustNegative = "Tổng sau điều chỉnh không được âm";

    /// <summary>Không có bill điều chỉnh [AI-PROPOSED].</summary>
    public const string MsgNoAdjustmentBill = "Hãy chọn ít nhất một bill điều chỉnh hoặc xoá nháp";

    /// <summary>Thuế suất dòng điều chỉnh khác dòng gốc.</summary>
    public const string MsgAdjustTaxDiffers = "Thuế suất dòng điều chỉnh khác dòng gốc";

    /// <summary>Không có bill nào [AI-PROPOSED].</summary>
    public const string MsgNoBill = "Hãy chọn ít nhất một bill";

    /// <summary>Xem trước chỉ cho hoá đơn thường.</summary>
    public const string MsgPreviewRelation = "Xem trước chỉ áp cho hoá đơn thường, không áp cho hoá đơn điều chỉnh hoặc thay thế";

    /// <summary>Chưa lấy được file xem trước.</summary>
    public const string MsgPreviewUnknown = "Chưa lấy được file hoá đơn từ nhà cung cấp, hãy thử lại sau";

    /// <summary>Hoá đơn quan hệ không đúng loại [AI-PROPOSED].</summary>
    public const string MsgNotAdjustment = "Hoá đơn không phải nháp điều chỉnh";

    /// <summary>Lệnh Xoá nháp nhận 1…50 mã [AI-PROPOSED].</summary>
    public const string MsgDeleteIds = "Chọn từ 1 đến 50 hoá đơn nháp";

    /// <summary>Giới hạn mã đặt phòng.</summary>
    public const string MsgBookingReferencesLimit = "Tối đa 50 mã đặt phòng mỗi lần tìm";

    /// <summary>Khoảng ngày hoàn tất sai.</summary>
    public const string MsgCompletedRange = "Từ ngày không được sau Đến ngày";

    /// <summary>Thông điệp dòng thiếu mã hàng.</summary>
    /// <param name="lineNo">Số dòng.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string MsgMissingItemCode(int lineNo) => $"Dòng {lineNo} chưa có mã hàng";

    /// <summary>Bill trong nháp khác (R-09-01-34).</summary>
    /// <param name="bill">Tên bill.</param>
    /// <param name="draftIds">Các nháp.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string MsgInOtherDraft(string bill, IEnumerable<int> draftIds) => $"{bill} đang nằm trong hoá đơn nháp số {string.Join(", ", draftIds)}";

    /// <summary>Bill đã nằm trong hoá đơn còn hiệu lực (R-09-01-4).</summary>
    /// <param name="bill">Tên bill.</param>
    /// <param name="invoice">Số hoá đơn hoặc «chưa có số».</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgAlreadyInvoiced(string bill, string invoice) => $"{bill} đã nằm trong hoá đơn {invoice} còn hiệu lực, hãy thay thế hoặc huỷ hoá đơn đó trước";

    /// <summary>Bill đổi từ lúc lập (R-09-02-6).</summary>
    /// <param name="bill">Tên bill.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgBillChanged(string bill) => $"{bill} đã thay đổi từ lúc lập nháp, hãy mở lại nháp và kiểm tra";

    /// <summary>Bill vượt trần dòng (R-09-01-10).</summary>
    /// <param name="bill">Tên bill.</param>
    /// <param name="lines">Số dòng.</param>
    /// <param name="max">Trần.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgBillOverLines(string bill, int lines, int max) => $"{bill} có {lines} dòng, vượt trần {max} dòng của một hoá đơn";

    /// <summary>Vượt trần nháp (gợi ý gộp / tách) [AI-PROPOSED].</summary>
    /// <param name="lines">Số dòng.</param>
    /// <param name="orders">Số đơn.</param>
    /// <param name="groups">Số nháp khi tách.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgOverLimit(int lines, int orders, int groups) => $"Hoá đơn có {lines} dòng của {orders} đơn, vượt trần; hãy bật Gộp dòng hoặc tách thành {groups} hoá đơn nháp";

    /// <summary>Chọn tất cả vượt 1000.</summary>
    /// <param name="count">Số bill khớp.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgSelectOverLimit(int count) => $"Có {count} bill khớp, vượt 1000, hãy thu hẹp bộ lọc";

    /// <summary>Mức thuế chưa ánh xạ (R-09-01-16).</summary>
    /// <param name="rates">Các mức thiếu.</param>
    /// <param name="count">Số giao dịch.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgTaxUnmapped(IEnumerable<decimal> rates, int count)
        => $"Mức thuế {string.Join(", ", rates.Select(x => EInvoiceTaxRateRules.Format(x) + "%"))} của {count} giao dịch chưa được ánh xạ sang loại thuế suất của hoá đơn; vào Ánh xạ mức thuế để thêm rồi lập lại";

    /// <summary>Dòng âm (R-09-01-14).</summary>
    /// <param name="count">Số dòng âm.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string MsgNegativeLines(int count) => $"Hoá đơn có {count} dòng âm";

    /// <summary>Thiếu bộ chuyển đổi (R-09-02-14).</summary>
    /// <param name="providerCode">Mã nhà cung cấp.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgAdapterMissing(string? providerCode) => $"Chưa có bộ chuyển đổi cho nhà cung cấp {providerCode}";

    /// <summary>Bộ giả lập chỉ chạy với cấu hình nhãn Thử (DEV CHỐT 2) [AI-PROPOSED câu chữ].</summary>
    public const string MsgSimulatorRealEnvironment = "Bộ chuyển đổi giả lập chỉ dùng với cấu hình nhà cung cấp ở chế độ Thử";

    /// <summary>Lập chậm (R-09-02-35).</summary>
    /// <param name="days">Số ngày.</param>
    /// <param name="completed">Ngày hoàn tất.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string MsgLate(int days, DateOnly completed) => $"Hoá đơn lập chậm {days} ngày so với ngày hoàn tất đơn {completed:dd/MM/yyyy}";

    /// <summary>Không xem trước được theo khả năng (R-09-01-46).</summary>
    /// <param name="providerCode">Mã.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgPreviewUnsupported(string? providerCode) => $"Nhà cung cấp {providerCode} chưa hỗ trợ xem trước hoá đơn nháp qua phần mềm, hãy xem trên cổng nhà cung cấp";

    /// <summary>File xem trước quá 10 MB.</summary>
    /// <param name="providerCode">Mã.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgPreviewTooLarge(string? providerCode) => $"File hoá đơn từ nhà cung cấp {providerCode} lớn hơn 10 MB, hãy xem trên cổng nhà cung cấp";

    /// <summary>Thay thế vượt trần (R-09-03-11).</summary>
    /// <param name="max">Trần.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgReplacementOverLimit(int max) => $"Hoá đơn thay thế vượt trần {max} của một hoá đơn, hãy bỏ bớt bill";

    /// <summary>Nhà cung cấp đòi văn bản thoả thuận (R-09-03-6).</summary>
    /// <param name="providerCode">Mã.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgAgreementRequired(string? providerCode) => $"Nhà cung cấp {providerCode} đòi số và ngày văn bản thoả thuận";

    /// <summary>Từ chối vì ngày (R-09-02-23).</summary>
    /// <param name="date">Ngày lập pháp lý.</param>
    /// <returns>Câu lỗi.</returns>
    public static string MsgIssueDateRejected(DateOnly? date)
        => $"Nhà cung cấp từ chối ngày lập hoá đơn {date:dd/MM/yyyy}: ngày không được lùi so với hoá đơn đã phát hành trước đó cùng ký hiệu. Hãy phát hành các hoá đơn theo thứ tự ngày ký, hoặc dùng Huỷ hoá đơn đã ký rồi lập và ký lại";

    /// <summary>Tên bill hiển thị: «Bill [Folio], trang [n] của đơn [BookingReference]».</summary>
    /// <param name="folioName">Tên Folio (số phòng / «Sổ quỹ chung»).</param>
    /// <param name="page">Trang.</param>
    /// <param name="bookingReference">Mã đặt phòng.</param>
    /// <returns>Chuỗi.</returns>
    public static string BillName(string folioName, int page, string bookingReference) => $"Bill {folioName}, trang {page} của đơn {bookingReference}";

    /// <summary>Số hiển thị: số hoá đơn hoặc «Nháp số [Id]» (R-09-01-55).</summary>
    /// <param name="invoiceNumber">Số hoá đơn.</param>
    /// <param name="id">Mã.</param>
    /// <returns>Chuỗi.</returns>
    public static string DisplayNumber(string? invoiceNumber, int id) => string.IsNullOrEmpty(invoiceNumber) ? $"Nháp số {id}" : invoiceNumber;

    /// <summary>Rút gọn thông điệp nhà cung cấp tối đa 500 ký tự (R-09-02-17).</summary>
    /// <param name="message">Thông điệp.</param>
    /// <returns>Chuỗi đã cắt.</returns>
    public static string Shorten(string? message)
    {
        var text = (message ?? string.Empty).Trim();
        return text.Length <= ProviderMessageMax ? text : text[..ProviderMessageMax];
    }

    /// <summary>Ghép thêm ghi chú vào lý do huỷ, cắt cho vừa 500 (R-09-02-26, R-09-03-5).</summary>
    /// <param name="reason">Lý do.</param>
    /// <param name="note">Ghi chú thêm.</param>
    /// <returns>Lý do sau ghép.</returns>
    public static string AppendNote(string reason, string note)
    {
        // Cắt PHẦN LÝ DO, giữ nguyên câu ghi thêm (review vòng 1 mục 14) — câu ghi nhận tay là bằng chứng, không được mất.
        const string Separator = " — ";
        var room = Math.Max(0, ReasonMax - note.Length - Separator.Length);
        var head = reason.Trim();
        if (head.Length > room)
            head = head[..room];
        return $"{head}{Separator}{note}";
    }

    /// <summary>Dòng nhật ký khi tick «Tôi đã kiểm tra trên cổng của nhà cung cấp…» được DÙNG (R-09-02-21, 41).</summary>
    public const string ManualReconcileLog = "Xác nhận đối soát tay: đã kiểm tra trên cổng nhà cung cấp rằng hoá đơn chưa được phát hành";

    /// <summary>Dòng nhật ký khi lượt phát hành mới gặp mốc <c>IssueStartedAt</c> cũ chưa xoá (R-09-02-45): lượt trước bị ngắt giữa chừng ⇒ đặt cờ chưa rõ kết quả.</summary>
    public const string InterruptedIssueLog = "Lượt phát hành trước bị ngắt giữa chừng, chưa ghi được kết quả";

    /// <summary>Trần khoảng ngày hoàn tất của tìm bill [AI-PROPOSED — tệp chức năng / OQ-M09-011 không nêu; theo 31 ngày của Làm mới khai báo].</summary>
    public const int MaxBillRangeDays = 31;

    /// <summary>Tìm bill thiếu khoảng ngày.</summary>
    public const string MsgBillRangeRequired = "Hãy chọn Từ ngày và Đến ngày hoàn tất (hoặc nhập mã đặt phòng)";

    /// <summary>Tìm bill khoảng ngày quá trần.</summary>
    public const string MsgBillRangeTooLarge = "Khoảng ngày hoàn tất tối đa 31 ngày";
}
