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
