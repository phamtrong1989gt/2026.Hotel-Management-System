# Bản riêng của báo cáo trung tâm: cổng «chứng từ thật khớp hình mẫu» (A-220, mở rộng ra 17 báo cáo còn lại)

> Lưu nguyên văn lý do, đo đạc và quyết định của lượt mở rộng 22/12/2026 để hàng A-220 ở [decisions.md](../decisions.md) gọn. Không sửa tệp này.

## Phát hiện khi chuẩn bị nhân ra 17 báo cáo còn lại (22/12, sau chuỗi ADR)

Bố cục riêng (Đợt 4) sinh MỘT lần từ dữ liệu MẪU rồi gắn dữ liệu thật theo VỊ TRÍ: nhãn thông tin, tên bảng, tiêu đề cột là CHỮ CỐ ĐỊNH của bố cục (`DocumentLayoutStarter`), còn giá trị đi theo thứ tự
(`Info1Value…`, `C1…C20`, `Note1…`). Chứng từ thật mà khác hình mẫu thì số liệu nằm dưới nhãn / tiêu đề khác, KHÔNG báo lỗi. Ba cách lệch có thật:

1. **Cột bị bỏ vì trống ở mọi dòng** (`ReportTableBuilder.Build`): cột giữa bị bỏ ⇒ các cột sau lùi một ô. ADR: kỳ không bán phòng nào (hoặc chưa cấu hình dịch vụ tiền phòng theo ngày) ⇒ `Adr` (và `RoomRevenue`) `null` ở MỌI dòng
   kể cả Tổng ⇒ mất cột «ADR» (thứ 7 trên 10) ⇒ «Doanh thu thuê giờ» hiện dưới tiêu đề «ADR». **Kết luận «ADR chỉ có cột cuối trống được» ghi ở lượt thí điểm là SAI** (bài kiểm cũ chỉ thử dòng có bán phòng).
2. **Dòng «Điều kiện lọc» bỏ khi bộ lọc trống** (`PmsReportDocuments.Start`): nhãn cố định «Điều kiện lọc» đứng trên giá trị «Số liệu lúc».
3. **Ghi chú**: bố cục chỉ chừa đúng số dòng ghi chú của mẫu; mẫu ADR chỉ có 1 ghi chú trong khi báo cáo thật có tới 4 (tạm tính, mở lại, chưa cấu hình tiền phòng, lệch tổng) ⇒ cảnh báo thật MẤT trên bản riêng.

Giới hạn cứng của lõi (`DocumentDataSet`): 4 bảng, 20 cột, 12 dòng thông tin, 8 dòng tổng, 8 ghi chú — vượt thì từ chối dựng (bản riêng bị đánh dấu lỗi, rơi về mẫu gốc). Night Audit có 7–9 khối ⇒ không thể có bản riêng.

## Đã làm (PMS, chưa commit)

- `PmsReportLayoutFit` (cổng): chứng từ thật chỉ xem bằng bản riêng khi khớp mẫu — nhãn thông tin y hệt; cùng số bảng, cùng tên bảng; cột thật là ĐẦU danh sách cột mẫu (chỉ được thiếu cột CUỐI); nhãn tổng, chức danh ký, có / không «Bằng chữ» y hệt;
  số ghi chú thật ≤ số ghi chú mẫu. Không khớp ⇒ ra bằng mẫu gốc (đúng và đủ).
- `PmsReportSource.PrintSlotCode` quyết định THEO TỪNG LẦN dựng (đặt sau `BuildAsync` khi khớp; trước khi dựng và khi dựng lỗi là `null`). Lõi đọc thuộc tính này sau `BuildAsync` (`ReportCenterService.ViewAsync`); đọc sớm hơn ⇒ `null` = mẫu gốc (hỏng theo hướng an toàn).
- Mẫu ADR đủ bốn ghi chú. Bài kiểm: 124 xanh (nhóm ReportPdf); 7 ca phá (bỏ kiểm cột / nhãn / ghi chú / số bảng, bắt cột phải bằng hết, nguồn không xoá kết quả lần trước, nguồn đặt vị trí không qua cổng) đều đỏ, trả mã ⇒ xanh.

