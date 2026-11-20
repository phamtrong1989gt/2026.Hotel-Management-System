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
