---
id: F-13-04
name: Danh sách và tìm kiếm khiếu nại
module: ComplaintCompensation
module_no: 13
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.7 §4, doc/modules/MOD-13_khieu-nai-den-bu/04_F04_danh-sach-va-tim-kiem-khieu-nai.md, doc/modules/MOD-13_khieu-nai-den-bu/01_quy-tac-chung.md, doc/modules/MOD-13_khieu-nai-den-bu/05_du-lieu.md, doc/modules/MOD-13_khieu-nai-den-bu/06_tich-hop.md, doc/modules/MOD-13_khieu-nai-den-bu/07_nghiem-thu_F04.md, A-09, A-10, A-37, A-39, Q-30, Q-66, DC-14, VW-03, VW-04, VW-05, VW-07, VW-10, D21, D31, D89, D91, OQ-M13-027]
tables:
  - sql-table/Complaint.sql | chi-doc
  - sql-table/ComplaintCategory.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
enums: [EComplaintSeverity, EComplaintStatus, EReservationRoomStatus]
open: []
---

# F-13-04 — Danh sách và tìm kiếm khiếu nại

## Mục tiêu
Xem, lọc, tìm và sắp xếp khiếu nại của khách sạn đang mở, mở chi tiết, và thấy ngay số khiếu nại chưa xử lý xong. Đây là màn vào của module MOD-13. Chức năng chỉ đọc, không đổi trạng thái hồ sơ nào nên KHÔNG thuộc key nào của luồng 7; thuộc §4 của tệp luồng (`16_NEW_BusinessFlow.md`, bảng chức năng không đổi trạng thái, tác nhân Lễ tân, loại "Đọc"), A-39.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và khách sạn đang mở thuộc tập khách sạn được gán (INV-05); quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn đã chọn, chọn rồi không đổi (D13). Không cần dữ liệu nào có sẵn: khách sạn chưa có khiếu nại thì danh sách rỗng.
- Đọc được khung nhìn của module khác: VW-04 (đơn), VW-03 (phòng-đơn), VW-05 (giao dịch), VW-07 (số phòng), VW-10 (loại khiếu nại).

