-- ShiftCloseRequest — Yêu cầu đóng ca chờ người thứ hai duyệt: dữ liệu chi tiết của trạng thái PendingClose (MOD-10, F02, F03).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F02_dong-ca.md, 04_F03_duyet-chenh-lech-ca.md (bảng Trường dữ liệu); BR-M10-030, 031, 033, 034, 035, 036, 037. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: tối đa MỘT yêu cầu chờ duyệt (Status = 0) mỗi ca — chỉ mục duy nhất LỌC theo Status = 0 vì SRS đòi rõ (05_du-lieu.md), ngoại lệ có chủ đích của quy ước "không lọc" ở A-60. Enum: EShiftCloseRequestStatus (Status); luồng 3: yêu cầu Pending ứng với ca CA.ChoDuyet. Dòng chỉ đổi MỘT lần từ Pending sang trạng thái khác, không xoá.
-- Status là tinyint theo SRS (bốn giá trị), KHÔNG phải bit mặc định 1 của A-60. CreatedUser = chủ ca gửi; UpdatedDate, UpdatedUser = người duyệt, từ chối hoặc chủ ca khi rút (trống khi Pending). RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftCloseRequest_Status, CK_ShiftCloseRequest_Cash, CK_ShiftCloseRequest_Difference, CK_ShiftCloseRequest_OverThreshold, CK_ShiftCloseRequest_DifferenceReason, CK_ShiftCloseRequest_Decision, CK_ShiftCloseRequest_Actors; DF_ShiftCloseRequest_Status; hai chỉ mục thường IX_ShiftCloseRequest_*.
CREATE TABLE dbo.ShiftCloseRequest (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của ca (A-10); bất biến (BR-M10-001)
    ShiftId                       int             NOT NULL, -- ca PendingClose được yêu cầu đóng
    Status                        tinyint         NOT NULL CONSTRAINT DF_ShiftCloseRequest_Status DEFAULT (0), -- EShiftCloseRequestStatus: 0 Pending (chờ duyệt), 1 Approved (đã duyệt), 2 Rejected (từ chối), 3 Withdrawn (đã rút); giá trị mới chỉ thêm ở cuối (CR-02)
    CountedCash                   decimal(15,2)   NOT NULL, -- bản sao tiền đếm lúc gửi (BR-M10-030)
    ExpectedCash                  decimal(15,2)   NOT NULL, -- bản sao tiền kỳ vọng lúc gửi; Duyệt tính lại và so, khác thì ERR-STATE (BR-M10-035)
    Difference                    decimal(15,2)   NOT NULL, -- bản sao chênh lệch lúc gửi, có dấu; vượt ngưỡng nên luôn khác 0
    DifferenceReason              nvarchar(500)   NOT NULL, -- lý do chủ ca nhập (BR-M10-029)
    CloseNote                     nvarchar(500)   NULL,
    ThresholdAtRequest            decimal(15,2)   NOT NULL, -- ngưỡng CF-05 tại lúc gửi (BR-M10-030, BR-M10-037)
    DecisionNote                  nvarchar(500)   NULL,     -- ghi chú duyệt, lý do từ chối hoặc lý do rút; bắt buộc khi Status khác 0 (BR-M10-034)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm gửi yêu cầu, giờ Việt Nam UTC+7
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc gửi yêu cầu (VW-01), CHỈ để hiển thị; trống = yêu cầu cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    CreatedUser                   int             NOT NULL, -- chủ ca gửi yêu cầu (BR-M10-033)
    UpdatedDate                   datetime2       NULL,     -- thời điểm duyệt, từ chối hoặc rút; trống khi Pending
    DecidedBusinessDate           date            NULL,     -- ngày hệ thống lúc duyệt / từ chối / rút, đi cùng UpdatedDate; CHỈ để hiển thị; trống khi Pending hoặc yêu cầu cũ (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ShiftCloseRequest PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftCloseRequest_Status CHECK (Status IN (0, 1, 2, 3)),
    CONSTRAINT CK_ShiftCloseRequest_Cash CHECK (CountedCash >= 0 AND CountedCash = FLOOR(CountedCash) AND ExpectedCash = FLOOR(ExpectedCash) AND Difference = FLOOR(Difference) AND ThresholdAtRequest >= 0 AND ThresholdAtRequest = FLOOR(ThresholdAtRequest)),
    CONSTRAINT CK_ShiftCloseRequest_Difference CHECK (Difference = CountedCash - ExpectedCash),
    CONSTRAINT CK_ShiftCloseRequest_OverThreshold CHECK (ABS(Difference) > ThresholdAtRequest),
    CONSTRAINT CK_ShiftCloseRequest_DifferenceReason CHECK (LEN(LTRIM(RTRIM(DifferenceReason))) > 0),
    CONSTRAINT CK_ShiftCloseRequest_Decision CHECK ((Status = 0 AND DecisionNote IS NULL AND UpdatedDate IS NULL AND UpdatedUser IS NULL) OR (Status IN (1, 2, 3) AND DecisionNote IS NOT NULL AND LEN(LTRIM(RTRIM(DecisionNote))) > 0 AND UpdatedDate IS NOT NULL AND UpdatedUser IS NOT NULL)),
    CONSTRAINT CK_ShiftCloseRequest_Actors CHECK (Status = 0 OR (Status IN (1, 2) AND UpdatedUser <> CreatedUser) OR (Status = 3 AND UpdatedUser = CreatedUser))
);
-- BR-M10-031: tối đa một yêu cầu chờ duyệt mỗi ca; yêu cầu đã duyệt, từ chối hoặc rút không bị ràng buộc.
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftCloseRequest_ShiftId_Pending ON dbo.ShiftCloseRequest (ShiftId) WHERE Status = 0;
-- Đọc mọi yêu cầu của một ca (đếm tham chiếu DC-12) và danh sách yêu cầu chờ duyệt theo khách sạn, phân trang (BR-M10-072) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftCloseRequest_ShiftId ON dbo.ShiftCloseRequest (ShiftId);
CREATE NONCLUSTERED INDEX IX_ShiftCloseRequest_HotelId_Status ON dbo.ShiftCloseRequest (HotelId, Status);
