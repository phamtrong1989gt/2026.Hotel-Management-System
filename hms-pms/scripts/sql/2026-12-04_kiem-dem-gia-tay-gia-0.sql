/*
   2026-12-04 — kiem-dem-gia-tay-gia-0 (PMS): script KIỂM CHỈ ĐỌC — liệt kê đêm giá 0 do LỖI CŨ «đêm mới của phòng-đơn giá tay theo đêm lấy ReservationRoom.Price = 0»
     (MOD-06 · module #28 Reservation · F-06-04 R-06-04-13 + F-06-05 R-06-05-16; backlog Reservation, decisions #97; mã đã sửa 2026-12-04 ở ReservationService.Rooms.cs / .CheckIn.cs).
   Lỗi: đơn tạo với giá tay KHÁC NHAU TỪNG ĐÊM (ManualPrices) lưu ReservationRoom.Price = 0 (đúng R-06-02-12) nhưng đêm kéo dài / đổi ngày (EditRoom) và đêm bù lúc Check-in
     đọc cột đó ⇒ ghi ReservationRoomPrice.Price = 0, IsManual = 1. Mã mới (DEV CHỐT 2026-12-04, decisions #97): đêm mới của MỌI phòng-đơn LUÔN tra bảng giá VW-08 (IsManual 0), thiếu ⇒ THIEU_GIA.

   KHÔNG ĐỔI DỮ LIỆU: chỉ SELECT, không giao dịch, không ghi adm.SchemaVersion. Sửa giá từng đêm do người có quyền làm bằng «Sửa giá theo đêm» (EditRoomPrice, R-06-04-17 — có nhật ký + lý do);
     đêm ĐÃ có tiền phòng (cột HasRoomCharge = 1) thì sửa giá KHÔNG đổi giao dịch đã ghi — xử lý ở Folio (điều chỉnh), quyết định của nghiệp vụ.
   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). Tự dừng (52002) nếu thiếu bảng hoặc thấy adm.IdpSession / adm.App (CSDL SSO).

   Kết quả 1 «NGHI LỖI»: đêm giá tay giá 0, ghi SAU lúc tạo phòng-đơn (CreatedDate dòng giá > CreatedDate phòng-đơn), phòng-đơn giá tay (IsDefaultPrice 0) có Price = 0, và phòng-đơn còn ÍT NHẤT
     một đêm giá tay khác giá > 0 ⇒ gần như chắc là lỗi. Theo #97 đêm này ĐÚNG RA mang giá bảng giá ⇒ sửa ở lưới «Sửa giá»: «tra lại bảng giá» (hoặc nhập tay nếu nghiệp vụ muốn). Cột NearestManualPrice = giá tay > 0 của đêm gần nhất trước (không có thì sau) — CHỈ THAM KHẢO.
   Kết quả 2 «CẦN XEM»: như trên nhưng MỌI đêm giá tay của phòng-đơn đều 0 ⇒ có thể là giá tay 0 nhập tường minh (được phép kèm lý do, R-06-02-12) — đối chiếu nhật ký «Giá nhập tay» của đơn.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -W -s "|" -i scripts\sql\2026-12-04_kiem-dem-gia-tay-gia-0.sql   (chạy ở thư mục repo hms-pms)
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.ReservationRoomPrice', N'U') IS NULL OR OBJECT_ID(N'dbo.ReservationRoom', N'U') IS NULL OR OBJECT_ID(N'dbo.Reservation', N'U') IS NULL
   OR OBJECT_ID(N'dbo.[Transaction]', N'U') IS NULL OR COL_LENGTH(N'dbo.ReservationRoomPrice', N'IsManual') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng / cột: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS đã chạy 2026-12-03_reservation-room-price-is-manual.sql (cần dbo.ReservationRoomPrice.IsManual, dbo.ReservationRoom, dbo.Reservation, dbo.[Transaction]; KHÔNG được có adm.IdpSession / adm.App). Không có gì bị đổi.', 1;

WITH Suspect AS (
    SELECT p.Id AS PriceId, p.ReservationRoomId, p.Date, p.CreatedDate AS PriceCreatedDate, p.CreatedUser AS PriceCreatedUser,
           rr.ReservationId, rr.HotelId, rr.Status AS RoomStatus, rr.RoomId, rr.CreatedDate AS RoomCreatedDate,
           CASE WHEN EXISTS (SELECT 1 FROM dbo.ReservationRoomPrice o
                             WHERE o.ReservationRoomId = p.ReservationRoomId AND o.IsEffective = 1 AND o.IsManual = 1 AND o.Price > 0) THEN 1 ELSE 0 END AS HasPositiveManual
    FROM dbo.ReservationRoomPrice p
    JOIN dbo.ReservationRoom rr ON rr.Id = p.ReservationRoomId
    WHERE p.IsEffective = 1 AND p.IsManual = 1 AND p.Price = 0
      AND rr.IsDefaultPrice = 0 AND rr.Price = 0 AND rr.RentalType = 0
      AND p.CreatedDate > rr.CreatedDate   -- dòng ghi SAU lúc tạo phòng-đơn: đêm kéo dài / đổi ngày / bù lúc Check-in (Tạo đơn, Thêm phòng ghi cùng thời điểm)
)
SELECT CASE s.HasPositiveManual WHEN 1 THEN N'NGHI LỖI' ELSE N'CẦN XEM' END AS Kind,
       r.BookingReference, s.HotelId, s.ReservationId, s.ReservationRoomId, s.RoomStatus, s.RoomId, CONVERT(char(10), s.Date, 23) AS Night,
       s.PriceId, s.PriceCreatedDate, s.PriceCreatedUser,
       COALESCE(prev.Price, nxt.Price) AS NearestManualPrice,   -- tham khảo; theo #97 giá đúng là giá bảng giá
       CASE WHEN EXISTS (SELECT 1 FROM dbo.[Transaction] t   -- VW-06 «đêm đã có tiền phòng»: ROOM_DAY gốc, không trang 100, theo phòng phát sinh, ngày = DateSystem
                         WHERE t.ReservationId = s.ReservationId AND t.UseReservationRoomId = s.ReservationRoomId AND t.BindingCode = 'ROOM_DAY' AND t.Page <> 100
                           AND ISNULL(t.ReferentType, 255) <> 2 AND ISNULL(t.PostMode, 0) <> 1 AND CAST(t.DateSystem AS date) = CAST(s.Date AS date)) THEN 1 ELSE 0 END AS HasRoomCharge
FROM Suspect s
JOIN dbo.Reservation r ON r.Id = s.ReservationId
OUTER APPLY (SELECT TOP (1) o.Price FROM dbo.ReservationRoomPrice o
             WHERE o.ReservationRoomId = s.ReservationRoomId AND o.IsEffective = 1 AND o.IsManual = 1 AND o.Price > 0 AND o.Date < s.Date ORDER BY o.Date DESC) prev
OUTER APPLY (SELECT TOP (1) o.Price FROM dbo.ReservationRoomPrice o
             WHERE o.ReservationRoomId = s.ReservationRoomId AND o.IsEffective = 1 AND o.IsManual = 1 AND o.Price > 0 AND o.Date > s.Date ORDER BY o.Date ASC) nxt
ORDER BY s.HasPositiveManual DESC, s.HotelId, r.BookingReference, s.ReservationRoomId, s.Date;

-- Tổng hợp theo khách sạn (đọc nhanh): số đêm «nghi lỗi» và tổng số đêm giá tay 0 ghi sau lúc tạo phòng-đơn (nghi lỗi + cần xem).
SELECT x.HotelId, SUM(x.HasPositiveManual) AS SuspectNights, COUNT(*) AS ZeroManualNightsAddedLater
FROM (
    SELECT rr.HotelId,
           CASE WHEN EXISTS (SELECT 1 FROM dbo.ReservationRoomPrice o
                             WHERE o.ReservationRoomId = p.ReservationRoomId AND o.IsEffective = 1 AND o.IsManual = 1 AND o.Price > 0) THEN 1 ELSE 0 END AS HasPositiveManual
    FROM dbo.ReservationRoomPrice p
    JOIN dbo.ReservationRoom rr ON rr.Id = p.ReservationRoomId
    WHERE p.IsEffective = 1 AND p.IsManual = 1 AND p.Price = 0 AND rr.IsDefaultPrice = 0 AND rr.Price = 0 AND rr.RentalType = 0 AND p.CreatedDate > rr.CreatedDate
) x
GROUP BY x.HotelId
ORDER BY x.HotelId;