## Luồng chính
1. Người dùng mở chức năng với khách sạn đã chọn: hệ thống hiện trang đầu với bộ lọc mặc định (chip trạng thái Mới ghi nhận và Đang xử lý cùng chọn, tức nhóm Chưa xử lý xong; các bộ lọc khác "Tất cả", không giới hạn ngày) và thứ tự mặc định, chỉ gồm khiếu nại của khách sạn đó. (đổi 2026-12-11, dev duyệt bản mẫu: màn không còn ba thẻ đếm)
2. Người dùng đổi bộ lọc, nhập chuỗi vào ô từ khoá ở đầu cột Nội dung (Enter mới gọi máy chủ) hoặc áp điều kiện ở «Bộ lọc nâng cao»: danh sách chỉ còn khiếu nại khớp mọi điều kiện lọc và chuỗi tìm; về trang 1.
3. Người dùng đổi trang, đổi số dòng hoặc bấm tiêu đề cột: danh sách tải lại theo trang và thứ tự mới.
4. Người dùng bấm Xem chi tiết hoặc bấm đúp một dòng: hệ thống nạp lại khiếu nại theo `Id`, đọc VW-04, VW-03, VW-05 (mỗi khung nhìn một lần) rồi mở chi tiết khiếu nại (F-13-03); khiếu nại không còn thì "Dữ liệu không tồn tại".
5. Người dùng bấm Ghi khiếu nại: mở hộp ghi khiếu nại (F-13-01); quyền kiểm ở mã hành động của F-13-01.
6. Người dùng bấm Bỏ lọc ở hàng công cụ: mọi ô lọc cột và điều kiện nâng cao bị bỏ, chip trạng thái giữ nguyên. Ở trạng thái rỗng do lọc, nút Xóa bộ lọc đưa mọi bộ lọc về mặc định. (đổi 2026-12-11, dev duyệt bản mẫu)

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-13-04-1 | Chức năng chỉ đọc (`M13-F04-VIEW`): không có dữ liệu nào thay đổi, không ghi `Complaint`, không ghi nhật ký thao tác, không phát sự kiện; không thuộc key nào (§4 tệp luồng). Không có nút xoá khiếu nại và không có thao tác hàng loạt; không xuất file, không in, không báo cáo (MOD-15 thêm báo cáo đọc VW-16 qua EP-06 khi cần). | BR-M13-006, 00_index "Không làm", A-39, VW-16, EP-06 |
| R-13-04-2 | Danh sách, tìm kiếm và đếm chỉ gồm khiếu nại của khách sạn đang mở: mọi truy vấn mang `HotelId`, máy chủ lọc và từ chối khách sạn khác, kể cả gọi thẳng API; không có báo cáo gộp nhiều khách sạn. | BR-M13-001, BR-M13-044, A-10, D21, INV-05 |
| R-13-04-3 | Các bộ lọc kết hợp bằng phép VÀ. Mặc định: Trạng thái "Chưa xử lý xong", các bộ lọc khác "Tất cả", công tắc Của tôi tắt, không giới hạn ngày. Bộ lọc theo nhóm Chưa xử lý xong viết theo nhóm của SM-08 (Open và InProgress), gặp giá trị chưa khai nhóm thì từ chối an toàn. | BR-M13-044, BR-M13-007, CR-11 |
| R-13-04-4 | Bộ lọc Trạng thái có năm giá trị: Chưa xử lý xong (Open và InProgress), Tất cả, Mới ghi nhận (0), Đang xử lý (2), Đã xử lý xong (1). Bộ lọc Mức độ: Tất cả, Thấp (0), Trung bình (1), Cao (2). | BR-M13-007, BR-M13-008, EComplaintStatus, EComplaintSeverity |
| R-13-04-5 | Bộ lọc Loại khiếu nại liệt kê các loại đang Sử dụng (VW-10) CỘNG các loại mà khiếu nại của khách sạn đang mở đang tham chiếu (tra theo `Id`, kể cả loại đã Ngừng sử dụng) để lọc được khiếu nại cũ; loại Ngừng sử dụng chưa được khiếu nại nào của khách sạn tham chiếu thì không có trong danh sách. | BR-M13-049, VW-10 |
| R-13-04-6 | Bộ lọc Người phụ trách: Tất cả, Chưa phân công (`AssignedUserId` trống), hoặc một người dùng đã được phân công ở khách sạn; công tắc Của tôi bật thì chỉ còn khiếu nại có `AssignedUserId` là người đang đăng nhập. | BR-M13-044 |
| R-13-04-7 | Bộ lọc Từ ngày, Đến ngày theo NGÀY GHI NHẬN: ngày theo đồng hồ UTC+7 của `CreatedDate`, không phải ngày hệ thống (`DateSystem`); gồm cả hai đầu mút; Đến ngày nhỏ hơn Từ ngày thì chặn "Đến ngày phải không nhỏ hơn Từ ngày". | BR-M13-010, BR-M13-044, DC-01 |
| R-13-04-8 | Bộ lọc Có đền bù có bốn giá trị loại trừ nhau: Có (có đền bù hiệu lực: `TransactionId` có giá trị và giao dịch chưa huỷ), Đã huỷ (`TransactionId` có giá trị và giao dịch đã huỷ), Không (`TransactionId` trống), Tất cả. Để phân biệt Có và Đã huỷ, máy chủ lấy các khiếu nại thoả các bộ lọc còn lại có `TransactionId`, đọc VW-05 theo danh sách mã giao dịch (tối đa 100 mã mỗi lần) để biết giao dịch nào đã huỷ (ở trang 100 và có giao dịch đảo dấu), rồi lọc và phân trang. Không và Tất cả không đọc VW-05 để lọc. | BR-M13-044, BR-M13-035, DC-14, VW-05, OQ-M13-010 (đã đóng) |
| R-13-04-9 | Bộ lọc Có đền bù (Có hoặc Đã huỷ) có trần số khiếu nại phải đọc VW-05: máy chủ đếm trước các khiếu nại có `TransactionId` thoả các bộ lọc còn lại; nhiều hơn 1.000 thì KHÔNG đọc VW-05 và từ chối "Có hơn 1.000 khiếu nại có đền bù, hãy chọn khoảng ngày hẹp hơn hoặc thêm bộ lọc" (lệnh gọi thẳng cũng bị từ chối cùng thông điệp); từ 1.000 trở xuống thì đọc VW-05 theo danh sách mã giao dịch (tối đa 10 lần đọc, mỗi lần 100 mã). Cột Số tiền đền bù của một trang vẫn đọc theo lô (R-13-04-14). Trần 1.000 là mặc định của người viết SRS (quy mô vài nghìn khiếu nại mỗi năm, D31). [CẦN XÁC NHẬN: OQ-M13-027] | BR-M13-067, R9-13-05, VW-05, DC-14, D31, D91, OQ-M13-027 |
| R-13-04-10 | Ô tìm nhanh tối đa 100 ký tự, khớp không phân biệt hoa thường khi MỘT trong các giá trị sau chứa chuỗi nhập: `Description` (cột của `Complaint`); `BookingReference`, `BookingName`, họ tên người đặt (VW-04); số phòng của phòng lúc ghi (`Complaint.RoomId`, số phòng đọc từ VW-07). Khi chuỗi chỉ gồm chữ số thì khớp thêm mã khiếu nại bằng đúng số đó. Chuỗi ngắn hơn 2 ký tự chỉ khớp `Description` và mã khiếu nại, vì bộ lọc chuỗi của VW-04 đòi từ 2 ký tự. | BR-M13-045, VW-04, VW-07, D89 |
| R-13-04-11 | Cách chạy ô tìm nhanh, số lần đọc KHÔNG phụ thuộc số khiếu nại: (1) chuỗi từ 2 ký tự: đọc VW-04 hai lần (tham số `BookingReference` chứa chuỗi; từ khoá khớp `BookingName` hoặc họ tên người đặt) rồi hợp hai tập thành tập `ReservationId`, và đọc danh sách phòng của khách sạn qua VW-07 (hết các trang 100 dòng) để lấy tập `RoomId` có số phòng chứa chuỗi; (2) lọc `Complaint` có `Description` chứa chuỗi, hoặc `ReservationId` thuộc tập (chia nhóm tối đa 100 mã mỗi lần tra), hoặc `RoomId` thuộc tập, hoặc `Id` bằng số nhập, cùng các bộ lọc khác, rồi phân trang. | BR-M13-045, OQ-M13-019 (đã đóng), R9-13-05, DC-14 |
| R-13-04-12 | Phòng hiện tại của phòng-đơn (sau khi đổi phòng ở MOD-06) KHÔNG dùng để tìm mà chỉ hiển thị; ô tìm nhanh khớp theo "Phòng lúc ghi" (`Complaint.RoomId`). | BR-M13-045, BR-M13-060, OQ-M13-023 (đã đóng) |
| R-13-04-13 | Sắp xếp mặc định theo `CreatedDate` giảm dần, bằng nhau thì `Id` giảm dần. Bấm tiêu đề cột Mã khiếu nại, Ngày ghi nhận, Mức độ hoặc Trạng thái để đổi cột và chiều sắp xếp. Số dòng mỗi trang chọn 10, 20 hoặc 50, mặc định 20; phân trang ở máy chủ (DC-14). Các giá trị này do người điều phối chấp nhận. | BR-M13-046, OQ-M13-010 (đã đóng), DC-14 |
| R-13-04-14 | Mỗi dòng hiện theo thứ tự: mã khiếu nại; phòng lúc ghi (số phòng của `Complaint.RoomId` qua VW-07; trống khi khiếu nại chung của đơn hoặc phòng-đơn chưa gán phòng lúc ghi); mức độ; nội dung (`Description`, một dòng cắt «…», rê chuột đọc đủ); người phụ trách; trạng thái; «Đã mở» (thời gian từ `CreatedDate` tới lúc xem: dưới 60 phút tính phút, dưới 24 giờ tính giờ, còn lại tính ngày; khiếu nại đã xử lý xong hiện "—"; giao diện tính, không lưu); rồi cuộn ngang: tên loại (VW-10, tra theo `Id` kể cả loại đã Ngừng sử dụng), mã đặt phòng (VW-04), ngày ghi nhận, số tiền đền bù (giá trị tuyệt đối của `Total` giao dịch `TransactionId` đọc từ VW-05; hiện "Đã huỷ" khi giao dịch đã huỷ; trống khi chưa gắn) và người ghi nhận. Phòng hiện tại (số phòng của `RoomId` hiện tại của phòng-đơn `ReservationRoomId`, đọc VW-03 rồi VW-07; trống khi khiếu nại chung) ẩn mặc định, bật ở cấu hình cột. Trạng thái đơn không hiện ở lưới. (đổi 2026-12-11, dev duyệt bản mẫu) | BR-M13-048, BR-M13-035, BR-M13-060, VW-03, VW-04, VW-05, VW-07, VW-10, dev duyệt 2026-12-11 |
| R-13-04-15 | Một trang đọc theo LÔ, số lần đọc không phụ thuộc số dòng của trang: VW-04 một lần với danh sách `ReservationId` của trang, VW-03 một lần với danh sách `ReservationRoomId` của trang, VW-05 một lần với danh sách mã giao dịch `TransactionId` của trang, VW-07 một lần cho số phòng của hai cột phòng; mỗi danh sách tối đa 100 mã nên trang 50 dòng luôn đủ một lần đọc mỗi khung nhìn; không đọc từng dòng. | BR-M13-048, BR-M13-011, DC-14, D89 |
| R-13-04-16 | Màn KHÔNG còn dải ba thẻ đếm (đổi 2026-12-11, dev duyệt bản mẫu: màn theo dõi dùng chip trạng thái có số đếm và cột «Đã mở»). Phép đếm ba số (khiếu nại thuộc nhóm Chưa xử lý xong; trong đó mức Cao (2); thuộc nhóm đó đang giao cho người đăng nhập) VẪN còn ở máy chủ (`GET Summary`: chỉ dữ liệu khách sạn đang mở, KHÔNG phụ thuộc bộ lọc, không lưu); hợp đồng này không bị xoá. | BR-M13-047, BR-M13-007, BR-M13-008, dev duyệt 2026-12-11 |
| R-13-04-17 | Danh sách hiện `Description` ở cột «Nội dung» (đổi 2026-12-11, dev duyệt bản mẫu). Người không giữ quyền `Complaint/Detail` nhận `Description` rỗng từ máy chủ (ô hiện «—»; cột và ô từ khoá vẫn giữ) — mặc định bảo mật, chờ dev chốt. Mô tả vẫn là nội bộ và KHÔNG công bố qua VW-16; khiếu nại đã che mô tả hiện "ĐÃ ẨN DANH" ở lưới và ở chi tiết (F-13-03). Họ tên người đặt chỉ dùng để tìm và hiển thị theo VW-04, MOD-13 không đọc hồ sơ khách. | BR-M13-014, BR-M13-043, VW-04, VW-16, dev duyệt 2026-12-11 |
| R-13-04-18 | Bấm Xem chi tiết trên một dòng mở chi tiết của F-13-03 (`M13-F03-VIEW`); bấm Ghi khiếu nại chuyển sang F-13-01 (`M13-F01-ADD`); quyền kiểm ở mã hành động của chức năng đích. Màn không dựng nút xoá bộ lọc riêng ở hàng công cụ: nút Bỏ lọc của lõi bỏ mọi ô lọc cột và điều kiện nâng cao (chip trạng thái giữ nguyên); nút Xóa bộ lọc ở trạng thái rỗng do lọc đưa mọi bộ lọc về mặc định. (đổi 2026-12-11, dev duyệt bản mẫu) | LF-M13-05 bước 4, M13-F04 bảng Hành động, BR-M13-044, dev duyệt 2026-12-11 |
| R-13-04-19 | Chức năng chỉ đọc nên KHÔNG ghi dòng nhật ký `adm.Log` cho việc xem, lọc hay tìm (SRS không đòi nhật ký tra cứu cho danh sách khiếu nại). Họ tên người đặt hiển thị lấy nguyên văn từ VW-04, kể cả "ĐÃ ẨN DANH" khi người đặt đã ẩn danh hoá. | M13-F04, BR-M13-043, GAP-23 [AI đề xuất: không ghi nhật ký tra cứu] |
| R-13-04-20 | "Người ghi nhận" lấy từ `CreatedUser` và "Người phụ trách" lấy từ `AssignedUserId`, đều là mã người dùng của lõi hiển thị thành tên người dùng (DC-07); `AssignedUserId` trống hiện "Chưa phân công"; `CreatedUser` bằng 0 hiện "Hệ thống" (A-59). | DC-07, A-59, BR-M13-009 |
| R-13-04-21 | Phân trang, sắp xếp, lọc và đếm đều ở máy chủ (DC-14, mặc định 50 dòng tối đa 100 cho khung nhìn; màn này chọn 10, 20 hoặc 50). Chỉ mục gợi ý của `Complaint` cho danh sách: (`HotelId`, `Status`, `CreatedDate`), (`HotelId`, `AssignedUserId`), (`ReservationId`), (`HotelId`, `RoomId`), (`HotelId`, `DateSystem`). | BR-M13-046, DC-14, 05_du-lieu, Complaint.sql |
| R-13-04-22 | «Bộ lọc nâng cao» thêm điều kiện VÀ / HOẶC trên Mức độ, Loại, Người phụ trách và Ngày ghi nhận. Cả cây điều kiện được VÀ với phạm vi khách sạn, chip trạng thái và các ô lọc ở cột, nên không nới được phạm vi nào. KHÔNG lọc nâng cao theo Nội dung, Cách xử lý và Ngày xử lý xong (nội dung nội bộ, không mở đường dò): gửi điều kiện trên ba trường này bị từ chối HTTP 400 như trường lạ. Trạng thái do chip giữ, Có đền bù chỉ lọc ở cột, không lọc theo `Id` hay người ghi nhận. Điều kiện "Người phụ trách bằng Chưa phân công" khớp khiếu nại có `AssignedUserId` trống ("khác Chưa phân công" khớp khiếu nại đã phân công). Điều kiện không hợp lệ thì máy chủ từ chối, không trả danh sách. Đếm chip theo cùng điều kiện. Bộ lọc đã lưu là của lõi. (thêm 2026-12-11, dev duyệt bản mẫu) | BR-M13-044, A-10, R-13-04-2, R-13-04-3, dev duyệt 2026-12-11 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Đến ngày nhỏ hơn Từ ngày | DATE_RANGE_INVALID [AI đề xuất] | "Đến ngày phải không nhỏ hơn Từ ngày"; không gọi máy chủ; lệnh gọi thẳng bị từ chối |
| Bộ lọc Có đền bù (Có hoặc Đã huỷ) mà hơn 1.000 khiếu nại có đền bù | COMPENSATION_FILTER_TOO_WIDE [AI đề xuất] | "Có hơn 1.000 khiếu nại có đền bù, hãy chọn khoảng ngày hẹp hơn hoặc thêm bộ lọc"; KHÔNG đọc VW-05; lệnh gọi thẳng cũng bị từ chối |
| Chuỗi tìm quá 100 ký tự | SEARCH_TOO_LONG [AI đề xuất] | Giao diện giới hạn 100 ký tự; lệnh gọi thẳng bị từ chối |
| Giá trị trạng thái chưa khai nhóm | (từ chối an toàn) | Không khớp bộ lọc theo nhóm; không đoán nhóm (CR-11) |
| Điều kiện lọc nâng cao không hợp lệ | FILTER_INVALID [AI đề xuất] | Máy chủ từ chối với thông điệp của lõi, không trả danh sách |
| Khiếu nại không còn khi mở chi tiết | NOT_FOUND | "Dữ liệu không tồn tại" |
| Khách sạn khác khách sạn đang mở | HOTEL_MISMATCH [AI đề xuất] | Từ chối ở máy chủ |
| Khách sạn chưa có khiếu nại nào | (danh sách rỗng) | "Khách sạn chưa có khiếu nại nào" kèm nút Ghi khiếu nại |
| Không có khiếu nại khớp bộ lọc | (danh sách rỗng do lọc) | Câu riêng kèm nút Xoá bộ lọc |
| Lỗi đọc khung nhìn của module khác | LOAD_ERROR [AI đề xuất] | Thông báo lỗi tải kèm nút Thử lại; không hiện dữ liệu dở dang |
| Người dùng không có quyền xem | FORBIDDEN [AI đề xuất] | Không vào được màn; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Lễ tân và Quản lý của khách sạn đang mở thấy mọi khiếu nại của khách sạn đó (mọi trạng thái, mọi người phụ trách); không thấy khiếu nại của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Chức năng thuộc §4 (không đổi trạng thái) nên không có tên quyền ở §3; tên `Complaint/Index` là [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M13-F04-VIEW. Nút Ghi khiếu nại và Xem chi tiết dùng quyền của chức năng đích (`Complaint/Create`, `Complaint/Detail` [AI đề xuất]).
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12); SRS cho Lễ tân và Quản lý cùng xem, tệp luồng §4 ghi Lễ tân.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Complaint` | SELECT | `Id`, `HotelId`, `ReservationId`, `ReservationRoomId`, `RoomId`, `ComplaintCategoryId`, `Severity`, `Description` (tìm và hiển thị ở cột Nội dung), `Status`, `AssignedUserId`, `TransactionId`, `CreatedDate`, `CreatedUser` — lọc, tìm, đếm, sắp xếp, phân trang; không ghi gì |
| `ComplaintCategory` | SELECT | `Id`, `Code`, `Name`, `Status` — bộ lọc Loại và tên loại theo `Id` (VW-10) |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `BookingName`, `OrdererFullName`, `Status` — ô tìm nhanh và hiển thị mã đặt phòng, trạng thái đơn (VW-04) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId` — phòng hiện tại của phòng-đơn (VW-03) |
| `Room` | SELECT | `Id`, `HotelId`, `Code` — số phòng lúc ghi và phòng hiện tại; ô tìm nhanh theo số phòng (VW-07) |
| `Transaction` | SELECT | `Id`, `HotelId`, `Page`, `Total`, `ReferentId`, `ReferentType` — số tiền đền bù và trạng thái huỷ (VW-05); dùng cho cột Số tiền đền bù và bộ lọc Có đền bù |

