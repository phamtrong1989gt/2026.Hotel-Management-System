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
