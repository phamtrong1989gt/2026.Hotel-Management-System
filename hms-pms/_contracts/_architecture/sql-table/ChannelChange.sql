-- ChannelChange — Hàng đợi thay đổi đi lên kênh bán Hotel Link (MOD-16, M16-F04; A-211). Một dòng = "số phòng trống của loại phòng từ đêm DateFrom đến đêm DateTo có thể đã đổi"; KHÔNG mang số phòng trống (job đẩy tính lại tại lúc đẩy, BR-M16-016).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EChannelChangeStatus (enums.md).
-- Khác SRS có chủ đích (A-211): chưa có ChangeKind, ForceAll, RunId (đẩy giá và đồng bộ đầy đủ chưa làm, thêm cột sau); không duy nhất theo SourceEventId (sự kiện chưa có EventId, chờ outbox A-55).
-- Ghi: chỉ THÊM dòng, cùng giao dịch của lệnh nghiệp vụ, chỉ khi Hotel.ChannelSyncEnabled = 1. Không màn hình ghi nên không có cột người tạo. Không khoá ngoại.
CREATE TABLE dbo.ChannelChange (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    RoomTypeId                    int             NOT NULL, -- loại phòng bị ảnh hưởng
    DateFrom                      date            NOT NULL, -- đêm đầu tiên bị ảnh hưởng
    DateTo                        date            NOT NULL, -- đêm cuối cùng bị ảnh hưởng (tính cả)
    SourceEventCode               nvarchar(10)    NOT NULL, -- mã sự kiện EV-nn
    SourceEventId                 nvarchar(50)    NULL, -- mã lần thao tác của lệnh nguồn khi sự kiện có mang
    Status                        tinyint         NOT NULL CONSTRAINT DF_ChannelChange_Status DEFAULT (0), -- EChannelChangeStatus: 0 Pending, 1 InProgress, 2 Done, 3 Failed, 4 Skipped
    Attempts                      int             NOT NULL CONSTRAINT DF_ChannelChange_Attempts DEFAULT (0),
    NextAttemptAt                 datetime2       NOT NULL,
    LeaseUntil                    datetime2       NULL, -- chỉ có khi InProgress
    LastErrorCode                 nvarchar(40)    NULL,
    LastErrorMessage              nvarchar(200)   NULL,
    CreatedDate                   datetime2       NOT NULL,
    UpdatedDate                   datetime2       NULL,
    ProcessedDate                 datetime2       NULL,
    CONSTRAINT PK_ChannelChange PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelChange_Dates CHECK (DateTo >= DateFrom),
    CONSTRAINT CK_ChannelChange_Status CHECK (Status IN (0, 1, 2, 3, 4))
);
CREATE NONCLUSTERED INDEX IX_ChannelChange_HotelId_Status_NextAttemptAt ON dbo.ChannelChange (HotelId, Status, NextAttemptAt);