Danh sách người dùng của lõi để lọc Người phụ trách không phải bảng của PMS. Chức năng chỉ đọc nên không có `CommandRequest`, không phát hay nhận sự kiện (không cần outbox của lõi [chờ A-55]).

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`; chi tiết mở bằng `detail-dialog`); bộ lọc, cột, thẻ đếm lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F04_danh-sach-va-tim-kiem-khieu-nai`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup** (nguồn cũ không có màn danh sách khiếu nại: bộ lọc, ô tìm, thẻ đếm và thứ tự mặc định là thiết kế mới của người viết SRS), nên bố cục chi tiết là thiết kế mới của AI (D10). Hai điểm SRS lệch luật list của khung (`list.md` L1, L4): công tắc "Của tôi" và ô tìm nhanh riêng ngoài lưới; AI đề xuất bám khung và nêu phương án giữ nguyên SRS ở bảng quyết. Bộ lọc ở tiêu đề cột ẩn mặc định chưa kiểm với khung: ghi "chưa kiểm". (đổi 2026-12-11, dev duyệt bản mẫu `features/sample/complaint`: bỏ ba thẻ đếm, đổi thứ tự cột, thêm cột Nội dung và Đã mở, thêm bộ lọc nâng cao.)

**Màn và luồng.** M1 Danh sách khiếu nại (`list`, trang chính của module); từ M1: bấm đúp một dòng hoặc nút `Xem chi tiết` → M1 của F-13-03 (`detail-dialog`, `dialog-xl`); nút `Ghi khiếu nại` → M1 của F-13-01 (`form-dialog`, `dialog-lg`); sau khi thêm hoặc sửa thành công M1 nạp lại. Không có màn xem riêng cho danh sách (chi tiết là màn của F-13-03, D11). Không có nút Xuất, Nhập, Xoá hay thao tác hàng loạt (SRS "Không làm"; điểm chung C3).

