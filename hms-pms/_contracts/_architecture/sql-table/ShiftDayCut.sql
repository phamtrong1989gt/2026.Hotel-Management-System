-- ShiftDayCut — Mốc đóng ngày hoặc mở lại ngày ghi vào ca đang mở: dòng ghi khi MOD-10 nhận sự kiện EV-10 (Đóng ngày) và EV-11 (Mở lại ngày) (MOD-10, F07; luồng 3 K36). CHỈ GHI THÊM: không sửa, không xoá (INV-01).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F07_kiem-tra-ca-cho-cong-chan-moc-dong-ngay.md (bảng Trường dữ liệu); BR-M10-060, 061, 099, 105. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: (HotelId, NightAuditLogId) và EventId (chống xử lý lặp một sự kiện, BR-M10-061) — cả hai là chỉ mục DUY NHẤT (UX_ShiftDayCut_HotelId_NightAuditLogId, UX_ShiftDayCut_EventId). Enum: ENightAuditAction dùng chung với nhật ký đóng ngày của MOD-11, chỉ nhận 0 Close, 1 Reopen (không nhận 2 SetDate).
-- Biến thể audit theo SRS: CHỈ CreatedDate; người thực hiện nằm ở CutByUserId (thay CreatedUser, cùng cách nhật ký đóng ngày dùng UserId); KHÔNG có UpdatedDate, UpdatedUser, Status. NightAuditLogId là mã dòng nhật ký đóng ngày do MOD-11 giữ (tham chiếu mềm, không khoá ngoại). BusinessDate và CutByUserId trống được khi phong bì thiếu (BR-M10-105).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): kiểu varchar(64) của EventId; CK_ShiftDayCut_Action, CK_ShiftDayCut_EventId; chỉ mục thường IX_ShiftDayCut_HotelId_CutAt.
CREATE TABLE dbo.ShiftDayCut (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn, lấy từ phong bì sự kiện (DC-10, BR-M10-061)
    NightAuditLogId               int             NOT NULL, -- mã dòng nhật ký đóng ngày của MOD-11 (mã đối tượng của phong bì); không khoá ngoại
    Action                        tinyint         NOT NULL, -- ENightAuditAction: 0 Close (từ EV-10), 1 Reopen (từ EV-11)
    BusinessDate                  date            NULL,     -- ngày vừa đóng (EV-10) hoặc ngày được mở lại (EV-11); trống khi payload thiếu (BR-M10-105)
    CutAt                         datetime2       NOT NULL, -- thời điểm của phong bì sự kiện, giờ Việt Nam UTC+7
    CutByUserId                   int             NULL,     -- người đóng ngày hoặc mở lại ngày (mã người dùng của core); trống khi phong bì thiếu (BR-M10-105)
    EventId                       varchar(64)     NOT NULL, -- EventId của phong bì (DC-10); duy nhất, gặp lại thì bỏ qua
    CreatedDate                   datetime2       NOT NULL, -- thời điểm MOD-10 ghi dòng
    CONSTRAINT PK_ShiftDayCut PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftDayCut_Action CHECK (Action IN (0, 1)),
    CONSTRAINT CK_ShiftDayCut_EventId CHECK (LEN(LTRIM(RTRIM(EventId))) > 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftDayCut_HotelId_NightAuditLogId ON dbo.ShiftDayCut (HotelId, NightAuditLogId);
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftDayCut_EventId ON dbo.ShiftDayCut (EventId);
-- Bảng "Mốc đóng ngày trong ca" và nhật ký mốc lọc theo khoảng CutAt của khách sạn (BR-M10-047, BR-M10-099) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftDayCut_HotelId_CutAt ON dbo.ShiftDayCut (HotelId, CutAt);