## Vì sao CHƯA nhân ra 17 báo cáo

Cổng chỉ chặn sai; nó không làm bản riêng dùng được thường xuyên. Nhiều báo cáo có cột GIỮA hay trống (vd «Đối tác» khi khách lẻ; «Ngày» của Doanh thu theo nhóm dịch vụ khi không chia theo ngày; cột % khi mẫu số 0) ⇒ phần lớn lần xem sẽ rơi về mẫu gốc.
Nhiều báo cáo còn đổi cột theo «Cách xem» (Công suất phòng theo ngày / loại phòng; Khách theo quốc tịch / hạng; Khách đến và đi gom theo đơn) ⇒ mỗi cách xem là một hình mẫu khác. Cần lõi hỗ trợ hai việc (phiếu lõi, chờ dev chốt):
(a) giữ VỊ TRÍ gốc của cột khi bỏ cột trống (`ReportTableColumn` thêm vị trí gốc, `DocumentDataSet` đặt ô theo đó) — cột trống chỉ thành ô trắng, bản riêng không lệch;
(b) nguồn chọn vị trí / mẫu in THEO lần chạy (có giá trị tham số và chứng từ trong tay) thay vì một mã cố định cho cả báo cáo.

## Phiếu lõi đã soạn (22/12, dev: «oke soạn phiếu cho lõi đi»)

- `E:/CongViec/0.Core/_bmad/_pending/2026-12-22_ReportCenter_ban-rieng-lech-so-lieu-khi-bo-cot-trong-vi-gan-theo-vi-tri-cot.prompt.md` (degrade): `ReportTableColumn.Slot` do bộ dựng bảng gán, `DocumentColumn.Slot` ở Report Service, `DocumentDataSet.From` và bố cục khởi đầu đặt ô theo `Slot` ⇒ cột bỏ vì trống chỉ thành ô trắng ở bản riêng.
- `…/2026-12-22_ReportCenter_nguon-bao-cao-chon-vi-tri-in-theo-lan-chay-chua-la-hop-dong.prompt.md` (noise): `IReportDataSource.ResolvePrintSlot(document, values)` gọi sau khi dựng, thay cho thứ tự ngầm «đọc `PrintSlotCode` sau `BuildAsync`».
- Sau khi lõi xong, PMS: dùng `ResolvePrintSlot` (bỏ trạng thái trong nguồn), nới `PmsReportLayoutFit` sang so khớp theo `Slot`, rồi khai mẫu + vị trí in cho từng báo cáo (mỗi hình một mẫu: Công suất phòng theo ngày / loại phòng, Khách theo quốc tịch / hạng, Khách đến và đi gom theo đơn). Night Audit loại (7–9 khối > 4 bảng của lõi); Thanh toán của khách (số bảng 1–3 tuỳ khối) cần xem riêng.

## Cập nhật 22/12/2026 (chiều) — lõi đã xong hai phiếu, PMS làm tiếp

Phiên lõi đóng hai phiếu (chưa commit ở thời điểm ghi): `ReportTableColumn.Slot` (bộ dựng bảng gắn vị trí gốc cho cột giữ lại; `DocumentDataSet` / `DocumentLayoutStarter` đặt ô vào `C{(Slot ?? i)+1}`, ô thiếu là chuỗi RỖNG, kiểm ngoài dải 0–19 và trùng) và `IReportDataSource.ResolvePrintSlot(document, values)` (mặc định trả `PrintSlotCode`; gọi đúng một lần sau khi dựng thành công).
Việc kế của PMS (chưa làm): (1) `PmsReportSource` dùng `ResolvePrintSlot` thay cho đọc `PrintSlotCode` sau `BuildAsync`; (2) nới `PmsReportLayoutFit` so tiêu đề cột theo `Slot` thay cho «tiền tố» — cột giữa trống không còn làm lệch; (3) khai mẫu / vị trí in theo từng báo cáo (và theo hình dạng của từng chế độ xem), rồi nhân ra 16 báo cáo còn lại — Night Audit loại trừ, Thanh toán của khách xem riêng; (4) chạy lại chuỗi ADR trên PMS thật sau khi dựng lại API (API đang chạy PID 59092 dựng TRƯỚC cổng khớp).

