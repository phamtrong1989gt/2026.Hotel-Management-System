---
id: F-11-06
name: Rà soát dữ liệu
module: NightAudit
module_no: 11
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.4 §4, doc/modules/MOD-11_dong-ngay/04_F06_ra-soat-du-lieu.md, doc/modules/MOD-11_dong-ngay/01_quy-tac-chung.md, doc/modules/MOD-11_dong-ngay/05_du-lieu.md, doc/modules/MOD-11_dong-ngay/07_nghiem-thu_F06.md, doc/modules/MOD-11_dong-ngay/08_diem-mo.md, F-02-01 R-02-01-19 R-02-01-20, A-09, A-10, A-61, A-67, A-68, Q-60, Q-61, OQ-M11-020, OQ-M11-022, BR-M11-001, BR-M11-007, BR-M11-081, BR-M11-088, BR-M11-091, BR-M11-092, BR-M11-093, BR-M11-094, BR-M11-095, BR-M11-096, BR-M11-097, BR-M11-098, BR-M11-099, BR-M11-102, BR-M11-104, BR-M11-107, XF-33, GATE-05, CF-12, CF-31, CF-32, D49, INV-12]
tables:
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
enums: [ENightAuditAction]
open: []
---

# F-11-06 — Rà soát dữ liệu

