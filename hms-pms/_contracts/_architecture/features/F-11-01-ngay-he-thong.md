---
id: F-11-01
name: Ngày hệ thống
module: NightAudit
module_no: 11
actor: Hệ thống — Hệ thống
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.4 §3 K22, doc/modules/MOD-11_dong-ngay/04_F01_ngay-he-thong.md, doc/modules/MOD-11_dong-ngay/01_quy-tac-chung.md, doc/modules/MOD-11_dong-ngay/05_du-lieu.md, doc/modules/MOD-11_dong-ngay/07_nghiem-thu_F01.md, F-02-01 R-02-01-30 R-02-01-33 R-02-01-34, A-09, A-10, A-55, A-56, A-59, A-60, A-61, A-65, A-67, A-68, Q-57, Q-60, BR-M11-001, BR-M11-002, BR-M11-003, BR-M11-004, BR-M11-006, BR-M11-007, BR-M11-008, BR-M11-010, BR-M11-011, BR-M11-012, BR-M11-013, BR-M11-014, BR-M11-055, EV-18, XF-01, INV-24, INV-04]
tables:
  - sql-table/TimeSystem.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
enums: []
open: []
---

# F-11-01 — Ngày hệ thống

## Mục tiêu
Giữ **ngày hệ thống** (ngày kinh doanh) của từng khách sạn: mỗi khách sạn có đúng một dòng `TimeSystem`, công bố qua VW-01 cho mọi module đọc, và hiển thị cho người dùng. **Chức năng là bên nhận EV-18 của K77 (Tạo khách sạn, F-02-01)**: khi MOD-02 tạo khách sạn, MOD-11 nhận sự kiện ĐỒNG BỘ trong cùng giao dịch và tạo dòng `TimeSystem` với ngày hệ thống bắt đầu. Sau đó `Date` chỉ đổi bằng ba lệnh của chức năng khác trong MOD-11 (Đóng ngày, Mở lại ngày, Sửa ngày hệ thống).

Chức năng thuộc một key của tệp luồng (`16_NEW_BusinessFlow.md` mục 2.4 và §3), tác nhân **Hệ thống**, không có quyền, không có hành động nhật ký:

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng | Tình trạng |
|---|---|---|---|---|---|
| **K22** | Khởi tạo ngày hệ thống khi tạo khách sạn (nhận EV-18) | — | — → `NG.Mo` (ngày hệ thống bắt đầu đang mở) | — | `he-thong` |

Ngày hệ thống là **dữ liệu, không phải trạng thái**: chỉ có MỘT trạng thái `NG.Mo`; Đóng ngày, Mở lại ngày và Sửa ngày chỉ đổi giá trị ngày nên ghi "giữ" (SM-03). Phần xem (M11-F01-VIEW) và công bố VW-01 không đổi trạng thái nên không phải key.

## Tiền điều kiện
- **K22 (hệ thống làm):** MOD-02 đang chạy K77 và đã ghi `Hotel` trong cùng giao dịch; ngày hệ thống bắt đầu do Quản trị viên nhập ở hộp thêm khách sạn (F-02-01 R-02-01-27). Không có người dùng thao tác riêng và không cần quyền riêng cho K22 (chạy dưới ngữ cảnh người đang tạo khách sạn).
- Khách sạn chưa có dòng `TimeSystem` (INV-24).
- **Xem ngày hệ thống:** người dùng đã đăng nhập qua SSO, khách sạn đã chọn thuộc tập khách sạn được gán (INV-05) và chọn rồi không đổi (D13); giai đoạn 1 luồng phẳng (A-10, D12). Khách sạn chưa có dòng thì màn chỉ hiện thông báo (R-11-01-17).
- Bảng đã có: `sql-table/TimeSystem.sql` (A-68). **Chưa có** `EventInbox` / `EventOutbox` (chờ outbox ở lõi, A-55); EV-18 đồng bộ không dùng chúng (R-11-01-11): xem Tác động bảng và Còn mở.

