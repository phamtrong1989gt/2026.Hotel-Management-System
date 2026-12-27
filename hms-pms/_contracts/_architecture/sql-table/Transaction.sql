-- Transaction — Sổ giao dịch (sổ cái tiền) của đơn đặt phòng: doanh thu, tiền phòng, phí huỷ, đền bù, giảm giá toàn đơn, thanh toán, đặt cọc, hoàn tiền, công nợ đối tác (MOD-08, F01–F09). SỔ CÁI CHỈ GHI THÊM (INV-01, BR-M08-002): không xoá; mọi cột bất biến trừ bốn cột Page, FolioReservationRoomId, ReferentId, ReferentType (chỉ đổi qua huỷ / chuyển trang / chuyển Folio, XF-08). Riêng giao dịch thanh toán (Nature 1) còn đổi UseReservationRoomId, RoomId khi chuyển Folio (F-08-05 R-08-05-37).
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (bảng cột của Transaction) và 04_F01..F09_*.md (bảng Trường dữ liệu); hợp đồng 03 DC-04, DC-05, DC-09, DC-11, DC-15, INV-25, INV-28, mục 2.3. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status (sổ chỉ ghi thêm). Tên bảng trùng từ khoá T-SQL TRANSACTION nên viết dbo.[Transaction] (mọi chỗ gọi bảng này phải đặt trong ngoặc vuông).
-- Dấu lưu theo DC-09 (người dùng nhập số dương, hệ thống gán dấu): Revenue Total >= 0; Payment, Deposit, Receivable Total < 0; Refund Total > 0; dòng đảo dấu (CreateCancel) và dòng điều chỉnh (Edit) mang dấu ngược gốc; Quantity âm chỉ ở điều chỉnh, đền bù (COMPENSATION), giảm giá toàn đơn. Cặp giao dịch gốc + đảo dấu ở trang 100 cộng ra 0. Ràng buộc dấu cần đọc hàng khác (cặp huỷ, gốc) nên KHÔNG đặt ở DB — NA-16, NA-17 của Đóng ngày kiểm. Số dư (Balance) luôn tính ra, không lưu cột (INV-02).
-- Enum: Nature = EServiceNature (0 Revenue, 1 Payment), PaymentKind = EPaymentKind (0 Payment, 1 Deposit, 2 Refund, 3 Receivable), BillType = EBillType (0 Default, 1 BillItems), BindingCode = EBindingCode (MOD-02, đã có ở enums.md); ReferentType = EReferentType, PostMode = EPostMode (MOD-08, enums.md).
-- Duy nhất: (1) ReferentId của giao dịch ReferentType 1 CreateCancel (INV-25); (2) (UseReservationRoomId, DateSystem, BindingCode) cho giao dịch tiền phòng (INV-28, BR-M08-170, BR-M08-215) — cả hai là chỉ mục LỌC vì SRS đòi rõ điều kiện (ngoại lệ có chủ đích của quy ước "không lọc" ở A-60). Khoá chống lặp (HotelId, RequestId) KHÔNG ở bảng này mà ở bảng nền tảng lệnh (DC-08).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-08): CK_Transaction_Nature_PaymentKind, CK_Transaction_IsCash, CK_Transaction_IsDiscountTrans, CK_Transaction_ShiftId, CK_Transaction_CashShift, CK_Transaction_Referent, CK_Transaction_PaymentRef, CK_Transaction_ChargedToTime, CK_Transaction_HasRealCash, CK_Transaction_WholeVnd, CK_Transaction_Total, CK_Transaction_DateSystem, CK_Transaction_ServiceName; cách viết điều kiện lọc của UX_Transaction_UseReservationRoomId_DateSystem_BindingCode; bảy chỉ mục thường IX_Transaction_*.
CREATE TABLE dbo.[Transaction] (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), chép từ đơn lúc ghi, BẤT BIẾN (BR-M08-001, GAP-27)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) cùng khách sạn
    UseReservationRoomId          int             NULL,     -- phòng-đơn phát sinh dịch vụ; trống chỉ khi loại dịch vụ có RequireRoom false (BR-M08-005, BR-M08-039); cùng đơn
    FolioReservationRoomId        int             NULL,     -- phòng-đơn chịu ghi nợ (Folio); TRỐNG = sổ quỹ chung; cùng đơn; ĐỔI ĐƯỢC qua chuyển Folio (BR-M08-069)
    RoomId                        int             NULL,     -- snapshot phòng của phòng-đơn phát sinh lúc ghi; không đổi khi đổi phòng (BR-M08-011)
    ServiceId                     int             NOT NULL, -- dịch vụ (MOD-02) cùng khách sạn
    ServiceName                   nvarchar(200)   NOT NULL, -- snapshot tên dịch vụ lúc ghi (DC-05)
    BindingCode                   varchar(50)     NULL,     -- snapshot mã gán EBindingCode của dịch vụ lúc ghi: ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT, CANCEL_FEE, COMPENSATION; trống nếu dịch vụ không được gán
    IsDiscountTrans               bit             NOT NULL CONSTRAINT DF_Transaction_IsDiscountTrans DEFAULT (0), -- snapshot Service.IsDiscountTrans: true = giảm giá toàn đơn (D69, D70, BR-M08-178)
    Nature                        tinyint         NOT NULL, -- EServiceNature: 0 Revenue, 1 Payment (gồm mọi PaymentKind); snapshot
    PaymentKind                   tinyint         NULL,     -- EPaymentKind: 0 Payment, 1 Deposit, 2 Refund, 3 Receivable; trống với Revenue; snapshot
    IsCash                        bit             NOT NULL CONSTRAINT DF_Transaction_IsCash DEFAULT (0), -- snapshot: thu / chi bằng tiền mặt (vào ca, INV-18); nguồn của SealCash ở Đóng ngày
    BillType                      tinyint         NOT NULL, -- EBillType: 0 Default, 1 BillItems (có dòng chi tiết); snapshot
    Page                          int             NOT NULL CONSTRAINT DF_Transaction_Page DEFAULT (1), -- trang (bill) 1..99 theo CF-08; 100 = giao dịch đã huỷ (DC-15); ĐỔI ĐƯỢC qua chuyển trang / huỷ
    Price                         decimal(15,2)   NOT NULL, -- đơn giá; giao dịch Payment mang dấu của Total (Quantity 1, Price = Total có dấu, BR-M08-052)
    Quantity                      decimal(15,3)   NOT NULL, -- khác 0; âm chỉ ở điều chỉnh một phần, điều chỉnh sau Check-out, đền bù, giảm giá toàn đơn và dòng đảo dấu (BR-M08-012)
    TaxRate                       decimal(5,3)    NOT NULL, -- phần trăm; snapshot [LỆCH: OQ-M08-002]
    ServiceRate                   decimal(5,3)    NOT NULL, -- phần trăm phí phục vụ; snapshot [LỆCH: OQ-M08-002]
    DiscountRate                  decimal(15,3)   NULL CONSTRAINT DF_Transaction_DiscountRate DEFAULT (0),  -- phần trăm chiết khấu 0..100 (BR-M08-042); trống đọc là 0
    DiscountPrice                 decimal(15,2)   NULL CONSTRAINT DF_Transaction_DiscountPrice DEFAULT (0), -- số tiền chiết khấu nhập; trống đọc là 0
    TotalDiscount                 decimal(15,2)   NOT NULL CONSTRAINT DF_Transaction_TotalDiscount DEFAULT (0), -- chiết khấu thực áp dụng, có dấu của Giá × Số lượng
    TotalFirstTax                 decimal(15,2)   NOT NULL, -- giá gốc thuần sau chiết khấu, trước thuế và phí
    TotalService                  decimal(15,2)   NOT NULL CONSTRAINT DF_Transaction_TotalService DEFAULT (0), -- phí dịch vụ
    TotalTax                      decimal(15,2)   NOT NULL CONSTRAINT DF_Transaction_TotalTax DEFAULT (0), -- thuế
    Total                         decimal(15,2)   NOT NULL, -- = TotalFirstTax + TotalService + TotalTax; mang dấu theo DC-09 (BR-M08-009)
    IsNET                         bit             NOT NULL, -- true = giá đã gồm thuế và phí; snapshot
    ReferentId                    int             NULL,     -- giao dịch liên quan (huỷ hoặc điều chỉnh); ĐỔI ĐƯỢC khi huỷ (BR-M08-061)
    ReferentType                  tinyint         NULL,     -- EReferentType: 0 Cancel, 1 CreateCancel, 2 Edit, 3 Replace; ĐỔI ĐƯỢC khi huỷ
    DateSystem                    datetime2       NOT NULL, -- ngày hệ thống lúc commit (BR-M08-007); datetime2 nhưng lưu giờ 00:00:00, so sánh theo phần ngày
    ShiftId                       int             NULL,     -- ca đang mở lúc ghi (MOD-10); trống với Revenue (BR-M08-018, INV-18)
    PaymentRef                    nvarchar(50)    NULL,     -- mã tham chiếu chuyển khoản / máy POS; chỉ giao dịch Nature Payment; 1..50 ký tự sau khi cắt khoảng trắng (BR-M08-118, BR-M08-188)
    PostMode                      tinyint         NULL CONSTRAINT DF_Transaction_PostMode DEFAULT (0), -- EPostMode: 0 Normal, 1 Adjustment (dòng của M08-F08); trống đọc là Normal (CR-14); bất biến
    HasRealCash                   bit             NOT NULL CONSTRAINT DF_Transaction_HasRealCash DEFAULT (1), -- 0 chỉ với dòng đảo dấu / đối ứng của khoản tiền mặt thuộc ca đã đóng mà người thực hiện xác nhận không có tiền mặt thật (BR-M08-193, D89)
    ChargedToTime                 datetime2       NULL,     -- giờ ra đã dùng để tính tiền (UTC+7); chỉ giao dịch ROOM_HOUR và EAL_OUT (BR-M08-138)
    TaxFormulaVersion             int             NULL CONSTRAINT DF_Transaction_TaxFormulaVersion DEFAULT (1), -- 1 = công thức hiện hành; trống đọc là 1
    Note                          nvarchar(500)   NULL,
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi thật (giờ Việt Nam), khác DateSystem
    CreatedUser                   int             NOT NULL, -- người ghi; 0 = Hệ thống (A-59)
    CONSTRAINT PK_Transaction PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Transaction_ServiceName CHECK (LEN(ServiceName) > 0 AND ServiceName = LTRIM(RTRIM(ServiceName))),
    CONSTRAINT CK_Transaction_BindingCode CHECK (BindingCode IS NULL OR BindingCode IN ('ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION')),
    CONSTRAINT CK_Transaction_Nature_PaymentKind CHECK ((Nature = 0 AND PaymentKind IS NULL) OR (Nature = 1 AND PaymentKind IN (0, 1, 2, 3))),
    CONSTRAINT CK_Transaction_IsCash CHECK (IsCash = 0 OR (Nature = 1 AND PaymentKind IN (0, 1, 2))),
    CONSTRAINT CK_Transaction_IsDiscountTrans CHECK (IsDiscountTrans = 0 OR (Nature = 0 AND BillType = 0)),
    CONSTRAINT CK_Transaction_BillType CHECK (BillType IN (0, 1)),
    CONSTRAINT CK_Transaction_Page CHECK (Page BETWEEN 1 AND 100),
    CONSTRAINT CK_Transaction_Quantity CHECK (Quantity <> 0),
    CONSTRAINT CK_Transaction_Rates CHECK (TaxRate >= 0 AND ServiceRate >= 0 AND (DiscountRate IS NULL OR DiscountRate BETWEEN 0 AND 100) AND (DiscountPrice IS NULL OR DiscountPrice >= 0)),
    CONSTRAINT CK_Transaction_WholeVnd CHECK (Price = FLOOR(Price) AND TotalDiscount = FLOOR(TotalDiscount) AND TotalFirstTax = FLOOR(TotalFirstTax) AND TotalService = FLOOR(TotalService) AND TotalTax = FLOOR(TotalTax) AND Total = FLOOR(Total) AND (DiscountPrice IS NULL OR DiscountPrice = FLOOR(DiscountPrice))),
    CONSTRAINT CK_Transaction_Total CHECK (Total = TotalFirstTax + TotalService + TotalTax),
    CONSTRAINT CK_Transaction_ReferentType CHECK (ReferentType IS NULL OR ReferentType IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_Transaction_Referent CHECK (ReferentType IS NULL OR ReferentId IS NOT NULL),
    CONSTRAINT CK_Transaction_DateSystem CHECK (DateSystem = CAST(CAST(DateSystem AS date) AS datetime2)),
    CONSTRAINT CK_Transaction_ShiftId CHECK (Nature = 1 OR ShiftId IS NULL),
    CONSTRAINT CK_Transaction_CashShift CHECK (IsCash = 0 OR ShiftId IS NOT NULL),
    CONSTRAINT CK_Transaction_PaymentRef CHECK (PaymentRef IS NULL OR (Nature = 1 AND LEN(PaymentRef) > 0 AND PaymentRef = LTRIM(RTRIM(PaymentRef)))),
    CONSTRAINT CK_Transaction_PostMode CHECK (PostMode IS NULL OR PostMode IN (0, 1, 2)),
    CONSTRAINT CK_Transaction_HasRealCash CHECK (HasRealCash = 1 OR (IsCash = 1 AND ReferentType IN (0, 1, 2))), -- dòng đối ứng (Edit) bị huỷ cùng ngày đổi thành Cancel (BR-M08-061) nên gồm cả 0
    CONSTRAINT CK_Transaction_ChargedToTime CHECK (ChargedToTime IS NULL OR BindingCode IN ('ROOM_HOUR', 'EAL_OUT'))
);
-- INV-25: mỗi giao dịch gốc có tối đa MỘT giao dịch đảo dấu (ReferentType 1 CreateCancel trỏ về gốc bằng ReferentId). LỌC theo ReferentType = 1 vì SRS đòi rõ.
CREATE UNIQUE NONCLUSTERED INDEX UX_Transaction_ReferentId_CreateCancel ON dbo.[Transaction] (ReferentId) WHERE ReferentType = 1;
-- INV-28, BR-M08-170, BR-M08-215: chốt cuối chặn ghi trùng tiền phòng. Điều kiện SRS: bốn mã tiền phòng, chưa ở trang 100, PostMode Normal hoặc trống, ReferentType không phải Edit.
-- ◐ Chỉ mục lọc của SQL Server KHÔNG cho OR / ISNULL nên viết PostMode = 0 AND ReferentType IS NULL: với bốn mã tiền phòng chưa ở trang 100 thì ReferentType chỉ có thể trống hoặc Edit (tiền phòng không Huỷ và ghi lại được — BR-M08-148 điều 6; Cancel / CreateCancel luôn ở trang 100), và dòng PostMode trống chỉ do dữ liệu cũ (CR-14, CR-09: không áp cho giao dịch cũ). Dự án chưa có dữ liệu chạy thật nên không thêm điều kiện "tạo sau thời điểm nâng cấp".
CREATE UNIQUE NONCLUSTERED INDEX UX_Transaction_UseReservationRoomId_DateSystem_BindingCode ON dbo.[Transaction] (UseReservationRoomId, DateSystem, BindingCode) WHERE BindingCode IN ('ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT') AND Page <> 100 AND PostMode = 0 AND ReferentType IS NULL;
-- BR-M08-181: dạng tổng của VW-05 (khoảng đến 366 ngày) chạy bằng quét chỉ mục; IsCash, ShiftId thêm cho SealCash / SealPayment / SealRevenue / SealTransactionCount của MOD-11 và bộ kiểm NA (BR-M08-172) ◐.
CREATE NONCLUSTERED INDEX IX_Transaction_HotelId_DateSystem ON dbo.[Transaction] (HotelId, DateSystem) INCLUDE (ReservationId, UseReservationRoomId, Nature, BindingCode, PaymentKind, IsDiscountTrans, IsCash, ShiftId, Total, TotalFirstTax);
-- BR-M08-180, BR-M08-185: dạng tổng và dạng danh sách theo đơn; thêm Folio và Page cho số dư theo Folio / bill (DC-03, DC-15, BR-M08-004) ◐.
CREATE NONCLUSTERED INDEX IX_Transaction_HotelId_ReservationId ON dbo.[Transaction] (HotelId, ReservationId, FolioReservationRoomId, Page) INCLUDE (Total, Nature, PaymentKind); -- ◐ đủ cột cho câu đọc số dư bill trong lệnh ghi Folio, để hai quầy ghi hai đơn không khoá chéo (A-238, scripts/sql/2026-12-28_transaction-chi-muc-so-du-bill.sql)
CREATE NONCLUSTERED INDEX IX_Transaction_UseReservationRoomId ON dbo.[Transaction] (UseReservationRoomId); -- số giao dịch hiệu lực và giờ ra đã dùng theo phòng-đơn (VW-06, BR-M08-101), kiểm đủ tiền phòng, NA-15 ◐
CREATE NONCLUSTERED INDEX IX_Transaction_ReferentId ON dbo.[Transaction] (ReferentId); -- tìm dòng điều chỉnh / giao dịch đảo dấu trỏ về gốc (BR-M08-060, BR-M08-102, BR-M08-148) ◐
CREATE NONCLUSTERED INDEX IX_Transaction_ServiceId ON dbo.[Transaction] (ServiceId); -- đếm tham chiếu khi xoá hoặc đổi thuộc tính khoá của dịch vụ (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_Transaction_RoomId ON dbo.[Transaction] (RoomId); -- đếm tham chiếu khi xoá phòng (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_Transaction_ShiftId ON dbo.[Transaction] (ShiftId); -- tiền kỳ vọng của ca (MOD-10 đọc VW-05 theo ShiftId, BR-M08-172) ◐