## Mục tiêu
Cho Quản lý (SRS còn cho Kế toán và Kỹ thuật viên) tìm lỗi dữ liệu của các **ngày đã qua** mà không cần đóng ngày — tiền phòng ghi trùng, quên ghi tiền phòng, tiền mặt không ca, ca lệch số liệu, hai phòng-đơn Checkin cùng phòng: **chạy lại bộ kiểm toàn vẹn (danh mục NA) theo từng ngày** trong khoảng đã chọn ở chế độ `Scan` của GATE-05, xem kết quả nhóm theo module và theo ngày kèm người thực hiện và đường dẫn mở chỗ sửa, rồi xuất file. **Chỉ đọc**: không thay Đóng ngày, không sửa dữ liệu, không đổi ngày hệ thống, không khoá `TimeSystem` (XF-33, D49).

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md`, mục 2.4 và §4), KHÔNG phải key quy trình: tác nhân Quản lý (`QUAN_LY`), loại "Chỉ đọc: không ghi, không khoá `TimeSystem`, không đổi dữ liệu (XF-33); xuất file chỉ ghi nhật ký người chạy". Các kiểm do module khác đăng ký (MOD-05, MOD-06, MOD-07, MOD-08, MOD-10, MOD-12, MOD-16); MOD-11 chỉ chạy, gộp và hiển thị.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đã chọn thuộc tập khách sạn được gán (INV-05) và chọn rồi không đổi (D13); giai đoạn 1 luồng phẳng (A-09, A-10, D12).
- Khách sạn đã có dòng `TimeSystem` (F-11-01); chưa có thì màn hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Chạy rà soát (R-11-06-7).
- Đọc được ba tham số của khách sạn qua VW-07: CF-12 (`GateCheckTimeoutSeconds`), CF-31 (`GateRunTimeoutSeconds`), CF-32 (`DataScanMaxDays`).
- Các module đăng ký kiểm đã đăng ký vào GATE-05 (MOD-06 ở F-06-07, MOD-08 ở F-08-09, MOD-10 ở F-10-07, MOD-12 ở F-12-05; MOD-16 giai đoạn 2); chưa có module nào thì lượt chạy không có kiểm nào để chạy (R-11-06-8).
- Chỗ lưu tạm kết quả dùng chung cho mọi máy chủ ứng dụng (R-11-06-24): chưa chọn ở tầng kiến trúc, xem Còn mở (OQ-M11-022).

## Luồng chính
**Xem màn hình** (M11-F06-VIEW)
1. Người dùng mở chức năng: hệ thống hiện khoảng ngày mặc định (Từ ngày bằng ngày hệ thống trừ 7 ngày, Đến ngày bằng ngày hệ thống; trừ ít hơn nếu CF-32 nhỏ hơn 8), chưa chạy, kết quả KHÔNG tự chạy khi mở màn. Khách sạn chưa có `TimeSystem` thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Chạy rà soát.
2. Có lượt gần nhất còn hạn trong phiên của người dùng thì hiện kết quả của lượt đó.

**Chạy rà soát** (M11-F06-RUN_SCAN)
1. Người dùng chọn Từ ngày, Đến ngày và (tuỳ chọn) bộ lọc Module hoặc Mã kiểm, bấm Chạy rà soát.
2. Máy chủ kiểm đầu vào (khoảng không quá CF-32 ngày tính cả hai đầu, Đến ngày không lớn hơn ngày hệ thống, Từ ngày không lớn hơn Đến ngày, bộ lọc hợp lệ, chưa có lượt Đang chạy của cùng người dùng và khách sạn); sai thì chặn, nêu giới hạn, không chạy.
3. Hợp lệ: máy chủ KHÔNG lấy khoá `TimeSystem` và không ghi gì vào dữ liệu nghiệp vụ; nhật ký của lõi ghi người chạy, khoảng ngày và bộ lọc; sinh `ScanRunId`, trả ngay `ScanRunId` và chạy nền.
4. Với từng ngày theo thứ tự tăng dần, tuần tự giữa các ngày: MOD-11 tính ngữ cảnh (`ScanDate`, `LastCloseAt`, `DayStartAt`, `DayEndAt`) và chạy SONG SONG mọi kiểm "Theo ngày" của GATE-05 ở chế độ `Scan`; kiểm "Hiện tại" chạy MỘT lần cho cả khoảng; kiểm "Không" bị bỏ. Mỗi kiểm trả một dòng kết quả kể cả khi đạt; lỗi hoặc quá hạn một kiểm hay một ngày không dừng các kiểm và ngày còn lại.
5. Màn hiện tiến độ "Đã xong [x] trên [n] ngày", cập nhật định kỳ; kết quả từng ngày được lưu tạm theo (người dùng, khách sạn, `ScanRunId`). Đóng trình duyệt thì lượt vẫn chạy tới xong.
6. **Dừng:** người dùng bấm Dừng thì lượt dừng sau ngày đang xử lý; ngày đã xong giữ kết quả, ngày chưa chạy hiện "Chưa rà soát xong". **Chạy lại riêng ngày:** ở dòng ngày "Chưa rà soát xong", chạy lại đúng ngày đó với cùng bộ lọc.

**Xem kết quả**
1. Kết quả nhóm theo module rồi theo ngày; mỗi kiểm một dòng kể cả khi đạt (mã kiểm, ngày, trạng thái, số vướng, thời gian ms); kèm tổng số vướng theo mã kiểm, theo ngày, theo người thực hiện.
2. Người dùng mở một dòng kết quả: hiện các dòng vướng (mã vướng, mức khi Đóng ngày, thông điệp, mã đối tượng, người thực hiện, thời điểm ghi, liên kết sửa), tối đa 200 dòng cho mỗi kiểm mỗi ngày; tổng thật lớn hơn 200 thì có liên kết Xem đầy đủ mở danh sách sống của module đăng ký kiểm.
3. Phân trang, lọc theo module và mã kiểm, bảng tổng đọc từ bản lưu tạm của lượt nên không đổi khi dữ liệu nguồn đổi; muốn số mới thì Chạy lại.
4. Bấm Mở chỗ sửa ở một dòng vướng: mở màn của module sở hữu dữ liệu kèm mã đối tượng; sửa bằng luồng có sẵn của module đó rồi Chạy rà soát lại để thấy vướng đã hết. Không có lối sửa trong ứng dụng thì mở màn xem đối tượng kèm "Cần hỗ trợ kỹ thuật" và lý do.

**Xuất file** (M11-F06-EXPORT)
1. Người dùng có kết quả (không đang chạy) bấm Xuất file, chọn Excel hoặc CSV: máy chủ xuất đúng kết quả đang hiển thị từ bản lưu tạm; nhật ký của lõi ghi người chạy, khoảng ngày và người xuất.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-11-06-1 | Chức năng chỉ ĐỌC, KHÔNG thuộc key nào (§4 tệp luồng): chạy lại bộ kiểm NA theo từng ngày ở chế độ `Scan`, xem và xuất kết quả; KHÔNG thay Đóng ngày, KHÔNG sửa dữ liệu vi phạm, KHÔNG đổi ngày hệ thống. | 16_NEW_BusinessFlow §4, XF-33, D49, 04_F06 (Mục đích) |
| R-11-06-2 | Rà soát KHÔNG lấy khoá `TimeSystem` (nên không chờ và không làm giao dịch khác chờ), không ghi `NightAuditLog`, không phát sự kiện, không đổi dữ liệu nghiệp vụ, không có giao dịch ghi (không có TX). GATE-05 chạy ở chế độ `Scan` với `ScanDate` là ngày D đang rà soát; mức hiển thị là mức khi Đóng ngày. | BR-M11-092, XF-33, AC-M11-140 |
| R-11-06-3 | Nhật ký của lõi ghi người chạy, khoảng ngày và bộ lọc khi bấm Chạy rà soát, và ghi người xuất khi Xuất file; ngoài đó không có nhật ký nào. Rà soát KHÔNG là hành động nhạy cảm (không cần lý do). | BR-M11-092, BR-M11-096, BR-M11-097, mục 12 hợp đồng |
| R-11-06-4 | Phạm vi theo khách sạn: mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu với khách sạn đã chọn và tập khách sạn được gán, từ chối khi sai (kể cả gọi thẳng API); kết quả chỉ chứa dữ liệu của khách sạn đã chọn. | BR-M11-001, BR-M11-092, BR-M11-095, A-10, INV-05, AC-M11-140 |
| R-11-06-5 | `ScanFromDate` và `ScanToDate` bắt buộc. Mặc định: Từ ngày bằng ngày hệ thống trừ 7 ngày, Đến ngày bằng ngày hệ thống; nếu CF-32 nhỏ hơn 8 thì Từ ngày bằng ngày hệ thống trừ (CF-32 trừ 1) ngày để khoảng mặc định không vượt CF-32. | BR-M11-091, AC-M11-138, AC-M11-139 |
| R-11-06-6 | Khoảng không quá CF-32 ngày tính cả hai đầu (CF-32 là `Hotel.DataScanMaxDays`, 1 đến 366, mặc định 31, trống đọc là 31); Đến ngày không lớn hơn ngày hệ thống hiện tại; Từ ngày không lớn hơn Đến ngày. Vi phạm thì chặn, không chạy, nêu giới hạn bằng ba câu ở mục Ngoại lệ. | BR-M11-091, F-02-01 R-02-01-20, AC-M11-139 |
| R-11-06-7 | Khách sạn chưa có dòng `TimeSystem`: hiện "Khách sạn chưa có ngày hệ thống" và nút Chạy rà soát khoá. | BR-M11-007, BR-M11-091, AC-M11-138 |
| R-11-06-8 | Bộ lọc Module và Mã kiểm chỉ thu hẹp kiểm được chạy: Module phải là module có kiểm trong danh mục; Mã kiểm phải là mã `NA-nn` có cột Rà soát khác "Không" (danh sách chọn chỉ liệt kê các mã đó). Bộ lọc chọn toàn kiểm có cột Rà soát là "Không" (ví dụ NA-01 gọi thẳng API) thì không chạy gì và hiện "Không có kiểm nào để chạy." | BR-M11-091, BR-M11-093, AC-M11-149 |
| R-11-06-9 | Các ngày chạy theo thứ tự tăng dần và TUẦN TỰ (ngày sau chỉ bắt đầu khi ngày trước xong, để không dồn tải); trong một ngày mọi kiểm chạy SONG SONG. | BR-M11-093, AC-M11-142 |
| R-11-06-10 | Kiểm có cột Rà soát "Theo ngày" chạy cho từng ngày D với `ScanDate` bằng D: NA-06, NA-07, NA-11, NA-12, NA-13, NA-15, NA-16, NA-17, NA-18, NA-19, NA-20, NA-21, NA-22, NA-23, NA-26, NA-29, NA-34 (17 mã). | BR-M11-093, mục 3 của `01_quy-tac-chung` |
| R-11-06-11 | Kiểm có cột "Hiện tại" (NA-25, NA-28, NA-36) chạy MỘT lần cho cả khoảng theo trạng thái hiện tại; kết quả là một dòng không gắn ngày (không phải một dòng mỗi ngày) và cũng chịu CF-12 giây mỗi kiểm, CF-31 giây cả lượt. | BR-M11-093, BR-M11-081, AC-M11-141, AC-M11-157 |
| R-11-06-12 | Kiểm có cột "Không" KHÔNG chạy (NA-01 đến NA-05, NA-08, NA-14, NA-24, NA-27, NA-31, NA-33, NA-35, NA-37, và ba mã kiểm sẵn NA-09, NA-10, NA-32). NA-09 và NA-10 không chạy riêng: kiểm lỗi hoặc quá hạn hiện bằng mã `KIEM_TRA_LOI`, `QUA_THOI_GIAN` (R-11-06-16). Mỗi kiểm chạy có một dòng kết quả cho mỗi ngày (hoặc một dòng cho cả khoảng với kiểm "Hiện tại"), kể cả khi đạt. | BR-M11-093, BR-M11-094, AC-M11-141 |
| R-11-06-13 | Thời hạn: mỗi kiểm tối đa CF-12 giây (`Hotel.GateCheckTimeoutSeconds`, 5 đến 120, mặc định 15); mỗi lượt một ngày tối đa CF-31 giây (`Hotel.GateRunTimeoutSeconds`, 5 đến 295 và không nhỏ hơn CF-12, mặc định 60, trống đọc là 60); thời gian từng kiểm tính riêng bằng mili giây. MOD-11 không tự đặt thời hạn riêng. | BR-M11-081, BR-M11-093, F-02-01 R-02-01-14, R-02-01-19 |
| R-11-06-14 | Ngữ cảnh truyền cho MỌI kiểm của lượt một ngày: `ScanDate`; `LastCloseAt` (`CreatedDate` của dòng Đóng ngày mới nhất chưa bị Mở lại: dòng Đóng ngày có dòng Mở lại ngày liền sau là đã bị mở lại, dòng Sửa ngày hệ thống không tính; trống nếu chưa có); `DayStartAt` (thời điểm dòng Đóng ngày của ngày D trừ một ngày, hoặc 00:00 UTC+7 của D nếu chưa có); `DayEndAt` (thời điểm dòng Đóng ngày của D, hoặc thời điểm chạy theo giờ UTC+7 nếu D chưa đóng, kể cả đã được mở lại). Khoảng của ngày D là nửa mở (`DayStartAt`, `DayEndAt`]: đối tượng đúng bằng mốc chỉ tính ở ngày trước. Một ngày có nhiều dòng Đóng ngày (đóng, mở lại, đóng lại) thì lấy dòng mới nhất chưa bị Mở lại. MOD-11 chỉ tính và truyền, KHÔNG tự dùng hai mốc để kiểm. | BR-M11-099, OQ-M11-023 (đã đóng), AC-M11-151, AC-M11-152, AC-M11-153 |
| R-11-06-15 | Cách xét theo ngày (điều kiện chi tiết do module đăng ký viết): NA-06 xét đêm D của phòng-đơn thuê ngày Checkin hoặc Checkout; NA-07 xét đơn có `StatusDateSystem` lớn nhất bằng D; NA-13 xét ca có `ClosedAt` nằm trong (`DayStartAt`, `DayEndAt`] của ngày D (điều kiện do MOD-10 viết, BR-M10-087, BR-M10-089; sửa theo F-10-07, trước đó ghi nhầm "ca đóng khi ngày hệ thống là D"); NA-21 phần (b) so `CreatedDate` với thời điểm dòng Đóng ngày của D; NA-34 chỉ ngày D có dòng Đóng ngày mang niêm phong, so với sổ cái hiện tại của D. Phòng-đơn thuê ngày Check-out ra trong ngày nhận phòng (0 đêm) không có đêm D nên không vướng NA-06 ở Rà soát, kể cả khi chưa có `ROOM_DAY`. | BR-M11-093, AC-M11-170, BR-M10-087, BR-M10-089 |
| R-11-06-16 | Kiểm trả lỗi là vướng Chặn `KIEM_TRA_LOI`; kiểm vượt CF-12 giây hoặc lượt một ngày vượt CF-31 giây là vướng Chặn `QUA_THOI_GIAN` kèm "Không kiểm tra được điều kiện của [module]"; với quá hạn, ngày đó hiện "Chưa rà soát xong" và người dùng chạy lại riêng ngày đó. Lỗi hay quá hạn của một kiểm hoặc một ngày KHÔNG dừng các kiểm và những ngày còn lại. | BR-M11-094, BR-M11-058, AC-M11-143 |
| R-11-06-17 | Kết quả hiện nhóm theo module rồi theo ngày; kiểm đạt cũng hiện dòng. Trạng thái của dòng kết quả: Đạt, Cảnh báo, Cảnh báo cần lý do, Cảnh báo cao, Chặn, Lỗi, Quá hạn. Mỗi dòng vướng hiện mã kiểm, mã vướng, mức khi Đóng ngày (Chặn, Cảnh báo cần lý do, Cảnh báo, Cảnh báo cao), thông điệp do module đăng ký đặt, mã đối tượng, `ActorUser`, `ActedAt` và `FixLink`. | BR-M11-095, BR-M11-092, BR-M11-077 |
| R-11-06-18 | Tổng số vướng hiện theo mã kiểm, theo ngày và theo người thực hiện (bảng đếm theo người của mỗi kiểm tối đa 20 người, không bị cắt ở 200 dòng chi tiết). Mỗi kiểm mỗi ngày tối đa 200 dòng chi tiết; ô tổng ghi tổng thật kể cả vướng ngoài 200 dòng; liên kết Xem đầy đủ (danh sách phân trang theo DC-14: 50 dòng mỗi trang, tối đa 100) CHỈ có khi tổng số vướng của kiểm trong ngày lớn hơn 200. | BR-M11-095, BR-M11-088, BR-M11-057, BR-M11-102, AC-M11-134, AC-M11-144 |
| R-11-06-19 | Người thực hiện: `ActorUser` là mã người dùng của lõi (DC-07), là người ghi, người cập nhật hoặc chủ ca của bản ghi vi phạm; trống khi không có bản ghi vi phạm cụ thể thì hiện "Không xác định"; `ActedAt` là thời điểm ghi bản ghi vi phạm theo giờ UTC+7; hiện tên người dùng theo lõi. Mục đích quy trách nhiệm. | BR-M11-088, D49, AC-M11-134, AC-M11-135 |
| R-11-06-20 | `FixLink` do module sở hữu dữ liệu trả; MOD-11 chỉ hiển thị liên kết và KHÔNG gọi module đích. Liên kết luôn mở được đối tượng vướng: màn sửa khi có lối sửa trong ứng dụng, màn xem kèm "Cần hỗ trợ kỹ thuật" và lý do khi không có; trống chỉ khi vướng không gắn đối tượng cụ thể. | BR-M11-088, BR-M11-098, AC-M11-135, AC-M11-148 |
| R-11-06-21 | Lối mở chỗ sửa theo nhóm vướng của MOD-08 theo BR-M08-171 (module sở hữu vướng quyết lối sửa: F-08-09 R-08-09-66, F-08-08 R-08-08-31): quên ghi tiền phòng (`THIEU_TIEN_PHONG`, `THIEU_TIEN_PHONG_PHONG_CUOI`) mở màn tính tiền phòng của MOD-08 (XF-06) nếu D là ngày hệ thống hiện tại, ngày đã đóng thì `FixLink` TRỐNG và hiện "Cần hỗ trợ kỹ thuật" (dòng bổ sung `ROOM_DAY` của F-08-08 mang ngày hiện tại nên không bù được đêm đã đóng; KHÔNG mở XF-22); tiền phòng ghi trùng (`TIEN_PHONG_TRUNG`) mở danh sách giao dịch của phòng-đơn để huỷ (XF-08), ngày đã đóng thì `FixLink` TRỐNG (hai giao dịch gốc trùng của ngày đã đóng không xoá được, INV-01, INV-12); giao dịch sai số hoặc sai dấu (`GIAO_DICH_SAI_SO`) và ghi sai ngày (`GHI_SAI_NGAY`) mở giao dịch để huỷ (XF-08) hoặc Huỷ và ghi lại (XF-32), ngày đã đóng thì XF-22; tham chiếu chéo (`THAM_CHIEU_CHEO`), trang 100 không cân (`TRANG_100_KHONG_CAN`) và niêm phong lệch (`NIEM_PHONG_LECH`) không có lối sửa trong ứng dụng nên `FixLink` TRỐNG ở mọi ngày, kể cả ngày đã đóng (hiện "Cần hỗ trợ kỹ thuật"); bill còn khác 0 (`SO_DU_FOLIO_PHONG_CUOI`, `SO_DU_DON_KHAC_0`) mở bill để thanh toán hoặc hoàn tiền (XF-07), Folio đã đóng sổ thì XF-22; tiền mặt không ca và ca lệch không có lối sửa trong ứng dụng (màn xem kèm "Cần hỗ trợ kỹ thuật"); hai Checkin cùng phòng, Checkin không có phòng mở phòng-đơn để Đổi phòng (XF-09) hoặc hoàn tác Check-in (XF-25); kho lệch giao dịch (`KHO_LECH_GIAO_DICH`) điều chỉnh kho (XF-18); vướng còn lại mở bản ghi để xem. | BR-M11-098, XF-33 bước 5, AC-M11-148, BR-M08-171; sửa theo F-08-09 R-08-09-66 [AI đề xuất, Q-73] |
| R-11-06-22 | Ngày đã đóng, với vướng có lối sửa (R-11-06-21), chỉ điều chỉnh bằng XF-22 (INV-12); vướng không có lối sửa thì `FixLink` trống; sửa xong người dùng Chạy lại để thấy vướng đã hết. Dữ liệu cũ vi phạm sẵn: lần chạy đầu sau nâng cấp dùng thêm bảng truy vấn rà dữ liệu cũ ở mục 13 hợp đồng; kết quả chỉ để xử lý hoặc ghi nhận và KHÔNG chặn Đóng ngày. Phạm vi mọi kiểm là ngày D và đối tượng đang mở, không quét toàn lịch sử. | BR-M11-098, BR-M11-078, INV-12, CR-09 |
| R-11-06-23 | Lượt chạy nền: bấm Chạy rà soát tạo `ScanRunId` (máy chủ sinh), chạy lần lượt từng ngày ở nền và trả ngay `ScanRunId`; màn hiện tiến độ "Đã xong [x] trên [n] ngày" và cập nhật định kỳ; người dùng đóng trình duyệt thì lượt vẫn chạy tới xong. | BR-M11-104, AC-M11-166 |
| R-11-06-24 | Kết quả từng ngày và từng kiểm (dòng kết quả, vướng, bảng đếm theo người, tổng số vướng) lưu tạm theo bộ ba (người dùng, khách sạn, `ScanRunId`) ở chỗ lưu tạm dùng chung cho mọi máy chủ ứng dụng của khách sạn; KHÔNG phải bảng nghiệp vụ, không nhật ký, không có TX. Hết hạn sau 60 phút kể từ lần đọc cuối; mở `ScanRunId` đã hết hạn hoặc của người khác thì hiện "Kết quả rà soát đã hết hạn hoặc không tồn tại, hãy chạy lại." | BR-M11-104, BR-M11-092, OQ-M11-022 (mở), AC-M11-165 |
| R-11-06-25 | Phân trang, lọc theo module và mã kiểm, bảng tổng và Xuất file đọc từ bản lưu tạm nên cùng một kết quả giữa các trang dù dữ liệu nguồn đổi; liên kết Xem đầy đủ mở danh sách sống của module đăng ký nên có thể khác bản lưu tạm; muốn số mới thì Chạy lại (lượt mới, `ScanRunId` mới). | BR-M11-095, BR-M11-104, AC-M11-165 |
| R-11-06-26 | Dừng: dừng lượt sau ngày đang xử lý; ngày đã xong giữ kết quả, ngày chưa chạy hiện "Chưa rà soát xong" kèm nút Chạy lại riêng ngày. Chạy lại riêng ngày chạy lại đúng ngày đó với cùng bộ lọc. | BR-M11-094, BR-M11-104, AC-M11-143, AC-M11-166 |
| R-11-06-27 | Lượt có năm trạng thái: Đang chạy, Xong, Đã dừng, Lỗi, Hết hạn. Lượt Đang chạy quá tuổi tối đa tuyệt đối (số ngày của khoảng nhân CF-31 giây cộng 300 giây, `ScanRunMaxAge`), tính từ lúc bấm Chạy và KHÔNG gia hạn theo lần đọc, chuyển sang Lỗi "Lượt rà soát bị gián đoạn, hãy chạy lại."; ngày đã xong giữ kết quả. | BR-M11-104, BR-M11-102, AC-M11-196 |
| R-11-06-28 | Một người dùng ở một khách sạn có tối đa MỘT lượt Đang chạy: máy chủ từ chối lệnh Chạy thứ hai "Đang có lượt rà soát chạy.", không chỉ khoá nút ở giao diện. | BR-M11-104, BR-M11-107, AC-M11-166, AC-M11-196 |
| R-11-06-29 | Kiểm đầu vào ở máy chủ, kể cả gọi thẳng API: `ScanFromDate` hoặc `ScanToDate` thiếu hoặc không phải ngày hợp lệ thì "Thiếu khoảng ngày hoặc ngày không hợp lệ."; khoảng vi phạm R-11-06-6; `ModuleFilter` không phải module có kiểm thì "Module không có kiểm để rà soát."; `CheckFilter` không phải mã `NA-nn` của danh mục thì "Mã kiểm không hợp lệ."; `PageIndex` nhỏ hơn 1 hoặc `PageSize` ngoài 1 đến 100 thì "Số trang hoặc cỡ trang không hợp lệ."; đọc kết quả hoặc xuất file thiếu `ScanRunId` thì "Thiếu mã lượt rà soát."; `PageIndex` vượt tổng số trang thì trả rỗng kèm tổng số dòng, không báo lỗi. Các lỗi này trả thông điệp chữ, không nêu mã `ERR-INPUT`. | BR-M11-107, OQ-M11-029 (đã đóng), AC-M11-195 |
| R-11-06-30 | Xuất file (Excel hoặc CSV, mặc định Excel) đúng kết quả đang hiển thị: mã kiểm, mã vướng, mức khi Đóng ngày, ngày, thông điệp, mã đối tượng, người thực hiện, thời điểm ghi; chỉ gồm tối đa 200 dòng chi tiết mỗi kiểm mỗi ngày như đang hiển thị kèm tổng số vướng thật; đọc từ cùng bản lưu tạm; khoá khi chưa có kết quả hoặc đang chạy. Nhật ký của lõi ghi người chạy, khoảng ngày và người xuất. | BR-M11-096, OQ-M11-020 (mở), AC-M11-146 |
| R-11-06-31 | Ba mã hành động riêng: `M11-F06-VIEW` (xem), `M11-F06-RUN_SCAN` (Chạy rà soát, Dừng, Chạy lại riêng ngày), `M11-F06-EXPORT` (Xuất file), khai `inherit_from` hoặc `default: deny` (CR-13). Người chỉ có `M11-F06-VIEW` không có nút Dừng, Chạy lại riêng ngày, Xuất file và lệnh gọi thẳng API bị từ chối. Quyền theo `Controller/Action` ở SSO (A-09), giai đoạn 1 luồng phẳng (D12). | BR-M11-097, A-09, CR-13, AC-M11-146, AC-M11-147, AC-M11-196 |
| R-11-06-32 | Hiển thị điều khiển: nút Chạy rà soát khoá khi khách sạn chưa có `TimeSystem` hoặc khi đang chạy — KHÔNG khoá theo khoảng ngày: khoảng sai thì lỗi hiện dưới đúng ô «Từ ngày» / «Đến ngày» (lõi) và bấm nút sẽ tô đỏ + nhảy tới ô [dev 2026-12-24 chốt review UX S5b]; Dừng chỉ hiện khi lượt của người dùng đang chạy; Chạy lại riêng ngày chỉ hiện ở ngày chưa xong và khoá khi đang chạy; Xuất file khoá khi chưa có kết quả hoặc đang chạy. | 04_F06 (Hành động và nút), BR-M11-091 |
| R-11-06-33 | Hậu điều kiện: `TimeSystem`, `NightAuditLog`, `NightAuditAvailability`, `EventOutbox` và dữ liệu của mọi module giữ nguyên, không giữ khoá; kết quả của lần chạy chỉ nằm ở màn hình hoặc file xuất; chỉ có nhật ký của lõi khi chạy và khi xuất file. | 04_F06 (Hậu điều kiện), BR-M11-092 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS khi SRS có nêu.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khoảng quá CF-32 ngày | SCAN_RANGE_TOO_LONG | "Khoảng rà soát tối đa [CF-32] ngày, tính cả hai đầu."; chặn, không chạy |
| Đến ngày lớn hơn ngày hệ thống | SCAN_TO_AFTER_SYSTEM_DATE | "Đến ngày không được lớn hơn ngày hệ thống [ngày]."; chặn |
| Từ ngày lớn hơn Đến ngày | SCAN_FROM_AFTER_TO | "Từ ngày không được lớn hơn Đến ngày."; chặn |
| Thiếu khoảng ngày hoặc ngày không hợp lệ | SCAN_DATE_INVALID | "Thiếu khoảng ngày hoặc ngày không hợp lệ."; không chạy, không đọc |
| `ModuleFilter` không phải module có kiểm | SCAN_MODULE_INVALID | "Module không có kiểm để rà soát." |
| `CheckFilter` không phải mã `NA-nn` của danh mục | SCAN_CHECK_INVALID | "Mã kiểm không hợp lệ." |
| Bộ lọc chọn toàn kiểm có cột Rà soát là "Không" | SCAN_NO_CHECK | "Không có kiểm nào để chạy."; không chạy gì |
| `PageIndex` nhỏ hơn 1 hoặc `PageSize` ngoài 1 đến 100 | PAGE_INVALID | "Số trang hoặc cỡ trang không hợp lệ." |
| `PageIndex` vượt tổng số trang | (không lỗi) | Danh sách rỗng kèm tổng số dòng |
| Đọc kết quả hoặc xuất file thiếu `ScanRunId` | SCAN_RUN_ID_REQUIRED | "Thiếu mã lượt rà soát." |
| `ScanRunId` hết hạn hoặc của người khác | SCAN_RUN_EXPIRED | "Kết quả rà soát đã hết hạn hoặc không tồn tại, hãy chạy lại." |
| Bấm Chạy khi cùng người dùng và khách sạn đã có lượt Đang chạy | SCAN_ALREADY_RUNNING | "Đang có lượt rà soát chạy."; máy chủ từ chối kể cả gọi thẳng API |
| Lượt Đang chạy quá tuổi tối đa tuyệt đối | SCAN_INTERRUPTED | Lượt chuyển Lỗi "Lượt rà soát bị gián đoạn, hãy chạy lại."; ngày đã xong giữ kết quả |
| Khách sạn chưa có `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất; đổi từ NOT_INITIALIZED theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; nút Chạy rà soát khoá |
| Một kiểm trả lỗi | KIEM_TRA_LOI | Vướng Chặn "Không kiểm tra được điều kiện của [module]"; các kiểm và ngày khác vẫn chạy |
| Một kiểm vượt CF-12 hoặc lượt một ngày vượt CF-31 | QUA_THOI_GIAN | Vướng Chặn cùng thông điệp; ngày đó "Chưa rà soát xong", chạy lại riêng ngày |
| Lệnh mang `HotelId` của khách sạn khác hoặc ngoài tập được gán | HOTEL_MISMATCH | Từ chối, không chạy, không đọc [AI đề xuất tên mã] |
| Người chỉ có `M11-F06-VIEW` gọi chạy, dừng, chạy lại riêng ngày hoặc xuất file | FORBIDDEN | Từ chối ở máy chủ; giao diện không hiện nút (BR-M11-097) |
| Xuất file khi chưa có kết quả hoặc đang chạy | EXPORT_NOT_READY | Nút khoá; máy chủ từ chối nếu gọi thẳng [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Người dùng chỉ thấy kết quả của khách sạn đang mở (A-10, D13) và của chính lượt do mình chạy (bản lưu tạm theo người dùng, khách sạn, `ScanRunId`); không mở được lượt của người khác (R-11-06-24). Giai đoạn 1 luồng phẳng: mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09), không có key nên tên là [AI đề xuất]: `NightAudit/ScanIndex` (xem, đọc kết quả), `NightAudit/ScanRun` (Chạy rà soát, Dừng, Chạy lại riêng ngày), `NightAudit/ScanExport` (Xuất file). Mã truy vết SRS (không dùng làm tên quyền): `M11-F06-VIEW`, `M11-F06-RUN_SCAN`, `M11-F06-EXPORT`; cả ba không nhạy cảm.
- SRS cho Quản lý, Kế toán và Kỹ thuật viên dùng; tệp luồng gán `QUAN_LY`. Luồng phẳng nên chưa lệch hành vi; khi bật phân quyền cần quyết ba mã cấp cho vai trò nào.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31), `DataScanMaxDays` (CF-32) — thời hạn và giới hạn khoảng ngày; không ghi |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống hiện tại (mặc định khoảng ngày, cận Đến ngày, kiểm đã có dòng); KHÔNG lấy khoá, KHÔNG ghi |
| `NightAuditLog` | SELECT | `Id`, `HotelId`, `Date`, `Action`, `CreatedDate` — tìm dòng Đóng ngày của ngày D và D trừ một, dòng liền sau là Mở lại ngày, để tính `LastCloseAt`, `DayStartAt`, `DayEndAt`; KHÔNG ghi |
| Kết quả kiểm của module đăng ký (GATE-05 chế độ `Scan`) | Do module khác đọc | Bảng của các module đó đã có ở `sql-table/` (A-70, A-72, A-74; MOD-16 giai đoạn 2, chưa có) — MOD-06 (NA-25, NA-26; F-06-07), MOD-08 (NA-06, NA-07, NA-15 đến NA-23, NA-34; F-08-09), MOD-10 (NA-11 đến NA-13; F-10-07), MOD-12 (NA-21 phần kho, NA-28, NA-29; F-12-05), MOD-16 (NA-36) đọc bảng riêng của họ, chỉ đọc; MOD-11 không đọc trực tiếp bảng nào của họ |
| Bảng truy vấn rà dữ liệu cũ (mục 13 hợp đồng) | SELECT do module đăng ký | [chờ đợt 3–5] — chỉ lần chạy đầu sau nâng cấp, kết quả không chặn Đóng ngày |
| Bản lưu tạm kết quả của lượt | Ghi và đọc tạm | Không có bảng ở `sql-table/`: chỗ lưu tạm dùng chung cho mọi máy chủ ứng dụng của khách sạn, hết hạn 60 phút kể từ lần đọc cuối, không phải bảng nghiệp vụ, không có nhật ký (OQ-M11-022); nên không khai ở `tables:` |
| `adm.User` (lõi) | SELECT | `Id`, `DisplayName` (dự phòng `UserName`) — hiện tên Người thực hiện (`ActorUser`). Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | Khi bấm Chạy rà soát (người chạy, khoảng ngày, bộ lọc) và khi Xuất file (người xuất) |
| `NightAuditAvailability`, `EventOutbox` | Không đụng | Rà soát không ghi và không phát sự kiện |

