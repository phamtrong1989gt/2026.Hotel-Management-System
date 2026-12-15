/*
   2026-12-15 — einvoice-nguoi-mua-gom-phong-tra-cuu-mst (PMS): phần DB của lượt «hoá đơn điện tử một màn» (quyết định EInvoice #35 đến #41).
     A. dbo.EInvoice THÊM 5 cột:
          BuyerKind            tinyint       NULL            kiểu người mua theo NĐ 254/2026: 0 Cá nhân · 1 Đơn vị · 2 Người tiêu dùng; NULL = hoá đơn cũ chưa chọn kiểu.
          BuyerNationalityId   int           NULL            quốc tịch người mua (khách nước ngoài) — mã danh mục của lõi, không khoá ngoại.
          BuyerNationality     nvarchar(200) NULL            tên quốc tịch chụp lúc lưu (gửi nhà cung cấp).
          RoomNightsGrouped    bit NOT NULL mặc định 0      nháp gom tiền phòng theo đêm liền nhau (#37).
          LinesAdjusted        bit NOT NULL mặc định 0      nháp đã điều chỉnh dòng bằng tay (#39).
     B. dbo.EInvoiceTaxLookupSource (BẢNG MỚI, DÙNG CHUNG mọi khách sạn — KHÔNG có HotelId): nguồn tra cứu mã số thuế (#41). HeadersEnc là cột MÃ HOÁ (AES-256-GCM của lõi).
   Không khoá ngoại, chỉ THÊM, dữ liệu cũ giữ nguyên (cột mới NULL hoặc có mặc định).

   Mã EF đi kèm: Domain/EInvoice.cs · Domain/EInvoiceTaxLookupSource.cs · Persistence/Configurations.
   DDL nền: _contracts/_architecture/sql-table/EInvoice.sql · EInvoiceTaxLookupSource.sql.
   THỨ TỰ TRIỂN KHAI: chạy script TRƯỚC khi chạy bản API mới (bản mới đọc / ghi các cột này; thiếu cột ⇒ lỗi SQL «Invalid column name»).
   Bản API cũ chạy tiếp được sau script (cột mới NULL hoặc có mặc định, bản cũ không nêu cột khi ghi).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM cột / bảng). Chạy lặp an toàn: CÓ (IF COL_LENGTH / OBJECT_ID; đã có mà sai định nghĩa ⇒ dừng 52702, không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng dbo.EInvoice đã có + adm.SchemaVersion.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 cột / bảng đã có nhưng sai định nghĩa · 52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-15_einvoice-nguoi-mua-gom-phong-tra-cuu-mst.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; mất giá trị đã nhập ở các cột / bảng mới, không mất dữ liệu khác):
          ALTER TABLE dbo.EInvoice DROP CONSTRAINT CK_EInvoice_BuyerKind, DF_EInvoice_RoomNightsGrouped, DF_EInvoice_LinesAdjusted;
          ALTER TABLE dbo.EInvoice DROP COLUMN BuyerKind, BuyerNationalityId, BuyerNationality, RoomNightsGrouped, LinesAdjusted;
          DROP TABLE dbo.EInvoiceTaxLookupSource;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-15_einvoice-nguoi-mua-gom-phong-tra-cuu-mst.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.EInvoice', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.EInvoice, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

-- Cột đã có thì phải ĐÚNG kiểu / cho trống; sai định nghĩa ⇒ dừng TRƯỚC khi đổi gì.
DECLARE @Col TABLE (Name sysname NOT NULL, TypeName sysname NOT NULL, IsNullable bit NOT NULL, MaxLength smallint NOT NULL);
INSERT @Col (Name, TypeName, IsNullable, MaxLength) VALUES
    (N'BuyerKind',          N'tinyint',  1, 1),
    (N'BuyerNationalityId', N'int',      1, 4),
    (N'BuyerNationality',   N'nvarchar', 1, 400),
    (N'RoomNightsGrouped',  N'bit',      0, 1),
    (N'LinesAdjusted',      N'bit',      0, 1);

IF EXISTS (SELECT 1 FROM @Col x
           JOIN sys.columns c ON c.object_id = OBJECT_ID(N'dbo.EInvoice') AND c.name = x.Name COLLATE DATABASE_DEFAULT
           JOIN sys.types t ON t.user_type_id = c.user_type_id
           WHERE t.name <> x.TypeName COLLATE DATABASE_DEFAULT OR c.is_nullable <> x.IsNullable OR c.max_length <> x.MaxLength)
    THROW 52702, N'Cột của dbo.EInvoice đã có nhưng sai định nghĩa (BuyerKind tinyint NULL · BuyerNationalityId int NULL · BuyerNationality nvarchar(200) NULL · RoomNightsGrouped bit NOT NULL · LinesAdjusted bit NOT NULL). Không có gì bị đổi.', 1;

-- Bảng nguồn tra cứu đã có thì từng cột phải đủ và ĐÚNG kiểu / cho trống / độ dài (max_length tính theo byte; datetime2 không so độ dài vì phụ thuộc độ chính xác); lệch ⇒ dừng, không đổi gì.
DECLARE @SrcCol TABLE (Name sysname NOT NULL, TypeName sysname NOT NULL, IsNullable bit NOT NULL, MaxLength smallint NULL);
INSERT @SrcCol (Name, TypeName, IsNullable, MaxLength) VALUES
    (N'Id',             N'int',       0, 4),
    (N'SortOrder',      N'int',       0, 4),
    (N'Name',           N'nvarchar',  0, 200),
    (N'IsActive',       N'bit',       0, 1),
    (N'Method',         N'tinyint',   0, 1),
    (N'Url',            N'nvarchar',  0, 1000),
    (N'Body',           N'nvarchar',  1, 8000),
    (N'HeadersEnc',     N'varbinary', 1, 8000),
    (N'TimeoutSeconds', N'int',       0, 4),
    (N'SuccessPath',    N'nvarchar',  1, 400),
    (N'SuccessValue',   N'nvarchar',  1, 400),
    (N'NamePath',       N'nvarchar',  0, 400),
    (N'AddressPath',    N'nvarchar',  0, 400),
    (N'StatusPath',     N'nvarchar',  1, 400),
    (N'EmailPath',      N'nvarchar',  1, 400),
    (N'LastTestOk',     N'bit',       1, 1),
    (N'LastTestAt',     N'datetime2', 1, NULL),
    (N'CreatedDate',    N'datetime2', 0, NULL),
    (N'CreatedUser',    N'int',       0, 4),
    (N'UpdatedDate',    N'datetime2', 1, NULL),
    (N'UpdatedUser',    N'int',       1, 4);

IF OBJECT_ID(N'dbo.EInvoiceTaxLookupSource', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM @SrcCol x
               LEFT JOIN sys.columns c ON c.object_id = OBJECT_ID(N'dbo.EInvoiceTaxLookupSource') AND c.name = x.Name COLLATE DATABASE_DEFAULT
               LEFT JOIN sys.types t ON t.user_type_id = c.user_type_id
               WHERE c.column_id IS NULL OR t.name <> x.TypeName COLLATE DATABASE_DEFAULT OR c.is_nullable <> x.IsNullable
                  OR (x.MaxLength IS NOT NULL AND c.max_length <> x.MaxLength))
    THROW 52702, N'dbo.EInvoiceTaxLookupSource đã có nhưng thiếu cột hoặc sai kiểu / cho trống / độ dài (định nghĩa khác bản của script). Không có gì bị đổi.', 1;

BEGIN TRAN;

IF COL_LENGTH(N'dbo.EInvoice', N'BuyerKind') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.EInvoice ADD BuyerKind tinyint NULL;');
    PRINT N'  + thêm dbo.EInvoice.BuyerKind';
END
ELSE PRINT N'  = đã có dbo.EInvoice.BuyerKind';

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_EInvoice_BuyerKind' AND parent_object_id = OBJECT_ID(N'dbo.EInvoice'))
BEGIN
    EXEC (N'ALTER TABLE dbo.EInvoice ADD CONSTRAINT CK_EInvoice_BuyerKind CHECK (BuyerKind IS NULL OR BuyerKind IN (0, 1, 2));');
    PRINT N'  + thêm CK_EInvoice_BuyerKind';
END

IF COL_LENGTH(N'dbo.EInvoice', N'BuyerNationalityId') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.EInvoice ADD BuyerNationalityId int NULL;');
    PRINT N'  + thêm dbo.EInvoice.BuyerNationalityId';
END

IF COL_LENGTH(N'dbo.EInvoice', N'BuyerNationality') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.EInvoice ADD BuyerNationality nvarchar(200) NULL;');
    PRINT N'  + thêm dbo.EInvoice.BuyerNationality';
END

IF COL_LENGTH(N'dbo.EInvoice', N'RoomNightsGrouped') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.EInvoice ADD RoomNightsGrouped bit NOT NULL CONSTRAINT DF_EInvoice_RoomNightsGrouped DEFAULT (0);');
    PRINT N'  + thêm dbo.EInvoice.RoomNightsGrouped';
END

IF COL_LENGTH(N'dbo.EInvoice', N'LinesAdjusted') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.EInvoice ADD LinesAdjusted bit NOT NULL CONSTRAINT DF_EInvoice_LinesAdjusted DEFAULT (0);');
    PRINT N'  + thêm dbo.EInvoice.LinesAdjusted';
END

IF OBJECT_ID(N'dbo.EInvoiceTaxLookupSource', N'U') IS NULL
BEGIN
    EXEC (N'CREATE TABLE dbo.EInvoiceTaxLookupSource (
        Id              int             IDENTITY(1,1) NOT NULL,
        SortOrder       int             NOT NULL,
        Name            nvarchar(100)   NOT NULL,
        IsActive        bit             NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_IsActive DEFAULT (1),
        Method          tinyint         NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_Method DEFAULT (0),
        Url             nvarchar(500)   NOT NULL,
        Body            nvarchar(4000)  NULL,
        HeadersEnc      varbinary(8000) NULL,
        TimeoutSeconds  int             NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_TimeoutSeconds DEFAULT (10),
        SuccessPath     nvarchar(200)   NULL,
        SuccessValue    nvarchar(200)   NULL,
        NamePath        nvarchar(200)   NOT NULL,
        AddressPath     nvarchar(200)   NOT NULL,
        StatusPath      nvarchar(200)   NULL,
        EmailPath       nvarchar(200)   NULL,
        LastTestOk      bit             NULL,
        LastTestAt      datetime2       NULL,
        CreatedDate     datetime2       NOT NULL,
        CreatedUser     int             NOT NULL,
        UpdatedDate     datetime2       NULL,
        UpdatedUser     int             NULL,
        CONSTRAINT PK_EInvoiceTaxLookupSource PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_EInvoiceTaxLookupSource_Method CHECK (Method IN (0, 1)),
        CONSTRAINT CK_EInvoiceTaxLookupSource_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
        CONSTRAINT CK_EInvoiceTaxLookupSource_Url CHECK (Url LIKE N''https://%''),
        CONSTRAINT CK_EInvoiceTaxLookupSource_Timeout CHECK (TimeoutSeconds BETWEEN 1 AND 30),
        CONSTRAINT CK_EInvoiceTaxLookupSource_SortOrder CHECK (SortOrder >= 0)
    );');
    PRINT N'  + tạo dbo.EInvoiceTaxLookupSource';
END
ELSE PRINT N'  = đã có dbo.EInvoiceTaxLookupSource';

-- kiểm cuối: đủ cột đúng định nghĩa và có bảng mới.
IF (SELECT COUNT(*) FROM @Col x
    JOIN sys.columns c ON c.object_id = OBJECT_ID(N'dbo.EInvoice') AND c.name = x.Name COLLATE DATABASE_DEFAULT
    JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE t.name = x.TypeName COLLATE DATABASE_DEFAULT AND c.is_nullable = x.IsNullable AND c.max_length = x.MaxLength) <> 5
   OR OBJECT_ID(N'dbo.EInvoiceTaxLookupSource', N'U') IS NULL
    THROW 52710, N'Lược đồ sau khi thêm không đúng định nghĩa. Không có gì bị đổi.', 1;

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT).';
END;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-15_einvoice-nguoi-mua-gom-phong-tra-cuu-mst.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-15_einvoice-nguoi-mua-gom-phong-tra-cuu-mst.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
