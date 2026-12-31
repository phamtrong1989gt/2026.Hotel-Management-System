using System.Globalization;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hằng số, mã lỗi, thông điệp và hàm thuần của module Folio (MOD-08 · F-08-01, 02, 03, 04, 10; #31 đợt 1). Thông điệp theo SRS ở cột «Ngoại lệ &amp; mã lỗi» của từng chức năng; câu SRS không có đánh dấu [AI-PROPOSED].
/// Mã lỗi kỹ thuật là tên gợi ý của đặc tả (chốt ở GĐ 6) — nằm ở <c>Data.ResultCode</c> của lệnh bị từ chối.
/// </summary>
public static partial class FolioRules
{
    /// <summary>Trang dành riêng cho giao dịch đã huỷ (DC-15).</summary>
    public const int CancelledPage = 100;

    /// <summary>Chữ máy chủ tự ghép khi phòng-đơn chưa gán phòng (nhãn phiếu in, ô tìm Folio). Trường <c>RoomCode</c> của DTO để TRỐNG trong trường hợp này — giao diện tự đặt chữ.</summary>
    public const string UnassignedRoomText = "Chưa gán phòng";

    /// <summary>Số dòng mỗi trang của bảng giao dịch / bill (R-08-01-9, R-08-01-10).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Tối đa số dòng mỗi trang.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Số Folio mỗi trang của danh sách thẻ Folio (R-08-01-5).</summary>
    public const int FolioPageSize = 10;

    /// <summary>Tối đa giao dịch cho một lệnh huỷ (R-08-04-4).</summary>
    public const int MaxCancelCount = 200;

    /// <summary><c>EReferentType</c> Split — cặp CHẾT của lệnh chia (phiếu gốc và dòng đảo, cùng trang 100): tổng bằng 0, báo cáo thu / chi KHÔNG tính.</summary>
    public const byte ReferentSplit = 4;

    /// <summary><c>EPostMode</c> Split — dòng do lệnh chia sinh ra (dòng đảo và các phần): niêm phong ngày KHÔNG đếm thêm.</summary>
    public const byte PostModeSplit = 2;

    /// <summary>Số phần tối đa của một lần chia.</summary>
    public const int MaxSplitParts = 50;

    public const string NoteSplit = "Chia cho các phòng";
    public const string MsgSplitNoSource = "Vui lòng chọn phiếu cần chia";
    public const string MsgSplitNoParts = "Nhập số tiền cho ít nhất một phòng";
    public const string MsgSplitTooMany = "Một lần chia tối đa 50 phần";
    public const string MsgSplitAmount = "Số tiền chia phải là số dương, tròn đồng";
    public const string MsgSplitDuplicate = "Mỗi bill chỉ nhận một phần";
    public const string MsgSplitKind = "Chỉ chia được phiếu Thanh toán hoặc Đặt cọc";
    public const string MsgSplitNotEffective = "Phiếu đã huỷ, đã chia hoặc không hiệu lực, không chia được";
    public const string MsgSplitAdjusted = "Phiếu đã có dòng điều chỉnh, không chia được";
    public const string MsgSplitSign = "Bill đã có hoàn tiền hoặc đền bù dựa trên phiếu này, không chia được";

    public static string MsgSplitOver(decimal amount) => $"Tổng các phần vượt số tiền của phiếu ({FormatMoney(amount)})";

    /// <summary>Độ dài tối đa lý do / ghi chú (R-08-02-10, R-08-04-17).</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Độ dài tối đa mã tham chiếu thanh toán (R-08-03-17).</summary>
    public const int PaymentRefMaxLength = 50;

    /// <summary>Giá / số tiền tối đa (R-08-02-13, R-08-03-6).</summary>
    public const decimal MaxPrice = 9_999_999_999_999m;

    /// <summary>Giới hạn <c>decimal(15,2)</c> của thành tiền (R-08-02-13).</summary>
    public const decimal MaxTotal = 9_999_999_999_999.99m;

    /// <summary>Độ dài tối đa của <c>RequestId</c>-dùng-chung không có; chờ khoá cộng thêm (giây) ngoài CF-31 (R-08-02-20).</summary>
    public const int LockGraceSeconds = 5;

    /// <summary>Mã gán dịch vụ (EBindingCode) không ghi được ở màn ghi dịch vụ thường (R-08-02-5).</summary>
    public static readonly string[] RoomBindings = ["ROOM_DAY", "ROOM_HOUR", "EAL_IN", "EAL_OUT"];

    public const string BindingCancelFee = "CANCEL_FEE";

    public const string BindingCompensation = "COMPENSATION";

    /// <summary>Mã kho chính (R-08-02-25).</summary>
    public const string MainWarehouseCode = "KHO_CHINH";

    // ── Mã kết quả ──
    public const string CodeErrBusy = "ERR-BUSY";
    public const string CodeErrDay = "ERR-DAY";
    public const string CodeErrInput = "ERR-INPUT";
    public const string CodeNoSystemDate = "NO_SYSTEM_DATE";
    public const string CodeNoOpenShift = "CA_CHUA_MO";
    public const string CodeShiftPending = "CA_CHO_DUYET";
    public const string CodeHotelMismatch = "HOTEL_MISMATCH";
    public const string CodeFolioClosed = "FOLIO_CLOSED";
    public const string CodeRoomState = "ROOM_STATE";
    public const string CodeServiceRoute = "SERVICE_ROUTE";
    public const string CodeBindingMissing = "BINDING_MISSING";
    public const string CodeRefundCap = "REFUND_CAP";
    public const string CodeReceivableCap = "RECEIVABLE_CAP";
    public const string CodeCompensationCap = "COMPENSATION_CAP";
    public const string CodeDuplicateRef = "WARN_DUP_PAYMENTREF";
    public const string ReasonSettingChanged = "FOLIO_SETTING_CHANGED";
    public const string ReasonPageInfoChanged = "FOLIO_PAGEINFO_CHANGED";
    public const string ReasonStateChanged = "FOLIO_STATE_CHANGED";

    // ── Thông điệp ──
    public const string MsgNotFound = "Dữ liệu không tồn tại";
    public const string MsgErrBusy = "Hệ thống đang bận, thử lại sau ít phút";
    public const string MsgErrInput = "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại";
    public const string MsgStateFallback = "Trạng thái đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.";
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống, chưa ghi được giao dịch";
    public const string MsgNoOpenShift = "Bạn chưa mở ca";
    public const string MsgShiftPending = "Ca của bạn đang chờ duyệt đóng, chưa ghi được giao dịch tiền mặt";
    public const string MsgReasonRequired = "Hãy nhập lý do";
    public const string MsgReasonTooLong = "Lý do tối đa 500 ký tự";
    public const string MsgPageInvalid = "Số trang không hợp lệ (từ 1 đến số trang tối đa, 100 dành cho giao dịch đã huỷ)";
    public const string MsgPageInfoChanged = "Thông tin khách của bill đã được người khác sửa, hãy mở lại hộp thoại";
    public const string MsgPageInfoFolioClosed = "Folio đã đóng sổ, không lưu được thông tin khách của bill";
    public const string MsgNoPageInfo = "Đơn không có thông tin khách của bill";
    public const string MsgSettingChanged = "Cấu hình số trang Folio đã được người khác sửa, hãy mở lại hộp thoại";
    public const string MsgMaxPageInvalid = "Số trang tối đa phải là số nguyên từ 1 đến 99";
    public const string MsgMaxQuantityInvalid = "Số lượng tối đa phải từ 1 đến 9.999,999";
    public const string MsgQuantityZero = "Thêm thất bại, số lượng phải khác 0";
    public const string MsgQuantityNegative = "Số lượng phải lớn hơn 0";
    public const string MsgPriceNegative = "Giá không được âm";
    public const string MsgPriceLimit = "Giá vượt giới hạn 9.999.999.999.999";
    public const string MsgTotalLimit = "Thành tiền vượt giới hạn";
    public const string MsgRoomRequired = "Dịch vụ này bắt buộc chọn phòng";
    public const string MsgNoProductLinked = "Dịch vụ chưa gắn sản phẩm nào, chưa ghi giao dịch được";
    public const string MsgPaymentRefRevenue = "Dịch vụ doanh thu không có mã tham chiếu thanh toán";
    public const string MsgPaymentRefRequired = "Hãy nhập mã tham chiếu thanh toán";
    public const string MsgPaymentRefTooLong = "Mã tham chiếu tối đa 50 ký tự";
    public const string MsgAmountZero = "Số tiền không thể bằng 0";
    public const string MsgCancelNoSelection = "Bạn chưa chọn giao dịch nào";
    public const string MsgNoChange = "Chưa có thay đổi nào";
    public const string MsgCompensationAmount = "Số tiền đền bù phải lớn hơn 0";
    public const string MsgCompensationWhole = "Số tiền đền bù phải là số nguyên đồng";
    public const string MsgCompensationReason = "Phải nhập lý do đền bù";
    public const string MsgCompensationReasonLong = "Lý do đền bù tối đa 500 ký tự";
    public const string MsgDiscountReason = "Phải nhập lý do giảm giá";
    public const string MsgDiscountNotService = "Dịch vụ này không phải dịch vụ giảm giá";
    public const string MsgDiscountPercentRange = "Phần trăm giảm phải lớn hơn 0 và không quá 100";
    public const string MsgDiscountPercentScale = "Phần trăm giảm tối đa 3 chữ số thập phân";
    public const string MsgDiscountNoBase = "Bill chưa có khoản nào để giảm";
    public const string MsgDiscountNotNet = "Giảm theo phần trăm chỉ dùng cho dịch vụ giảm giá đã gồm thuế phí (IsNET bật)";
    public const string MsgPartnerDefault = "Đơn chỉ có đối tác mặc định Khách lẻ, không ghi công nợ đối tác được";
    public const string MsgPartnerHotel = "Đối tác của đơn không thuộc khách sạn của Folio";
    public const string MsgAllocatedHasRealCash = "Chỉ chọn Không cho khoản tiền mặt của ca đã đóng";
    public const string MsgHasAdjustment = "Hủy thất bại, giao dịch còn giao dịch điều chỉnh một phần còn hiệu lực; hãy huỷ giao dịch điều chỉnh trước";
    public const string MsgCancelledAlready = "Hủy thất bại, giao dịch đã huỷ hoặc là giao dịch đảo dấu";
    public const string MsgCancelFolioClosed = "Hủy thất bại, Folio đã đóng sổ";
    public const string MsgCancelOneBill = "Chỉ huỷ các giao dịch cùng một Folio và một trang";
    public const string MsgDesignEarlyBuild = "Chức năng này chỉ ghi ở đợt sau";

    /// <summary>Số tiền / giá trị có phần thập phân không (số nguyên đồng).</summary>
    /// <param name="value">Số cần kiểm.</param>
    /// <returns>true khi là số nguyên đồng.</returns>
    public static bool IsWhole(decimal value) => value == decimal.Truncate(value);

    /// <summary>Số chữ số thập phân thực tế của <paramref name="value"/> (bỏ số 0 cuối).</summary>
    /// <param name="value">Số cần đếm.</param>
    /// <returns>Số chữ số lẻ.</returns>
    public static int Scale(decimal value) => (decimal.GetBits(value / 1.000000000000000000000000000000m)[3] >> 16) & 0xFF;

    /// <summary>Cắt khoảng trắng đầu / cuối; rỗng ⇒ null.</summary>
    /// <param name="value">Chuỗi thô.</param>
    /// <returns>Chuỗi đã cắt hoặc null.</returns>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Ngăn nghìn «.», lẻ «,» kiểu Việt Nam cho số trong câu và nhật ký — khai tay để không phụ thuộc culture / ICU của máy.</summary>
    public static readonly NumberFormatInfo VietnameseNumbers = NumberFormatInfo.ReadOnly(new NumberFormatInfo { NumberGroupSeparator = ".", NumberDecimalSeparator = "," });

    /// <summary>Định dạng tiền VND nguyên đồng kiểu Việt Nam (R-08-01-17).</summary>
    /// <param name="value">Số tiền.</param>
    /// <returns>Chuỗi «1.234.000».</returns>
    public static string FormatMoney(decimal value) => value.ToString("#,##0", VietnameseNumbers);

    /// <summary>Số dư nói bằng chữ, số luôn dương (dev 2026-12-31): dương ⇒ «còn nợ 500.000» · âm ⇒ «thừa 500.000» · 0 ⇒ «đã cân». Cùng cách gọi với giao diện.</summary>
    /// <param name="balance">Số dư: dương = khách còn nợ, âm = khách thừa.</param>
    /// <returns>Cụm chữ để ghép vào câu.</returns>
    public static string BalanceWords(decimal balance)
        => balance > 0 ? $"còn nợ {FormatMoney(balance)}" : balance < 0 ? $"thừa {FormatMoney(-balance)}" : "đã cân";

    /// <summary>
    /// Folio chọn sẵn khi MỞ màn mà nơi gọi không chỉ định (R-08-01-5, dev 2026-12-31): Folio còn nợ đầu tiên, không có thì Folio khách thừa đầu tiên, mọi Folio đã cân thì Folio đầu danh sách.
    /// Trước đây luôn là Folio đầu (sổ quỹ chung): thu ngân bấm Thanh toán ngay là ghi tiền vào sổ chung trong khi nợ nằm ở Folio phòng.
    /// </summary>
    /// <param name="cards">Các Folio đã lọc, theo thứ tự hiển thị.</param>
    /// <returns>Khoá Folio; danh sách trống ⇒ null.</returns>
    public static int? FolioToOpen(IReadOnlyList<FolioCardDTO> cards)
        => (cards.FirstOrDefault(x => x.Balance > 0) ?? cards.FirstOrDefault(x => x.Balance < 0) ?? cards.FirstOrDefault())?.FolioKey;

    /// <summary>Ngày dd/MM/yyyy (R-08-01-17).</summary>
    /// <param name="value">Ngày.</param>
    /// <returns>Chuỗi ngày.</returns>
    public static string FormatDate(DateTime value) => value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Phòng-đơn ở nhóm «Giữ chỗ hoặc Đang ở» (Booked, Checkin) — nhận giao dịch mới (R-08-02-8).</summary>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <returns>true khi nhóm đầu.</returns>
    public static bool IsOpenGroup(EReservationRoomStatus status) => status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin;

    /// <summary>Nhãn trạng thái dùng trong câu «trạng thái phòng CHECKOUT không thể thêm» (R-08-02-8).</summary>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <returns>CHECKOUT / CANCEL / NO SHOW.</returns>
    // Nhãn theo SRS R-08-02-8 (CHECKOUT / CANCEL / NO SHOW) là CHỦ Ý: nhãn Display của enum («Khách đã Check-out», «Hủy phòng», «Khách không đến») KHÔNG khớp câu thông điệp của SRS nên không dùng ToDisplayName().
    public static string RoomStateLabel(EReservationRoomStatus status) => status.ToDisplayName();

    /// <summary>Tên Folio hiện ở thông điệp: MAIN hoặc mã phòng-đơn (R-08-01-4).</summary>
    /// <param name="folioReservationRoomId">Phòng-đơn của Folio; null = sổ quỹ chung.</param>
    /// <returns>Tên Folio.</returns>
    public static string FolioName(int? folioReservationRoomId, PmsRoomLabels? names = null) => (names ?? PmsRoomLabels.Empty).FolioColumn(folioReservationRoomId);

    /// <summary>Tên bill trong câu gợi ý: «sổ quỹ chung» (MAIN) hoặc «Folio {tên}, trang {n}» (R-08-03-13, R-08-09-34; dev 2026-12-12).</summary>
    /// <param name="folioReservationRoomId">Phòng-đơn của Folio; null = sổ quỹ chung.</param>
    /// <param name="page">Trang của bill.</param>
    /// <returns>Tên bill.</returns>
    public static string BillName(int? folioReservationRoomId, int page, PmsRoomLabels? names = null)
        => folioReservationRoomId is null ? PmsText.MainFundInline : $"{(names ?? PmsRoomLabels.Empty).Folio(folioReservationRoomId)}, trang {page}";

    /// <summary>Gợi ý NỐI THÊM sau câu «Hoàn tiền vượt số khách đang thừa [X]» khi bill đích không thừa nhưng bill khác của đơn còn TRẦN HOÀN lớn hơn 0 (R-08-03-13, dev 2026-12-12; A-232 «Bổ sung (i)»: số trong ngoặc là trần hoàn của bill đó; chỉ chữ, mã lỗi và điều kiện chặn không đổi).</summary>
    /// <param name="folioReservationRoomId">Phòng-đơn của Folio còn trần hoàn; null = sổ quỹ chung.</param>
    /// <param name="page">Trang của bill đó.</param>
    /// <param name="surplus">Trần hoàn của bill đó (<see cref="FolioMoney.RefundableMax"/>, dương).</param>
    /// <returns>Câu gợi ý (không có dấu chấm cuối).</returns>
    public static string MsgRefundElsewhere(int? folioReservationRoomId, int page, decimal surplus, PmsRoomLabels? names = null)
        => $"Tiền thừa đang ở {BillName(folioReservationRoomId, page, names)} ({FormatMoney(surplus)}), hãy hoàn ở đó";

    /// <summary>Gợi ý NỐI THÊM sau câu «Trang [n] của Folio [tên] còn [số dư]» của Folio phòng-đơn khi bill còn dương và sổ quỹ chung đang âm (R-08-09-34, dev 2026-12-12; chỉ chữ, mức Chặn và mã không đổi).</summary>
    public const string HintCollectedInMain = "Tiền đã thu đang ở sổ quỹ chung: thu ở Folio của phòng, hoặc dùng «Chia cho các phòng»";

    /// <summary>Thông điệp «Folio đã đóng sổ» của lệnh ghi (R-08-02-8).</summary>
    /// <param name="folioReservationRoomId">Phòng-đơn của Folio; null = sổ quỹ chung.</param>
    /// <returns>Câu thông điệp.</returns>
    public static string MsgFolioClosed(int? folioReservationRoomId, PmsRoomLabels? names = null)
        => $"Ghi thất bại, {(names ?? PmsRoomLabels.Empty).Folio(folioReservationRoomId)} đã đóng sổ; hãy ghi vào Folio của phòng đang ở hoặc vào sổ quỹ chung, hoặc dùng Điều chỉnh sau Check-out";

    /// <summary>Thông điệp «ERR-DAY» (R-08-02-19).</summary>
    /// <param name="expected">Ngày người dùng thấy lúc mở hộp.</param>
    /// <param name="actual">Ngày hệ thống lúc commit.</param>
    /// <returns>Câu thông điệp.</returns>
    public static string MsgErrDay(DateTime expected, DateTime actual)
        => $"Ngày hệ thống đã đổi từ {FormatDate(expected)} sang {FormatDate(actual)}, vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại.";

    /// <summary>Thông điệp thiếu dịch vụ cấu hình theo loại nút thanh toán (R-08-03-4).</summary>
    /// <param name="kind">Loại: 0 thanh toán, 1 đặt cọc, 2 hoàn tiền, 3 công nợ đối tác.</param>
    /// <returns>Câu thông điệp.</returns>
    public static string MsgNoPaymentService(byte kind) => "Khách sạn chưa cấu hình dịch vụ " + kind switch
    {
        1 => "đặt cọc",
        2 => "hoàn tiền",
        3 => "công nợ đối tác",
        _ => "thanh toán",
    };

    /// <summary>Thông điệp chặn dịch vụ mang mã gán đặc biệt khi gửi thẳng (R-08-02-5).</summary>
    /// <param name="bindingCode">Mã gán của dịch vụ.</param>
    /// <param name="isDiscount">Dịch vụ giảm giá toàn đơn.</param>
    /// <returns>Câu thông điệp, hoặc null khi dịch vụ ghi được ở màn thường.</returns>
    public static string? RouteMessage(string? bindingCode, bool isDiscount)
    {
        if (isDiscount)
            return "Dịch vụ giảm giá chỉ ghi bằng hộp thoại Giảm giá toàn đơn";
        return bindingCode switch
        {
            "ROOM_DAY" or "ROOM_HOUR" or "EAL_IN" or "EAL_OUT" => "Dịch vụ này chỉ ghi ở màn tính tiền phòng",
            BindingCancelFee => "Dịch vụ này chỉ ghi ở hộp thoại Huỷ hoặc No-show",
            BindingCompensation => "Dịch vụ này chỉ ghi ở hộp thoại ghi đền bù",
            _ => null,
        };
    }

    /// <summary>Nơi ghi được của một dịch vụ không ghi được ở màn thường — cùng điều kiện với <see cref="RouteMessage"/> (chỉ để hiển thị).</summary>
    /// <param name="bindingCode">Mã gán của dịch vụ.</param>
    /// <param name="isDiscount">Dịch vụ giảm giá toàn đơn.</param>
    /// <returns><c>discount</c> · <c>roomCharge</c> · <c>cancelFee</c> · <c>compensation</c>, hoặc null khi ghi được ở màn thường.</returns>
    public static string? RouteOf(string? bindingCode, bool isDiscount)
    {
        if (isDiscount)
            return "discount";
        return bindingCode switch
        {
            BindingRoomDay or BindingRoomHour or BindingEarlyIn or BindingLateOut => "roomCharge",
            BindingCancelFee => "cancelFee",
            BindingCompensation => "compensation",
            _ => null,
        };
    }

    /// <summary>Số lượng / phần trăm trong câu và nhật ký, ngăn nghìn bằng dấu chấm, lẻ bằng dấu phẩy: «9.999,999», «12,5».</summary>
    /// <param name="value">Số.</param>
    /// <returns>Chuỗi.</returns>
    public static string Num(decimal value) => value.ToString("#,##0.###", VietnameseNumbers);
}