**M1 — Danh sách khiếu nại.**
- Đầu trang: tiêu đề "Khiếu nại"; nút `Ghi khiếu nại` (chính); không có `Xuất Excel`, `Nhập Excel`.
- Hàng công cụ (của lõi): bên trái chip trạng thái có số đếm Tất cả · Mới ghi nhận · Đang xử lý · Đã xử lý xong (chọn nhiều; mặc định Mới ghi nhận và Đang xử lý), thay ô chọn Trạng thái của SRS; thẻ điều kiện đang lọc kèm nút Bỏ lọc; bên phải «Bộ lọc nâng cao». Màn không tự dựng hàng chip hay nút «Xóa bộ lọc (n)». (đổi 2026-12-11, dev duyệt bản mẫu)
- Lưới: một dòng một khiếu nại, cuộn trong khung; ghim trái STT · Mã · Phòng, ghim phải cột tác vụ. Cột theo thứ tự: STT · Mã · Phòng · Mức độ (pill: Thấp xám, Trung bình vàng, Cao đỏ) · Nội dung (cột rộng nhất) · Người phụ trách ("Chưa phân công" chữ tông cảnh báo kèm biểu tượng) · Trạng thái (pill) · Đã mở, rồi cuộn ngang: Loại (pill xám) · Mã đặt phòng · Ngày ghi nhận · Đền bù ("Đã huỷ" khi giao dịch huỷ) · Người ghi nhận. Phòng hiện tại ẩn mặc định, bật ở cấu hình cột; người đã lưu cấu hình cột cũ (chưa có cột Nội dung) thấy cấu hình mặc định mới. Sắp mặc định Ngày ghi nhận giảm dần rồi Mã giảm dần; tiêu đề Mã, Ngày ghi nhận, Mức độ, Trạng thái bấm để sắp. Phân trang chọn 10, 20 hoặc 50, mặc định 20. Cột thao tác: `Xem chi tiết` và ⋮ `Lịch sử` (bấm đúp dòng cũng mở). (đổi 2026-12-11, dev duyệt bản mẫu)
- Tìm và lọc: ở TIÊU ĐỀ CỘT (hàng tìm ở cột, Enter mới gọi máy chủ; luật list L4): cột Nội dung có ô từ khoá (tối đa 100 ký tự) ánh xạ tham số từ khoá chung và khớp mô tả, mã đặt phòng, tên đặt phòng, họ tên người đặt, số phòng lúc ghi và mã khiếu nại (R-13-04-10); cột Ngày ghi nhận có lọc khoảng Từ–Đến; cột Loại ô chọn (loại đang Sử dụng cộng loại đang được tham chiếu); cột Mức độ ô chọn (Thấp, Trung bình, Cao); cột Người phụ trách ô chọn có mục "Chưa phân công", "Tôi" và từng người; cột Đền bù ô chọn Có · Đã huỷ · Không; cột Trạng thái không có ô lọc (chip đã lọc). «Bộ lọc nâng cao» của lõi: điều kiện VÀ / HOẶC và bộ lọc đã lưu (R-13-04-22); ô từ khoá không lặp trong ngăn. Lỗi lọc ngày: "Đến ngày phải không nhỏ hơn Từ ngày"; lọc Có đền bù quá trần: "Có hơn 1.000 khiếu nại có đền bù, hãy chọn khoảng ngày hẹp hơn hoặc thêm bộ lọc" hiện ở vùng rỗng của lưới. (đổi 2026-12-11, dev duyệt bản mẫu)
- Trạng thái rỗng: chưa có khiếu nại nào: "Khách sạn chưa có khiếu nại nào" + nút `Ghi khiếu nại`; rỗng do lọc (kể cả bộ lọc mặc định "Chưa xử lý xong"): "Không có khiếu nại khớp bộ lọc" + nút `Xóa bộ lọc`; lỗi tải: `g-error-state` + `Thử lại`; đang tải: `g-skeleton`.

