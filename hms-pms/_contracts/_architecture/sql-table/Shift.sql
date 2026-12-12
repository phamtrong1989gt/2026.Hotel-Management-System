-- Shift — Ca làm việc: một phiên tiền mặt của MỘT người dùng (chủ ca) ở MỘT khách sạn, từ Mở ca đến Đóng ca (MOD-10, F01, F02, F03, F04, F05, F07).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F01..F05_*.md (bảng Trường dữ liệu); BR-M10-003, 004, 005, 010, 011, 073, 102, 104, 106. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: tối đa MỘT ca chưa đóng (Status khác 1) mỗi (HotelId, UserId) — chỉ mục duy nhất LỌC theo Status khác 1 vì SRS đòi rõ (INV-18, BR-M10-004), ngoại lệ có chủ đích của quy ước "không lọc" ở A-60. Enum: EShiftStatus (Status), EShiftCloseKind (CloseKind). Luồng 3: 0 Open = CA.Mo, 2 PendingClose = CA.ChoDuyet, 1 Closed = CA.Dong (bất biến, BR-M10-005).
-- Status là tinyint theo SRS (ba giá trị), KHÔNG phải bit mặc định 1 của A-60. Nhóm cột đóng ca (ClosedAt đến CloseNote, ThresholdAtClose) chỉ có giá trị khi Closed. TotalCashIn, TotalCashOut, TotalDrop, TotalPayout, OpenDuration, PendingPayoutCount là cột TÍNH RA, không lưu; ExpectedCash chỉ lưu lúc đóng (BR-M10-010). RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_Shift_Status, CK_Shift_CloseKind, CK_Shift_CreatedUser, CK_Shift_NonNegative, CK_Shift_WholeVnd, CK_Shift_ClosedState, CK_Shift_ClosedAt, CK_Shift_CloseActors, CK_Shift_Difference, CK_Shift_DifferenceReason, CK_Shift_ForceReason, CK_Shift_ThresholdAtCloseSet, CK_Shift_FirstCounted, CK_Shift_OpeningReason; DF_Shift_Status; bốn chỉ mục thường IX_Shift_*.
CREATE TABLE dbo.Shift (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M10-001)
    UserId                        int             NOT NULL, -- chủ ca: mã người dùng của core; bất biến (BR-M10-004, BR-M10-019)
    Status                        tinyint         NOT NULL CONSTRAINT DF_Shift_Status DEFAULT (0), -- EShiftStatus: 0 Open (đang mở), 1 Closed (đã đóng), 2 PendingClose (chờ duyệt đóng); giá trị mới chỉ thêm ở cuối (CR-02)
    OpenedAt                      datetime2       NOT NULL, -- giờ máy chủ lúc Mở ca, giờ Việt Nam UTC+7 (BR-M10-006)
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc Mở ca (VW-01), CHỈ để hiển thị «ngày hệ thống + giờ»; không so, không chặn; trống = ca cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong.sql, decisions #43)
    OpeningCash                   decimal(15,2)   NOT NULL, -- tiền đầu ca, số nguyên từ 0; đổi bằng Sửa tiền đầu ca (mỗi lần có một dòng ở bảng lịch sử sửa tiền đầu ca)
    OpeningReason                 nvarchar(500)   NULL,     -- lý do khi tiền đầu ca khác số bàn giao lúc Mở ca (BR-M10-022, BR-M10-104)
    OpenNote                      nvarchar(500)   NULL,
    ClosedAt                      datetime2       NULL,     -- chỉ khi Closed; giờ Việt Nam UTC+7
    ClosedBusinessDate            date            NULL,     -- ngày hệ thống lúc đóng ca (khác BusinessDate khi ca băng qua Đóng ngày); chỉ khi Closed, cùng ý nghĩa với BusinessDate
    CloseKind                     tinyint         NULL,     -- EShiftCloseKind: 0 Normal (đóng thường, kể cả qua duyệt), 1 Forced (đóng cưỡng bức); trống khi ca chưa đóng
    ClosedByUserId                int             NULL,     -- người bấm lệnh làm ca sang Closed: chủ ca (đóng thường), người duyệt (đóng qua duyệt), quản lý (đóng cưỡng bức) (BR-M10-035, BR-M10-043)
    ApprovedByUserId              int             NULL,     -- người duyệt chênh lệch, khác chủ ca; trống khi không cần duyệt (BR-M10-033)
    ExpectedCash                  decimal(15,2)   NULL,     -- tiền mặt kỳ vọng, chỉ lưu lúc đóng (BR-M10-010); có thể âm
    CountedCash                   decimal(15,2)   NULL,     -- tiền đếm thực tế, chỉ lưu lúc đóng
    Difference                    decimal(15,2)   NULL,     -- CountedCash trừ ExpectedCash, có dấu (BR-M10-011); chỉ lưu lúc đóng
    DifferenceReason              nvarchar(500)   NULL,     -- bắt buộc khi Difference khác 0 (BR-M10-029); đóng cưỡng bức: bằng ForceReason (F04)
    ForceReason                   nvarchar(500)   NULL,     -- chỉ khi CloseKind = 1, bắt buộc (BR-M10-040)
    CloseNote                     nvarchar(500)   NULL,
    FirstCountedCash              decimal(15,2)   NULL,     -- số đếm của lần Xem chênh lệch đầu của chủ ca (hoặc của lệnh đóng khi còn trống); ghi một lần, không sửa (BR-M10-073)
    FirstCountedAt                datetime2       NULL,     -- thời điểm ghi FirstCountedCash; mốc đánh dấu khoản ghi sau lần đếm đầu (BR-M10-094, BR-M10-095); ca cũ trống (CR-14)
    FirstCountedBusinessDate      date            NULL,     -- ngày hệ thống lúc ghi FirstCountedAt, CHỈ để hiển thị «ngày hệ thống + giờ»; không so, không chặn; trống = ca cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    RecountCount                  int             NOT NULL CONSTRAINT DF_Shift_RecountCount DEFAULT (0), -- số lần Xem chênh lệch của chủ ca sau lần đầu (BR-M10-073, CF-20)
    LastViewedCountedCash         decimal(15,2)   NULL,     -- số đếm của lần Xem chênh lệch thành công gần nhất của chủ ca; nội bộ (BR-M10-102)
    SuggestedOpeningCash          decimal(15,2)   NULL,     -- số bàn giao máy chủ tính lúc Mở ca; trống khi chưa có số bàn giao (BR-M10-104)
    ShiftDefinitionId             int             NULL,     -- ca định nghĩa chọn lúc Mở ca (cùng HotelId, đang dùng lúc chọn); bất biến sau Mở ca (BR-M10-113); công bố qua VW-11
    ThresholdAtClose              decimal(15,2)   NULL,     -- ngưỡng CF-05 đã áp lúc đóng ca (BR-M10-106); trống khi lúc đóng chưa đặt ngưỡng hoặc ca cũ
    ThresholdAtCloseSet           bit             NOT NULL CONSTRAINT DF_Shift_ThresholdAtCloseSet DEFAULT (0), -- 1 = MOD-10 đã ghi ngưỡng lúc đóng (kể cả khi chưa đặt CF-05); 0 = ca cũ, so CF-05 hiện hành (BR-M10-106)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- bằng UserId lúc Mở ca (BR-M10-019); 0 = Hệ thống (A-59) không xảy ra ở bảng này
    UpdatedDate                   datetime2       NULL,     -- lần sửa tiền đầu ca hoặc lần đóng đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Shift PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Shift_Status CHECK (Status IN (0, 1, 2)),
    CONSTRAINT CK_Shift_CloseKind CHECK (CloseKind IS NULL OR CloseKind IN (0, 1)),
    CONSTRAINT CK_Shift_CreatedUser CHECK (CreatedUser = UserId),
    CONSTRAINT CK_Shift_NonNegative CHECK (OpeningCash >= 0 AND RecountCount >= 0 AND (CountedCash IS NULL OR CountedCash >= 0) AND (FirstCountedCash IS NULL OR FirstCountedCash >= 0) AND (LastViewedCountedCash IS NULL OR LastViewedCountedCash >= 0) AND (SuggestedOpeningCash IS NULL OR SuggestedOpeningCash >= 0) AND (ThresholdAtClose IS NULL OR ThresholdAtClose >= 0)),
    CONSTRAINT CK_Shift_WholeVnd CHECK (OpeningCash = FLOOR(OpeningCash) AND (ExpectedCash IS NULL OR ExpectedCash = FLOOR(ExpectedCash)) AND (CountedCash IS NULL OR CountedCash = FLOOR(CountedCash)) AND (Difference IS NULL OR Difference = FLOOR(Difference)) AND (FirstCountedCash IS NULL OR FirstCountedCash = FLOOR(FirstCountedCash)) AND (LastViewedCountedCash IS NULL OR LastViewedCountedCash = FLOOR(LastViewedCountedCash)) AND (SuggestedOpeningCash IS NULL OR SuggestedOpeningCash = FLOOR(SuggestedOpeningCash)) AND (ThresholdAtClose IS NULL OR ThresholdAtClose = FLOOR(ThresholdAtClose))),
    CONSTRAINT CK_Shift_ClosedState CHECK ((Status = 1 AND ClosedAt IS NOT NULL AND CloseKind IS NOT NULL AND ClosedByUserId IS NOT NULL AND ExpectedCash IS NOT NULL AND CountedCash IS NOT NULL AND Difference IS NOT NULL) OR (Status <> 1 AND ClosedAt IS NULL AND CloseKind IS NULL AND ClosedByUserId IS NULL AND ApprovedByUserId IS NULL AND ExpectedCash IS NULL AND CountedCash IS NULL AND Difference IS NULL AND DifferenceReason IS NULL AND ForceReason IS NULL AND CloseNote IS NULL AND ThresholdAtClose IS NULL AND ThresholdAtCloseSet = 0)),
    CONSTRAINT CK_Shift_ClosedAt CHECK (ClosedAt IS NULL OR ClosedAt >= OpenedAt),
    CONSTRAINT CK_Shift_CloseActors CHECK (ClosedByUserId IS NULL OR (CloseKind = 1 AND ApprovedByUserId IS NULL AND ClosedByUserId <> UserId) OR (CloseKind = 0 AND ApprovedByUserId IS NULL AND ClosedByUserId = UserId) OR (CloseKind = 0 AND ApprovedByUserId IS NOT NULL AND ApprovedByUserId = ClosedByUserId AND ApprovedByUserId <> UserId)),
    CONSTRAINT CK_Shift_Difference CHECK (Difference IS NULL OR (CountedCash IS NOT NULL AND ExpectedCash IS NOT NULL AND Difference = CountedCash - ExpectedCash)),
    CONSTRAINT CK_Shift_DifferenceReason CHECK (Difference IS NULL OR Difference = 0 OR (DifferenceReason IS NOT NULL AND LEN(LTRIM(RTRIM(DifferenceReason))) > 0)),
    CONSTRAINT CK_Shift_ForceReason CHECK ((ISNULL(CloseKind, 0) = 1 AND ForceReason IS NOT NULL AND LEN(LTRIM(RTRIM(ForceReason))) > 0) OR (ISNULL(CloseKind, 0) = 0 AND ForceReason IS NULL)),
    CONSTRAINT CK_Shift_ThresholdAtCloseSet CHECK (ThresholdAtClose IS NULL OR ThresholdAtCloseSet = 1),
    CONSTRAINT CK_Shift_FirstCounted CHECK ((FirstCountedCash IS NULL AND FirstCountedAt IS NULL) OR (FirstCountedCash IS NOT NULL AND FirstCountedAt IS NOT NULL)),
    CONSTRAINT CK_Shift_OpeningReason CHECK (OpeningReason IS NULL OR LEN(LTRIM(RTRIM(OpeningReason))) > 0)
);
-- INV-18, BR-M10-004: tối đa một ca chưa đóng (Open hoặc PendingClose) mỗi (khách sạn, người dùng); ca Closed không bị ràng buộc.
CREATE UNIQUE NONCLUSTERED INDEX UX_Shift_HotelId_UserId_Open ON dbo.Shift (HotelId, UserId) WHERE Status <> 1;
-- Danh sách ca (F05: lọc Từ ngày / Đến ngày theo OpenedAt, người dùng, trạng thái) và kiểm GATE-06 "ca mở sau mốc đóng ngày" (BR-M10-060); ca chưa đóng đã có chỉ mục duy nhất lọc ở trên ◐.
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_OpenedAt ON dbo.Shift (HotelId, OpenedAt);
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_UserId_OpenedAt ON dbo.Shift (HotelId, UserId, OpenedAt);
-- Ca Closed gần nhất của khách sạn (két chung CF-44, BR-M10-092) và của một người (số bàn giao đầu ca, BR-M10-022) ◐.
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_Status_ClosedAt ON dbo.Shift (HotelId, Status, ClosedAt);
-- Cột tham chiếu ca định nghĩa: đếm số ca làm việc đã chọn (BR-M10-112) và đếm tham chiếu DC-12 ◐.
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_ShiftDefinitionId ON dbo.Shift (HotelId, ShiftDefinitionId);