## Giao diện

**[dev 2026-12-12 — «các chức năng phụ mở popup là tốt nhất»]** M1 mở bằng HỘP `dialog-2xl` trên trang «Ngày hệ thống» (không còn trang / route riêng). Hàng lọc bốn cột thẳng lưới; đầu hộp: `Xuất file` · trợ giúp; chân hộp: `Đóng` · `Chạy rà soát`. Thẻ «Ngày» chỉ hiện khi còn ngày chưa rà soát xong. Chỗ nào bên dưới còn ghi «trang» / «nút trang» thì đọc là hộp.
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`analytics-dashboard` kèm khối `readonly-table` tương tác `paging` + `selectable`, `detail-dialog`, `status-band`, `stat-card` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md` mục "Nhiều báo cáo cạnh nhau" và "Hành vi" (poll), `detail-dialog.md`, `list.md` L4 và L5); ô, nút, cột và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F06_ra-soat-du-lieu`) và AC-M11-138…170, 195, 196. **SRS ghi rõ "Giao diện cũ không có màn Rà soát dữ liệu: mọi nút ở khối Hành động là đề xuất của SRS mới" và không có mockup**, nên bố cục là thiết kế mới của AI (D10). **Khung chưa có tiền lệ cho màn chạy tác vụ nền có tiến độ, nút Dừng và kết quả lưu tạm**: chọn `analytics-dashboard` làm gần nhất (hàng lọc, dải trạng thái, thẻ số, bảng tương tác, poll định kỳ) — chưa kiểm bằng lượt sinh thật; phương án thay thế ở UI-11-06-1.