**Hình phác (M1).**
```
 Khiếu nại                                                                [Ghi khiếu nại] ⋮
 [Tất cả 45] [Mới ghi nhận 8] [Đang xử lý 4] [Đã xử lý xong 33]   [Mức độ: Cao x] Bỏ lọc   [Bộ lọc nâng cao v]
 STT Mã Phòng Mức độ     Nội dung [từ khoá]            Người phụ trách    Trạng thái   Đã mở  ‖ cuộn: Loại  Mã đặt phòng  Ngày ghi nhận  Đền bù  Người ghi nhận
  1  12 305   Trung bình Phòng bên cạnh ồn sau 23:00…  Lê Văn B           Đang xử lý   2 giờ  ‖
  2  11 —     Cao        Phòng chưa dọn khi nhận…      (!) Chưa phân công Mới ghi nhận 1 ngày ‖
 Tổng: 12                                                                          20 v  1-12/12  |< < > >|
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-13-04-1 | Ô từ khoá đặt Ở TIÊU ĐỀ cột Nội dung, ánh xạ từ khoá chung (luật list L4); không dựng ô «Tìm» riêng ngoài lưới, không lặp trong ngăn «Bộ lọc» (đổi 2026-12-11, dev duyệt bản mẫu) | Giữ ô ở tiêu đề cột Mã đặt phòng (bản trước): cột này nay nằm ngoài khung nhìn đầu; hoặc ô «Tìm» riêng phía trên lưới như SRS (lệch luật L4) |
| UI-13-04-2 | Bỏ công tắc "Của tôi" (luật L1, L4: phạm vi người là cột Người phụ trách, có mục "Tôi"); KHÔNG còn ô số liệu bấm được (đổi 2026-12-11, dev duyệt bản mẫu) | Giữ công tắc "Của tôi" như SRS (nút phạm vi ngoài lưới, lệch L4); hoặc dựng lại ô số liệu bấm được: tốn chỗ, dev đã bỏ |
| UI-13-04-3 | Bộ lọc Trạng thái là chip có số đếm của hàng công cụ lõi, mặc định chọn Mới ghi nhận và Đang xử lý (thay ô chọn của SRS); cột Trạng thái không có ô lọc (đổi 2026-12-11, dev duyệt bản mẫu) | Thêm lại ô chọn nhiều ở cột Trạng thái: cần cột rộng khoảng 216px, «Đã mở» bị đẩy ra ngoài khung 1366 |
| UI-13-04-4 | Hiện mặc định: STT, Mã, Phòng, Mức độ, Nội dung, Người phụ trách, Trạng thái, Đã mở (trong khung ở 1366), rồi cuộn ngang Loại, Mã đặt phòng, Ngày ghi nhận, Đền bù, Người ghi nhận; Phòng hiện tại ẩn (đổi 2026-12-11, dev duyệt bản mẫu; quá 8 cột hiện mặc định của list.md, dev đã duyệt) | Tối đa 8 cột hiện, còn lại bật ở cấu hình cột: đúng luật list nhưng người theo dõi phải tự bật |
| UI-13-04-5 | Không dựng nút «Xóa bộ lọc (n)» riêng: dùng thẻ điều kiện và nút Bỏ lọc của hàng công cụ lõi (đổi 2026-12-11, dev duyệt bản mẫu) | Giữ nút riêng của màn: trùng việc với nút của lõi |
| UI-13-04-6 | Không có Xuất Excel, Nhập Excel, Xoá, thao tác hàng loạt (SRS "Không làm"; điểm chung C3) | Thêm `Xuất Excel` theo bộ list chuẩn RD-74: ngoài SRS, cần endpoint `Export` và dev bỏ "Không làm" |
| UI-13-04-7 | Không có dải thẻ đếm: số theo trạng thái đã có ở chip, việc để lâu thấy ở cột «Đã mở»; phép đếm Summary vẫn còn ở máy chủ (đổi 2026-12-11, dev duyệt bản mẫu) | Giữ ba thẻ `g-stat-tile`: tốn một hàng màn hình, số trùng với chip |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) theo A-81 (mặc định ở bảng "Điểm cần dev quyết"); chưa duyệt thì AI không tự chốt các điểm giao diện còn mở.
- OQ-M13-027: SRS (`08_diem-mo.md`) ghi đã đóng theo mặc định D91, nhưng BR-M13-067 vẫn gắn thẻ `[CẦN XÁC NHẬN]` và `10_kiem-tra.md` còn mục "người dùng xem mặc định D91" chưa tick; giữ ở `open:` để dev xác nhận. Mặc định: trần 1.000 khiếu nại cho bộ lọc Có đền bù (Có và Đã huỷ), tối đa 10 lần đọc VW-05, vượt thì bắt chọn khoảng ngày hẹp hơn hoặc thêm bộ lọc.
- Lệch SRS và khung FE (không sửa ở đây): SRS đòi công tắc "Của tôi", ô tìm nhanh riêng, ô chọn Trạng thái và nút Xoá bộ lọc luôn hiện; luật list L1 và L4 của khung cấm ô «Tìm» ngoài lưới và nút phạm vi «Của tôi». AI đề xuất bám khung (UI-13-04-1, UI-13-04-2, UI-13-04-3, UI-13-04-5); dev quyết.
- Ba thẻ đếm (BR-M13-047) bỏ khỏi màn, mô tả hiện thành cột lưới theo dev 2026-12-11 (R-13-04-16, -17); SRS chưa cập nhật.
- Tên quyền `Complaint/Index` chỉ là gợi ý [AI đề xuất], chốt ở GĐ 6; tác nhân §4 ghi Lễ tân trong khi SRS cho Lễ tân và Quản lý cùng xem (D12 luồng phẳng).
- Bộ lọc Người phụ trách liệt kê "một người dùng đã được phân công ở khách sạn": SRS không nói lấy danh sách từ lõi hay từ các `AssignedUserId` đã có; mặc định lấy từ danh sách người dùng của lõi (mục 14 hợp đồng) [AI đề xuất].
- Không xuất file, không in, không báo cáo ở chức năng này (SRS "Không làm"); `Complaint` chưa có người đọc VW-16 ở giai đoạn 1 (MOD-15 thêm qua EP-06 khi cần).
