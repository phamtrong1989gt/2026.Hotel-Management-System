-- ShiftCashMovement — Khoản Nộp két và Chi tiền mặt trong ca, chỉ để đối soát tiền mặt của ca, KHÔNG phải giao dịch (MOD-10, F08; luồng 3 K32 đến K35). Không xoá dòng: huỷ khoản là đặt IsVoided khi ca còn Open (BR-M10-069).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F08_nop-ket-va-chi-tien-mat-trong-ca.md (bảng Trường dữ liệu); BR-M10-066, 067, 068, 069, 079, 080, 081, 103. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Không có ràng buộc duy nhất. Enum: EShiftCashMovementType (Type), EShiftCashApprovalStatus (ApprovalStatus, cột cho phép trống). Trạng thái khoản theo luồng 3 suy từ hai cột: IsVoided = 1 là KT.DaHuy; ngược lại ApprovalStatus trống là KT.HieuLuc, 0 là KT.ChoXacNhan, 1 là KT.DaXacNhan, 2 là KT.BiTuChoi.
-- Không có Status bit (SRS dùng IsVoided và ApprovalStatus). CreatedUser = chủ ca ghi; UpdatedDate, UpdatedUser = thời điểm và người HUỶ khoản. Ca Closed bất biến (BR-M10-005). RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftCashMovement_Type, CK_ShiftCashMovement_ApprovalStatus, CK_ShiftCashMovement_Amount, CK_ShiftCashMovement_Reason, CK_ShiftCashMovement_Recipient, CK_ShiftCashMovement_Void, CK_ShiftCashMovement_Decision; DF_ShiftCashMovement_IsVoided; hai chỉ mục thường IX_ShiftCashMovement_*.
CREATE TABLE dbo.ShiftCashMovement (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của ca (A-10); bất biến (BR-M10-001)
    ShiftId                       int             NOT NULL, -- ca Open của chủ ca lúc ghi (BR-M10-066)
    Type                          tinyint         NOT NULL, -- EShiftCashMovementType: 0 NopKet (Nộp két), 1 ChiTienMat (Chi tiền mặt)
    Amount                        decimal(15,2)   NOT NULL, -- số nguyên từ 1, tối đa 13 chữ số (BR-M10-067)
    Reason                        nvarchar(500)   NOT NULL, -- từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối (BR-M10-067, BR-M10-103)
    Recipient                     nvarchar(200)   NULL,     -- người nhận, CHỈ khoản Nộp két (BR-M10-066); khoản Chi không có
    IsVoided                      bit             NOT NULL CONSTRAINT DF_ShiftCashMovement_IsVoided DEFAULT (0), -- 1 = đã huỷ: không tính vào TotalDrop, TotalPayout (BR-M10-069)
    VoidReason                    nvarchar(500)   NULL,     -- bắt buộc khi IsVoided = 1 (BR-M10-069)
    ApprovalStatus                tinyint         NULL,     -- EShiftCashApprovalStatus: trống = không cần xác nhận (Nộp két, Chi không vượt hạn mức CF-19); 0 Pending (chờ xác nhận), 1 Confirmed (đã xác nhận), 2 Rejected (bị từ chối); chỉ khoản Chi (BR-M10-079)
    DecidedByUserId               int             NULL,     -- người thứ hai xác nhận hoặc từ chối, khác CreatedUser (BR-M10-080)
    DecidedAt                     datetime2       NULL,     -- giờ Việt Nam UTC+7
    DecidedBusinessDate           date            NULL,     -- ngày hệ thống lúc xác nhận / từ chối, đi cùng DecidedAt; CHỈ để hiển thị; trống = khoản cũ hoặc chưa quyết định (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    DecisionNote                  nvarchar(500)   NULL,     -- bắt buộc khi xác nhận hoặc từ chối (BR-M10-080)
    CreatedDate                   datetime2       NOT NULL, -- giờ máy chủ lúc ghi, giờ Việt Nam UTC+7
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc ghi khoản (VW-01), CHỈ để hiển thị «ngày hệ thống + giờ»; trống = khoản cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong.sql, decisions #43)
    CreatedUser                   int             NOT NULL, -- chủ ca (BR-M10-066)
    UpdatedDate                   datetime2       NULL,     -- thời điểm huỷ khoản
    VoidedBusinessDate            date            NULL,     -- ngày hệ thống lúc huỷ khoản, đi cùng UpdatedDate khi IsVoided; CHỈ để hiển thị; trống = khoản cũ hoặc chưa huỷ (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    UpdatedUser                   int             NULL,     -- người huỷ khoản
    CONSTRAINT PK_ShiftCashMovement PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftCashMovement_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_ShiftCashMovement_ApprovalStatus CHECK (ApprovalStatus IS NULL OR (ApprovalStatus IN (0, 1, 2) AND Type = 1)),
    CONSTRAINT CK_ShiftCashMovement_Amount CHECK (Amount >= 1 AND Amount = FLOOR(Amount)),
    CONSTRAINT CK_ShiftCashMovement_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
    CONSTRAINT CK_ShiftCashMovement_Recipient CHECK (Recipient IS NULL OR (Type = 0 AND LEN(LTRIM(RTRIM(Recipient))) > 0)),
    CONSTRAINT CK_ShiftCashMovement_Void CHECK ((IsVoided = 0 AND VoidReason IS NULL) OR (IsVoided = 1 AND VoidReason IS NOT NULL AND LEN(LTRIM(RTRIM(VoidReason))) > 0 AND UpdatedDate IS NOT NULL AND UpdatedUser IS NOT NULL AND ISNULL(ApprovalStatus, 0) <> 2)),
    CONSTRAINT CK_ShiftCashMovement_Decision CHECK ((ISNULL(ApprovalStatus, 0) = 0 AND DecidedByUserId IS NULL AND DecidedAt IS NULL AND DecisionNote IS NULL) OR (ISNULL(ApprovalStatus, 0) IN (1, 2) AND DecidedByUserId IS NOT NULL AND DecidedAt IS NOT NULL AND DecisionNote IS NOT NULL AND LEN(LTRIM(RTRIM(DecisionNote))) > 0 AND DecidedByUserId <> CreatedUser))
);
-- Cột tham chiếu ca (đếm tham chiếu DC-12) và đọc các khoản của một ca để tính TotalDrop, TotalPayout, PendingPayoutCount (LF-M10-01 bước 4, BR-M10-075) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftCashMovement_ShiftId ON dbo.ShiftCashMovement (ShiftId, Type);
-- Danh sách khoản chi chờ xác nhận của khách sạn, phân trang (BR-M10-072) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftCashMovement_HotelId_ApprovalStatus ON dbo.ShiftCashMovement (HotelId, ApprovalStatus);
