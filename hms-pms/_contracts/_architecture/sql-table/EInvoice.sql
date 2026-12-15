-- EInvoice — Hoá đơn điện tử (đầu hoá đơn: người mua, người bán, mẫu số, ký hiệu, nhà cung cấp, tổng, bằng chữ, vòng đời nháp → ký → phát hành → huỷ / điều chỉnh / thay thế) (MOD-09, F01 lập nháp; F02 ký và phát hành; F03 điều chỉnh, thay thế, huỷ).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01, F02, F03_*.md (bảng Trường dữ liệu); BR-M09-003, BR-M09-004, BR-M09-043, BR-M09-048, BR-M09-053, BR-M09-067, BR-M09-143, BR-M09-146; hợp đồng 03 SM-02, INV-13, INV-23, mục 2.3. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Trạng thái Status = EInvoiceStatus (tinyint, SM-02, luồng 5 mã HD.*): 0 Draft, 1 Signed, 2 Issued, 3 Cancelled, 4 Adjusted, 5 Replaced. HD.Bo KHÔNG có giá trị lưu: nháp bị xoá CỨNG (BR-M09-033). Từ Signed trở đi nội dung bất biến, chỉ ghi các cột vòng đời (BR-M09-004). Enum khác: EInvoiceType, EInvoiceRelationType, EPaymentMethodType, EInvoiceBuyerSourceType, EInvoiceBuyerIdType, EInvoiceEnvironment (enums.md).
-- Duy nhất (chỉ mục LỌC vì SRS đòi rõ điều kiện): (HotelId, TemplateNo, SeriesSymbol, InvoiceNumber) khi InvoiceNumber có giá trị; (HotelId, IssueRequestId) khi có giá trị; RelatedInvoiceId của hoá đơn quan hệ đang mở (Draft hoặc Signed). Tiền VND, decimal(15,2) đồng nguyên (DC-11, BR-M09-007). Không khoá ngoại: RelatedInvoiceId trỏ EInvoice, ProviderConfigId trỏ EInvoiceProviderConfig, BuyerSourceId là mã Partner hoặc Customer cùng HotelId (snapshot, BR-M09-110).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoice_BuyerName, _BuyerSource, _BuyerPartner, _BuyerTaxCodeAddress, _BuyerIdType, _BuyerBudgetUnitCode, _WholeVnd, _TotalAmount, _TotalAmountRange, _TotalAmountPositive, _Relation, _RelationReason, _LegalInvoiceDate, _Draft, _Signed, _Issued, _Cancelled, _CancelReason, _IssueRequestId, _IssueAttemptCount; tám chỉ mục thường IX_EInvoice_*; điều kiện lọc Status <= 1 (Draft, Signed) của UX_EInvoice_RelatedInvoiceId_Open.
CREATE TABLE dbo.EInvoice (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M09-001, INV-16)
    InvoiceType                   tinyint         NOT NULL CONSTRAINT DF_EInvoice_InvoiceType DEFAULT (0), -- EInvoiceType: 0 GTGT (khấu trừ), 1 BanHang (bán hàng trực tiếp) (BR-M09-029)
    HasTaxAuthorityCode           bit             NOT NULL CONSTRAINT DF_EInvoice_HasTaxAuthorityCode DEFAULT (1), -- true = hoá đơn có mã của cơ quan thuế (BR-M09-029)
    InvoiceDate                   datetime2       NOT NULL, -- ngày hệ thống (ngày kinh doanh, VW-01) lúc tạo nháp; không đổi; nghiệp vụ so sánh theo phần ngày (BR-M09-008)
    LegalInvoiceDate              date            NULL,     -- ngày lập pháp lý = phần ngày của SignedAt; trống ở Draft; bất biến (BR-M09-008, BR-M09-043)
    Status                        tinyint         NOT NULL CONSTRAINT DF_EInvoice_Status DEFAULT (0), -- EInvoiceStatus (SM-02): 0 Draft (HD.Draft), 1 Signed (HD.Signed), 2 Issued (HD.Issued), 3 Cancelled (HD.Cancelled), 4 Adjusted (HD.Adjusted), 5 Replaced (HD.Replaced); chỉ MOD-09 đổi, không quay lui (BR-M09-003); Draft không khoá bill, Signed + Issued + Adjusted giữ khoá bill
    TemplateNo                    nvarchar(20)    NULL,     -- mẫu số hoá đơn; bắt buộc từ khi Signed, trống ở Draft; snapshot cấu hình lúc ký (BR-M09-043)
    SeriesSymbol                  nvarchar(20)    NULL,     -- ký hiệu hoá đơn; bắt buộc từ khi Signed, trống ở Draft; snapshot (BR-M09-043)
    ProviderCode                  nvarchar(50)    NULL,     -- mã nhà cung cấp (MINVOICE, FAST, VIETTEL); bắt buộc từ khi Signed; snapshot; danh sách bộ chuyển đổi đã cài do máy chủ kiểm (BR-M09-074)
    ProviderConfigId              int             NULL,     -- cấu hình đã dùng lúc ký (EInvoiceProviderConfig); mọi thao tác sau với nhà cung cấp dùng đúng cấu hình này (BR-M09-043, BR-M09-045); MOD-09 đếm cột này khi sửa cấu hình (BR-M09-072)
    ProviderEnvironment           tinyint         NULL,     -- EInvoiceEnvironment: 0 Thu (Thử), 1 That (Thật); chụp từ EnvironmentLabel của cấu hình ở lần phát hành đầu cùng lúc lưu IssueRequestId; trống khi chưa phát hành lần nào; bất biến sau khi chụp (BR-M09-117); nội bộ, không công bố VW-12
    SellerName                    nvarchar(200)   NULL,     -- người bán: CompanyName của khách sạn, trống thì Name; snapshot lúc ký; bắt buộc từ khi Signed (BR-M09-043, BR-M09-109)
    SellerTaxCode                 nvarchar(50)    NULL,     -- mã số thuế người bán; snapshot lúc ký; bắt buộc từ khi Signed (BR-M09-043)
    SellerAddress                 nvarchar(1000)  NULL,     -- địa chỉ người bán; snapshot lúc ký; không sửa (BR-M09-043)
    BuyerName                     nvarchar(200)   NOT NULL, -- tên người mua; thiếu thì không lưu "Hoá đơn chưa có người mua" (BR-M09-028); EV-24 che thành "ĐÃ ẨN DANH" ở nháp (BR-M09-038)
    BuyerTaxCode                  nvarchar(20)    NULL,     -- mã số thuế người mua; bắt buộc khi BuyerSourceType = 1; có giá trị thì BuyerAddress bắt buộc (BR-M09-143, BR-M09-146)
    BuyerAddress                  nvarchar(500)   NULL,     -- địa chỉ người mua
    BuyerIdCard                   nvarchar(20)    NULL,     -- số giấy tờ người mua; lưu nguyên văn, KHÔNG mã hoá, hiện đầy đủ (D90, BR-M09-010, BR-M09-150)
    BuyerIdType                   tinyint         NULL,     -- EInvoiceBuyerIdType: 1 CitizenId (căn cước hoặc CCCD, BuyerIdCard tối đa 12 ký tự), 2 Passport (hộ chiếu); chỉ có giá trị khi BuyerIdCard có giá trị (BR-M09-129; ràng buộc "có số giấy tờ" để máy chủ kiểm, xem qs-MOD-09 về EV-24)
    BuyerBudgetUnitCode           nvarchar(7)     NULL,     -- mã đơn vị có quan hệ với ngân sách của người mua: tối đa 7 ký tự chữ và số (BR-M09-129)
    BuyerEmail                    nvarchar(100)   NULL,     -- định dạng email do máy chủ kiểm (BR-M09-028)
    BuyerSourceType               tinyint         NOT NULL CONSTRAINT DF_EInvoice_BuyerSourceType DEFAULT (0), -- EInvoiceBuyerSourceType: 0 Manual (nhập tay), 1 Partner (đối tác), 2 Customer (khách) (BR-M09-025, BR-M09-026, BR-M09-027)
    BuyerSourceId                 int             NULL,     -- mã Partner (BuyerSourceType 1) hoặc Customer (2) cùng HotelId, để truy vết và kiểm GATE-11; không khoá ngoại (snapshot); trống khi nhập tay (BR-M09-037, BR-M09-110)
    BuyerPersonalDataCleared      bit             NOT NULL CONSTRAINT DF_EInvoice_BuyerPersonalDataCleared DEFAULT (0), -- true khi EV-24 đã che nháp; nháp này không ký được cho tới khi nhập lại người mua (BR-M09-038)
    BuyerKind                     tinyint         NULL,     -- EInvoiceBuyerKind: 0 Individual (cá nhân), 1 Organization (đơn vị), 2 Consumer (người tiêu dùng không lấy hoá đơn); NULL = hoá đơn lập trước khi có kiểu người mua (NĐ 254/2026, quyết định EInvoice #38)
    BuyerNationalityId            int             NULL,     -- quốc tịch của khách nước ngoài (danh mục lõi, không khoá ngoại); chỉ có khi BuyerKind = 0 và BuyerIdType = 2 (#38)
    BuyerNationality              nvarchar(200)   NULL,     -- tên quốc tịch chụp lúc lưu nháp, gửi nhà cung cấp (#38)
    NeedsRecheck                  bit             NOT NULL CONSTRAINT DF_EInvoice_NeedsRecheck DEFAULT (0), -- true khi nhận EV-11 mà nháp chứa bill của đơn có ngày hoàn tất bằng ngày được mở lại (BR-M09-036)
    PaymentMethod                 tinyint         NOT NULL, -- EPaymentMethodType: 0 TienMat (tiền mặt), 1 ChuyenKhoan (chuyển khoản); bắt buộc chọn, điền sẵn khi suy ra được, không có DEFAULT (BR-M09-029, BR-M09-147)
    LinesMerged                   bit             NOT NULL CONSTRAINT DF_EInvoice_LinesMerged DEFAULT (0), -- true khi nháp dùng tuỳ chọn gộp dòng cùng dịch vụ, cùng đơn giá, cùng thuế suất (BR-M09-098)
    RoomNightsGrouped             bit             NOT NULL CONSTRAINT DF_EInvoice_RoomNightsGrouped DEFAULT (0), -- true khi nháp gom các đêm liền nhau của một phòng cùng đơn giá và thuế suất thành một dòng tiền phòng (quyết định EInvoice #37)
    LinesAdjusted                 bit             NOT NULL CONSTRAINT DF_EInvoice_LinesAdjusted DEFAULT (0), -- true khi người dùng điều chỉnh dòng bằng tay; tổng phải bằng tổng giao dịch nguồn, khoá gom / gộp / đổi bill (quyết định EInvoice #39)
    TotalAmountBeforeTax          decimal(15,2)   NOT NULL, -- tổng tiền trước thuế; tính ra, đồng nguyên (BR-M09-007, BR-M09-024)
    TotalTaxAmount                decimal(15,2)   NOT NULL, -- tổng tiền thuế; tính ra, đồng nguyên
    TotalAmount                   decimal(15,2)   NOT NULL, -- tổng tiền = TotalAmountBeforeTax + TotalTaxAmount; hoá đơn thường và thay thế PHẢI > 0, hoá đơn điều chỉnh có thể âm hoặc 0; |TotalAmount| không vượt 9,999,999,999,999 (BR-M09-022, BR-M09-093)
    AmountInWords                 nvarchar(500)   NOT NULL, -- số tiền bằng chữ tiếng Việt; snapshot, ghi cứng, không tính lại khi đọc (BR-M09-093)
    RelatedInvoiceId              int             NULL,     -- hoá đơn gốc (EInvoice) cùng HotelId; chỉ có ở hoá đơn điều chỉnh và thay thế; bất biến (BR-M09-067, INV-16); không khoá ngoại
    RelationType                  tinyint         NULL,     -- EInvoiceRelationType: 0 Adjustment (điều chỉnh), 1 Replacement (thay thế); chỉ có giá trị khi RelatedInvoiceId có giá trị (BR-M09-067)
    RelationReason                nvarchar(500)   NULL,     -- lý do điều chỉnh hoặc thay thế, từ 5 đến 500 ký tự; bắt buộc khi RelatedInvoiceId có giá trị (BR-M09-002, BR-M09-067)
    RelationAgreementRef          nvarchar(100)   NULL,     -- số văn bản thoả thuận hoặc thông báo sai sót với người mua; NÊN nhập khi huỷ, thay thế, điều chỉnh hoá đơn đã gửi; với huỷ hoá đơn Issued lưu ở hoá đơn bị huỷ (BR-M09-103)
    RelationAgreementDate         date            NULL,     -- ngày của văn bản trên; không sau ngày hệ thống (máy chủ kiểm, BR-M09-103)
    SignedAt                      datetime2       NULL,     -- thời điểm đồng hồ thực lúc ký (giờ Việt Nam UTC+7); bất biến; trống ở Draft (BR-M09-008, BR-M09-043)
    SignedBy                      int             NULL,     -- người ký, mã người dùng của core (BR-M09-043)
    InvoiceNumber                 nvarchar(20)    NULL,     -- số hoá đơn: chỉ nhận từ nhà cung cấp, KHÔNG tự sinh; trống đến khi Issued (BR-M09-017, BR-M09-048)
    LookupCode                    nvarchar(50)    NULL,     -- mã tra cứu công khai của người mua (BR-M09-048)
    TaxAuthorityCode              nvarchar(50)    NULL,     -- mã của cơ quan thuế; bắt buộc khi HasTaxAuthorityCode true và bộ chuyển đổi khai Trả mã, lúc Issued (BR-M09-048, BR-M09-112)
    ProviderInvoiceId             nvarchar(100)   NULL,     -- mã chính bên nhà cung cấp theo khai của bộ chuyển đổi; dùng cho Huỷ, Điều chỉnh, Thay thế, Tra cứu; các mã khác ở EInvoiceProviderRef (BR-M09-115)
    IssueRequestId                nvarchar(50)    NULL,     -- GUID 32 ký tự chữ hoa (0-9, A-F) không dấu gạch; sinh ở lần phát hành đầu, dùng lại mọi lần thử; duy nhất theo HotelId (BR-M09-046, BR-M09-122); khác RequestId của DC-08
    IssueAttemptCount             int             NOT NULL CONSTRAINT DF_EInvoice_IssueAttemptCount DEFAULT (0), -- số lần bấm Phát hành hoặc Thử lại; từ 0, không vượt EInvoiceSetting.MaxIssueAttempts (máy chủ kiểm, BR-M09-049, BR-M09-051)
    IssueStartedAt                datetime2       NULL,     -- thời điểm bắt đầu lần gọi đang chạy; trống khi không có lần nào chạy (BR-M09-047)
    IssueUnknownResult            bit             NOT NULL CONSTRAINT DF_EInvoice_IssueUnknownResult DEFAULT (0), -- true khi lần gọi gần nhất không rõ kết quả (BR-M09-050, BR-M09-051)
    IssuedAt                      datetime2       NULL,     -- giờ phát hành do nhà cung cấp trả, chính xác tới giây, giờ Việt Nam UTC+7 (BR-M09-048, BR-M09-115)
    IssuedBy                      int             NULL,     -- người bấm Phát hành hoặc Đối soát dẫn tới Issued (BR-M09-048)
    CancelledAt                   datetime2       NULL,     -- thời điểm huỷ, giờ Việt Nam UTC+7 (BR-M09-053, BR-M09-059)
    CancelledBy                   int             NULL,     -- người huỷ, mã người dùng của core
    CancelReason                  nvarchar(500)   NULL,     -- lý do huỷ, từ 5 đến 500 ký tự; bắt buộc khi Cancelled; huỷ Signed không đối soát được thì ghi thêm việc xác nhận thủ công — máy chủ cắt cho vừa 500 (BR-M09-002, BR-M09-053)
    CreatedDate                   datetime2       NOT NULL, -- giờ Việt Nam UTC+7
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- chỉ điền khi sửa nháp hoặc đổi cột vòng đời (BR-M09-004)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoice PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoice_InvoiceType CHECK (InvoiceType IN (0, 1)),
    CONSTRAINT CK_EInvoice_BuyerKind CHECK (BuyerKind IS NULL OR BuyerKind IN (0, 1, 2)), -- quyết định EInvoice #38
    CONSTRAINT CK_EInvoice_Status CHECK (Status IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoice_ProviderEnvironment CHECK (ProviderEnvironment IS NULL OR ProviderEnvironment IN (0, 1)),
    CONSTRAINT CK_EInvoice_PaymentMethod CHECK (PaymentMethod IN (0, 1)),
    CONSTRAINT CK_EInvoice_BuyerName CHECK (LEN(BuyerName) > 0 AND BuyerName = LTRIM(RTRIM(BuyerName))),
    CONSTRAINT CK_EInvoice_BuyerSource CHECK ((BuyerSourceType = 0 AND BuyerSourceId IS NULL) OR (BuyerSourceType IN (1, 2) AND BuyerSourceId IS NOT NULL)), -- BR-M09-110: nhập tay thì trống mã nguồn
    CONSTRAINT CK_EInvoice_BuyerPartner CHECK (BuyerSourceType <> 1 OR (LEN(ISNULL(LTRIM(RTRIM(BuyerTaxCode)), N'')) > 0 AND LEN(ISNULL(LTRIM(RTRIM(BuyerAddress)), N'')) > 0)), -- BR-M09-143 (D88): người mua là đối tác phải có mã số thuế và địa chỉ
    CONSTRAINT CK_EInvoice_BuyerTaxCodeAddress CHECK (LEN(ISNULL(LTRIM(RTRIM(BuyerTaxCode)), N'')) = 0 OR LEN(ISNULL(LTRIM(RTRIM(BuyerAddress)), N'')) > 0), -- BR-M09-146 (D89): có mã số thuế thì có địa chỉ, mọi nguồn người mua
    CONSTRAINT CK_EInvoice_BuyerIdType CHECK (BuyerIdType IS NULL OR (BuyerIdType IN (1, 2) AND (BuyerIdType = 2 OR BuyerIdCard IS NULL OR LEN(BuyerIdCard) <= 12))), -- BR-M09-129: loại 1 thì số giấy tờ tối đa 12 ký tự
    CONSTRAINT CK_EInvoice_BuyerBudgetUnitCode CHECK (BuyerBudgetUnitCode IS NULL OR (LEN(BuyerBudgetUnitCode) > 0 AND BuyerBudgetUnitCode COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^0-9A-Za-z]%')), -- BR-M09-129: chỉ chữ và số
    CONSTRAINT CK_EInvoice_WholeVnd CHECK (TotalAmountBeforeTax = FLOOR(TotalAmountBeforeTax) AND TotalTaxAmount = FLOOR(TotalTaxAmount) AND TotalAmount = FLOOR(TotalAmount)), -- BR-M09-007: đồng nguyên
    CONSTRAINT CK_EInvoice_TotalAmount CHECK (TotalAmount = TotalAmountBeforeTax + TotalTaxAmount),
    CONSTRAINT CK_EInvoice_TotalAmountRange CHECK (TotalAmount BETWEEN -9999999999999 AND 9999999999999), -- BR-M09-093: tối đa 13 chữ số phần nguyên
    CONSTRAINT CK_EInvoice_TotalAmountPositive CHECK ((RelationType IS NOT NULL AND RelationType = 0) OR TotalAmount > 0), -- BR-M09-022: chỉ hoá đơn điều chỉnh được âm hoặc 0
    CONSTRAINT CK_EInvoice_Relation CHECK ((RelatedInvoiceId IS NULL AND RelationType IS NULL) OR (RelatedInvoiceId IS NOT NULL AND RelationType IN (0, 1))), -- BR-M09-067
    CONSTRAINT CK_EInvoice_RelationReason CHECK (RelatedInvoiceId IS NULL OR LEN(ISNULL(LTRIM(RTRIM(RelationReason)), N'')) >= 5), -- BR-M09-067: bắt buộc, từ 5 ký tự (tối đa 500 do độ dài cột)
    CONSTRAINT CK_EInvoice_LegalInvoiceDate CHECK (LegalInvoiceDate IS NULL OR LegalInvoiceDate = CAST(SignedAt AS date)), -- BR-M09-008, BR-M09-043: phần ngày của SignedAt
    CONSTRAINT CK_EInvoice_Draft CHECK (Status <> 0 OR (TemplateNo IS NULL AND SeriesSymbol IS NULL AND ProviderCode IS NULL AND ProviderConfigId IS NULL AND ProviderEnvironment IS NULL AND SellerName IS NULL AND SellerTaxCode IS NULL AND SellerAddress IS NULL AND SignedAt IS NULL AND SignedBy IS NULL AND LegalInvoiceDate IS NULL AND InvoiceNumber IS NULL AND IssueRequestId IS NULL AND IssueAttemptCount = 0 AND IssueStartedAt IS NULL AND IssueUnknownResult = 0 AND IssuedAt IS NULL AND CancelledAt IS NULL)), -- nháp chưa có cột vòng đời (BR-M09-029, BR-M09-043)
    CONSTRAINT CK_EInvoice_Signed CHECK (Status = 0 OR (TemplateNo IS NOT NULL AND SeriesSymbol IS NOT NULL AND ProviderCode IS NOT NULL AND ProviderConfigId IS NOT NULL AND SellerName IS NOT NULL AND SellerTaxCode IS NOT NULL AND SignedAt IS NOT NULL AND SignedBy IS NOT NULL AND LegalInvoiceDate IS NOT NULL)), -- bắt buộc từ khi Signed (BR-M09-043)
    CONSTRAINT CK_EInvoice_Issued CHECK ((Status IN (2, 4, 5) AND InvoiceNumber IS NOT NULL AND IssuedAt IS NOT NULL) OR (Status = 1 AND InvoiceNumber IS NULL AND IssuedAt IS NULL) OR Status IN (0, 3)), -- Issued, Adjusted, Replaced có số hoá đơn và giờ phát hành; Signed chưa có (BR-M09-048); Cancelled có hoặc không tuỳ huỷ từ Issued hay Signed
    CONSTRAINT CK_EInvoice_Cancelled CHECK (Status <> 3 OR (CancelledAt IS NOT NULL AND CancelledBy IS NOT NULL AND CancelReason IS NOT NULL)), -- BR-M09-053, BR-M09-059
    CONSTRAINT CK_EInvoice_CancelReason CHECK (CancelReason IS NULL OR LEN(LTRIM(RTRIM(CancelReason))) >= 5), -- BR-M09-002: từ 5 ký tự (tối đa 500 do độ dài cột)
    CONSTRAINT CK_EInvoice_IssueRequestId CHECK (IssueRequestId IS NULL OR (LEN(IssueRequestId) = 32 AND IssueRequestId COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^0-9A-F]%')), -- BR-M09-046: GUID 32 ký tự chữ hoa không dấu gạch
    CONSTRAINT CK_EInvoice_IssueAttemptCount CHECK (IssueAttemptCount >= 0)
);
-- SM-02 và BR-M09-048: số hoá đơn duy nhất trong (khách sạn, mẫu số, ký hiệu) khi có giá trị. LỌC InvoiceNumber IS NOT NULL vì SRS đòi rõ điều kiện (ngoại lệ có chủ đích của quy ước "không lọc" ở A-60); nháp và Signed chưa số có thể nhiều dòng.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoice_HotelId_TemplateNo_SeriesSymbol_InvoiceNumber ON dbo.EInvoice (HotelId, TemplateNo, SeriesSymbol, InvoiceNumber) WHERE InvoiceNumber IS NOT NULL;
-- BR-M09-046: IssueRequestId duy nhất theo khách sạn khi có giá trị. LỌC IS NOT NULL vì SRS đòi rõ.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoice_HotelId_IssueRequestId ON dbo.EInvoice (HotelId, IssueRequestId) WHERE IssueRequestId IS NOT NULL;
-- 05_du-lieu.md: mỗi hoá đơn gốc tối đa MỘT hoá đơn quan hệ đang mở (Draft hoặc Signed) theo RelatedInvoiceId. LỌC vì SRS đòi rõ. ◐ Viết Status <= 1 (Draft 0, Signed 1) thay cho IN (0, 1); EInvoiceStatus chỉ thêm giá trị ở cuối (CR-02) nên điều kiện giữ đúng.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoice_RelatedInvoiceId_Open ON dbo.EInvoice (RelatedInvoiceId) WHERE RelatedInvoiceId IS NOT NULL AND Status <= 1;
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_CreatedDate ON dbo.EInvoice (HotelId, CreatedDate); -- danh sách hoá đơn sắp theo ngày tạo giảm dần, phân trang (BR-M09-084) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_InvoiceDate ON dbo.EInvoice (HotelId, InvoiceDate); -- bộ lọc khoảng InvoiceDate, VW-12 theo ngày kinh doanh (BR-M09-084) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_Status_SignedAt ON dbo.EInvoice (HotelId, Status, SignedAt); -- bộ lọc Trạng thái; NA-30 (a) ký trong ngày kinh doanh và (b) Signed quá 24 giờ chưa phát hành (BR-M09-106) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_LegalInvoiceDate ON dbo.EInvoice (HotelId, LegalInvoiceDate); -- bộ lọc Hết thời hạn lưu: LegalInvoiceDate cộng RetentionYears (BR-M09-091) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_InvoiceNumber ON dbo.EInvoice (HotelId, InvoiceNumber); -- bộ lọc theo InvoiceNumber không kèm mẫu số, ký hiệu (BR-M09-084) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_BuyerSourceType_BuyerSourceId ON dbo.EInvoice (HotelId, BuyerSourceType, BuyerSourceId); -- GATE-11, EV-24, EV-30 tìm nháp và hoá đơn theo cặp (HotelId, mã khách) (BR-M09-001, BR-M09-037, BR-M09-038) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_RelatedInvoiceId ON dbo.EInvoice (RelatedInvoiceId); -- chuỗi quan hệ: mọi hoá đơn điều chỉnh, thay thế của một hoá đơn gốc, kể cả đã đóng (BR-M09-068); khác chỉ mục duy nhất lọc ở trên chỉ phủ hoá đơn đang mở ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_ProviderConfigId ON dbo.EInvoice (ProviderConfigId); -- đếm hoá đơn dùng một cấu hình khi sửa hoặc xoá khoá (BR-M09-072, BR-M09-152) ◐