## Luồng chính
**Khởi tạo ngày hệ thống — key K22 (— → `NG.Mo`)** (EV-18, không có mã hành động của người dùng)
1. Ở K77 (F-02-01, bước 4), MOD-02 phát EV-18 ĐỒNG BỘ trong cùng giao dịch tạo khách sạn; sự kiện chỉ mang `HotelId` của khách sạn mới và ngày hệ thống bắt đầu (`InitialBusinessDate`) (F-02-01, 06_tich-hop mục EV-18); không có `EventId` vì bên nhận chạy ĐỒNG BỘ trong cùng giao dịch.
2. MOD-11 nhận sự kiện ngay trong giao dịch K77. Không có bước kiểm `EventId` hay hộp nhận: chống lặp chỉ nhờ chỉ mục duy nhất `HotelId` của `TimeSystem` (INV-24, R-11-01-11).
3. MOD-11 chuẩn hoá ngày bắt đầu: thiếu hoặc không phải ngày hợp lệ thì từ chối; giá trị có phần giờ thì đổi sang giờ UTC+7 (nếu mang độ lệch múi giờ) hoặc coi là giờ UTC+7 (nếu không mang), lấy phần ngày, đặt giờ 00:00:00.
4. Trên ngày sau khi cắt, MOD-11 kiểm: không lớn hơn ngày đồng hồ UTC+7 cộng một ngày; không trước 2000-01-01; khách sạn chưa có dòng `TimeSystem`.
5. Một điều kiện sai: MOD-11 từ chối với thông điệp ở mục Ngoại lệ; vì EV-18 đồng bộ nên giao dịch K77 không thành công — không tạo khách sạn, không sao chép ba mức thuế phí mặc định, không tạo Kho chính; thông điệp hiện ở hộp thêm khách sạn của F-02-01.
6. Hợp lệ: MOD-11 ghi đúng MỘT dòng `TimeSystem` (`HotelId`, `Date` = ngày bắt đầu 00:00:00) trong cùng giao dịch rồi trả thành công cho K77. Khách sạn mới có ngày hệ thống đang mở bằng ngày bắt đầu. Không ghi `NightAuditLog`.

**Xem ngày hệ thống** (M11-F01-VIEW; Nhân viên ca đêm, Quản lý, Kế toán)
1. Người dùng mở chức năng với khách sạn đã chọn: hệ thống đọc dòng `TimeSystem` của khách sạn.
2. Có dòng: hiện ngày hệ thống (`Date`), ngày đồng hồ UTC+7 (`ClockDate`, tính ra) và số ngày chênh lệch (`LagDays` = `ClockDate` trừ `Date`, tính ra, không lưu): dương là ngày hệ thống trễ, âm là vượt ngày đồng hồ.
3. Không có dòng: hiện "Khách sạn chưa có ngày hệ thống", các ô còn lại để trống.
4. Bấm Làm mới: đọc lại từ VW-01 và cập nhật các ô.

