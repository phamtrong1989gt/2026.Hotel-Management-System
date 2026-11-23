---
part_of: MOD-07
file: 10_kiem-tra.md
kind: checklist
read_first: 00_index.md
---
## 10. Danh sách kiểm tra

- [x] Khối YAML đủ khoá; `functions` khớp các chức năng ở mục 4
- [x] Đủ 10 tiêu đề `##` đúng thứ tự; mỗi chức năng đủ 9 khối `####` đúng thứ tự
- [x] Mọi mã đúng biểu thức và không trùng
- [x] Mọi mã được nhắc tới đã được định nghĩa
- [x] Mọi `BR` có ít nhất một `AC`
- [x] Mọi mã hành động nằm đúng chức năng và có trong mục 2
- [x] Mọi thẻ điểm chưa chắc trong thân file có mã `OQ` ở mục 8; mọi `OQ` được nhắc trong thân file
- [x] Không còn cụm bị cấm theo mục 8 và mục 9 của chuẩn (`02_chuan-md.md`)
- [x] Mọi file trong `sources` có hàng ở mục 9
- [x] Mục 6 nhắc đủ mọi luồng `XF`, sự kiện `EV` và bất biến `INV` của module theo hợp đồng bản 0.4.46 (khoá `contract` giữ 0.4.0); M07-F07 (D84) chỉ dùng các khung nhìn VW-01, VW-03, VW-07, VW-09, VW-10, VW-18, VW-21 đã có
- [ ] Có định dạng file của cổng dịch vụ công (OQ-M07-001)
- [x] Hợp đồng 0.4.42 (D90): VW-18 đọc số giấy tờ nguyên văn theo lô, không mục đích, mã lý do hay nhật ký riêng; mục 12 không còn hàng hiện số giấy tờ đầy đủ (OQ-M07-026 đã đóng; BR-M07-080, BR-M07-086, AC-M07-109)
- [x] M07-F07 hiện số giấy tờ nguyên văn, không còn hành động Hiện số giấy tờ đầy đủ và ba mã hành động còn lại khai `default: deny` (BR-M07-098, BR-M07-086, AC-M07-109, AC-M07-127)
- [ ] Pháp chế xác nhận hồ sơ khai báo lưu số giấy tờ nguyên văn tới hết CF-25 (OQ-M07-033; BR-M07-004, BR-M07-016); giữ cảnh báo số giấy tờ ở ô văn bản tự do (OQ-M07-034, BR-M07-096); mã `M07-F02-EXPORT` và `M07-F02-DOWNLOAD` còn là hành động nhạy cảm (OQ-M07-035, BR-M07-025)
- [ ] Pháp chế xác nhận mẫu danh sách khách lưu trú giao cơ quan công an, trần dòng, trẻ em và khách đã ẩn danh hoá (OQ-M07-020, OQ-M07-022, OQ-M07-023, OQ-M07-024)
- [ ] MOD-03 thêm cột địa chỉ thường trú nếu cần (OQ-M07-025; phần loại giấy tờ đã làm theo D88); xác nhận cách tính khách trả phòng trong ngày và phòng-đơn chưa có khách (OQ-M07-027, OQ-M07-028)
- [x] Hợp đồng 0.4.41 đã bổ sung EV-19 loại `DOI_NO_ID_DOCUMENT` khi chỉ đổi cờ Không có giấy tờ (BR-M07-097, AC-M07-125, AC-M07-126; OQ-M07-029 đã đóng; đổi loại giấy tờ đã có EV-29 từ bản 0.4.40)
- [ ] Pháp chế xác nhận năm trường khai báo, việc khai báo trẻ em và việc tắt cờ Không có giấy tờ ở hồ sơ đã xuất hoặc đã khai báo (OQ-M07-001, OQ-M07-007, OQ-M07-032)
- [ ] Pháp chế xác nhận hạn khai báo, thời hạn lưu, giữ hồ sơ Đã khai báo khi ẩn danh hoá, trẻ em và khách không giấy tờ, huỷ khai báo khi hoàn tác Check-in (OQ-M07-002, OQ-M07-007, OQ-M07-009, OQ-M07-012)
- [x] Khách tick Không có giấy tờ dưới ngưỡng tuổi được miễn số giấy tờ, từ ngưỡng hoặc không có ngày sinh thì không tính quá hạn sau Check-out (BR-M07-094, BR-M07-095, AC-M07-115, AC-M07-116, AC-M07-119); EV-29 làm mới hồ sơ và so số giấy tờ trực tiếp với cột đã lưu (BR-M07-016, BR-M07-060, AC-M07-117); làm mới trước khi xuất file (BR-M07-024, AC-M07-118); số giấy tờ nguyên văn (BR-M07-004, BR-M07-090, BR-M07-098)
- [x] Nguồn của giờ giữ file và xoá sớm (CF-04), hai giờ hạn (CF-04), ngưỡng tuổi 0 đến 18 (CF-47) và `FormatCode` (mục 2.3) trỏ hợp đồng 0.4.41 (BR-M07-029, BR-M07-091, BR-M07-092, BR-M07-093; AC-M07-120, AC-M07-121, AC-M07-122, AC-M07-123)
- [ ] Pháp chế xác nhận ngưỡng tuổi 12 và việc dùng ngày sinh (OQ-M07-007); hồ sơ không thể khai báo xử lý ngoài phần mềm theo mặc định D91, không có lối miễn (OQ-M07-030 đã đóng, BR-M07-040); MOD-06 trả lời có cho gỡ khách cuối cùng khỏi phòng-đơn đang Checkin không (OQ-M07-031)
- [x] Hợp đồng 0.4.43 (D91): hồ sơ Đã khai báo của khách bị gộp đổi `CustomerId` sang khách giữ khi phòng-đơn chưa có hồ sơ của khách giữ, trùng khoá thì `IsObsolete` (BR-M07-063; AC-M07-076, AC-M07-128, AC-M07-129, AC-M07-130); hồ sơ có `ErasureRequestedAt` không hiện ở ba màn thường (BR-M07-099; AC-M07-074, AC-M07-131, AC-M07-135); bên đọc VW-09 chia lô 100 mã (BR-M07-100; AC-M07-068, AC-M07-132, AC-M07-133)
- [x] Luồng nhận EV-29 bước 4 khớp BR-M07-016 và BR-M07-060 (AC-M07-117); bản chụp số giấy tờ có thể trễ so với VW-18, chấp nhận (BR-M07-004, AC-M07-136); lời nhắc nhập ngày sinh không chặn Check-in và không thêm mã vào `MissingCodes` (BR-M07-101, AC-M07-134, OQ-M07-037 đã đóng theo D91); ví dụ ô văn bản tự do không còn dùng khẳng định sai (AC-M07-124)
- [ ] Pháp chế xác nhận cách ẩn hồ sơ có `ErasureRequestedAt` ở ba màn thường và cách truy xuất khi cơ quan có thẩm quyền yêu cầu (OQ-M07-009, OQ-M07-036; PC-4 câu (e) và (f))
- [x] Hợp đồng 0.4.44 (R10b): lời gọi VW-09 của MOD-07 nêu danh sách cột cố định theo ba loại, không xin điện thoại, email, đồng ý hay số giấy tờ ở lời gọi không cần (BR-M07-102; AC-M07-138, AC-M07-139); phong bì thiếu mã đối tượng hoặc thời điểm không làm mới (BR-M07-007; AC-M07-140); MOD-06 không phát EV-19 sau khi đổi khách theo EV-30, MOD-07 so lại ở lần làm mới sau (BR-M07-063; AC-M07-137)
- [x] Đợt R11 (hợp đồng 0.4.45): vướng `KHAI_BAO_CO_DU_LIEU` vẫn tính hồ sơ có `ErasureRequestedAt`, chấp nhận có điều kiện kèm hướng dẫn vận hành (BR-M07-065, BR-M07-099, AC-M07-135); `RequestId` sinh một lần cho mỗi ý định thao tác (BR-M07-009)
- [x] Đợt R13 (hợp đồng 0.4.46, D93): ngưỡng tuổi CF-47 mặc định 12 ở mọi BR, AC và ví dụ tuổi (BR-M07-091, BR-M07-094, BR-M07-101, AC-M07-115, AC-M07-116, AC-M07-134, AC-M07-141); file khai báo là XML, bộ chuyển đổi mặc định ghi XML UTF-8 (BR-M07-028, AC-M07-030, AC-M07-142); AC dùng Mở lại ngày đặt rõ CF-30 lớn hơn 0 (AC-M07-079)
- [x] Đợt R13b (hợp đồng 0.4.47): hàng truy vết cũ về ngưỡng tuổi 14 gắn "đổi ở 0.4.46: 12 tuổi", không đổi quy tắc (K6-08)
- [ ] Có lược đồ XML hoặc file mẫu của cổng công an khu vực (OQ-M07-001)
- [ ] Pháp chế xác nhận việc hồ sơ có `ErasureRequestedAt` vẫn chặn sửa ngày hệ thống (OQ-M07-038; PC-4 câu (e))
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