**Màn và luồng.** M1 Màn Rà soát dữ liệu (`analytics-dashboard`, trang) → bấm **Chạy rà soát** → lượt chạy nền, M1 cập nhật tiến độ → bấm `Xem vướng` (hoặc bấm đúp) ở một dòng kết quả có vướng → M2 Hộp vướng của một kiểm trong một ngày (`detail-dialog`, `dialog-xl`, footer chỉ nút `Đóng`); bấm `Mở chỗ sửa` ở một dòng vướng → màn của module sở hữu dữ liệu (tab mới, UI-11-06-10); `Xem đầy đủ` → danh sách sống của module đăng ký; `Xuất file` → tải file. Không có hộp xác nhận: Chạy, Dừng, Chạy lại riêng ngày không phá huỷ và không nhạy cảm (R-11-06-3). Màn xem một dòng kết quả là M2 (chi tiết của MỘT dòng mở bằng hộp, không dựng khối dưới lưới — L5).

**M1 — Màn Rà soát dữ liệu.** Đầu trang: tiêu đề "Rà soát dữ liệu", nút `Xuất file` (nút có menu hai mục "Excel (.xlsx)", "CSV (.csv)"; khoá khi chưa có kết quả hoặc đang chạy; ẩn khi không có `M11-F06-EXPORT`), nút trợ giúp. Các khối từ trên xuống:
1. **Hàng lọc** (MỘT hàng flex-wrap, ô cỡ `sm`, rộng theo nội dung): Từ ngày* (ô ngày, điền sẵn mặc định) · Đến ngày* (ô ngày, không chọn được sau ngày hệ thống) · Module (ô chọn, "Tất cả module", chỉ module có kiểm Rà soát) · Mã kiểm (ô chọn có tìm, "Tất cả kiểm", chỉ mã có cột Rà soát khác Không và theo Module đã chọn) · nút `Chạy rà soát` (chính; khoá theo R-11-06-32) · nút `Dừng` (chỉ khi lượt của chính người dùng đang chạy) · `Xóa lọc` (icon). Dòng chú thích dưới hàng: "Tối đa [CF-32] ngày, tính cả hai đầu · Ngày hệ thống: dd/MM/yyyy". Lỗi khoảng ngày hiện dưới ô.
2. **Dải trạng thái** (`status-band`, mảng màu duy nhất của màn): Chưa chạy (trung tính) "Chưa rà soát. Chọn khoảng ngày rồi bấm Chạy rà soát."; Đang chạy "Đang rà soát — đã xong [x] trên [n] ngày" kèm thanh tiến độ; Xong, mức theo vướng nặng nhất: ok "Không có vướng nào trong khoảng này", cảnh báo "[N] vướng cảnh báo ở [M] ngày", lỗi "[N] vướng Chặn ở [M] ngày" kèm các dòng lý do; Đã dừng (cảnh báo) "Đã dừng sau [x] trên [n] ngày — [y] ngày chưa rà soát xong"; Lỗi "Lượt rà soát bị gián đoạn, hãy chạy lại."; Hết hạn "Kết quả rà soát đã hết hạn hoặc không tồn tại, hãy chạy lại."; chưa có `TimeSystem` "Khách sạn chưa có ngày hệ thống".
3. **Hàng số** (`stat-card`, luôn vẽ đủ năm ô, mặc định "0", điền khi có kết quả; `--alert` chỉ khi lớn hơn 0): Tổng số vướng · Chặn · Cảnh báo cần lý do · Cảnh báo cao · Cảnh báo, kèm kỳ "[Từ] – [Đến]".
4. **Thẻ "Kết quả theo module và ngày"** (`readonly-table` tương tác, phân trang ở máy chủ, bấm dòng để chọn): STT · Module · Ngày (kiểm "Hiện tại" hiện "Hiện tại") · Mã kiểm · Trạng thái (pill có viền, màu theo mức: Đạt xanh, Cảnh báo và Cảnh báo cần lý do cam, Cảnh báo cao và Chặn đỏ, "Chưa rà soát xong" cam) · Số vướng · Thời gian (ms) · tác vụ (`Xem vướng` khi có vướng; `Chạy lại riêng ngày` ở dòng "Chưa rà soát xong", khoá khi đang chạy). Sắp theo module, ngày tăng dần, mã kiểm. Hàng tìm ở tiêu đề cột (Module, Ngày, Mã kiểm, Trạng thái) lọc kết quả đã lưu tạm, không chạy lại. 50 dòng mỗi trang (tối đa 100). Rỗng trước khi chạy: "Chưa có kết quả" kèm câu "Chọn khoảng ngày rồi bấm Chạy rà soát"; lỗi tải: "Thử lại".
5. **Ba thẻ "Tổng số vướng"** (cùng lưới, từ 1280px ba cột): theo mã kiểm · theo ngày · theo người thực hiện (có dòng "Không xác định"); mỗi thẻ là bảng nhỏ có thanh cuộn nội bộ, không nút hành động.

