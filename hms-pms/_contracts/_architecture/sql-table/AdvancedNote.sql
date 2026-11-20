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
