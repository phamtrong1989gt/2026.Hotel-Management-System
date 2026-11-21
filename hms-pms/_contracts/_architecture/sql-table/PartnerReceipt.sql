-- PartnerReceipt — Phiếu thu công nợ đối tác (Kind 0) và phiếu đảo (Kind 1) (MOD-08, F11; XF-30, CMD-06). CHỈ GHI THÊM (INV-01, BR-M08-128): không sửa, không xoá; sai thì ghi phiếu đảo. Không gắn đơn, không dùng tiền mặt nên KHÔNG có ShiftId.
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của PartnerReceipt") và 04_F11_*.md (bảng Trường dữ liệu); BR-M08-127..134, BR-M08-188, BR-M08-192. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Enum: Kind = EPartnerReceiptKind (0 Receipt phiếu thu, 1 Reversal phiếu đảo; enums.md). Không có cột trạng thái: phiếu đã bị đảo nhận biết bằng phiếu Kind 1 trỏ về nó (PT.DaGhi, PT.DaDao).
-- Duy nhất: ReversesReceiptId (một phiếu thu bị đảo tối đa một lần) — chỉ mục LỌC theo ReversesReceiptId khác trống vì SRS đòi rõ (phiếu thu gốc để trống không bị ràng buộc). Khoá chống lặp (HotelId, RequestId) ở bảng nền tảng lệnh (DC-08), không phải cột của bảng này.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_PartnerReceipt_Amount, CK_PartnerReceipt_Reverses, CK_PartnerReceipt_PaymentRef, CK_PartnerReceipt_ReverseNote, CK_PartnerReceipt_DateSystem; ba chỉ mục thường IX_PartnerReceipt_*.
CREATE TABLE dbo.PartnerReceipt (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), bất biến; PHẢI cùng khách sạn với đối tác (INV-37, BR-M08-127)
    PartnerId                     int             NOT NULL, -- đối tác (MOD-03) khác đối tác mặc định Khách lẻ
    ServiceId                     int             NOT NULL, -- dịch vụ Payment (PaymentKind 0) không tiền mặt, cùng khách sạn (BR-M08-131)
    Kind                          tinyint         NOT NULL CONSTRAINT DF_PartnerReceipt_Kind DEFAULT (0), -- EPartnerReceiptKind: 0 Receipt (phiếu thu), 1 Reversal (phiếu đảo)
    Amount                        decimal(15,2)   NOT NULL, -- số nguyên đồng lớn hơn 0, LUÔN DƯƠNG, tối đa 9,999,999,999,999
    PaymentRef                    nvarchar(50)    NULL,     -- mã tham chiếu chuyển khoản; bắt buộc khi dịch vụ RequirePaymentRef; 1..50 ký tự sau khi cắt khoảng trắng; phiếu đảo không có mã
    ReversesReceiptId             int             NULL,     -- chỉ phiếu đảo (Kind 1): trỏ phiếu thu bị đảo; phiếu thu để trống
    Note                          nvarchar(500)   NULL,     -- ghi chú; lý do đảo bắt buộc ở phiếu đảo (BR-M08-134)
    DateSystem                    datetime2       NOT NULL, -- ngày hệ thống lúc commit (BR-M08-007); lưu giờ 00:00:00, so sánh theo phần ngày
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_PartnerReceipt PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PartnerReceipt_Kind CHECK (Kind IN (0, 1)),
    CONSTRAINT CK_PartnerReceipt_Amount CHECK (Amount > 0 AND Amount <= 9999999999999 AND Amount = FLOOR(Amount)),
    CONSTRAINT CK_PartnerReceipt_Reverses CHECK ((Kind = 0 AND ReversesReceiptId IS NULL) OR (Kind = 1 AND ReversesReceiptId IS NOT NULL)),
    CONSTRAINT CK_PartnerReceipt_PaymentRef CHECK (PaymentRef IS NULL OR (Kind = 0 AND LEN(PaymentRef) > 0 AND PaymentRef = LTRIM(RTRIM(PaymentRef)))),
    CONSTRAINT CK_PartnerReceipt_ReverseNote CHECK (Kind = 0 OR (Note IS NOT NULL AND LEN(LTRIM(RTRIM(Note))) > 0)),
    CONSTRAINT CK_PartnerReceipt_DateSystem CHECK (DateSystem = CAST(CAST(DateSystem AS date) AS datetime2))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerReceipt_ReversesReceiptId ON dbo.PartnerReceipt (ReversesReceiptId) WHERE ReversesReceiptId IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_PartnerReceipt_PartnerId ON dbo.PartnerReceipt (PartnerId); -- công nợ còn lại và dư chưa phân bổ của đối tác (VW-20, BR-M08-129); đếm tham chiếu khi xoá đối tác (MOD-03, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_PartnerReceipt_ServiceId ON dbo.PartnerReceipt (ServiceId); -- đếm tham chiếu khi xoá hoặc đổi thuộc tính khoá của dịch vụ (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_PartnerReceipt_HotelId_DateSystem ON dbo.PartnerReceipt (HotelId, DateSystem); -- VW-20 lọc phiếu thu và phiếu đảo theo DateSystem (BR-M08-135) ◐
