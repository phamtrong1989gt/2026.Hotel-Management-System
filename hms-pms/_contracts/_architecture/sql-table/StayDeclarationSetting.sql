-- StayDeclarationSetting — Cấu hình khai báo lưu trú của khách sạn: hạn khai báo và giữ file xuất (CF-04), thời hạn lưu hồ sơ (CF-25), ngưỡng tuổi miễn số giấy tờ (CF-47), bộ chuyển đổi định dạng (MOD-07, F05).
-- Nguồn: doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu); cột khớp mục 2.3 của hợp đồng. Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất HotelId: mỗi khách sạn tối đa một dòng (BR-M07-046). KHÔNG có enum.
-- Chưa có dòng nghĩa là dùng mặc định của CF-04, CF-25, CF-47 và bộ chuyển đổi mặc định; dòng được tạo khi Lưu lần đầu; chỉ tạo hoặc sửa, không có nút xoá (nên không có Status). Có đủ bốn cột kiểm toán. KHÔNG có cột danh sách mã quốc tịch: khách trong nước nhận biết bằng cờ trong nước của quốc tịch (BR-M07-015).
-- Giá trị mặc định (23:00, 08:00, 12, 4, 10, 12) và các khoảng còn [CẦN XÁC NHẬN] chờ pháp chế (OQ-M07-002, PC-2, PC-6, PC-10); DEFAULT ở DB lặp lại cột Mặc định của SRS để dòng tạo thiếu giá trị vẫn đúng theo CF-04, CF-25, CF-47.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-07): kiểu time(0) cho hai giờ trong ngày và CHECK giây bằng 0; CHECK khoảng của năm cột số theo BR-M07-047, BR-M07-091; CK_StayDeclarationSetting_NextDayBeforeCutoff theo BR-M07-092; CK_StayDeclarationSetting_FormatCode (trống luôn là NULL).
CREATE TABLE dbo.StayDeclarationSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất trong bảng, bất biến sau khi tạo (BR-M07-001, BR-M07-046)
    DomesticCutoffTime            time(0)         NOT NULL CONSTRAINT DF_StayDeclarationSetting_DomesticCutoffTime DEFAULT ('23:00'), -- giờ hạn trong ngày của khách Việt Nam, giờ và phút 00:00..23:59 (BR-M07-047, CF-04)
    DomesticNextDayDeadlineTime   time(0)         NOT NULL CONSTRAINT DF_StayDeclarationSetting_DomesticNextDayDeadlineTime DEFAULT ('08:00'), -- giờ hạn sáng hôm sau của khách Việt Nam đến sau giờ hạn trong ngày; PHẢI sớm hơn DomesticCutoffTime (BR-M07-047, BR-M07-092)
    ForeignDeadlineHours          int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_ForeignDeadlineHours DEFAULT (12), -- số giờ kể từ lúc nhận phòng của khách nước ngoài: 1..72 (BR-M07-047)
    ExportFileRetentionHours      int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_ExportFileRetentionHours DEFAULT (4), -- số giờ giữ file xuất: 1..24; đổi chỉ áp cho lô tạo sau (BR-M07-047, BR-M07-048)
    RecordRetentionYears          int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_RecordRetentionYears DEFAULT (10), -- CF-25: số năm lưu hồ sơ, 1..30 (BR-M07-047, BR-M07-054, BR-M07-067)
    NoIdAgeThreshold              int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_NoIdAgeThreshold DEFAULT (12), -- CF-47: ngưỡng tuổi miễn số giấy tờ khi khách tick Không có giấy tờ, 0..18; 0 = không miễn khách nào (BR-M07-091, BR-M07-094)
    FormatCode                    nvarchar(50)    NULL,     -- mã bộ chuyển đổi định dạng file xuất đã cài; NULL = bộ chuyển đổi mặc định chạy thử (BR-M07-093); danh sách mã do máy chủ kiểm, KHÔNG CHECK miền
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_StayDeclarationSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StayDeclarationSetting_DomesticCutoffTime CHECK (DATEPART(SECOND, DomesticCutoffTime) = 0),
    CONSTRAINT CK_StayDeclarationSetting_DomesticNextDayDeadlineTime CHECK (DATEPART(SECOND, DomesticNextDayDeadlineTime) = 0),
    CONSTRAINT CK_StayDeclarationSetting_NextDayBeforeCutoff CHECK (DomesticNextDayDeadlineTime < DomesticCutoffTime), -- BR-M07-092 (D89, CF-04)
    CONSTRAINT CK_StayDeclarationSetting_ForeignDeadlineHours CHECK (ForeignDeadlineHours BETWEEN 1 AND 72),
    CONSTRAINT CK_StayDeclarationSetting_ExportFileRetentionHours CHECK (ExportFileRetentionHours BETWEEN 1 AND 24),
    CONSTRAINT CK_StayDeclarationSetting_RecordRetentionYears CHECK (RecordRetentionYears BETWEEN 1 AND 30),
    CONSTRAINT CK_StayDeclarationSetting_NoIdAgeThreshold CHECK (NoIdAgeThreshold BETWEEN 0 AND 18),
    CONSTRAINT CK_StayDeclarationSetting_FormatCode CHECK (FormatCode IS NULL OR (LEN(FormatCode) > 0 AND FormatCode = LTRIM(RTRIM(FormatCode))))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StayDeclarationSetting_HotelId ON dbo.StayDeclarationSetting (HotelId); -- mỗi khách sạn tối đa một dòng (BR-M07-046)
