-- Hotel — Khách sạn (MOD-02, F01).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có HotelId, KHÔNG có cột múi giờ, KHÔNG có thao tác xoá (GAP-35). Code = mã Department (hiển thị / nhập liệu); khách sạn ↔ đơn vị nối bằng `DepartmentMappingId` = `adm.Department.Id`, không khoá ngoại (A-83, thay A-57 mục 1); HotelId của request SUY từ đây; Code và Name duy nhất toàn hệ thống, vĩnh viễn (BR-M02-005..008).
-- Tham số vận hành (13 cột): khoảng giá trị còn [CẦN XÁC NHẬN] (OQ-M02-027, OQ-M02-037, OQ-M02-035) nên KHÔNG đặt CHECK khoảng ở DB; máy chủ kiểm (BR-M02-091, BR-M02-093, BR-M02-151). Khoảng theo SRS ghi cạnh từng cột.
-- Cột "trống đọc là X" theo SRS (CR-01) cho phép NULL và có DEFAULT; DefaultTaxRate / DefaultServiceCharge do mã đặt khi tạo khách sạn (10 và 5), nên không có DEFAULT ở DB.
CREATE TABLE dbo.Hotel (
    Id                            int             IDENTITY(1,1) NOT NULL,
    Code                          nvarchar(50)    NOT NULL, -- = mã Department (A-57)
    DepartmentMappingId           int             NOT NULL, -- Id của Department ở lõi (adm.Department.Id), KHÔNG khoá ngoại; mỗi đơn vị gắn đúng một khách sạn; HotelId của request suy từ cột này (A-83)
    Name                          nvarchar(200)   NOT NULL,
    TaxCode                       nvarchar(50)    NOT NULL,
    Address                       nvarchar(1000)  NULL,
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Fax                           nvarchar(100)   NULL,
    CompanyName                   nvarchar(200)   NULL,
    CompanyReportTitle1           nvarchar(200)   NULL,
    CompanyReportTitle2           nvarchar(200)   NULL,
    Logo                          nvarchar(200)   NULL, -- CŨ (đường dẫn tệp): form KHÔNG còn nhập, giữ nguyên giá trị đã có để hợp đồng API cũ vẫn đọc được; ảnh logo mới nằm ở LogoImage (OQ-M02-009 đóng 2026-12-21)
    LogoImage                     nvarchar(max)   NULL, -- ảnh logo nhúng `data:image/png;base64,…` hoặc `data:image/jpeg;base64,…` (≤ 100.000 ký tự ≈ 75 KB; chữ ký tệp PNG / JPEG khớp loại); trống = không có logo. Máy chủ kiểm khi lưu (R-02-01-9), KHÔNG CHECK ở DB. Danh sách KHÔNG đọc cột này. Thêm bằng scripts/sql/2026-12-21_hotel-logo-image.sql (dev chốt 2026-12-21)
    SettingCheckInTime            varchar(10)     NOT NULL, -- HH:mm 24 giờ, giờ chuẩn nhận phòng (CF-07), không có mặc định
    SettingCheckOutTime           varchar(10)     NOT NULL, -- HH:mm 24 giờ, giờ chuẩn trả phòng (CF-07), không có mặc định
    MinutesBlock                  int             NOT NULL CONSTRAINT DF_Hotel_MinutesBlock DEFAULT (10), -- phút ân hạn 0..60 (BR-M02-018)
    MaxRoomsPerReservation        int             NOT NULL CONSTRAINT DF_Hotel_MaxRoomsPerReservation DEFAULT (100), -- CF-10: 1..500
    BatchChunkSize                int             NOT NULL CONSTRAINT DF_Hotel_BatchChunkSize DEFAULT (50), -- CF-11: 10..100
    GateCheckTimeoutSeconds       int             NOT NULL CONSTRAINT DF_Hotel_GateCheckTimeoutSeconds DEFAULT (15), -- CF-12: 5..120 giây
    GuestImportFileRetentionHours int             NOT NULL CONSTRAINT DF_Hotel_GuestImportFileRetentionHours DEFAULT (24), -- CF-15: 1..72 giờ
    OverbookingLimit              int             NULL, -- CF-16: 0..9999; trống = không giới hạn, 0 = không cho đặt vượt tồn
    CleaningBufferMinutes         int             NOT NULL CONSTRAINT DF_Hotel_CleaningBufferMinutes DEFAULT (0), -- CF-17: 0..240 phút
    ResetHousekeepingOnDayClose   bit             NOT NULL CONSTRAINT DF_Hotel_ResetHousekeepingOnDayClose DEFAULT (1), -- CF-27: mặc định Bật (D93)
    CompensationRequiresComplaint bit             NULL CONSTRAINT DF_Hotel_CompensationRequiresComplaint DEFAULT (0), -- CF-29: trống đọc là Tắt
    ReopenDayWithinHours          int             NULL CONSTRAINT DF_Hotel_ReopenDayWithinHours DEFAULT (0), -- CF-30: 0..8760 giờ; 0 = không cho Mở lại ngày; trống = không giới hạn
    GateRunTimeoutSeconds         int             NULL CONSTRAINT DF_Hotel_GateRunTimeoutSeconds DEFAULT (60), -- CF-31: 5..295 giây, không nhỏ hơn CF-12; trống đọc là 60
    DataScanMaxDays               int             NULL CONSTRAINT DF_Hotel_DataScanMaxDays DEFAULT (31), -- CF-32: 1..366 ngày; trống đọc là 31
    CheckInUndoWithinMinutes      int             NULL CONSTRAINT DF_Hotel_CheckInUndoWithinMinutes DEFAULT (15), -- CF-48: 1..1440 phút; trống đọc là 15
    BookingTerms                  nvarchar(2000)  NULL, -- CF-49: trống = không in
    ReservationRetentionYears     int             NULL CONSTRAINT DF_Hotel_ReservationRetentionYears DEFAULT (10), -- CF-28: 1..50 năm; trống đọc là 10 (BR-M02-155)
    ChannelSyncEnabled            bit             NULL CONSTRAINT DF_Hotel_ChannelSyncEnabled DEFAULT (0), -- CF-33: chỉ đổi bằng M02-F01-SETTING_EDIT; trống đọc là Tắt
    ChannelSyncChangedAt          datetime2       NULL, -- giờ Việt Nam của lần đổi ChannelSyncEnabled gần nhất; hệ thống ghi
    DefaultServiceCharge          decimal(5,3)    NULL, -- CF-42: phần trăm 0..100; thuộc mức Sử dụng của TaxAndServiceCharge cùng khách sạn (BR-M02-136)
    DefaultTaxRate                decimal(5,3)    NULL, -- CF-42: chỉ 0, 5, 8, 10 (D92, BR-M02-163)
    Status                        bit             NOT NULL CONSTRAINT DF_Hotel_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Hotel PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Hotel_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Hotel_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Hotel_CheckInTime CHECK (SettingCheckInTime LIKE '[0-2][0-9]:[0-5][0-9]' AND LEFT(SettingCheckInTime, 2) <= '23'),
    CONSTRAINT CK_Hotel_CheckOutTime CHECK (SettingCheckOutTime LIKE '[0-2][0-9]:[0-5][0-9]' AND LEFT(SettingCheckOutTime, 2) <= '23'),
    CONSTRAINT CK_Hotel_MinutesBlock CHECK (MinutesBlock BETWEEN 0 AND 60),
    CONSTRAINT CK_Hotel_DefaultTaxRate CHECK (DefaultTaxRate IS NULL OR DefaultTaxRate IN (0, 5, 8, 10)),
    CONSTRAINT CK_Hotel_DefaultServiceCharge CHECK (DefaultServiceCharge IS NULL OR DefaultServiceCharge BETWEEN 0 AND 100)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Hotel_Code ON dbo.Hotel (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Hotel_DepartmentMappingId ON dbo.Hotel (DepartmentMappingId);
CREATE UNIQUE NONCLUSTERED INDEX UX_Hotel_Name ON dbo.Hotel (Name);
