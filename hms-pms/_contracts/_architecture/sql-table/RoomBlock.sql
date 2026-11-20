-- RoomBlock — Khoá phòng (MOD-02, F06).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Chỉ thêm và đóng (BR-M02-042, BR-M02-107): không xoá. HotelId sao từ Room lúc ghi, không đổi (BR-M02-047). Có đủ bốn cột kiểm toán (OQ-M02-011, D89).
-- Một phòng KHÔNG có hai khoá cùng Type đang hiệu lực: chỉ mục duy nhất LỌC theo ActualEndDate trống (GAP-34, CMD-05) — đây là ngoại lệ có chủ đích của quy ước "không lọc" ở A-60.
-- EffectiveFrom, EffectiveTo, IsOverdue là cột TÍNH RA, không lưu (BR-M02-044). RequestId (DC-08) lưu ở CommandRequest của nền tảng, không phải cột của RoomBlock (xem Q-53).
CREATE TABLE dbo.RoomBlock (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    RoomId                        int             NOT NULL, -- phòng cùng khách sạn
    Type                          tinyint         NOT NULL, -- ERoomBlockType: 0 OutOfOrder (hỏng tạm thời), 1 OutOfService (ngừng phục vụ dài hạn)
    Reason                        nvarchar(500)   NOT NULL,
    StartDate                     datetime2       NOT NULL, -- nghiệp vụ so sánh theo ngày; không nhỏ hơn ngày hệ thống khi tạo
    PlannedEndDate                datetime2       NULL, -- ngày cuối khoá dự kiến: bắt buộc khi Type 0 (D92), trống khi Type 1
    ActualEndDate                 datetime2       NULL, -- hệ thống ghi khi đóng; trống = đang hiệu lực (BR-M02-043)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_RoomBlock PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomBlock_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_RoomBlock_Reason CHECK (LEN(Reason) > 0 AND Reason = LTRIM(RTRIM(Reason))),
    CONSTRAINT CK_RoomBlock_PlannedEnd CHECK ((Type = 0 AND PlannedEndDate IS NOT NULL AND CAST(PlannedEndDate AS date) >= CAST(StartDate AS date)) OR (Type = 1 AND PlannedEndDate IS NULL)),
    CONSTRAINT CK_RoomBlock_ActualEnd CHECK (ActualEndDate IS NULL OR CAST(ActualEndDate AS date) >= CAST(StartDate AS date))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomBlock_RoomId_Type_Open ON dbo.RoomBlock (RoomId, Type) WHERE ActualEndDate IS NULL;
CREATE NONCLUSTERED INDEX IX_RoomBlock_RoomId ON dbo.RoomBlock (RoomId);
CREATE NONCLUSTERED INDEX IX_RoomBlock_HotelId_StartDate ON dbo.RoomBlock (HotelId, StartDate);