**Công bố và kiểm ngày lúc ghi** (không có người thao tác; do module khác dùng)
1. Module bất kỳ đọc ngày hệ thống chỉ qua VW-01: đúng hai giá trị `HotelId` và `Date`, một dòng cho mỗi khách sạn đã khởi tạo.
2. Module chủ lệnh ghi tiền (MOD-08) giữ `ExpectedDate` từ lúc mở form, lúc commit lấy khoá chia sẻ dòng `TimeSystem`, đọc `Date` qua VW-01 và so; khác thì `ERR-DAY`, không ghi gì. MOD-11 chỉ công bố ngày, không đăng ký kiểm vào GATE-09.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-11-01-1 | Chức năng thuộc MỘT key: K22 (Hệ thống, — → `NG.Mo`, không quyền, không hành động nhật ký, tình trạng `he-thong`). K22 là điểm nhận EV-18 của K77 (F-02-01): MOD-11 tạo dòng `TimeSystem` khi MOD-02 tạo khách sạn, không có màn hay nút tạo dòng. | 16_NEW_BusinessFlow §2.4 §3 K22, BR-M11-010 |
| R-11-01-2 | Mỗi khách sạn có đúng MỘT dòng `TimeSystem`; `HotelId` duy nhất (chỉ mục `UX_TimeSystem_HotelId`, duy nhất thường, không lọc). Cố tạo dòng thứ hai, qua EV-18 hoặc ghi trực tiếp, bị từ chối và dòng cũ giữ nguyên. | BR-M11-002, INV-24, A-60, AC-M11-003 |
| R-11-01-3 | Khi nhận EV-18, MOD-11 tạo đúng một dòng `TimeSystem` với `HotelId` của khách sạn mới và `Date` bằng ngày hệ thống bắt đầu trong sự kiện, giờ 00:00:00; trong cùng giao dịch với việc tạo khách sạn. | BR-M11-010, XF-01 bước 3, AC-M11-011 |
| R-11-01-4 | EV-18 được nhận ĐỒNG BỘ: MOD-11 từ chối thì giao dịch K77 không thành công, không để lại khách sạn, mức thuế phí, Kho chính hay dòng `TimeSystem` nào. Điểm nhận đồng bộ là giao diện do MOD-02 công bố, MOD-11 đăng ký qua DI (ngoại lệ A-08 của luật B3). | BR-M11-011, F-02-01 R-02-01-30, R-02-01-33, R-02-01-34 |
| R-11-01-5 | Ngày bắt đầu thiếu hoặc không phải ngày hợp lệ thì MOD-11 từ chối với mã `START_DATE_REQUIRED` (mã và điều kiện dùng chung với F-02-01 R-02-01-28; không có mã riêng `START_DATE_INVALID`), giao dịch tạo khách sạn không thành công, không có khách sạn mới và không có dòng `TimeSystem` mới. | BR-M11-011, AC-M11-012, F-02-01 R-02-01-28; mã dùng chung [AI đề xuất, Q-73] |
| R-11-01-6 | Cận trên (kiểm lại ở máy chủ kể cả khi gọi thẳng, không qua form MOD-02): ngày bắt đầu lớn hơn ngày đồng hồ UTC+7 cộng một ngày thì từ chối với mã `START_DATE_TOO_LATE` (cùng mã và cùng câu chữ với F-02-01 R-02-01-28, chỉ thêm tiền tố "Không tạo được khách sạn: " theo BR-M11-011); đúng bằng ngày đồng hồ cộng một ngày hoặc nhỏ hơn thì chấp nhận. Lý do: khách sạn không đóng được ngày và Sửa ngày hệ thống cũng chặn cùng ngưỡng. | BR-M11-011, BR-M11-055, AC-M11-162, BR-M02-094; mã dùng chung [AI đề xuất, Q-73] |
| R-11-01-7 | Cận dưới cứng: ngày bắt đầu trước 2000-01-01 thì từ chối với mã `START_DATE_TOO_EARLY` (cùng mã và cùng câu chữ với F-02-01 R-02-01-28, chỉ thêm tiền tố "Không tạo được khách sạn: " theo BR-M11-011); đúng 2000-01-01 thì chấp nhận. | BR-M11-011, OQ-M11-025 (đã đóng), AC-M11-188, BR-M02-094; mã dùng chung [AI đề xuất, Q-73] |
| R-11-01-8 | MOD-11 KHÔNG từ chối EV-18 chỉ vì ngày bắt đầu lùi về quá khứ, kể cả lùi quá 31 ngày, miễn không trước 2000-01-01: cảnh báo và xác nhận khi lùi quá 31 ngày thuộc form tạo khách sạn của MOD-02. Ngày nhập sai sửa sau bằng Sửa ngày hệ thống. | BR-M11-055, AC-M11-068 |
| R-11-01-9 | Ngày bắt đầu có phần giờ: giá trị mang độ lệch múi giờ thì đổi sang giờ UTC+7, giá trị không mang múi giờ thì coi là giờ UTC+7; lấy phần ngày rồi đặt 00:00:00; hai cận (R-11-01-6, R-11-01-7) kiểm trên ngày sau khi cắt; không giá trị nào giữ phần giờ. | BR-M11-011, AC-M11-188 |
| R-11-01-10 | Khách sạn đã có dòng `TimeSystem` (nhận lần hai, hoặc ghi trực tiếp dòng thứ hai) thì từ chối "Không tạo được khách sạn: khách sạn đã có ngày hệ thống"; dòng cũ giữ nguyên. Không phân biệt theo `EventId` (R-11-01-11). | BR-M11-011, AC-M11-014; bỏ phân biệt `EventId` [AI đề xuất, Q-73] |
| R-11-01-11 | Chống lặp của K22 CHỈ bằng chỉ mục duy nhất `UX_TimeSystem_HotelId` (INV-24, R-11-01-2): EV-18 chỉ mang `HotelId` và ngày bắt đầu (F-02-01, 06_tich-hop), bên nhận chạy ĐỒNG BỘ trong cùng giao dịch K77 nên không có `EventId` và không dùng hộp nhận sự kiện; lần nhận thứ hai cho khách sạn đã có dòng bị từ chối theo R-11-01-10, khách sạn vẫn đúng một dòng. `EventId` và hộp nhận của lõi chỉ áp cho sự kiện KHÔNG đồng bộ (như MOD-14 nhận EV-18), không áp cho chức năng này. | BR-M11-010, AC-M11-013, A-55; sửa theo soát chéo [AI đề xuất, Q-73] |
| R-11-01-12 | `TimeSystem.Date` là ngày thuần: phần giờ luôn 00:00:00 (kiểu `datetime2`, ràng buộc `CK_TimeSystem_Date` là lưới an toàn); mọi so sánh theo ngày của nghiệp vụ dùng giá trị này, không dùng ngày đồng hồ; ngày hệ thống có thể trễ hơn ngày đồng hồ khi chưa đóng ngày. | BR-M11-003, DC-01, INV-04, TimeSystem.sql |
| R-11-01-13 | `TimeSystem.Date` KHÔNG đổi bằng đường nào ngoài ba lệnh của MOD-11 (Đóng ngày tăng đúng một ngày, Mở lại ngày lùi đúng một ngày, Sửa ngày hệ thống đặt về ngày N có điều kiện chặn); KHÔNG có màn hình hay lệnh nào khác đổi ngày; KHÔNG xoá dòng `TimeSystem`. Chức năng này chỉ TẠO dòng và ĐỌC. | BR-M11-004, INV-24, SM-03 |
| R-11-01-14 | Giờ trong ngày và ngày đồng hồ (`ClockDate`) theo giờ Việt Nam UTC+7; bảng không có cột múi giờ. `ClockDate` và `LagDays` là cột TÍNH RA khi đọc, không lưu. **Từ 2026-12-26 (A-233 — MỘT đồng hồ):** «bây giờ» của toàn PMS là đồng hồ của lõi `AppClock.Now` (`Clock.Kind` Local = giờ máy chủ); KHÔNG nơi nào tự cộng 7 giờ vào giờ UTC (test kiến trúc canh). Máy chủ chạy PMS PHẢI đặt múi giờ UTC+7 (mọi khách sạn dùng giờ Việt Nam — dev mặc định 2026-12-26); khởi động mà múi giờ máy khác UTC+7 thì in cảnh báo cấu hình (không chặn khởi động); tài liệu triển khai ghi yêu cầu này. | BR-M11-006, D28; A-233 |
| R-11-01-15 | `LagDays` bằng `ClockDate` trừ `Date`, đơn vị ngày: dương là ngày hệ thống trễ (từ 2 trở lên thì Đóng ngày báo vướng NA-37 `NGAY_HE_THONG_TRE`, việc của F-11-02), 0 là bằng ngày đồng hồ, âm là ngày hệ thống vượt ngày đồng hồ. | 04_F01 (bảng Trường dữ liệu), BR-M11-108, AC-M11-004 |
| R-11-01-16 | Mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và với khách sạn đã chọn và tập khách sạn được gán, từ chối khi sai (kể cả gọi thẳng API); đọc VW-01 với `HotelId` khác không trả dữ liệu của khách sạn này. | BR-M11-001, A-10, INV-05, AC-M11-015 |
| R-11-01-17 | Khách sạn chưa có dòng `TimeSystem`: VW-01 không trả dòng nào cho khách sạn đó; chức năng hiện trạng thái trống "Khách sạn chưa có ngày hệ thống" thay cho thẻ ngày (mục M1); Đóng ngày, Mở lại ngày và Sửa ngày hệ thống bị khoá (khoá ở các chức năng đó); Check-in chưa làm được (việc chặn thuộc MOD-06). | BR-M11-007, GAP-01, AC-M11-008, AC-M11-175 |
| R-11-01-18 | VW-01 công bố cho mọi module đúng hai giá trị `HotelId` và `Date` (một giá trị, không có trạng thái riêng); luôn trả đúng MỘT dòng với ngày hệ thống hiện tại (không phải ngày đồng hồ) cho mọi khách sạn đã có dòng; `Id` là nội bộ, không công bố. Module khác đọc ngày hệ thống chỉ qua VW-01. | BR-M11-012, OQ-M11-001 (đã đóng), AC-M11-015, AC-M11-175 |
| R-11-01-19 | MOD-11 chỉ công bố ngày qua VW-01 và KHÔNG đăng ký kiểm tra vào GATE-09: kiểm ngày lúc ghi là việc của module chủ lệnh ghi (lệnh ghi tiền mang `ExpectedDate` bắt buộc; thiếu hoặc không hợp lệ thì module đó từ chối cả lệnh; khác ngày hệ thống lúc commit thì `ERR-DAY`, không ghi gì). | BR-M11-013, GATE-09, AC-M11-016, AC-M11-189 |
| R-11-01-20 | `Transaction.DateSystem` là `TimeSystem.Date` đọc trong cùng giao dịch ghi, tại lúc commit: các giao dịch TX-01 đến TX-07, TX-13, TX-14, TX-15, TX-19, TX-21, TX-28 lấy khoá chia sẻ dòng `TimeSystem` trước tiên và giữ tới hết giao dịch nên Đóng ngày, Mở lại ngày, Sửa ngày chờ chúng xong. Giao dịch ghi lúc 00:30 giờ Việt Nam trước khi đóng ngày vẫn mang ngày hệ thống cũ. Việc lấy khoá và ghi `DateSystem` do module chủ giao dịch làm; chức năng này chỉ cung cấp dòng để khoá và đọc. | BR-M11-014, DC-01, INV-04, AC-M11-017 |
| R-11-01-21 | Chờ khoá của giao dịch ghi khi Đóng ngày đang giữ khoá độc quyền: quá CF-31 cộng 5 giây thì module chủ lệnh trả `ERR-BUSY` (MOD-11 chỉ cung cấp khoá, không tự đặt thời hạn riêng cho module khác). | BR-M11-101, CF-31 |
| R-11-01-22 | K22 KHÔNG có hành động nhật ký quy trình (cột "Hành động nhật ký" của §3 là "—") và KHÔNG có quyền. Dấu vết khách sạn được tạo cùng ngày hệ thống nằm ở nhật ký `CreateHotel` của K77, ghi cùng giao dịch (F-02-01 R-02-01-50). SRS (BR-M11-008, AC-M11-009) đòi thêm một dòng nhật ký của lõi riêng cho việc tạo `TimeSystem`: lệch với §3, đang theo tệp luồng, xem Còn mở. | 16_NEW_BusinessFlow §3 K22, BR-M11-008; phần theo tệp luồng [AI đề xuất] |
| R-11-01-23 | `TimeSystem` là bảng hệ thống tự quản: KHÔNG có bốn cột kiểm toán AUD4, KHÔNG có `Status`, KHÔNG có dữ liệu khởi tạo; mọi thay đổi `Date` có một dòng `NightAuditLog` đi kèm do Đóng ngày, Mở lại ngày hoặc Sửa ngày ghi (việc tạo dòng ban đầu không ghi `NightAuditLog`). | 05_du-lieu, A-59, TimeSystem.sql |
| R-11-01-24 | Xem ngày hệ thống chỉ đọc: không ghi, không khoá, không phát sự kiện, không nhật ký; nút Làm mới đọc lại từ VW-01. Người dùng không nhập ngày hệ thống ở chức năng này. | BR-M11-004, M11-F01-VIEW, 04_F01 (Hậu điều kiện) |
| R-11-01-25 | Chức năng KHÔNG dùng khoá chống lặp `CommandRequest` / `RequestId`: K22 là sự kiện đồng bộ không do người dùng bấm; chống lặp chỉ dựa vào chỉ mục duy nhất theo `HotelId` (R-11-01-11), không dùng `EventId`. | DC-08, A-61; [AI đề xuất, Q-73] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS khi SRS có nêu.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| EV-18 thiếu ngày bắt đầu hoặc ngày không hợp lệ | START_DATE_REQUIRED | "Không tạo được khách sạn: thiếu ngày hệ thống bắt đầu hoặc ngày không hợp lệ"; từ chối, K77 không thành công, không tạo gì. Mã dùng chung với F-02-01 (thay `START_DATE_INVALID` cũ, Q-73) |
| Ngày bắt đầu lớn hơn ngày đồng hồ cộng một ngày | START_DATE_TOO_LATE | "Không tạo được khách sạn: ngày hệ thống bắt đầu [ngày N] lớn hơn ngày hiện tại cộng một ngày [ngày C cộng một]."; từ chối, không có dòng `TimeSystem` |
| Ngày bắt đầu trước 2000-01-01 | START_DATE_TOO_EARLY | "Không tạo được khách sạn: ngày hệ thống bắt đầu [ngày N] trước 2000-01-01."; từ chối |
| Khách sạn đã có dòng `TimeSystem` (nhận lần hai, hoặc ghi trực tiếp dòng thứ hai) | TIMESYSTEM_EXISTS | "Không tạo được khách sạn: khách sạn đã có ngày hệ thống"; dòng cũ giữ nguyên |
| Nhận lại EV-18 cho khách sạn đã có dòng | (xem dòng TIMESYSTEM_EXISTS) | EV-18 không mang `EventId` (đồng bộ): không có trường hợp "`EventId` đã xử lý"; chống lặp chỉ bằng chỉ mục duy nhất `HotelId` (R-11-01-11) |
| MOD-11 từ chối EV-18 | CREATE_ROLLBACK | K77 hoàn tác cả giao dịch (không khách sạn, mức thuế phí, Kho chính); thông điệp của MOD-11 hiện ở F-02-01 |
| Xem khi khách sạn chưa có dòng | NO_SYSTEM_DATE [AI đề xuất; đổi từ NOT_INITIALIZED theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; các ô khác để trống; VW-01 không trả dòng |
| Đọc hoặc gửi lệnh mang `HotelId` của khách sạn khác | HOTEL_MISMATCH | Từ chối, không đọc và không ghi dữ liệu của khách sạn kia [AI đề xuất tên mã] |
| Sửa hoặc xoá dòng `TimeSystem` ngoài ba lệnh của MOD-11 | NOT_SUPPORTED | Không có chức năng đó; từ chối nếu gọi thẳng API [AI đề xuất] |
| Lệnh ghi tiền thiếu hoặc sai `ExpectedDate` (module chủ lệnh trả) | ERR-INPUT | "Thiếu ngày hệ thống mong đợi hoặc ngày không hợp lệ"; không ghi (không phải lỗi của MOD-11) |
| Ngày hệ thống đã đổi giữa lúc mở form và lúc lưu (module chủ lệnh trả) | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; không ghi gì |
| Giao dịch ghi chờ khoá của Đóng ngày quá hạn (module chủ lệnh trả) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút" |

## Phạm vi dữ liệu & quyền
- K22 do Hệ thống làm: không người dùng thao tác, không quyền (tình trạng `he-thong` ở tệp luồng; không có `[AuthorizePermission]` cho key này). Việc tạo chạy trong giao dịch K77 do Quản trị viên khởi động.
- Xem ngày hệ thống: Nhân viên ca đêm, Quản lý, Kế toán (SRS), chỉ khách sạn đã chọn (A-10, D13); giai đoạn 1 luồng phẳng, mọi người dùng vào được mọi khách sạn (D12); khi sau này bật phân quyền theo khách sạn thì giới hạn theo tập khách sạn đã gán (INV-05). Mã truy vết SRS (không dùng làm tên quyền): `M11-F01-VIEW`, không nhạy cảm. Tệp luồng không khai quyền cho phần xem (K22 là "—" và F-11-01 không nằm ở §4): tên quyền xem [AI đề xuất] `NightAudit/CurrentDate`, chốt ở GĐ 6.
- Cột công bố qua VW-01 cho mọi module: `HotelId`, `Date`.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | INSERT | `HotelId`, `Date` — đúng một dòng khi nhận EV-18, trong cùng giao dịch K77 của F-02-01 (dòng "`TimeSystem` (MOD-11) INSERT do MOD-11" ở Tác động bảng của F-02-01 chính là dòng này; F-02-01 đã khai bảng ở `tables:`, Q-57 đã đóng ở F-02-01, A-75); `Id` tự sinh; không có cột kiểm toán |
| `TimeSystem` | SELECT | `HotelId`, `Date` — kiểm khách sạn đã có dòng (R-11-01-10), xem ngày hệ thống, công bố VW-01; `ClockDate`, `LagDays` tính ra |
| `Hotel` | SELECT | `Id`, `Code`, `Name` — hiện khách sạn đang chọn ở màn xem; xác nhận khách sạn đã ghi trong giao dịch K77 |
| `NightAuditLog` | Không đụng | Việc tạo dòng ban đầu không ghi nhật ký đóng ngày; bảng này do Đóng ngày, Mở lại ngày, Sửa ngày ghi |
| `EventInbox` (lõi) | SELECT / INSERT do lõi | KHÔNG dùng cho EV-18 (sự kiện đồng bộ, chống lặp bằng chỉ mục duy nhất `HotelId`, R-11-01-11); hộp nhận chỉ áp cho sự kiện không đồng bộ [chờ A-55]; PMS chưa có bảng này nên không khai ở `tables:` |
| Nhật ký của lõi (`adm.Log`) | Không ghi riêng cho K22 | Theo §3 K22 không có hành động nhật ký; dấu vết ở nhật ký `CreateHotel` của F-02-01; SRS đòi thêm một dòng, xem Còn mở |

Bảng của các module khác đã có ở `sql-table/` (A-70, A-72, A-74) nhưng không khai ở `tables:` vì MOD-11 không đọc hay ghi chúng: `Transaction` (MOD-08) mang `DateSystem` lấy từ chức năng này, và bảng của các module chủ lệnh ghi khác đọc ngày qua VW-01. Sự kiện EV-18 đồng bộ không đi qua outbox nên chức năng này không phụ thuộc `EventOutbox` và không dùng `EventInbox`.

## Giao diện
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`detail-dialog`, `g-note`, `g-error-state` trong `fe-ui-catalog.yaml`; `ux/kinds/detail-dialog.md`); ô và nhãn lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F01_ngay-he-thong`). **SRS chỉ mô tả bằng chữ (ô Ngày hệ thống, Ngày đồng hồ, Chênh lệch ngày, nút Làm mới), không có mockup**, nên bố cục là thiết kế mới của AI (D10). **K22 không có màn**: việc tạo dòng chạy trong K77; lỗi của MOD-11 hiện ở hộp thêm khách sạn của F-02-01. Phần dưới chỉ là màn XEM (M11-F01-VIEW).

**[dev 2026-12-12 — bố cục B] M1 là TRANG, không còn là hộp.** Thay đề xuất 2026-11-21 (hộp `dialog-md` tự bật che mất đường vào Đóng ngày). Nơi mở: mục menu "Ngày hệ thống". Đầu trang chuẩn `g-header`, một nút `Tải lại` (khoá và quay khi đang đọc). Thân hai cột (`g-grid-2`):

- **Cột trái — thẻ ngày:** dòng "Ngày hệ thống · [Mã] · [Tên]" · ngày hệ thống cỡ lớn (dd/MM/yyyy) · thứ trong tuần · "Ngày đồng hồ (UTC+7) dd/MM/yyyy" + nhãn chênh lệch ("Bằng ngày đồng hồ" xanh · "Trễ [n] ngày" / "Vượt ngày đồng hồ [n] ngày" vàng) · `g-note` cảnh báo theo `LagDays` (như bảng dưới) · nút lớn **"Đóng ngày dd/MM/yyyy"** (quyền `CloseDay`; sang F-11-02; ẩn khi khách sạn chưa có ngày hệ thống).
- **Cột phải — lối vào theo quyền** (mỗi lối một thẻ bấm được, có một câu nói việc): Nhật ký đóng ngày (`Index`) · Mở lại ngày (`ReopenDay`) · Sửa ngày hệ thống (`SetDate`) · Rà soát dữ liệu (`ScanIndex`).

| Nhãn | Nguồn | Hiển thị |
|---|---|---|
| Khách sạn | `Hotel.Code`, `Hotel.Name` | "[Mã] · [Tên]" |
| Ngày hệ thống | `Date` | dd/MM/yyyy (không giờ), cỡ lớn, kèm thứ |
| Ngày đồng hồ (UTC+7) | `ClockDate` | dd/MM/yyyy |
| Chênh lệch | `LagDays` | "Bằng ngày đồng hồ" khi 0; "Trễ [n] ngày" khi dương; "Vượt ngày đồng hồ [n] ngày" khi âm |

`g-note` theo `LagDays`: từ 2 trở lên (tông cảnh báo) "Ngày hệ thống trễ [n] ngày so với ngày đồng hồ. Đóng ngày sẽ báo cảnh báo cần lý do (NA-37)."; âm (tông cảnh báo) "Ngày hệ thống đang vượt ngày đồng hồ [n] ngày."; 0 hoặc 1 không có `g-note`. Khách sạn chưa có dòng: thẻ ngày thay bằng `g-empty-state` "Khách sạn chưa có ngày hệ thống". Nạp lần đầu: `g-skeleton` trong thẻ; đã có ngày thì giữ nguyên tới khi có kết quả mới; lỗi nạp: `g-error-state` + "Thử lại". Không quyền `Index` thì không đọc ngày, chỉ còn nút và lối vào theo quyền.

**Thông báo và xác nhận.** Không có hộp xác nhận. `Tải lại` thành công không toast; lỗi nạp hiện `g-error-state`.

**Hình phác (M1).**
```
 Ngày hệ thống                                                    [Tải lại]
 +-------------------------------+  +--------------------------------------+
 |  Ngày hệ thống · HD · Hải Đăng |  | Nhật ký đóng ngày                  > |
 |         14/11/2026             |  +--------------------------------------+
 |          Thứ Bảy               |  | Mở lại ngày                        > |
 |  Ngày đồng hồ 15/11  [Trễ 1]   |  +--------------------------------------+
 |  [   Đóng ngày 14/11/2026   ]  |  | Sửa ngày hệ thống                  > |
 +-------------------------------+  +--------------------------------------+
                                    | Rà soát dữ liệu                    > |
                                    +--------------------------------------+
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-11-01-1 | **Thay (dev 2026-12-12):** trang riêng bố cục B, không hộp | Hộp `dialog-md` tự mở từ mục menu (đề xuất 2026-11-21): che đường vào Đóng ngày |
| UI-11-01-2 | Chênh lệch hiện bằng chữ "Trễ [n] ngày" / "Vượt ngày đồng hồ [n] ngày" kèm `g-note` từ 2 ngày trở lên, ngưỡng 2 khớp NA-37 | Hiện số có dấu (`LagDays` thô) đúng chữ SRS "số ngày trễ": kém đọc; hoặc `g-note` từ 1 ngày: dễ nhiễu vì sau nửa đêm trễ 1 ngày là bình thường |
| UI-11-01-3 | Có hàng Khách sạn (mã · tên) ở đầu thân để xác nhận khách sạn đang chọn | Bỏ hàng này vì khách sạn đã hiện ở thanh đầu: gọn hơn, không phải đọc `Hotel` |
| UI-11-01-4 | Nút `Tải lại` ở đầu hộp (chữ SRS là "Làm mới"; dùng nhãn "Tải lại" theo khung FE) | Giữ nhãn "Làm mới" đúng SRS |
| UI-11-01-5 | **Thay (dev 2026-12-12):** trang có nút «Đóng ngày» và bốn lối vào theo quyền; vẫn không nút `Lịch sử` | Không nút đi tới Đóng ngày (đề xuất 2026-11-21) |