## Cập nhật 23/12/2026 — PMS nhân sửa mẫu ra 16 báo cáo (A-222)

Dev: «oke nhân mẫu sửa được ra các báo cáo còn lại đi». Làm đúng bốn việc kế của mục trên:

1. **Cổng khớp theo `Slot`** (`PmsReportLayoutFit`): mỗi cột thật phải có cột mẫu cùng vị trí gốc với cùng tiêu đề. Cột bỏ vì trống (giữa hay cuối) chỉ thành ô trắng. Kết luận cũ «thiếu cột giữa ⇒ mẫu gốc» **không còn đúng** (bài kiểm ADR «kỳ không bán phòng nào» đổi chiều: nay khớp, «Doanh thu thuê giờ» mang `Slot` 7).
2. **`PmsReportSource.ResolvePrintSlot`** (hàm thuần) thay `PrintSlotCode` nhớ kết quả: `PmsReportLayouts` = các hình của báo cáo + hàm chọn hình theo giá trị ô lọc (`viewMode`, `groupByReservation`); chọn xong vẫn qua cổng khớp.
3. **Khai mẫu + vị trí in** ở `PmsReportPrintSlots.Revenue/Operations/Guest.cs` — 19 hình của 16 báo cáo (xem A-222). Dữ liệu mẫu do `PmsReportSampleData` điền ĐỦ mọi thuộc tính của dòng rồi chạy qua đúng hàm dựng thật; cột đọc thẳng `Export/*/export.json`.
4. **Không mở:** Night Audit (7–9 khối, trần lõi 4 bảng) và Thanh toán của khách (số bảng 1–3 tuỳ dữ liệu — bố cục cố định số bảng, mà cổng khớp đòi cùng số bảng nên phần lớn lần xem sẽ rơi về mẫu gốc; có thể làm sau bằng ba hình theo tổ hợp khối nếu dev cần).

**Phát hiện thêm khi nhân:** «Điều kiện lọc» bỏ khi bộ lọc trống chỉ xảy ra ở Tiền cọc nhận trước (ô tìm trống) — nay `PmsReportDocuments.Start` luôn giữ dòng, «Tất cả» khi không lọc (đổi nhỏ ở bản gốc, ghi A-222). Số ghi chú tối đa mỗi báo cáo lấy từ mã dịch vụ (Công suất theo loại phòng 5; Huỷ và NoShow 3; Số đêm / Dịch vụ sử dụng 2; còn lại 0–4) — bố cục riêng chỉ chừa đúng chừng đó dòng nên mẫu phải mang đủ.

**Kiểm:** `PmsReportLayoutsTests` (theo từng hình: cột = `export.json`, ghi chú tối đa, trong trần lõi, khớp chính nó; chứng từ THƯA nhất — thuộc tính nullable bỏ trống, cờ «không» — vẫn khớp, và ≥ 12 hình thật sự mất cột khi thưa để bài kiểm có nghĩa), `PmsReportSourceTests` (21 ca giá trị ô lọc → đúng hình; 6 ca hình này không xem bằng mẫu hình kia), `PmsReportLayoutFitTests`. Bốn lớp: 183 bài xanh; **17 ca phá đều ĐỎ** (cổng bỏ Slot / tiêu đề / trùng vị trí / vị trí ngoài mẫu · mất dòng lọc · nguồn bỏ cổng · chọn hình sai · mẫu thiếu ghi chú / cột · phạm vi thưa vô tác dụng · báo cáo khách không khai hình · thiếu một hình trong danh sách · không đăng ký vào lõi · đổi mã vị trí). Hai ca đầu lượt chạy không cắn (M5 do bộ chạy ca phá viết sai dấu xuống dòng; M16 do dòng Tổng mẫu của Tồn kho không có chữ «Tổng» nên bài kiểm tìm sai chỗ) — đã sửa bài kiểm (M16: kiểm «không có dòng đậm nào») và chạy lại, đỏ.

