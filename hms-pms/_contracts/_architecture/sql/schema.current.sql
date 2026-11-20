/* =====================================================================
   schema.current.sql — Property Management System: SCHEMA HIEN HANH cua 39 bang nghiep vu (schema dbo)
   TEP SINH TU DONG tu _contracts/_architecture/sql-table/<Bang>.sql bang scripts/sql-table/build-install-script.mjs — KHONG sua tay; sua tep bang roi chay lai.
   - KHONG tao FOREIGN KEY (khoa ngoai ngam dinh). Chay MOT LAN tren DB MOI, collation khuyen nghi Vietnamese_100_CI_AS:
       sqlcmd -S <server> -d <db> -E -C -I -b -f 65001 -i schema.current.sql
   - Toan bo DDL nam trong MOT transaction voi XACT_ABORT ON.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
-- Guard: chi chay 1 lan. Da co bang thi dung han.
IF OBJECT_ID(N'dbo.SeedLedger', N'U') IS NOT NULL OR OBJECT_ID(N'dbo.GuestClass', N'U') IS NOT NULL
BEGIN
    RAISERROR(N'Schema Property Management System da ton tai: dung. Thay doi ve sau viet script migration rieng.', 16, 1);
    SET NOEXEC ON;
END;
IF CONVERT(sysname, DATABASEPROPERTYEX(DB_NAME(), 'Collation')) NOT LIKE N'Vietnamese%'
    PRINT N'Canh bao: collation DB khong phai Vietnamese_100_*.';
GO
BEGIN TRANSACTION;

-- SeedLedger — sổ dữ liệu khởi tạo đã nạp (MOD-01, BR-M01-049). Bảng NỘI BỘ: không màn hình, không khung nhìn, không HotelId, không bốn cột kiểm toán.
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md. Ghi một dòng cho MỖI dòng khởi tạo đã nạp (cùng giao dịch với bản ghi); dòng đã có KHÔNG bao giờ nạp lại, dù bản ghi đã bị xoá hoặc đổi Code và Name.
-- CatalogTable: chỉ bốn danh mục có dữ liệu khởi tạo ở PMS (Nationality do SSO đồng bộ nên KHÔNG nạp và không có dòng ở đây — A-58).
-- Khoá chính (CatalogTable, SeedKey) so sánh KHÔNG phân biệt hoa thường theo collation CSDL (BR-M01-049, INV-10).
CREATE TABLE dbo.SeedLedger (
    CatalogTable  nvarchar(50)   NOT NULL,
    SeedKey       nvarchar(50)   NOT NULL,   -- Code của dòng khởi tạo
    SeededAt      datetime2      NOT NULL,
    CONSTRAINT PK_SeedLedger PRIMARY KEY CLUSTERED (CatalogTable, SeedKey),
    CONSTRAINT CK_SeedLedger_CatalogTable CHECK (CatalogTable IN (N'GuestClass', N'Unit', N'BookingStatus', N'Payment'))
);

-- Dòng sổ của MỌI dòng dữ liệu khởi tạo đã nạp ở các tệp GuestClass, Unit, BookingStatus, Payment (BR-M01-049). Chỉ ghi vào bảng này nên không phụ thuộc tệp bảng khác.
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'THUONG', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'VIP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'VVIP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'CAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'CHAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'LON', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'DEM', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'GIO', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'PHAN', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'TRUC_TIEP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'DIEN_THOAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'WEBSITE', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'OTA', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'TIEN_MAT', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'CHUYEN_KHOAN', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'THE', DATEADD(HOUR, 7, SYSUTCDATETIME()));

-- GuestClass — Hạng khách (MOD-01, M01-F02). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.GuestClass (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Note          nvarchar(2000) NULL,   -- BR-M01-019
    IsHighlighted bit            NOT NULL CONSTRAINT DF_GuestClass_IsHighlighted DEFAULT (0),   -- cờ nổi bật, công bố qua VW-10 (BR-M01-021)
    Status        bit            NOT NULL CONSTRAINT DF_GuestClass_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_GuestClass PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_GuestClass_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_GuestClass_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_Code ON dbo.GuestClass (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_Name ON dbo.GuestClass (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): ba hạng, BR-M01-046.
-- Mỗi dòng nạp MỘT lần; dòng SeedLedger tương ứng ghi ở SeedLedger.sql (cùng script cài đặt, cùng giao dịch; tệp bảng không tham chiếu tệp khác để ghép được theo thứ tự bất kỳ). Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.GuestClass (Code, Name, IsHighlighted, Status, CreatedDate, CreatedUser) VALUES (N'THUONG', N'Thường', 0, 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.GuestClass (Code, Name, IsHighlighted, Status, CreatedDate, CreatedUser) VALUES (N'VIP', N'VIP', 1, 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.GuestClass (Code, Name, IsHighlighted, Status, CreatedDate, CreatedUser) VALUES (N'VVIP', N'VVIP', 1, 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);

-- Unit — Đơn vị tính (MOD-01, M01-F03). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.Unit (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(100)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_Unit_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_Unit PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Unit_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Unit_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_Code ON dbo.Unit (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_Name ON dbo.Unit (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): sáu đơn vị.
-- Mỗi dòng nạp MỘT lần; dòng SeedLedger tương ứng ghi ở SeedLedger.sql (cùng script cài đặt, cùng giao dịch; tệp bảng không tham chiếu tệp khác để ghép được theo thứ tự bất kỳ). Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'CAI', N'Cái', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'CHAI', N'Chai', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'LON', N'Lon', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'DEM', N'Đêm', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'GIO', N'Giờ', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'PHAN', N'Phần', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);

-- BookingStatus — Nguồn đặt phòng (nhãn tham khảo, không điều khiển logic, BR-M01-024) (MOD-01, M01-F04). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.BookingStatus (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_BookingStatus_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_BookingStatus PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_BookingStatus_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_BookingStatus_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_Code ON dbo.BookingStatus (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_Name ON dbo.BookingStatus (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): bốn nguồn.
-- Mỗi dòng nạp MỘT lần; dòng SeedLedger tương ứng ghi ở SeedLedger.sql (cùng script cài đặt, cùng giao dịch; tệp bảng không tham chiếu tệp khác để ghép được theo thứ tự bất kỳ). Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'TRUC_TIEP', N'Trực tiếp', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'DIEN_THOAI', N'Điện thoại', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'WEBSITE', N'Website', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'OTA', N'OTA', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);

-- AdvancedNote — Ghi chú nâng cao (MOD-01, M01-F05). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.AdvancedNote (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Type          tinyint        NULL,   -- EAdvancedNoteType (enums.md): trống; 0 GuestFacing; 1 InternalOnly (BR-M01-026)
    Status        bit            NOT NULL CONSTRAINT DF_AdvancedNote_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_AdvancedNote PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_AdvancedNote_Type CHECK (Type IS NULL OR Type IN (0, 1)),
    CONSTRAINT CK_AdvancedNote_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_AdvancedNote_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_Code ON dbo.AdvancedNote (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_Name ON dbo.AdvancedNote (Name);

-- Không có dữ liệu khởi tạo (quản trị viên tự tạo).

-- ComplaintCategory — Loại khiếu nại (MOD-01, M01-F06). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.ComplaintCategory (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_ComplaintCategory_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_ComplaintCategory PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ComplaintCategory_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_ComplaintCategory_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_Code ON dbo.ComplaintCategory (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_Name ON dbo.ComplaintCategory (Name);

-- Không có dữ liệu khởi tạo (BR-M01-041: chưa có loại Sử dụng thì MOD-13 chưa ghi được khiếu nại).

-- Payment — Hình thức thanh toán (nhãn tham khảo, D15, BR-M01-029) (MOD-01, M01-F07). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F07_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.Payment (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_Payment_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_Payment PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Payment_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Payment_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_Code ON dbo.Payment (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_Name ON dbo.Payment (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): ba hình thức.
-- Mỗi dòng nạp MỘT lần; dòng SeedLedger tương ứng ghi ở SeedLedger.sql (cùng script cài đặt, cùng giao dịch; tệp bảng không tham chiếu tệp khác để ghép được theo thứ tự bất kỳ). Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.Payment (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'TIEN_MAT', N'Tiền mặt', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Payment (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'CHUYEN_KHOAN', N'Chuyển khoản', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Payment (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'THE', N'Thẻ', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);

-- Hotel — Khách sạn (MOD-02, F01).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có HotelId, KHÔNG có cột múi giờ, KHÔNG có thao tác xoá (GAP-35). Code = mã Department của lõi, nối bằng MÃ, không khoá ngoại (A-56, A-57); Code và Name duy nhất toàn hệ thống, vĩnh viễn (BR-M02-005..008).
-- Tham số vận hành (13 cột): khoảng giá trị còn [CẦN XÁC NHẬN] (OQ-M02-027, OQ-M02-037, OQ-M02-035) nên KHÔNG đặt CHECK khoảng ở DB; máy chủ kiểm (BR-M02-091, BR-M02-093, BR-M02-151). Khoảng theo SRS ghi cạnh từng cột.
-- Cột "trống đọc là X" theo SRS (CR-01) cho phép NULL và có DEFAULT; DefaultTaxRate / DefaultServiceCharge do mã đặt khi tạo khách sạn (10 và 5), nên không có DEFAULT ở DB.
CREATE TABLE dbo.Hotel (
    Id                            int             IDENTITY(1,1) NOT NULL,
    Code                          nvarchar(50)    NOT NULL, -- = mã Department (A-57)
    Name                          nvarchar(200)   NOT NULL,
    TaxCode                       nvarchar(50)    NOT NULL,
    Address                       nvarchar(1000)  NULL,
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Fax                           nvarchar(100)   NULL,
    CompanyName                   nvarchar(200)   NULL,
    CompanyReportTitle1           nvarchar(200)   NULL,
    CompanyReportTitle2           nvarchar(200)   NULL,
    Logo                          nvarchar(200)   NULL, -- cách tải lên: OQ-M02-009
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
CREATE UNIQUE NONCLUSTERED INDEX UX_Hotel_Name ON dbo.Hotel (Name);

-- Zone — Khu vực (MOD-02, F02).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name). Type: EZoneType (enums.md); chỉ Type 0 (Hotel) hiện trên sơ đồ phòng.
CREATE TABLE dbo.Zone (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Type                          tinyint         NOT NULL CONSTRAINT DF_Zone_Type DEFAULT (3), -- EZoneType: 0 Hotel, 1 Kitchen, 2 SPA, 3 Other
    Status                        bit             NOT NULL CONSTRAINT DF_Zone_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Zone PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Zone_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Zone_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Zone_Type CHECK (Type IN (0, 1, 2, 3))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Code ON dbo.Zone (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Name ON dbo.Zone (HotelId, Name);

-- Floor — Tầng (MOD-02, F03).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Name duy nhất theo (HotelId, ZoneId) (INV-10, BR-M02-095); Code duy nhất theo HotelId (OQ-M02-028). Không có Type. ZoneId cùng HotelId (kiểm ở máy chủ, BR-M02-003).
CREATE TABLE dbo.Floor (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ZoneId                        int             NOT NULL, -- tham chiếu Zone cùng khách sạn (không khoá ngoại)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    [Order]                       int             NOT NULL, -- 0..9999, không bắt buộc duy nhất
    Status                        bit             NOT NULL CONSTRAINT DF_Floor_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Floor PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Floor_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Floor_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Floor_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_Code ON dbo.Floor (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_ZoneId_Name ON dbo.Floor (HotelId, ZoneId, Name);
CREATE NONCLUSTERED INDEX IX_Floor_ZoneId ON dbo.Floor (ZoneId);

-- RoomType — Loại phòng (MOD-02, F04).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Không có cột mã loại phòng của kênh bán: ánh xạ nằm ở bảng riêng của module kết nối kênh bán (D54, OQ-M02-039).
CREATE TABLE dbo.RoomType (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    GuestNumber                   int             NOT NULL CONSTRAINT DF_RoomType_GuestNumber DEFAULT (2), -- sức chứa mặc định 1..20 (BR-M02-030)
    [Order]                       int             NOT NULL, -- 0..9999
    Status                        bit             NOT NULL CONSTRAINT DF_RoomType_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_RoomType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_RoomType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_RoomType_GuestNumber CHECK (GuestNumber BETWEEN 1 AND 20),
    CONSTRAINT CK_RoomType_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Code ON dbo.RoomType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Name ON dbo.RoomType (HotelId, Name);

-- Room — Phòng (MOD-02, F05).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có Name (BR-M02-006 không áp dụng). Code là số phòng, duy nhất theo (HotelId, Code), vĩnh viễn.
-- HousekeepingStatus, HousekeepingNote, HousekeepingUpdatedAt do MOD-05 ghi sau khi tạo phòng (BR-M02-035); MOD-02 chỉ đặt 0 khi tạo. EHousekeepingStatus (enums.md). Được Complaint.RoomId tham chiếu (BR-M02-159).
CREATE TABLE dbo.Room (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ZoneId                        int             NOT NULL, -- khu vực Type 0 (Hotel), cùng khách sạn
    FloorId                       int             NOT NULL, -- tầng thuộc ZoneId
    RoomTypeId                    int             NOT NULL, -- loại phòng cùng khách sạn
    Code                          nvarchar(50)    NOT NULL,
    HousekeepingStatus            tinyint         NOT NULL CONSTRAINT DF_Room_HousekeepingStatus DEFAULT (0), -- EHousekeepingStatus: 0 Dirty, 1 Cleaning, 2 Clean, 3 Inspected, 4 DoNotDisturb
    HousekeepingNote              nvarchar(500)   NULL,
    HousekeepingUpdatedAt         datetime2       NULL, -- thời điểm cập nhật buồng phòng gần nhất (MOD-05 ghi), công bố qua VW-07
    [Order]                       int             NOT NULL, -- 0..9999
    Status                        bit             NOT NULL CONSTRAINT DF_Room_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Room PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Room_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Room_HousekeepingStatus CHECK (HousekeepingStatus BETWEEN 0 AND 4),
    CONSTRAINT CK_Room_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Room_HotelId_Code ON dbo.Room (HotelId, Code);
CREATE NONCLUSTERED INDEX IX_Room_ZoneId ON dbo.Room (ZoneId);
CREATE NONCLUSTERED INDEX IX_Room_FloorId ON dbo.Room (FloorId);
CREATE NONCLUSTERED INDEX IX_Room_RoomTypeId ON dbo.Room (RoomTypeId);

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

-- RoomConnection — Phòng thông nhau (MOD-02, F07).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F07_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần, không định hướng: KHÔNG có Id, HotelId, cột kiểm toán (BR-M02-013). Mỗi cặp một dòng, ghi cặp có RoomId nhỏ hơn đứng trước (BR-M02-049); CHECK chặn cả cặp ngược lẫn tự nối với chính mình (BR-M02-050, INV-16).
-- Hai phòng cùng khách sạn: máy chủ kiểm (BR-M02-003). Xoá phòng thì xoá các dòng của nó (BR-M02-011).
CREATE TABLE dbo.RoomConnection (
    RoomId                        int             NOT NULL,
    ConnectedRoomId               int             NOT NULL,
    CONSTRAINT PK_RoomConnection PRIMARY KEY CLUSTERED (RoomId, ConnectedRoomId),
    CONSTRAINT CK_RoomConnection_Order CHECK (RoomId < ConnectedRoomId)
);
CREATE NONCLUSTERED INDEX IX_RoomConnection_ConnectedRoomId ON dbo.RoomConnection (ConnectedRoomId);

-- RoomAdvancedNote — Ghi chú nâng cao gắn phòng (MOD-02, F08).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F08_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần: KHÔNG có Id, HotelId, cột kiểm toán (BR-M02-013). AdvancedNoteId thuộc bảng AdvancedNote của MOD-01; chỉ nhãn Sử dụng được gán (BR-M02-053). Công bố qua VW-07.
CREATE TABLE dbo.RoomAdvancedNote (
    RoomId                        int             NOT NULL,
    AdvancedNoteId                int             NOT NULL,
    CONSTRAINT PK_RoomAdvancedNote PRIMARY KEY CLUSTERED (RoomId, AdvancedNoteId)
);
CREATE NONCLUSTERED INDEX IX_RoomAdvancedNote_AdvancedNoteId ON dbo.RoomAdvancedNote (AdvancedNoteId);

-- ServiceType — Loại dịch vụ (MOD-02, F09).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F09_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Nature: EServiceNature; PaymentKind: EPaymentKind, chỉ có khi Nature = 1 (Payment), trống khi Nature = 0 (BR-M02-057, BR-M02-058).
CREATE TABLE dbo.ServiceType (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Nature                        tinyint         NOT NULL, -- EServiceNature: 0 Revenue (dịch vụ khách dùng), 1 Payment (thanh toán)
    RequireRoom                   bit             NOT NULL, -- điền sẵn false khi Nature = 1
    PaymentKind                   tinyint         NULL, -- EPaymentKind: 0 Payment, 1 Deposit, 2 Refund, 3 Receivable
    Status                        bit             NOT NULL CONSTRAINT DF_ServiceType_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ServiceType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ServiceType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_ServiceType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_ServiceType_Nature CHECK (Nature IN (0, 1)),
    CONSTRAINT CK_ServiceType_PaymentKind CHECK ((Nature = 1 AND PaymentKind IN (0, 1, 2, 3)) OR (Nature = 0 AND PaymentKind IS NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Code ON dbo.ServiceType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Name ON dbo.ServiceType (HotelId, Name);

-- Service — Dịch vụ (MOD-02, F10).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F10_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có cờ dùng kho (chuyển sang Product.UseWarehouse, BR-M02-068). Dịch vụ thuộc loại Nature 1 (Payment): UnitId trống, Price, TaxRate, ServiceCharge = 0, IsNET, IsAllowEditPrice, IsDiscountTrans = false (BR-M02-154) — ràng buộc theo loại cha do máy chủ kiểm (cần đọc ServiceType).
-- IsCash không có mặc định (D92, BR-M02-162): nhập bắt buộc khi thêm. TaxRate chỉ 0, 5, 8, 10 (D92, BR-M02-163). WarehouseId trống = Kho chính (BR-M02-166). ValidFrom / ValidTo chỉ cho dịch vụ giảm giá (BR-M02-165).
CREATE TABLE dbo.Service (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ServiceTypeId                 int             NOT NULL, -- loại dịch vụ cùng khách sạn; không đổi khi sửa
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    UnitId                        int             NULL, -- tham chiếu Unit của MOD-01; trống ở dịch vụ Nature 1
    Price                         decimal(15,2)   NOT NULL CONSTRAINT DF_Service_Price DEFAULT (0), -- giá niêm yết 0..9,999,999,999,999
    TaxRate                       decimal(5,2)    NOT NULL CONSTRAINT DF_Service_TaxRate DEFAULT (0), -- 0, 5, 8, 10
    ServiceCharge                 decimal(5,2)    NOT NULL CONSTRAINT DF_Service_ServiceCharge DEFAULT (0), -- 0..100
    IsNET                         bit             NOT NULL CONSTRAINT DF_Service_IsNET DEFAULT (0), -- true = giá nhập đã gồm thuế và phí
    BillType                      tinyint         NOT NULL CONSTRAINT DF_Service_BillType DEFAULT (0), -- EBillType: 0 Default, 1 BillItems (ghi theo từng sản phẩm)
    IsAllowEditPrice              bit             NOT NULL CONSTRAINT DF_Service_IsAllowEditPrice DEFAULT (0),
    IsDiscountTrans               bit             NOT NULL CONSTRAINT DF_Service_IsDiscountTrans DEFAULT (0), -- dịch vụ giảm giá toàn đơn
    IsCash                        bit             NOT NULL, -- tiền mặt (gắn ca, INV-18); không có mặc định (D92)
    RequirePaymentRef             bit             NOT NULL CONSTRAINT DF_Service_RequirePaymentRef DEFAULT (0), -- bắt buộc PaymentRef khi MOD-08 ghi (D88, BR-M02-143)
    WarehouseId                   int             NULL, -- tham chiếu Warehouse; chỉ khi BillType = 1; trống = Kho chính
    ValidFrom                     date            NULL, -- chỉ khi IsDiscountTrans
    ValidTo                       date            NULL, -- chỉ khi IsDiscountTrans; không nhỏ hơn ValidFrom
    Status                        bit             NOT NULL CONSTRAINT DF_Service_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Service PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Service_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Service_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Service_Price CHECK (Price >= 0),
    CONSTRAINT CK_Service_TaxRate CHECK (TaxRate IN (0, 5, 8, 10)),
    CONSTRAINT CK_Service_ServiceCharge CHECK (ServiceCharge BETWEEN 0 AND 100),
    CONSTRAINT CK_Service_BillType CHECK (BillType IN (0, 1)),
    CONSTRAINT CK_Service_DiscountBill CHECK (NOT (IsDiscountTrans = 1 AND BillType = 1)),
    CONSTRAINT CK_Service_Warehouse CHECK (WarehouseId IS NULL OR BillType = 1),
    CONSTRAINT CK_Service_Valid CHECK ((ValidFrom IS NULL AND ValidTo IS NULL) OR (IsDiscountTrans = 1 AND (ValidFrom IS NULL OR ValidTo IS NULL OR ValidTo >= ValidFrom)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Service_HotelId_Code ON dbo.Service (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Service_HotelId_Name ON dbo.Service (HotelId, Name);
CREATE NONCLUSTERED INDEX IX_Service_ServiceTypeId ON dbo.Service (ServiceTypeId);
CREATE NONCLUSTERED INDEX IX_Service_UnitId ON dbo.Service (UnitId);
CREATE NONCLUSTERED INDEX IX_Service_WarehouseId ON dbo.Service (WarehouseId);

-- Product — Sản phẩm (MOD-02, F11).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F11_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Xoá chỉ là Ngừng sử dụng (OQ-M02-001); Status là cột thêm mới [LỆCH: OQ-M02-001]. UseWarehouse không có mặc định (D92, BR-M02-164): nhập bắt buộc khi thêm. UnitId khoá khi còn StockMovement / TransactionItem (BR-M02-157, máy chủ kiểm).
CREATE TABLE dbo.Product (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    UnitId                        int             NOT NULL, -- tham chiếu Unit của MOD-01
    Price                         decimal(15,2)   NOT NULL, -- giá bán 0..9,999,999,999,999 (0 được phép: hàng tặng)
    ImportPrice                   decimal(15,2)   NOT NULL, -- giá nhập tham khảo
    MinimumInventory              decimal(10,2)   NULL, -- ngưỡng cảnh báo tồn tối thiểu
    MaximumInventory              decimal(10,2)   NULL, -- ngưỡng tồn tối đa
    UseWarehouse                  bit             NOT NULL, -- true = MOD-12 theo dõi tồn kho; không có mặc định
    Status                        bit             NOT NULL CONSTRAINT DF_Product_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Product PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Product_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Product_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Product_Price CHECK (Price >= 0 AND ImportPrice >= 0),
    CONSTRAINT CK_Product_Inventory CHECK ((MinimumInventory IS NULL OR MinimumInventory >= 0) AND (MaximumInventory IS NULL OR MaximumInventory >= 0) AND (MinimumInventory IS NULL OR MaximumInventory IS NULL OR MinimumInventory <= MaximumInventory))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Product_HotelId_Code ON dbo.Product (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Product_HotelId_Name ON dbo.Product (HotelId, Name);
CREATE NONCLUSTERED INDEX IX_Product_UnitId ON dbo.Product (UnitId);

-- ProductsService — Liên kết sản phẩm với dịch vụ (MOD-02, F11).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F11_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần: KHÔNG có Id, HotelId, cột kiểm toán. Sản phẩm phải gắn ít nhất một dịch vụ BillType 1 đang Sử dụng cùng khách sạn (BR-M02-073, máy chủ kiểm). Công bố qua VW-07. Xoá sản phẩm hoặc dịch vụ thì xoá các dòng của nó (BR-M02-011).
CREATE TABLE dbo.ProductsService (
    ProductId                     int             NOT NULL,
    ServiceId                     int             NOT NULL,
    CONSTRAINT PK_ProductsService PRIMARY KEY CLUSTERED (ProductId, ServiceId)
);
CREATE NONCLUSTERED INDEX IX_ProductsService_ServiceId ON dbo.ProductsService (ServiceId);

-- TaxAndServiceCharge — Thuế và phí dịch vụ (MOD-02, F13).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F13_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có Code, Name, không có khoá ngoại từ Service. Duy nhất (HotelId, Type, Percentage) (OQ-M02-008). Mức đang là mặc định của khách sạn (Hotel.DefaultTaxRate / DefaultServiceCharge) không xoá, không ngừng, không đổi Type hay Percentage (BR-M02-138, máy chủ kiểm). Độ chính xác của phí dịch vụ: OQ-M02-005.
CREATE TABLE dbo.TaxAndServiceCharge (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Type                          tinyint         NOT NULL, -- ETaxServiceChargeType: 0 Tax, 1 ServiceCharge
    Percentage                    decimal(5,3)    NOT NULL, -- Tax chỉ 0, 5, 8, 10 (D92); ServiceCharge 0..100
    Status                        bit             NOT NULL CONSTRAINT DF_TaxAndServiceCharge_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TaxAndServiceCharge PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TaxAndServiceCharge_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_TaxAndServiceCharge_Percentage CHECK ((Type = 0 AND Percentage IN (0, 5, 8, 10)) OR (Type = 1 AND Percentage BETWEEN 0 AND 100))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TaxAndServiceCharge_HotelId_Type_Percentage ON dbo.TaxAndServiceCharge (HotelId, Type, Percentage);

-- HotelServiceBinding — Gán dịch vụ cấu hình (MOD-02, F12).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F12_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Thay bốn cột *ServiceId cũ của Hotel (CF-01). BindingCode là danh mục cố định sáu mã (EBindingCode), mã mới chỉ thêm ở cuối (CR-02, BR-M02-078, BR-M02-090). Mỗi dịch vụ gán tối đa một mã (BR-M02-147): duy nhất (HotelId, ServiceId). Có đủ bốn cột kiểm toán (OQ-M02-011, D89).
CREATE TABLE dbo.HotelServiceBinding (
    HotelId                       int             NOT NULL,
    BindingCode                   varchar(20)     NOT NULL, -- ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT, CANCEL_FEE, COMPENSATION
    ServiceId                     int             NOT NULL, -- dịch vụ Revenue, RequireRoom, BillType 0 (BR-M02-148); CANCEL_FEE, COMPENSATION thêm IsNET (máy chủ kiểm)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_HotelServiceBinding PRIMARY KEY CLUSTERED (HotelId, BindingCode),
    CONSTRAINT CK_HotelServiceBinding_BindingCode CHECK (BindingCode IN ('ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION'))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_HotelServiceBinding_HotelId_ServiceId ON dbo.HotelServiceBinding (HotelId, ServiceId);

-- Warehouse — Danh mục kho (MOD-02, F16).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F16_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng mới từ hợp đồng 0.4.46 (D93). Dùng IsActive thay cho Status (tên cột theo hợp đồng). Mã KHO_CHINH dành riêng cho Kho chính; mỗi khách sạn có đúng một, tạo cùng giao dịch với Hotel (BR-M02-169, máy chủ làm). Duy nhất (HotelId, Code), (HotelId, Name), vĩnh viễn.
CREATE TABLE dbo.Warehouse (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL, -- KHO_CHINH = Kho chính (dành riêng)
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_Warehouse_IsActive DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Warehouse PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Warehouse_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Warehouse_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Code ON dbo.Warehouse (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Name ON dbo.Warehouse (HotelId, Name);

-- CommandRequest — khoá chống lặp của lệnh ghi (DC-08, INV-19). Bảng NỀN TẢNG ứng dụng: không thuộc module nghiệp vụ, không công bố qua khung nhìn (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-08, mục 2.3 dòng "nền tảng ứng dụng"). SRS chỉ nêu: (HotelId, RequestId, kết quả) + cột phụ tuỳ chọn do MODULE CHỦ LỆNH khai (CR-01).
-- ◐ Tên và kiểu cột dưới đây do AI suy ra từ DC-08 [CẦN XÁC NHẬN] (Q-55). Cột phụ của từng module (vd. ShiftId, CountedCash của lệnh Đóng ca ở MOD-10) THÊM SAU bằng script migration khi tới module đó (CR-01, chỉ thêm).
-- Chỉ lưu kết quả Thành công và ERR-STATE; ERR-BUSY, ERR-DAY và mọi từ chối khác KHÔNG lưu, để gửi lại cùng RequestId vẫn chạy được (DC-08). Tra RequestId TRƯỚC khi so ExpectedDate / ExpectedStatus / ExpectedLogId hay lấy khoá độc quyền.
-- Lệnh lô (DC-13): RequestId là của cả lô; lô con tự chia mang RequestId sinh xác định từ (RequestId của lần xác nhận, k).
CREATE TABLE dbo.CommandRequest (
    HotelId       int            NOT NULL,
    RequestId     varchar(64)    NOT NULL, -- ◐ giao diện sinh một lần cho mỗi ý định thao tác; độ dài 64 chứa GUID và khoá sinh xác định của lô con
    ResultCode    varchar(20)    NOT NULL, -- ◐ 'OK' (Thành công) | 'ERR-STATE'
    ReasonCode    varchar(50)    NULL,     -- ◐ mã nguyên nhân của ERR-STATE (vd. EXPECTED_CASH_DOI, SO_DEM_KHAC_LAN_XEM)
    ResultJson    nvarchar(max)  NULL,     -- ◐ kết quả cũ trả lại khi gửi lại cùng RequestId
    IsUsed        bit            NOT NULL CONSTRAINT DF_CommandRequest_IsUsed DEFAULT (0), -- cờ đã dùng (vd. miễn đếm lại ở XF-12 bước 3)
    CreatedDate   datetime2      NOT NULL,
    CONSTRAINT PK_CommandRequest PRIMARY KEY CLUSTERED (HotelId, RequestId),
    CONSTRAINT CK_CommandRequest_ResultCode CHECK (ResultCode IN ('OK', 'ERR-STATE'))
);

-- BatchOperation — lô thao tác hàng loạt (DC-13, SM-09, XF-26). Bảng NỀN TẢNG ứng dụng, không thuộc module nghiệp vụ (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-13, SM-09, EP-16). SRS nêu: trạng thái SM-09, RequestId của lô, ExpectedDate (trừ lô khách), AcknowledgedWarnings (cảnh báo mềm đã xác nhận), loại thao tác do module chủ đăng ký (EP-16).
-- ◐ Tên và kiểu cột do AI suy ra [CẦN XÁC NHẬN] (Q-55). Thử lại dòng lỗi cập nhật CHÍNH lô này, không tạo lô mới (DC-13).
CREATE TABLE dbo.BatchOperation (
    BatchId               int            IDENTITY(1,1) NOT NULL,
    HotelId               int            NOT NULL,
    OperationType         varchar(50)    NOT NULL, -- ◐ loại thao tác: danh sách MỞ do module chủ khai (EP-16, chỉ thêm giá trị, CR-02)
    Status                tinyint        NOT NULL, -- EBatchStatus (SM-09): 0 AwaitingConfirm, 1 Running, 2 Completed, 3 CompletedWithErrors, 4 StoppedByDayError
    RequestId             varchar(64)    NULL,     -- mới sinh lúc xác nhận (SM-09: Chờ xác nhận -> Đang chạy); trống khi chưa xác nhận
    ExpectedDate          date           NULL,     -- ngày hệ thống lúc xác nhận; trống ở lô khách (D75)
    AcknowledgedWarnings  nvarchar(max)  NULL,     -- cảnh báo mềm đã được xác nhận
    CreatedDate           datetime2      NOT NULL,
    CreatedUser           int            NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate           datetime2      NULL,
    UpdatedUser           int            NULL,
    CONSTRAINT PK_BatchOperation PRIMARY KEY CLUSTERED (BatchId),
    CONSTRAINT CK_BatchOperation_Status CHECK (Status BETWEEN 0 AND 4)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_BatchOperation_HotelId_RequestId ON dbo.BatchOperation (HotelId, RequestId) WHERE RequestId IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_BatchOperation_HotelId_Status ON dbo.BatchOperation (HotelId, Status);

-- BatchOperationItem — một dòng của lô: một phòng-đơn, một phòng hoặc một khách (DC-13, SM-09). Bảng NỀN TẢNG ứng dụng (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-08: khoá con (BatchId, số thứ tự dòng của lô); DC-13; SM-09). Không dùng mã phòng-đơn / phòng / khách làm khoá con vì một lô ghi dịch vụ theo số phòng có thể có nhiều dòng cùng phòng-đơn (D91).
-- ◐ Tên và kiểu cột do AI suy ra [CẦN XÁC NHẬN] (Q-55). Kết quả mới thay kết quả Lỗi của dòng khi Thử lại (DC-13).
CREATE TABLE dbo.BatchOperationItem (
    BatchId       int            NOT NULL,
    ItemNo        int            NOT NULL, -- số thứ tự dòng trong lô (theo mã dòng tăng dần)
    TargetId      bigint         NOT NULL, -- ◐ mã phòng-đơn, phòng hoặc khách tuỳ loại thao tác của lô
    Result        tinyint        NOT NULL, -- ◐ EBatchItemResult: 0 NotProcessed (Chưa xử lý), 1 Processed (Đã xử lý), 2 Skipped (Bỏ qua), 3 Error (Lỗi)
    ResultCode    varchar(50)    NULL,     -- mã lý do (Bỏ qua) hoặc mã lỗi (Lỗi, Chưa xử lý), vd. SO_DU_BILL, ERR-STATE, ERR-BUSY, ERR-DAY — danh sách mở do module chủ khai (SM-09)
    CONSTRAINT PK_BatchOperationItem PRIMARY KEY CLUSTERED (BatchId, ItemNo),
    CONSTRAINT CK_BatchOperationItem_Result CHECK (Result BETWEEN 0 AND 3)
);

-- ContractVersion — phiên bản hợp đồng luồng xuyên module mà dữ liệu đang chạy theo (CR-14). Bảng NỀN TẢNG ứng dụng (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (mục 2.3 dòng "nền tảng ứng dụng"; CR-14; hợp đồng đang là 0.4.47). SRS không liệt kê cột.
-- ◐ Tên và kiểu cột, và dòng khởi tạo, do AI suy ra [CẦN XÁC NHẬN] (Q-55). Mỗi lần nâng hợp đồng thêm MỘT dòng (lịch sử), dòng mới nhất là phiên bản hiện hành.
CREATE TABLE dbo.ContractVersion (
    Version       varchar(20)    NOT NULL, -- vd. 0.4.47
    AppliedAt     datetime2      NOT NULL,
    AppliedUser   int            NOT NULL, -- 0 = Hệ thống (A-59)
    Note          nvarchar(500)  NULL,
    CONSTRAINT PK_ContractVersion PRIMARY KEY CLUSTERED (Version)
);

-- Dữ liệu khởi tạo: cơ sở dữ liệu mới cài theo hợp đồng 0.4.47 (cơ sở dữ liệu mới bắt đầu trắng, không chuyển dữ liệu cũ).
INSERT INTO dbo.ContractVersion (Version, AppliedAt, AppliedUser, Note) VALUES ('0.4.47', DATEADD(HOUR, 7, SYSUTCDATETIME()), 0, N'Cài mới theo hợp đồng luồng xuyên module 0.4.47');

-- PartnerGroup — Nhóm nguồn khách (MOD-03, M03-F01). Khoá tra bảng giá mặc định khi đặt phòng; mỗi đối tác thuộc đúng một nhóm cùng khách sạn.
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name) (BR-M03-005, BR-M03-007): chỉ mục thường, không lọc theo Status; so hoa thường theo collation CSDL (_config.json). Không có enum. HotelId bất biến sau khi tạo (BR-M03-001).
-- KHÔNG có dữ liệu khởi tạo ở tệp này: bốn nhóm đề xuất (KHACH_LE, DAI_LY, OTA, KHACH_QUEN) do quản trị viên tạo tay ở TỪNG khách sạn với HotelId đã chọn (05_du-lieu.md, XF-01 bước 7); tệp bảng không biết HotelId nào (A-64).
-- KHÔNG có cột Note dù giao diện cũ có (OQ-M03-001 [CẦN XÁC NHẬN]). Xoá cứng chỉ khi chưa có tham chiếu (BR-M03-013); chỉ mục cột tham chiếu của bảng khác thuộc tệp bảng đó.
CREATE TABLE dbo.PartnerGroup (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Status                        bit             NOT NULL CONSTRAINT DF_PartnerGroup_Status DEFAULT (1), -- mặc định true (BR-M03-011, OQ-M03-002)
    IsOta                         bit             NOT NULL CONSTRAINT DF_PartnerGroup_IsOta DEFAULT (0), -- ô tick "Nhóm OTA" (BR-M03-184, D93); dữ liệu có trước nhận false (CR-01); công bố qua VW-09, MOD-09 đọc để đặt người mua hoá đơn
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_PartnerGroup PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PartnerGroup_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_PartnerGroup_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerGroup_HotelId_Code ON dbo.PartnerGroup (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerGroup_HotelId_Name ON dbo.PartnerGroup (HotelId, Name);

-- Partner — Đối tác (MOD-03, M03-F02). Mỗi đối tác thuộc đúng một nhóm nguồn khách cùng khách sạn (BR-M03-017); là người mua hoá đơn khi lập cho đối tác (BR-M03-038).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code) (BR-M03-019). Name KHÔNG duy nhất, chỉ cảnh báo mềm (BR-M03-021). Mỗi khách sạn tối đa MỘT đối tác IsDefault true (BR-M03-035): chỉ mục duy nhất LỌC theo IsDefault = 1 — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 (◐ SRS không liệt kê trong cột ràng buộc duy nhất; xem qs-MOD-03). Không có enum.
-- KHÔNG có dữ liệu khởi tạo ở tệp này: đối tác "Khách lẻ" (Code KHACH_LE, IsDefault true) do quản trị viên tạo tay ở TỪNG khách sạn, sau khi có nhóm KHACH_LE (05_du-lieu.md, OQ-M03-035); tệp bảng không biết HotelId nào (A-64). KHÔNG có cột Note (OQ-M03-001 [CẦN XÁC NHẬN]).
-- KHÔNG đặt CHECK dạng Email / TaxCode / Phone: dữ liệu cũ sai dạng vẫn lưu được khi không đổi (BR-M03-026, BR-M03-171); máy chủ kiểm. Address 200 ký tự theo từ điển dữ liệu (OQ-M03-007 [CẦN XÁC NHẬN]).
CREATE TABLE dbo.Partner (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách cùng HotelId, nhóm đang Sử dụng khi chọn mới (BR-M03-017, INV-37); không khoá ngoại
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    TaxCode                       nvarchar(20)    NULL, -- bằng giới hạn người mua của hoá đơn (BR-M03-170); cảnh báo mềm khi không đủ 10 hoặc 13 chữ số (BR-M03-171)
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Address                       nvarchar(200)   NULL, -- OQ-M03-007
    IsDefault                     bit             NOT NULL CONSTRAINT DF_Partner_IsDefault DEFAULT (0), -- true = đối tác mặc định "Khách lẻ"; không nhập trên form, hệ thống đặt khi Code là KHACH_LE (BR-M03-035, OQ-M03-035)
    Status                        bit             NOT NULL CONSTRAINT DF_Partner_Status DEFAULT (1), -- mặc định true (BR-M03-031, OQ-M03-002)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Partner PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Partner_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Partner_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Partner_IsDefault_Status CHECK (IsDefault = 0 OR Status = 1) -- đối tác mặc định không được ngừng sử dụng (BR-M03-036)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Partner_HotelId_Code ON dbo.Partner (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Partner_HotelId_IsDefault ON dbo.Partner (HotelId) WHERE IsDefault = 1; -- tối đa một đối tác mặc định mỗi khách sạn (BR-M03-035)
CREATE NONCLUSTERED INDEX IX_Partner_PartnerGroupId ON dbo.Partner (PartnerGroupId); -- đếm tham chiếu khi xoá nhóm (BR-M03-013, DC-12)
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_Name ON dbo.Partner (HotelId, Name); -- tìm trùng mềm theo Name / TaxCode / Phone trong một khách sạn (BR-M03-022)
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_TaxCode ON dbo.Partner (HotelId, TaxCode);
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_Phone ON dbo.Partner (HotelId, Phone);

-- Customer — Khách hàng (MOD-03, M03-F03; cột ẩn danh hoá M03-F05, gộp khách M03-F07, sao chép M03-F08). Hồ sơ tách theo khách sạn, không dùng chung (D75, BR-M03-136).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: ESex, EIdentificationType (enums.md).
-- KHÔNG có Code, KHÔNG có cột Status [LỆCH: OQ-M03-003], KHÔNG có ràng buộc duy nhất: hai khách cùng FullName là hợp lệ, trùng giấy tờ / điện thoại chỉ cảnh báo mềm (BR-M03-049, BR-M03-053). Chỉ mục thường cho so trùng và tìm theo số giấy tờ / điện thoại trong một HotelId (BR-M03-050).
-- IdentificationCard lưu ở dạng đã chuẩn hoá (chữ hoa, bỏ khoảng trắng và dấu gạch ngang; BR-M03-161), KHÔNG mã hoá, KHÔNG có cột dẫn xuất (D90, BR-M03-050, BR-M03-178). Phone lưu đúng như nhập; chuẩn hoá chỉ khi so trùng (BR-M03-162). Email KHÔNG có CHECK dạng: dữ liệu cũ sai dạng vẫn lưu được khi không đổi (BR-M03-046, OQ-M03-047).
-- Ẩn danh hoá / gộp ghi đè bảy cột FullName, IdentificationCard, Birthday, Phone, Email, Address, Note (BR-M03-088, BR-M03-129) nên sáu cột sau để NULL được; DB KHÔNG đặt CHECK trạng thái đã ẩn danh vì giá trị che và phạm vi che còn chờ pháp chế (Q-05, PC-4, OQ-M03-023). Lý do ẩn danh hoá / gộp lưu ở nhật ký của core, không phải cột ở đây.
-- ◐ CHECK dưới đây do AI suy từ luật cứng một dòng của SRS (xem qs-MOD-03): CK_Customer_IdentificationCard, CK_Customer_IdDocPair, CK_Customer_Birthday, CK_Customer_IdDocRevision, CK_Customer_MergedIntoId_Self, CK_Customer_MergedIntoId_Anonymized.
CREATE TABLE dbo.Customer (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    FullName                      nvarchar(100)   NOT NULL, -- cắt và gộp khoảng trắng khi lưu (BR-M03-164); sau ẩn danh hoá / gộp là "ĐÃ ẨN DANH" (BR-M03-088)
    Sex                           tinyint         NOT NULL, -- ESex: 0 Nam, 1 Nữ, 2 Khác (BR-M03-041)
    NationalityId                 int             NOT NULL, -- quốc tịch (bảng lõi Nationality do SSO đồng bộ, A-58); chỉ quốc tịch Sử dụng khi chọn mới; không khoá ngoại
    IdentificationCard            nvarchar(50)    NULL, -- số giấy tờ đã chuẩn hoá, tối đa 50 ký tự (BR-M03-043, BR-M03-161); NULL = không có số
    IdentificationType            tinyint         NULL, -- EIdentificationType: 0 Căn cước công dân hoặc căn cước, 1 Chứng minh nhân dân, 2 Hộ chiếu, 3 Giấy phép lái xe, 9 Khác (D88); có số thì phải có loại, không dùng để so trùng (BR-M03-150, BR-M03-151)
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Address                       nvarchar(200)   NULL,
    Birthday                      datetime2       NULL, -- chỉ dùng phần ngày; không trước 1900-01-01, không sau ngày hôm nay UTC+7 (BR-M03-163: phần "không sau hôm nay" do máy chủ kiểm)
    GuestClassId                  int             NULL, -- hạng khách (MOD-01), chỉ là nhãn CRM (BR-M03-047); không khoá ngoại
    CareStaffId                   int             NULL, -- mã người dùng của core, nhân viên chăm sóc (BR-M03-048)
    Note                          nvarchar(2000)  NULL, -- nội bộ, không công bố qua VW-09; bị che khi ẩn danh hoá và gộp (BR-M03-088)
    IsAnonymized                  bit             NOT NULL CONSTRAINT DF_Customer_IsAnonymized DEFAULT (0), -- chỉ M03-F05 và M03-F07 đặt true (BR-M03-064); true thì hồ sơ chỉ đọc (BR-M03-061)
    IdDocRevision                 int             NOT NULL CONSTRAINT DF_Customer_IdDocRevision DEFAULT (0), -- tăng 1 khi đổi số giấy tờ, loại giấy tờ, họ tên, quốc tịch hoặc ngày sinh; ẩn danh hoá và gộp không tăng (BR-M03-109)
    MergedIntoId                  int             NULL, -- hồ sơ giữ cùng HotelId khi hồ sơ này đã bị gộp; chỉ M03-F07 ghi (BR-M03-129); không khoá ngoại
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL, -- cũng là mốc chống sửa đồng thời của form sửa (BR-M03-166)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Customer PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Customer_FullName CHECK (LEN(FullName) > 0 AND FullName = LTRIM(RTRIM(FullName))),
    CONSTRAINT CK_Customer_Sex CHECK (Sex IN (0, 1, 2)),
    CONSTRAINT CK_Customer_IdentificationType CHECK (IdentificationType IS NULL OR IdentificationType IN (0, 1, 2, 3, 9)),
    CONSTRAINT CK_Customer_IdentificationCard CHECK (IdentificationCard IS NULL OR (LEN(IdentificationCard) > 0 AND IdentificationCard = LTRIM(RTRIM(IdentificationCard)))),
    CONSTRAINT CK_Customer_IdDocPair CHECK ((IdentificationCard IS NOT NULL AND IdentificationType IS NOT NULL) OR (IdentificationCard IS NULL AND (IdentificationType IS NULL OR IsAnonymized = 1))), -- BR-M03-151; ngoại lệ BR-M03-156 / BR-M03-157: hồ sơ đã ẩn danh hoá hoặc bị gộp có thể còn loại mà không còn số (OQ-M03-040)
    CONSTRAINT CK_Customer_Birthday CHECK (Birthday IS NULL OR Birthday >= '1900-01-01'),
    CONSTRAINT CK_Customer_IdDocRevision CHECK (IdDocRevision >= 0),
    CONSTRAINT CK_Customer_MergedIntoId_Self CHECK (MergedIntoId IS NULL OR MergedIntoId <> Id), -- hồ sơ giữ khác hồ sơ bị gộp (BR-M03-126)
    CONSTRAINT CK_Customer_MergedIntoId_Anonymized CHECK (MergedIntoId IS NULL OR IsAnonymized = 1) -- hồ sơ bị gộp luôn mang IsAnonymized true (BR-M03-129)
);
CREATE NONCLUSTERED INDEX IX_Customer_HotelId_IdentificationCard ON dbo.Customer (HotelId, IdentificationCard); -- so trùng và tìm nhanh theo số giấy tờ (BR-M03-050, BR-M03-053, BR-M03-056)
CREATE NONCLUSTERED INDEX IX_Customer_HotelId_Phone ON dbo.Customer (HotelId, Phone); -- so trùng và tìm nhanh theo điện thoại (BR-M03-053, BR-M03-056)
CREATE NONCLUSTERED INDEX IX_Customer_MergedIntoId ON dbo.Customer (MergedIntoId); -- hồ sơ giữ có hồ sơ bị gộp trỏ tới thì không xoá được (BR-M03-059, DC-12)
CREATE NONCLUSTERED INDEX IX_Customer_GuestClassId ON dbo.Customer (GuestClassId); -- đếm tham chiếu khi xoá hạng khách (MOD-01, DC-12) và bộ lọc Hạng khách (BR-M03-058)
CREATE NONCLUSTERED INDEX IX_Customer_NationalityId ON dbo.Customer (NationalityId); -- bộ lọc Quốc tịch (BR-M03-058) và đếm tham chiếu (DC-12)

-- CustomerChannelConsent — Đồng ý nhận thông báo theo kênh của khách (MOD-03, M03-F04). Thay hai cờ cũ nhận email và nhận SMS; thêm kênh mới không đổi lược đồ (EP-03, BR-M03-073).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: ENotificationChannel (dùng chung với MOD-14, ở đây chỉ Email và SMS), EConsentSource (enums.md).
-- Khoá chính theo SRS là (CustomerId, Channel) — KHÔNG có cột Id (khác quy ước chung, như bảng nối thuần); duy nhất thêm (HotelId, CustomerId, Channel) theo BR-M03-072. HotelId = HotelId của khách, bất biến (BR-M03-136). Có đủ bốn cột kiểm toán vì bảng có màn hình sửa (05_du-lieu.md).
-- Khách mới có sẵn một dòng mỗi kênh với IsAllowed false (BR-M03-074); kênh chưa có dòng đọc là không đồng ý (BR-M03-075). Ẩn danh hoá xoá mọi dòng của khách và không tạo lại; gộp khách xoá dòng của hồ sơ bị gộp (BR-M03-078): xoá thật, không có cột trạng thái.
-- ◐ CHECK miền của Channel và ConsentSource (quy tắc enum), và CHECK "tắt đồng ý thì nguồn trống" do AI đặt (xem qs-MOD-03): thêm kênh hoặc nguồn mới sẽ phải nới CHECK bằng script migration (CR-02).
CREATE TABLE dbo.CustomerChannelConsent (
    HotelId                       int             NOT NULL, -- bằng HotelId của khách (BR-M03-072); bất biến sau khi tạo
    CustomerId                    int             NOT NULL, -- khách cùng HotelId, chưa ẩn danh hoá (BR-M03-078); không khoá ngoại
    Channel                       tinyint         NOT NULL, -- ENotificationChannel: 0 Email, 1 SMS (BR-M03-073); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)
    IsAllowed                     bit             NOT NULL CONSTRAINT DF_CustomerChannelConsent_IsAllowed DEFAULT (0), -- false = chưa đồng ý (BR-M03-074)
    ConsentSource                 nvarchar(30)    NULL, -- EConsentSource: HOP_THOAI (hộp thoại M03-F04), FORM_KHACH (ô tick form thêm khách), CHECK_IN (hộp thoại Check-in MOD-06); trống ở dòng mặc định chưa đồng ý, dòng tắt đồng ý và dòng cũ (BR-M03-168, D89)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_CustomerChannelConsent PRIMARY KEY CLUSTERED (CustomerId, Channel),
    CONSTRAINT CK_CustomerChannelConsent_Channel CHECK (Channel IN (0, 1)),
    CONSTRAINT CK_CustomerChannelConsent_ConsentSource CHECK (ConsentSource IS NULL OR ConsentSource IN (N'HOP_THOAI', N'FORM_KHACH', N'CHECK_IN')),
    CONSTRAINT CK_CustomerChannelConsent_Source_Allowed CHECK (ConsentSource IS NULL OR IsAllowed = 1) -- tắt đồng ý thì nguồn về trống (BR-M03-168)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_CustomerChannelConsent_HotelId_CustomerId_Channel ON dbo.CustomerChannelConsent (HotelId, CustomerId, Channel);

-- TicketPriceForDay — Giá theo ngày: một dòng là giá MỘT ĐÊM của (loại phòng, nhóm nguồn khách) (MOD-04, F01).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (HotelId, PartnerGroupId, RoomTypeId, Date) (BR-M04-017). Không có enum.
-- Không có dòng = thiếu giá (GAP-02); xoá thật nên KHÔNG có cột Status (OQ-M04-006). Có đủ bốn cột kiểm toán. PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) phải cùng HotelId: máy chủ kiểm, không khoá ngoại.
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ CHECK Date chỉ có phần ngày (SRS: "datetime2, chỉ dùng phần ngày"). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceForDay (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37)
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16)
    [Date]                        datetime2       NOT NULL, -- ngày của đêm; chỉ dùng phần ngày (◐ CK_TicketPriceForDay_Date)
    Price                         decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, DC-11); 0 là giá hợp lệ, không phải thiếu giá
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceForDay_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-066); trống = theo IsNET của dịch vụ ROOM_DAY (CR-14); dữ liệu cũ giữ nguyên
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceForDay PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForDay_Date CHECK ([Date] = CAST(CAST([Date] AS date) AS datetime2)),
    CONSTRAINT CK_TicketPriceForDay_Price CHECK (Price BETWEEN 0 AND 9999999999999 AND Price = FLOOR(Price))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForDay_HotelId_PartnerGroupId_RoomTypeId_Date ON dbo.TicketPriceForDay (HotelId, PartnerGroupId, RoomTypeId, [Date]);
CREATE NONCLUSTERED INDEX IX_TicketPriceForDay_RoomTypeId ON dbo.TicketPriceForDay (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceForDay_PartnerGroupId ON dbo.TicketPriceForDay (PartnerGroupId);

-- TicketPriceForHour — Tiêu đề (header) giá theo giờ của (loại phòng, nhóm nguồn khách); các mốc giờ nằm ở TicketPriceForHourItem (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không có enum. Không có Code (BR-M04-027); không có Status mà dùng IsActive theo SRS.
-- Name duy nhất vĩnh viễn trong cùng HotelId, chỉ mục thường, kể cả tiêu đề đã tắt (BR-M04-028, chặt hơn INV-10 của hợp đồng 0.4.44 nên được phép). Tối đa MỘT tiêu đề IsActive = 1 cho mỗi (HotelId, RoomTypeId, PartnerGroupId): chỉ mục duy nhất LỌC theo IsActive (BR-M04-086) — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60.
-- IsActive luôn 0 khi thêm, chỉ bật được khi đã có mốc (BR-M04-085: mã kiểm, cần bảng mốc). RoomTypeId và PartnerGroupId không đổi sau lần lưu đầu (BR-M04-030). PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) cùng HotelId: máy chủ kiểm. Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceForHour (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37); không đổi sau lần lưu đầu
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16); không đổi sau lần lưu đầu
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_TicketPriceForHour_IsActive DEFAULT (0), -- luôn 0 khi thêm (BR-M04-085); 1 = tham gia tra giá VW-08
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceForHour PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForHour_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHour_HotelId_Name ON dbo.TicketPriceForHour (HotelId, Name);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHour_HotelId_RoomTypeId_PartnerGroupId_Active ON dbo.TicketPriceForHour (HotelId, RoomTypeId, PartnerGroupId) WHERE IsActive = 1;
CREATE NONCLUSTERED INDEX IX_TicketPriceForHour_RoomTypeId ON dbo.TicketPriceForHour (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceForHour_PartnerGroupId ON dbo.TicketPriceForHour (PartnerGroupId);

-- TicketPriceForHourItem — Mốc giờ của giá theo giờ: mỗi mốc có bảy giá theo thứ trong tuần (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (TicketPriceForHourId, Hour) (BR-M04-034). Không có enum.
-- KHÔNG có HotelId, KHÔNG có bốn cột kiểm toán, KHÔNG có Status theo SRS (BR-M04-038, OQ-M04-009 còn mở): khách sạn của mốc là khách sạn của tiêu đề cha, mọi truy vấn nối qua TicketPriceForHour (máy chủ kiểm); dấu vết sửa nằm ở AuditLog của core (BR-M04-057).
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceForHourItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    TicketPriceForHourId          int             NOT NULL, -- tiêu đề cha TicketPriceForHour; không đổi sau khi tạo
    [Hour]                        int             NOT NULL, -- số giờ của mốc 0..24 (BR-M04-033); 0 hợp lệ; không trùng trong cùng tiêu đề
    PriceMonday                   decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, BR-M04-035)
    PriceTuesday                  decimal(15,2)   NOT NULL,
    PriceWednesday                decimal(15,2)   NOT NULL,
    PriceThursday                 decimal(15,2)   NOT NULL,
    PriceFriday                   decimal(15,2)   NOT NULL,
    PriceSaturday                 decimal(15,2)   NOT NULL,
    PriceSunday                   decimal(15,2)   NOT NULL,
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceForHourItem_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-078); trống (mốc nạp ngoài) = theo IsNET của dịch vụ ROOM_HOUR
    CONSTRAINT PK_TicketPriceForHourItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForHourItem_Hour CHECK ([Hour] BETWEEN 0 AND 24),
    CONSTRAINT CK_TicketPriceForHourItem_PriceMonday CHECK (PriceMonday BETWEEN 0 AND 9999999999999 AND PriceMonday = FLOOR(PriceMonday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceTuesday CHECK (PriceTuesday BETWEEN 0 AND 9999999999999 AND PriceTuesday = FLOOR(PriceTuesday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceWednesday CHECK (PriceWednesday BETWEEN 0 AND 9999999999999 AND PriceWednesday = FLOOR(PriceWednesday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceThursday CHECK (PriceThursday BETWEEN 0 AND 9999999999999 AND PriceThursday = FLOOR(PriceThursday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceFriday CHECK (PriceFriday BETWEEN 0 AND 9999999999999 AND PriceFriday = FLOOR(PriceFriday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceSaturday CHECK (PriceSaturday BETWEEN 0 AND 9999999999999 AND PriceSaturday = FLOOR(PriceSaturday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceSunday CHECK (PriceSunday BETWEEN 0 AND 9999999999999 AND PriceSunday = FLOOR(PriceSunday))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHourItem_TicketPriceForHourId_Hour ON dbo.TicketPriceForHourItem (TicketPriceForHourId, [Hour]);

-- TicketPriceHourSetting — Tham số giá theo giờ của khách sạn (CF-18): cách chọn mốc và số giờ chuyển sang giá ngày (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EHourTierMode (◐ tên và tên giá trị do AI đặt, SRS chỉ nêu nghĩa). Duy nhất HotelId: mỗi khách sạn tối đa một dòng (BR-M04-068).
-- Chưa có dòng nghĩa là dùng mặc định HourTierMode 0 và HourToDayAfterHours trống (CR-07); chỉ tạo hoặc sửa, không có nút xoá (nên không có Status). Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceHourSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    HourTierMode                  tinyint         NOT NULL CONSTRAINT DF_TicketPriceHourSetting_HourTierMode DEFAULT (0), -- EHourTierMode: 0 SmallestNotBelow (mốc nhỏ nhất không nhỏ hơn số giờ tính), 1 LargestNotAbove (mốc lớn nhất không vượt quá số giờ tính); chỉ thêm giá trị ở cuối (CR-02); áp cho giá giờ và phụ phí
    HourToDayAfterHours           int             NULL, -- 1..24; trống = không chuyển sang giá ngày (BR-M04-068, BR-M04-069); chỉ áp cho giá giờ
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceHourSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceHourSetting_HourTierMode CHECK (HourTierMode IN (0, 1)),
    CONSTRAINT CK_TicketPriceHourSetting_HourToDayAfterHours CHECK (HourToDayAfterHours IS NULL OR HourToDayAfterHours BETWEEN 1 AND 24)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceHourSetting_HotelId ON dbo.TicketPriceHourSetting (HotelId);

-- TicketPriceEALCheckIn — Tiêu đề (header) phụ phí đến sớm và về muộn của (loại phòng, nhóm nguồn khách); các mốc nằm ở TicketPriceEALCheckInItem (MOD-04, F03).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không có enum. Không có Code (BR-M04-041); không có Status mà dùng IsActive theo SRS.
-- Name duy nhất vĩnh viễn trong cùng HotelId, chỉ mục thường, kể cả tiêu đề đã tắt (BR-M04-042, chặt hơn INV-10 của hợp đồng 0.4.44 nên được phép). Tối đa MỘT tiêu đề IsActive = 1 cho mỗi (HotelId, RoomTypeId, PartnerGroupId): chỉ mục duy nhất LỌC theo IsActive (BR-M04-089) — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60.
-- IsActive luôn 0 khi thêm, chỉ bật được khi đã có mốc ở một trong hai Type (BR-M04-088: mã kiểm, cần bảng mốc). RoomTypeId và PartnerGroupId không đổi sau lần lưu đầu (BR-M04-044). PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) cùng HotelId: máy chủ kiểm. Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceEALCheckIn (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37); không đổi sau lần lưu đầu
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16); không đổi sau lần lưu đầu
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_TicketPriceEALCheckIn_IsActive DEFAULT (0), -- luôn 0 khi thêm (BR-M04-088); 1 = tham gia tra giá VW-08
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceEALCheckIn PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceEALCheckIn_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceEALCheckIn_HotelId_Name ON dbo.TicketPriceEALCheckIn (HotelId, Name);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceEALCheckIn_HotelId_RoomTypeId_PartnerGroupId_Active ON dbo.TicketPriceEALCheckIn (HotelId, RoomTypeId, PartnerGroupId) WHERE IsActive = 1;
CREATE NONCLUSTERED INDEX IX_TicketPriceEALCheckIn_RoomTypeId ON dbo.TicketPriceEALCheckIn (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceEALCheckIn_PartnerGroupId ON dbo.TicketPriceEALCheckIn (PartnerGroupId);

-- TicketPriceEALCheckInItem — Mốc giờ lệch của phụ phí đến sớm (Type 0) và về muộn (Type 1): mỗi mốc có bảy giá theo thứ trong tuần (MOD-04, F03).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (TicketPriceEALCheckInId, Type, Hour) (BR-M04-049): Hour trùng giữa hai Type là hợp lệ. Enum: ETicketPriceEALCheckInItemType.
-- KHÔNG có HotelId, KHÔNG có bốn cột kiểm toán, KHÔNG có Status theo SRS (BR-M04-053, OQ-M04-009 còn mở): khách sạn của mốc là khách sạn của tiêu đề cha, mọi truy vấn nối qua TicketPriceEALCheckIn (máy chủ kiểm); dấu vết sửa nằm ở AuditLog của core (BR-M04-057).
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceEALCheckInItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    TicketPriceEALCheckInId       int             NOT NULL, -- tiêu đề cha TicketPriceEALCheckIn; không đổi sau khi tạo
    [Type]                        tinyint         NOT NULL, -- ETicketPriceEALCheckInItemType: 0 CheckInSom (đến sớm), 1 CheckOutMuon (về muộn); hệ thống tự gán theo bảng đang thao tác, không sửa sau khi lưu (BR-M04-047); chỉ thêm giá trị ở cuối (CR-02)
    [Hour]                        int             NOT NULL, -- số giờ lệch so với giờ chuẩn 0..24 (BR-M04-048); 0 hợp lệ; không trùng trong cùng tiêu đề và cùng Type
    PriceMonday                   decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, BR-M04-050)
    PriceTuesday                  decimal(15,2)   NOT NULL,
    PriceWednesday                decimal(15,2)   NOT NULL,
    PriceThursday                 decimal(15,2)   NOT NULL,
    PriceFriday                   decimal(15,2)   NOT NULL,
    PriceSaturday                 decimal(15,2)   NOT NULL,
    PriceSunday                   decimal(15,2)   NOT NULL,
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceEALCheckInItem_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-079); trống (mốc nạp ngoài) = theo IsNET của dịch vụ EAL_IN (Type 0) hoặc EAL_OUT (Type 1)
    CONSTRAINT PK_TicketPriceEALCheckInItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceEALCheckInItem_Type CHECK ([Type] IN (0, 1)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_Hour CHECK ([Hour] BETWEEN 0 AND 24),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceMonday CHECK (PriceMonday BETWEEN 0 AND 9999999999999 AND PriceMonday = FLOOR(PriceMonday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceTuesday CHECK (PriceTuesday BETWEEN 0 AND 9999999999999 AND PriceTuesday = FLOOR(PriceTuesday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceWednesday CHECK (PriceWednesday BETWEEN 0 AND 9999999999999 AND PriceWednesday = FLOOR(PriceWednesday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceThursday CHECK (PriceThursday BETWEEN 0 AND 9999999999999 AND PriceThursday = FLOOR(PriceThursday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceFriday CHECK (PriceFriday BETWEEN 0 AND 9999999999999 AND PriceFriday = FLOOR(PriceFriday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceSaturday CHECK (PriceSaturday BETWEEN 0 AND 9999999999999 AND PriceSaturday = FLOOR(PriceSaturday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceSunday CHECK (PriceSunday BETWEEN 0 AND 9999999999999 AND PriceSunday = FLOOR(PriceSunday))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceEALCheckInItem_TicketPriceEALCheckInId_Type_Hour ON dbo.TicketPriceEALCheckInItem (TicketPriceEALCheckInId, [Type], [Hour]);

-- TimeSystem — Ngày hệ thống của khách sạn (MOD-11, F01). Bảng HỆ THỐNG tự quản: KHÔNG có bốn cột kiểm toán, KHÔNG có Status, không có thao tác xoá (BR-M11-004).
-- Nguồn: doc/modules/MOD-11_dong-ngay/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60 (decisions.md).
-- Duy nhất: HotelId — đúng MỘT dòng mỗi khách sạn (INV-24, BR-M11-002). Không có enum. Date chỉ đổi qua Đóng ngày, Mở lại ngày (TX-08) và Sửa ngày hệ thống (TX-18); mỗi lần đổi có một dòng nhật ký đóng ngày đi kèm, ghi trong cùng giao dịch.
-- ClockDate, LagDays là cột TÍNH RA, không lưu (F01). Dòng được tạo khi nhận EV-18 (BR-M11-010), không phải dữ liệu khởi tạo nên không có seed.
-- ◐ [CẦN XÁC NHẬN] CK_TimeSystem_Date (chỉ ngày thuần, giờ 00:00:00) do AI đặt làm lưới an toàn của BR-M11-003; không đặt cận 2000-01-01 hay cận trên (BR-M11-011 chỉ áp lúc tạo; cận trên theo ngày đồng hồ nên máy chủ kiểm).
CREATE TABLE dbo.TimeSystem (
    Id        int          IDENTITY(1,1) NOT NULL, -- nội bộ, không công bố qua VW-01
    HotelId   int          NOT NULL, -- khách sạn (A-10); đúng một dòng mỗi khách sạn
    Date      datetime2    NOT NULL, -- ngày hệ thống (business date), ngày thuần: giờ luôn 00:00:00 (BR-M11-003); kiểu datetime2 theo F01
    CONSTRAINT PK_TimeSystem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TimeSystem_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TimeSystem_HotelId ON dbo.TimeSystem (HotelId);

-- NightAuditLog — Nhật ký đóng ngày: dòng Đóng ngày, Mở lại ngày, Sửa ngày hệ thống (MOD-11, F02, F03, F04, F05). CHỈ GHI THÊM: không sửa, không xoá qua ứng dụng (INV-01, BR-M11-005).
-- Nguồn: doc/modules/MOD-11_dong-ngay/05_du-lieu.md (kể cả đoạn cột kết quả kiểm và niêm phong, hợp đồng 0.4.10, 0.4.40) và 04_F02..F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60 (decisions.md).
-- Biến thể AUD2: chỉ CreatedDate (giờ Việt Nam UTC+7) và UserId (người thực hiện, mã người dùng của core); KHÔNG có CreatedUser, UpdatedDate, UpdatedUser, Status (OQ-M11-006, BR-M11-051). Không có ràng buộc duy nhất: một ngày có thể có nhiều dòng sau nhiều lần đóng và mở lại.
-- Action: ENightAuditAction (enums.md). Dòng mới nhất của khách sạn là dòng có Id lớn nhất của HotelId đó (BR-M11-033, BR-M11-099). Cột kết quả kiểm và niêm phong chỉ ghi ở dòng Close, trong cùng TX-08; HighWarningCount KHÔNG phải cột (tính từ CheckSummary, OQ-M11-018).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK): CK_NightAuditLog_Date, CK_NightAuditLog_Action, CK_NightAuditLog_Note, CK_NightAuditLog_PreviousDate, CK_NightAuditLog_CloseOnlyColumns, CK_NightAuditLog_SealTransactionCount; hai chỉ mục thường IX_NightAuditLog_HotelId_Id và IX_NightAuditLog_HotelId_Date cho các truy vấn BR-M11-033, BR-M11-054, BR-M11-099.
CREATE TABLE dbo.NightAuditLog (
    Id                    int             IDENTITY(1,1) NOT NULL, -- thứ tự dòng mới nhất theo Id (BR-M11-033)
    HotelId               int             NOT NULL, -- khách sạn (A-10); bất biến sau khi ghi
    Date                  datetime2       NOT NULL, -- ngày được thao tác, giờ 00:00:00 (BR-M11-003): Close = ngày vừa đóng; Reopen = ngày được mở lại (OQ-M11-002); SetDate = ngày mới N
    Action                tinyint         NOT NULL, -- ENightAuditAction: 0 Close (Đóng ngày), 1 Reopen (Mở lại ngày), 2 SetDate (Sửa ngày hệ thống); giá trị mới chỉ thêm ở cuối (CR-02)
    UserId                int             NOT NULL, -- mã người dùng của core (người bấm xác nhận); thay cho CreatedUser (AUD2)
    CreatedDate           datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M11-006)
    Note                  nvarchar(500)   NULL,     -- Close: tuỳ chọn; Reopen và SetDate: lý do bắt buộc (BR-M11-035, BR-M11-069)
    PreviousDate          date            NULL,     -- ngày hệ thống trước khi sửa; CHỈ dòng SetDate có giá trị (mục 2.3 hợp đồng, BR-M11-071)
    CheckCount            int             NULL,     -- chỉ dòng Close: số dòng kết quả kiểm đã chạy, theo cặp (mã kiểm, module) (BR-M11-085)
    WarningCount          int             NULL,     -- chỉ dòng Close: tổng số vướng Cảnh báo cần lý do, Cảnh báo và Cảnh báo cao của lần chạy có hiệu lực trong TX-08
    CheckSummary          nvarchar(max)   NULL,     -- chỉ dòng Close: các phần ngăn bằng ';', mỗi phần 'mã kiểm:mức:số vướng:số vướng theo người:lý do' (mức R, W, H; BR-M11-085)
    CheckDurationMs       int             NULL,     -- chỉ dòng Close: thời gian chạy mọi kiểm trong TX-08, mili giây
    SealTransactionCount  int             NULL,     -- chỉ dòng Close: số giao dịch có DateSystem bằng ngày vừa đóng, kể cả đảo dấu ở trang 100; không âm (BR-M11-086)
    SealRevenue           decimal(15,2)   NULL,     -- chỉ dòng Close: tổng Total của giao dịch Nature Revenue; giữ dấu lưu theo DC-09 (thường dương)
    SealPayment           decimal(15,2)   NULL,     -- chỉ dòng Close: tổng Total của giao dịch có Nature là thanh toán; giữ dấu lưu theo DC-09 (thường âm)
    SealCash              decimal(15,2)   NULL,     -- chỉ dòng Close: tổng Total của giao dịch IsCash true; số ròng, giữ dấu lưu (thường âm)
    CONSTRAINT PK_NightAuditLog PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NightAuditLog_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_NightAuditLog_Action CHECK (Action IN (0, 1, 2)),
    CONSTRAINT CK_NightAuditLog_Note CHECK (Action = 0 OR (Note IS NOT NULL AND LEN(LTRIM(RTRIM(Note))) > 0)),
    CONSTRAINT CK_NightAuditLog_PreviousDate CHECK ((Action = 2 AND PreviousDate IS NOT NULL) OR (Action <> 2 AND PreviousDate IS NULL)),
    CONSTRAINT CK_NightAuditLog_CloseOnlyColumns CHECK (Action = 0 OR (CheckCount IS NULL AND WarningCount IS NULL AND CheckSummary IS NULL AND CheckDurationMs IS NULL AND SealTransactionCount IS NULL AND SealRevenue IS NULL AND SealPayment IS NULL AND SealCash IS NULL)),
    CONSTRAINT CK_NightAuditLog_SealTransactionCount CHECK (SealTransactionCount IS NULL OR SealTransactionCount >= 0)
);
CREATE NONCLUSTERED INDEX IX_NightAuditLog_HotelId_Id ON dbo.NightAuditLog (HotelId, Id);
CREATE NONCLUSTERED INDEX IX_NightAuditLog_HotelId_Date ON dbo.NightAuditLog (HotelId, Date);

-- NightAuditAvailability — Số phòng khả dụng theo loại phòng, chốt lúc Đóng ngày (MOD-11, F02). CHỈ GHI THÊM trong TX-08, không sửa, không xoá (INV-01, BR-M11-060).
-- Nguồn: doc/modules/MOD-11_dong-ngay/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60 (decisions.md).
-- Duy nhất: (NightAuditLogId, RoomTypeId) — mỗi loại phòng một dòng cho mỗi dòng Close. Không có enum. KHÔNG có bốn cột kiểm toán, KHÔNG có Status, KHÔNG có HotelId (SRS không nêu; khách sạn suy ra từ dòng nhật ký Close mang NightAuditLogId).
-- Dòng Close trước bản 0.4.0 không có dòng ở bảng này (báo cáo tính trực tiếp). AvailableRooms bằng 0 vẫn ghi dòng. NightAuditLogId là mã dòng Close của nhật ký đóng ngày; RoomTypeId là mã loại phòng cùng khách sạn (kiểm ở máy chủ, không khoá ngoại).
-- ◐ [CẦN XÁC NHẬN] Khoá chính TỔ HỢP (NightAuditLogId, RoomTypeId) theo SRS ("đề xuất") thay cho Id IDENTITY của A-60 (đã có tiền lệ khoá chính tổ hợp ở các bảng nội bộ khác); CK_NightAuditAvailability_AvailableRooms và IX_NightAuditAvailability_RoomTypeId (cột tham chiếu cho đếm tham chiếu DC-12, A-62 điểm 7) do AI đặt.
CREATE TABLE dbo.NightAuditAvailability (
    NightAuditLogId  int  NOT NULL, -- mã dòng Close của nhật ký đóng ngày vừa ghi trong cùng giao dịch (BR-M11-060)
    RoomTypeId       int  NOT NULL, -- loại phòng của khách sạn có ít nhất một phòng thuộc khu vực cho thuê phòng
    AvailableRooms   int  NOT NULL, -- số phòng đang sử dụng, thuộc khu vực cho thuê phòng, không có khoá hiệu lực tại ngày vừa đóng; từ 0 trở lên, không sửa sau khi ghi
    CONSTRAINT PK_NightAuditAvailability PRIMARY KEY CLUSTERED (NightAuditLogId, RoomTypeId),
    CONSTRAINT CK_NightAuditAvailability_AvailableRooms CHECK (AvailableRooms >= 0)
);
CREATE NONCLUSTERED INDEX IX_NightAuditAvailability_RoomTypeId ON dbo.NightAuditAvailability (RoomTypeId);

COMMIT TRANSACTION;
GO
SET NOEXEC OFF;
GO