**M2 — Hộp vướng của một kiểm trong một ngày (`dialog-xl`, chỉ đọc, footer `Đóng`).** Đầu hộp: tiêu đề "[Mã kiểm] · [Module] · [Ngày]" kèm pill Trạng thái. Dải tóm tắt (`ct-info layout="inline"`): Tổng số vướng thật · Đang hiện [N ≤ 200] dòng · Số người thực hiện. Lưới vướng (≤ 8 cột): STT · Mã vướng · Mức khi Đóng ngày (pill) · Thông điệp (xuống dòng, có `title`) · Mã đối tượng · Người thực hiện · Thời điểm ghi · tác vụ `Mở chỗ sửa`. Phân trang 50 dòng (tối đa 100) đọc từ bản lưu tạm; khi tổng lớn hơn 200 có liên kết `Xem đầy đủ` cạnh tổng. Dòng có `ActorUser` trống hiện "Không xác định". Lưới không có hàng tìm ở cột (bảng con tối đa 200 dòng, luật L4 miễn lưới con). Rỗng (kiểm đạt): "Không có vướng nào".

**Hình phác (M1 / M2).** **[dev 2026-12-24, NightAudit decisions #52 S1]** Chữ trong hình phác theo MÀN HIỆN TẠI: không mã kiểm `NA-nn`, mã vướng, mã module, không cột «ms»; hiện tên đọc được (tên kiểm, tên module), ngày kiểu dd/MM/yyyy; ô lọc gọi là «Kiểm tra» (không «Mã kiểm»), cột nút «Hành động», nút «Đóng»; số đối tượng như «GD-1021» là số của nghiệp vụ, không phải mã kỹ thuật. Mã chỉ còn ở chú giải biểu tượng «Cần hỗ trợ kỹ thuật». Các chữ «Mã kiểm», «ms», «Mã vướng», «Tác vụ» trong phần mô tả M1 / M2 ở trên là chữ gốc của SRS; màn thật không hiện. Bố cục khối của hình phác vẫn là phác SRS; bố cục thật xem `_contracts/modules/NightAudit/ui-design.md`.
```
 M1  Rà soát dữ liệu                                     [Xuất file v] [?]
 Từ ngày [11/11/2026] Đến ngày [18/11/2026] Module [Tất cả v] Kiểm tra [Tất cả v]
 [Chạy rà soát] [Dừng]  (Tối đa 31 ngày, tính cả hai đầu · Ngày hệ thống 18/11/2026)
 +- Đang rà soát — đã xong 3 trên 8 ngày  [=====>      ] -------------------------+
 [Tổng 12] [Chặn 4] [Cần lý do 3] [Cảnh báo cao 0] [Cảnh báo 5]
 STT Module   Ngày       Kiểm tra                Trạng thái        Số vướng  Hành động
  1  Folio    14/11/2026 Tiền phòng ghi trùng    Chặn              3         [Xem vướng]
  2  Folio    14/11/2026 Giao dịch sai số tiền   Đạt               0
  3  Ca làm việc 16/11/2026 Số liệu của ca đã đóng Chưa rà soát xong —       [Chạy lại riêng ngày]
 [Theo kiểm tra]   [Theo ngày]   [Theo người thực hiện]

 M2 (xl)  Tiền phòng ghi trùng · Folio · 14/11/2026  [Chặn]                          [x]
 Tổng 3 vướng · hiện 3 dòng · 2 người
 STT Điều kiện              Mức  Thông điệp                       Đối tượng    Người     Thời điểm       Hành động
  1  Tiền phòng ghi trùng  Chặn Tiền phòng đêm 14/11 ghi trùng   GD-1021      Lê Văn C  14/11 21:05     [Mở chỗ sửa]
                                                                                                [Đóng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-11-06-1 | Loại màn `analytics-dashboard` (hàng lọc, dải trạng thái, thẻ số, bảng tương tác, poll); chưa có tiền lệ màn chạy nền có Dừng | `list` thuần (một lưới vướng, chạy ở nút đầu trang): đơn giản nhưng mất tiến độ, dải trạng thái và bảng tổng; hoặc `ops-config-page` (thẻ + nút Chạy ngay + poll): lệch vì là trang cấu hình |
| UI-11-06-2 | Hai lớp lọc: Module và Mã kiểm ở hàng lọc là THAM SỐ CHẠY (thu hẹp kiểm chạy, SRS BR-M11-091); lọc kết quả đã chạy ở tiêu đề cột của bảng (luật L4), đọc từ bản lưu tạm | Dùng chung hai ô: đổi ô sau khi chạy thì phải chạy lại, dễ nhầm giữa "chạy ít kiểm" và "ẩn bớt kết quả" |
| UI-11-06-3 | Chi tiết vướng của một dòng kết quả mở bằng hộp M2 (luật L5), bấm đúp hoặc nút `Xem vướng` | Mở rộng dòng ngay trong bảng hoặc khối dưới bảng: trái L5 (phải cuộn trang); hoặc đưa mọi dòng vướng vào MỘT lưới phẳng: ngắn gọn nhưng mất nhóm theo kiểm và ngày |
| UI-11-06-4 | "Nhóm theo module rồi theo ngày" = bảng phẳng sắp theo module, ngày, mã kiểm, có cột Module và Ngày; chưa kiểm khối `readonly-table` có hàng nhóm thu gọn | Hàng nhóm thu gọn theo module: cần control mới hoặc ngoại lệ có tên; thanh chip lọc theo module phía trên bảng: thêm một hàng chip |
| UI-11-06-5 | Mở lại màn tự nạp lượt gần nhất còn hạn của (người dùng, khách sạn) từ máy chủ (SRS: "lần chạy gần nhất trong phiên", nhưng không nêu cách tìm lại `ScanRunId` sau khi đóng trình duyệt) — cần thêm một truy vấn "lượt gần nhất của tôi", ngoài SRS | Giữ `ScanRunId` ở đường dẫn (đổi URL) hoặc `sessionStorage`: không thêm endpoint nhưng mất khi mở tab khác hay đóng trình duyệt |
| UI-11-06-6 | Poll tiến độ mỗi 5 giây (mẫu `ops-config-page`), dừng khi tab ẩn, khi lượt xong hoặc rời màn; SRS chỉ nói "cập nhật định kỳ" | Chu kỳ 2 giây hoặc 10 giây: nhanh hơn thì tốn tải máy chủ, chậm hơn thì tiến độ trễ; hoặc đẩy qua kênh thời gian thực (ngoài khung) |
| UI-11-06-7 | Chạy rà soát, Dừng và Chạy lại riêng ngày không hỏi xác nhận (chỉ đọc, chạy lại được); Dừng hiện toast "Đã yêu cầu dừng, lượt sẽ dừng sau ngày đang xử lý" | Hỏi xác nhận trước khi Dừng (`confirm`, `dialog-sm`): thêm một bước cho thao tác không phá huỷ |
| UI-11-06-8 | `Xuất file` là nút có menu hai mục Excel và CSV (mặc định mục đầu Excel); chưa kiểm khung có nút menu trong `pageActions` | Hộp chọn định dạng (`confirm`) hoặc hai nút riêng: thêm bước hoặc chật đầu trang |
| UI-11-06-9 | Hàng số năm ô (Tổng, Chặn, Cảnh báo cần lý do, Cảnh báo cao, Cảnh báo) | Bỏ hàng số, chỉ giữ dải trạng thái và ba thẻ tổng: gọn nhưng mất cái nhìn nhanh về mức |
| UI-11-06-10 | `Mở chỗ sửa` mở tab trình duyệt mới để giữ kết quả (bản lưu tạm hết hạn sau 60 phút không đọc) | Mở cùng tab: quay lại phải nạp lại lượt qua UI-11-06-5, dễ gặp "đã hết hạn" |
| UI-11-06-11 | Bảng "theo người thực hiện" cộng từ bảng đếm theo người của từng kiểm (tối đa 20 người mỗi kiểm), nên tổng theo người có thể thấp hơn tổng thật khi một kiểm có hơn 20 người (ô tổng vướng vẫn là tổng thật) | Chỉ hiện đếm theo người trong M2 của từng kiểm: không có cái nhìn gộp cả khoảng |
| UI-11-06-12 | Bảng kết quả mặc định hiện cả kiểm đạt (đúng SRS: "kiểm đạt cũng hiện dòng"), lọc cột Trạng thái để chỉ xem dòng có vướng; có thể 18 kiểm × 31 ngày cộng 3 dòng "Hiện tại" lớn hơn 560 dòng, phân trang 50 | Mặc định chỉ hiện dòng có vướng, kiểm đạt nằm sau chip "Tất cả": gọn hơn nhưng lệch chữ SRS |

## Còn mở
- Đã sửa theo soát chéo: (a) R-11-06-21 viết lại theo BR-M08-171 (F-08-09 R-08-09-66): `THIEU_TIEN_PHONG`, `THIEU_TIEN_PHONG_PHONG_CUOI`, `TIEN_PHONG_TRUNG` ở ngày đã đóng và `THAM_CHIEU_CHEO`, `TRANG_100_KHONG_CAN`, `NIEM_PHONG_LECH` có `FixLink` trống (trước đây ghi nhầm là mở XF-22); (b) mã lỗi chưa có ngày hệ thống là `NO_SYSTEM_DATE` (C1).
- Giao diện: M1, M2 và mười hai điểm UI-11-06-1…12 ở trên, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- **OQ-M11-020** (SRS) — xuất file chỉ có tối đa 200 dòng chi tiết mỗi kiểm mỗi ngày như đang hiển thị, trong khi khoảng 31 ngày có thể nhiều vướng hơn. Đang dùng: giữ đúng kết quả đang hiển thị (200 dòng mỗi kiểm mỗi ngày kèm tổng số vướng thật); cần đủ hơn thì thu hẹp khoảng ngày hoặc mở Xem đầy đủ của kiểm (R-11-06-30).
- **OQ-M11-022** (SRS) — bản lưu tạm kết quả giữ bao lâu và ở đâu. Đang dùng: chỗ lưu tạm dùng chung cho mọi máy chủ ứng dụng theo (người dùng, khách sạn, `ScanRunId`), hết hạn 60 phút kể từ lần đọc cuối (lượt Đang chạy có thêm tuổi tối đa tuyệt đối, không gia hạn theo lần đọc), một người dùng một khách sạn tối đa một lượt đang chạy; Xem đầy đủ là dữ liệu sống (R-11-06-24, R-11-06-27, R-11-06-28). Phần "chỗ lưu tạm là gì" (bộ nhớ đệm phân tán của lõi hay bảng tạm) chưa chọn ở tầng kiến trúc; hiện không có tệp ở `sql-table/`.
- Vì còn hai câu trên nên `trang_thai: de-xuat`.
- Ghi nhận lệch để dev biết (không có mã câu hỏi): (a) tác nhân: SRS cho Quản lý, Kế toán, Kỹ thuật viên dùng, tệp luồng chỉ ghi `QUAN_LY` và danh sách tác nhân của tệp luồng không có Kỹ thuật viên (chưa lệch hành vi vì luồng phẳng, D12); (b) tên quyền `NightAudit/ScanIndex`, `ScanRun`, `ScanExport` là [AI đề xuất] vì tệp luồng §4 không nêu tên; (c) SRS ("Hành động và nút", M11-F06-VIEW) nói "xem kết quả của lần chạy gần nhất trong phiên" nhưng không nêu cách tìm lại `ScanRunId` sau khi mở lại màn (UI-11-06-5); (d) toàn bộ kiểm chạy đọc bảng của module đợt 3–5 (MOD-05…MOD-10, MOD-12, MOD-16): bảng của các module đó đã có ở `sql-table/` (A-70, A-72, A-74; MOD-05 không có bảng riêng, MOD-16 giai đoạn 2 chưa có) và MOD-11 không đọc trực tiếp nên `tables:` không khai (xem Tác động bảng); (e) bảng truy vấn rà dữ liệu cũ ở mục 13 của hợp đồng chưa có tệp; (f) CF-12, CF-31, CF-32 nằm ở `Hotel` (F-02-01) với khoảng 5 đến 120, 5 đến 295 và 1 đến 366; chức năng này chỉ đọc; (g) `NightAuditLog.Date` là `datetime2` còn `PreviousDate` là `date` (A-81 điểm 12), `Date` được so theo ngày.