**Chưa làm:** dựng lại API PMS (PID 59092 dựng TRƯỚC cổng khớp) rồi chạy chuỗi Thiết kế → Lưu → Phát hành trên PMS thật cho vài báo cáo đại diện (Công suất theo loại phòng, Doanh thu theo nhóm dịch vụ, Khách đến và đi gom theo đơn); xuất PDF từ trình xem với bản riêng; hai khách sạn khác nhau.

## Chạy trên PMS thật (23/12/2026) — nguyên văn từ hàng A-222 của [decisions.md](../decisions.md)

**Chuỗi trên PMS thật (23/12, «Khách sạn mẫu 1», sao lưu COPY_ONLY `HMS.OPER_copyonly_20261223_truoc-thu-chuoi-slots.bak`, API bản mới PID 68024):** «Vị trí in» hiện đủ 19 vị trí báo cáo; Công suất phòng — theo loại phòng, Doanh thu theo nhóm dịch vụ, Khách đến và đi — gom theo đơn: sửa tiêu đề cột → Lưu nháp v1 → Phát hành → báo cáo ra bản riêng; cách xem khác («Theo ngày», bỏ tick «Gom theo đơn») vẫn in mẫu gốc; xong «Dùng mẫu mặc định» (Status 3 cả ba). **LỆCH CỘT (đã đóng):** lần đầu, khi bảng thật bỏ cột trống (Doanh thu theo nhóm dịch vụ không «Chia theo ngày») số liệu trượt trái khỏi tiêu đề vì Report Service đang chạy (PID 10688, dựng 22/12 14:41) cũ hơn commit Slot của lõi (17:16). Dev đồng ý («đồng ý») ⇒ dừng PID 10688, dựng lại từ lõi ra `.local/run-report` (bên PMS), bật lại cổng 5801 (PID 106468, cùng cấu hình: Development · https · Designer bật · chạy từ thư mục Report.Api của lõi để đọc appsettings.Local.json) ⇒ chạy lại ca: cột bỏ để TRẮNG đúng dưới tiêu đề, các số còn lại thẳng cột (đã «Dùng mẫu mặc định» sau thử). **Hai khách sạn (23/12; tạo thêm KS02 «Khách sạn mẫu 2», đơn vị 2039, bằng form «Thêm khách sạn»):** bản riêng ở KS1 chỉ KS1 thấy (KS2 ra mẫu gốc, không logo), bản riêng ở KS2 chỉ KS2 thấy; bản riêng chịu được báo cáo thưa (cột Công suất trống ⇒ tiêu đề còn, ô trắng); đã «Dùng mẫu mặc định» cả hai. **Chưa làm:** xuất PDF từ trình xem; Report Service :5801 nay chạy từ thư mục PMS (phiên lõi cần biết). **Sau khi lõi gộp origin/dev (23/12, đồng bộ `.claude` 4 tệp pt-dev / pt-ui):** dựng lại + bật lại cả hai (Report Service PID 112532, API PMS PID 67432), test nhóm báo cáo + kiến trúc + Reservation 285/285 xanh, chạy lại «Công suất phòng — theo loại phòng» (sửa → lưu v2 → phát hành → ra bản riêng; «Theo ngày» vẫn mẫu gốc; xong «Dùng mẫu mặc định»).
