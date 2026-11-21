-- StockCount — Đầu phiếu kiểm kê kho: mỗi phiếu thuộc đúng một kho, gồm nhiều dòng StockCountLine (MOD-12, F04, F06).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockCount") và 04_F04, F06_*.md (bảng Trường dữ liệu); BR-M12-049, BR-M12-050, BR-M12-053, BR-M12-059 đến BR-M12-062, BR-M12-073, BR-M12-082; SM-10 (hợp đồng). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Enum: Status = EStockCountStatus (SM-10). KK.Bo của luồng 8 (xoá phiếu nháp, K62) KHÔNG phải giá trị: phiếu Nháp bị xoá thật cùng các dòng của nó. Phiếu không phải sổ cái: chỉ phiếu Nháp sửa và xoá được (BR-M12-050). UpdatedDate cùng Status là dấu so sánh-rồi-ghi (BR-M12-073); HotelId và WarehouseId bất biến sau khi tạo (BR-M12-001, BR-M12-082). Không có ràng buộc duy nhất (một khách sạn có nhiều phiếu Nháp cùng lúc, BR-M12-051).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockCount_Status, _CountDate, _Reason, _ResolveNote, _Threshold, _Submitted, _Resolved; WarehouseId, CountDate, CreatedDate không DEFAULT; hai chỉ mục thường. Luật "người duyệt khác người lập và người gửi" (BR-M12-059) KHÔNG đặt ở DB vì OQ-M12-018 còn mở.
CREATE TABLE dbo.StockCount (
    Id                            int             IDENTITY(1,1) NOT NULL, -- số phiếu (BR-M12-049)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M12-001)
    WarehouseId                   int             NOT NULL, -- kho của phiếu, cùng khách sạn; chọn khi lập phiếu, bất biến (BR-M12-082); mặc định ứng dụng là Kho chính, không đặt DEFAULT ở DB
    Status                        tinyint         NOT NULL CONSTRAINT DF_StockCount_Status DEFAULT (0), -- EStockCountStatus: 0 Draft (Nháp), 1 PendingApproval (Chờ duyệt), 2 Posted (Đã ghi), 3 Rejected (Từ chối); giá trị mới chỉ thêm ở cuối (CR-02)
    CountDate                     datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00): ngày hệ thống lúc lập phiếu (BR-M12-051)
    Reason                        nvarchar(400)   NOT NULL, -- lý do kiểm kê, 1 đến 400 ký tự sau khi bỏ khoảng trắng đầu cuối (BR-M12-033)
    SubmittedUser                 int             NULL,     -- người bấm Ghi phiếu làm phiếu sang Chờ duyệt (BR-M12-053)
    SubmittedDate                 datetime2       NULL,     -- thời điểm phiếu sang Chờ duyệt (BR-M12-053)
    ThresholdAtSubmit             decimal(15,2)   NULL,     -- CF-21 lúc phiếu sang Chờ duyệt (BR-M12-053, BR-M12-062); số nguyên đồng từ 0 trở lên
    ResolvedUser                  int             NULL,     -- người duyệt hoặc từ chối (BR-M12-059)
    ResolvedDate                  datetime2       NULL,     -- thời điểm duyệt hoặc từ chối (BR-M12-060, BR-M12-061)
    ResolveNote                   nvarchar(500)   NULL,     -- ghi chú duyệt hoặc lý do từ chối, 1 đến 500 ký tự (BR-M12-060, BR-M12-061)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm lập phiếu, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người lập; 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- đặt khi phiếu hoặc một dòng của phiếu đổi, luôn lớn hơn giá trị cũ (BR-M12-073)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_StockCount PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockCount_Status CHECK (Status IN (0, 1, 2, 3)),
    CONSTRAINT CK_StockCount_CountDate CHECK (CountDate = CAST(CAST(CountDate AS date) AS datetime2)),
    CONSTRAINT CK_StockCount_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
    CONSTRAINT CK_StockCount_ResolveNote CHECK (ResolveNote IS NULL OR LEN(LTRIM(RTRIM(ResolveNote))) > 0),
    CONSTRAINT CK_StockCount_Threshold CHECK (ThresholdAtSubmit IS NULL OR (ThresholdAtSubmit >= 0 AND ThresholdAtSubmit = ROUND(ThresholdAtSubmit, 0))),
    CONSTRAINT CK_StockCount_Submitted CHECK ((Status = 0 AND SubmittedUser IS NULL AND SubmittedDate IS NULL AND ThresholdAtSubmit IS NULL) OR (Status IN (1, 3) AND SubmittedUser IS NOT NULL AND SubmittedDate IS NOT NULL AND ThresholdAtSubmit IS NOT NULL) OR Status = 2),
    CONSTRAINT CK_StockCount_Resolved CHECK ((Status IN (0, 1) AND ResolvedUser IS NULL AND ResolvedDate IS NULL AND ResolveNote IS NULL) OR (Status = 3 AND ResolvedUser IS NOT NULL AND ResolvedDate IS NOT NULL AND ResolveNote IS NOT NULL) OR Status = 2)
);
CREATE NONCLUSTERED INDEX IX_StockCount_HotelId_Status_CountDate ON dbo.StockCount (HotelId, Status, CountDate);
CREATE NONCLUSTERED INDEX IX_StockCount_WarehouseId ON dbo.StockCount (WarehouseId);