## Còn mở
- Giao diện: đề xuất M1 và năm điểm UI-11-01-1…5 ở trên, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- **A-75 — điểm nối với F-02-01.** Chức năng này là bên NHẬN EV-18 của K77 (F-02-01 R-02-01-33). Phía MOD-11 của A-75 đã đủ về bảng: `sql-table/TimeSystem.sql` có từ đợt 2 (A-68). Phía F-02-01 (tệp này KHÔNG sửa tệp khác): F-02-01 nay đã khai `TimeSystem`, `NotificationTemplate`, `NotificationRule` ở `tables:` và đã đóng A-75 (A-75, 2026-11-21); MOD-14 (bộ mẫu thông báo, nhận EV-18 không đồng bộ) nay có tệp F-14-01, F-14-02; còn lại `EventOutbox` / `EventInbox` vẫn chờ lõi (A-55). Hệ quả cho K22: K77 chạy được khi MOD-11 xong (đúng hướng A-67 điểm 4); nếu sinh mã đợt 1 mà chưa có MOD-11 thì K77 không chạy, vì EV-18 đồng bộ không có bên nhận.
- **Chống lặp của K22 (R-11-01-11) — đã sửa theo soát chéo.** SRS (BR-M11-010, AC-M11-013) đòi gặp lại `EventId` đã xử lý thì bỏ qua, nhưng EV-18 chỉ mang `HotelId` và ngày bắt đầu (F-02-01, 06_tich-hop) và bên nhận ĐỒNG BỘ trong cùng giao dịch, nên chống lặp theo `EventId` qua hộp nhận không có tác dụng. Đang dùng: chống lặp CHỈ bằng chỉ mục duy nhất `UX_TimeSystem_HotelId` (INV-24); lần nhận thứ hai bị từ chối "khách sạn đã có ngày hệ thống"; `EventId` / `EventInbox` chỉ áp cho sự kiện không đồng bộ. Mã từ chối ngày bắt đầu sai nay dùng chung với F-02-01 (`START_DATE_REQUIRED`, `START_DATE_TOO_LATE`, `START_DATE_TOO_EARLY`), bỏ `START_DATE_INVALID`; mã lỗi khi xem mà khách sạn chưa có ngày hệ thống là `NO_SYSTEM_DATE` (C1, trước là `NOT_INITIALIZED`). F-02-01 (ngoài phạm vi sửa này) còn một dòng "chống lặp theo `EventId` chờ `EventInbox`" ở Tác động bảng cần khớp lại.
- Ghi nhận lệch để dev biết (không có mã câu hỏi): (a) nhật ký của việc tạo `TimeSystem`: SRS (BR-M11-008, AC-M11-009) đòi một dòng nhật ký của lõi riêng kèm người thực hiện, còn tệp luồng §3 K22 ghi hành động nhật ký "—" và "không quyền"; đang theo tệp luồng (R-11-01-22), nếu dev muốn theo SRS thì thêm một giá trị vào `EProcessLogAction` hoặc ghi một dòng `adm.Log` mang `CreatedUser` của người đang tạo khách sạn; (b) tệp luồng chỉ có một hàng cho F-11-01 (K22, "—") mà SRS có thêm phần xem `M11-F01-VIEW` với màn riêng: phần xem chưa có tên quyền ở tệp luồng (R-11-01-24, mục Phạm vi dữ liệu & quyền); (c) dải cảnh báo "Ngày hệ thống trễ [n] ngày" ở Check-in và Folio là việc của MOD-06 và MOD-08, không thuộc tệp này.
- A-81 (đã gom ở `decisions.md`, dev duyệt sau): `TimeSystem.Date` là `datetime2` kèm CHECK chỉ có ngày (không đổi sang `date`); không đặt cận dưới 2000-01-01 hay cận trên ở DB (máy chủ kiểm theo R-11-01-6, R-11-01-7).
