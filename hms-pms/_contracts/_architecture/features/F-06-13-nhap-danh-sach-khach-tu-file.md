---
id: F-06-13
name: Nhập danh sách khách từ file
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §3 §4, doc/modules/MOD-06_dat-phong-luu-tru/04_F13_nhap-danh-sach-khach-tu-file.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, doc/modules/MOD-06_dat-phong-luu-tru/07_nghiem-thu_F13.md, features/F-02-05-phong.md, A-09, A-10, A-18, A-55, A-58, A-59, A-61, A-63, A-67, A-70, Q-62, Q-63, DC-08, DC-13, DC-14, CMD-04, XF-23, XF-26, TX-10, TX-16, EV-19, EV-26, VW-09, VW-21, CF-15, OQ-M06-020, OQ-M06-073]
tables:
  - sql-table/ReservationRoomCustomer.sql | doc-ghi
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, EBatchStatus, EBatchItemResult, ESex, EIdentificationType]
open: []
---

# F-06-13 — Nhập danh sách khách từ file

## Mục tiêu
Cho lễ tân nhập danh sách khách của một đơn nhiều phòng từ file CSV UTF-8 hoặc Excel (.xlsx): tải file, xem trước từng dòng (Hợp lệ, Cảnh báo trùng hồ sơ, Lỗi), chọn chính sách xử lý khách trùng rồi áp dụng bằng lô, mỗi dòng gán một khách vào một phòng-đơn của đơn. Hộp nhập và bảng kết quả hàng loạt theo cùng mẫu với nhập phòng từ file ở F-02-05 (Nhập › Xem trước › Kết quả, dòng lỗi không chặn dòng khác) và dùng chung khung lô của F-06-11 (Thử lại, tab nhật ký). Chức năng KHÔNG ghi hồ sơ khách (MOD-03 làm chủ, ghi qua CMD-04) và KHÔNG lưu số giấy tờ ở bảng nào của MOD-06.

Chức năng KHÔNG thuộc key nào: §4 của tệp luồng ghi F-06-13 là thao tác con của F-06-09 (khách trong phòng, cũng ở §4); gán khách không đổi trạng thái phòng-đơn nên không có hành động nhật ký quy trình riêng. Hai điểm giao với key khác: (a) mỗi dòng mà CMD-04 trả `Created` là một lần K68 `CreateCustomer` (`— → KH.BinhThuong`, `Customer/Create`) của F-03-03, do MOD-03 ghi nhật ký; (b) mỗi dòng Đã xử lý phát EV-19 (khách vào), MOD-07 nhận và làm mới hồ sơ khai báo lưu trú (K43, K44 luồng 6, hệ thống, không đồng bộ).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đang mở (A-10); quyền theo `Controller/Action` ở SSO (A-09); luồng phẳng D12. Chỉ người được core cho vào màn này mới thấy số giấy tờ trong bảng xem trước và kết quả (D90).
- Đã mở hộp thoại đơn (F-06-01); đơn có ít nhất một phòng-đơn Booked hoặc Checkin (không có thì nút Nhập danh sách khách không hiện).
- Khách sạn đã có dòng `TimeSystem` (MOD-11, VW-01): thiếu thì mọi lệnh ghi khoá "Khách sạn chưa có ngày hệ thống" (BR-M06-006).
- File đúng mẫu (R-06-13-4) và còn trong giới hạn 500 dòng, 2 MB.
- Lệnh tạo hoặc tìm khách CMD-04 của MOD-03 (F-03-03) gọi được; danh mục quốc tịch của lõi (`adm.Nationality`, A-58) và giới tính (`ESex`) dùng để đối chiếu cột Quốc tịch, Giới tính.
- Khung lô của F-06-11 (bảng kết quả, Thử lại, Tiếp tục) dùng chung.

## Luồng chính
**Chọn tệp** (M06-F13-UPLOAD)
1. Người dùng bấm `Nhập danh sách khách` ở hộp thoại đơn: hộp mở ở trạng thái Nhập, giao diện sinh MỘT `RequestId` cho cả lô. Có nút tải tệp mẫu.
2. Người dùng chọn hoặc thả tệp xlsx hoặc csv UTF-8: tệp lên chỗ tạm của máy chủ; máy chủ kiểm mẫu cả tệp (định dạng, tên cột và thứ tự, số dòng, dung lượng). Sai mẫu thì từ chối cả tệp "File không đúng mẫu: [lý do]", không xem trước, không ghi gì.

**Xem trước** (M06-F13-PREVIEW)
3. Bấm Xem trước: với mỗi dòng máy chủ xác định phòng-đơn (cột Mã phòng hoặc Thứ tự phòng-đơn), kiểm các ô, rồi gọi CMD-04 chế độ `Check` kèm `HotelId` của đơn để biết kết quả dự kiến (`Created`, `Existing`, `Duplicate` hoặc lỗi). KHÔNG ghi gì.
4. Bảng xem trước hiện từng dòng Hợp lệ, Cảnh báo (trùng hồ sơ có sẵn, trùng trong tệp) hoặc Lỗi kèm mã và số dòng của tệp; số giấy tờ hiện nguyên văn như trong tệp. Dòng Lỗi không chặn dòng khác.

**Áp dụng** (M06-F13-APPLY)
5. Người dùng chọn Chính sách trùng (`UseExisting`, `Hold` hoặc `ForceCreate`; không có mặc định), bấm Áp dụng: hộp xác nhận nêu số dòng và chính sách.
6. Xác nhận: máy chủ tra `RequestId`, tạo `BatchOperation` loại Nhập danh sách khách mang `RequestId`, `ExpectedDate`, mã đơn và chính sách; tệp lớn hơn CF-10 dòng thì chia nhiều lô liên tiếp, gộp kết quả một bảng.
7. Chạy tuần tự theo số thứ tự dòng của tệp, theo lô con CF-11: mỗi dòng gọi CMD-04 chế độ `Apply` kèm `HotelId` của đơn, `DuplicatePolicy` và `RequestId` con, rồi ghi một dòng `ReservationRoomCustomer` trong giao dịch riêng TX-10 (khoá `ReservationRoom` độc quyền, khoá chia sẻ `Customer`), kèm EV-19 mang `BatchId`.
8. Kết thúc: bảng kết quả (Đã xử lý, Bỏ qua kèm lý do, Lỗi kèm mã, dòng `Hold` chờ quyết định); phát EV-26; nhật ký ghi số dòng, không ghi số giấy tờ; tệp tạm xoá ngay khi mọi dòng đã ở kết quả cuối, ngược lại giữ tới hết CF-15.

**Thử lại và xử lý dòng giữ** 
9. Dòng Lỗi hoặc Chưa xử lý: `Thử lại` là lệnh mới (`RequestId` mới, `ExpectedDate` mới); máy chủ đọc lại nội dung dòng từ tệp tạm theo số thứ tự dòng rồi chạy lại chỉ các dòng đó.
10. Dòng `Hold` ở lại bảng kết quả kèm nội dung dòng đọc từ tệp tạm; người dùng chọn hồ sơ rồi gán bằng F-06-09.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-13-1 | Chức năng KHÔNG thuộc key (§4 tệp luồng): thao tác con của F-06-09. Gán khách không đổi `ReservationRoom.Status` nên không có hành động nhật ký quy trình riêng. Dòng nào CMD-04 trả `Created` là một lần K68 `CreateCustomer` của F-03-03 (nhật ký do MOD-03 ghi); EV-19 làm MOD-07 làm mới hồ sơ khai báo (K43, K44). | 16_NEW_BusinessFlow §4 §2.15, A-18, BR-M06-143, BR-M06-107 |
| R-06-13-2 | Mọi thao tác chỉ xử lý khách sạn đang mở: lệnh và truy vấn mang `HotelId`, máy chủ đối chiếu với bản ghi và từ chối khi sai (kể cả gọi thẳng API); mọi dòng khách ghi mang `HotelId` của đơn (bất biến); tìm khách và CMD-04 luôn kèm `HotelId` của đơn. | BR-M06-001, BR-M06-002, BR-M06-173, A-10 |
| R-06-13-3 | Phòng-đơn của dòng PHẢI là Booked hoặc Checkin của chính đơn đang mở; phòng-đơn Checkout, Cancel hoặc NoShow thì dòng là Lỗi `PHONG_DON_KHONG_HOP_LE` và lệnh ghi vào phòng-đơn nhóm Cuối bị từ chối `ERR-STATE`. Nút Nhập danh sách khách chỉ hiện khi đơn có phòng-đơn Booked hoặc Checkin. | BR-M06-141, BR-M06-096, BR-M06-143 |
| R-06-13-4 | Mẫu tệp: xlsx hoặc CSV mã hoá UTF-8, dấu phẩy ngăn cột; tối đa 500 dòng dữ liệu (không tính dòng tiêu đề) và 2 MB mỗi tệp; dòng đầu là tên cột cố định đúng thứ tự "Mã phòng", "Thứ tự phòng-đơn", "Họ tên", "Giới tính", "Quốc tịch", "Số giấy tờ", "Loại giấy tờ", "Ngày sinh", "Giờ vào". Lỗi cả tệp (không xem trước, không ghi gì) với "File không đúng mẫu: [lý do]": không phải xlsx hoặc csv UTF-8, thiếu cột hoặc sai tên hoặc sai thứ tự cột, không có dòng dữ liệu, quá 500 dòng, quá 2 MB. Số dòng KHÔNG bị chặn bởi CF-10 (tệp lớn hơn CF-10 dòng tự chia lô). | BR-M06-192, BR-M06-146, AC-M06-346 |
| R-06-13-5 | Mỗi dòng PHẢI có đúng MỘT trong hai cột: "Mã phòng" (so với `Room.Code` của phòng-đơn đã có phòng trong đơn) hoặc "Thứ tự phòng-đơn" (số thứ tự từ 1 của phòng-đơn trong đơn, chỉ cho phòng-đơn chưa xếp phòng). Thứ tự phòng-đơn tính trên mọi phòng-đơn của đơn theo mã phòng-đơn tăng dần [AI đề xuất; SRS chưa nêu thứ tự đếm, AC-M06-345 chỉ có ví dụ]. Cả hai cột trống hoặc cùng có giá trị, mã phòng hoặc thứ tự không thuộc phòng-đơn nào của đơn, hoặc thứ tự nhập cho phòng-đơn đã có phòng: dòng Lỗi `PHONG_KHONG_XAC_DINH`. | BR-M06-141, BR-M06-192, AC-M06-345, AC-M06-347 |
| R-06-13-6 | Giá trị các cột: Họ tên, Giới tính, Quốc tịch bắt buộc; độ dài và giá trị theo CMD-04 của MOD-03 (họ tên tối đa 100 ký tự sau chuẩn hoá). Giới tính nhận mã hoặc tên của danh sách giới tính do MOD-03 công bố (`ESex`: Nam, Nữ, Khác); Quốc tịch nhận `Code` hoặc tên của danh mục quốc tịch (bảng lõi, A-58); Loại giấy tờ nhận mã 0 (căn cước công dân hoặc căn cước), 1 (chứng minh nhân dân), 2 (hộ chiếu), 3 (giấy phép lái xe), 9 (khác) hoặc tên loại (`EIdentificationType`); Ngày sinh dạng dd/MM/yyyy; Giờ vào dạng dd/MM/yyyy HH:mm theo giờ Việt Nam UTC+7. | BR-M06-141, BR-M06-192, BR-M06-184 |
| R-06-13-7 | Mỗi dòng nhận mã lỗi đầu tiên đúng theo thứ tự khi xem trước: `PHONG_KHONG_XAC_DINH`; `PHONG_DON_KHONG_HOP_LE`; `THIEU_HO_TEN`; `SAI_GIOI_TINH`; `SAI_QUOC_TICH`; `SAI_NGAY_SINH` (sai định dạng hoặc ngày không tồn tại); `SAI_GIO_VAO` (sai định dạng hoặc ngoài cận của R-06-13-12); `THIEU_LOAI_GIAY_TO` (có số giấy tờ mà thiếu hoặc sai loại); lỗi trả từ CMD-04 giữ mã của MOD-03. Dòng Lỗi KHÔNG chặn dòng khác. Không thông điệp lỗi nào chứa số giấy tờ đầy đủ. | BR-M06-192, BR-M06-141, BR-M06-018, AC-M06-347 |
| R-06-13-8 | Dòng trùng trong chính tệp: dòng thứ hai trở đi có cùng cặp (số giấy tờ, quốc tịch) với một dòng đứng trước là Cảnh báo `TRUNG_TRONG_FILE` kèm số dòng trùng, vì xem trước gọi CMD-04 `Check` cho từng dòng độc lập nên không thấy trùng này; khi áp dụng dòng sau xử lý theo chính sách trùng như hồ sơ trùng (kết quả `Existing` hoặc `Duplicate` của CMD-04 `Apply`). | BR-M06-192, BR-M06-143, AC-M06-348 |
| R-06-13-9 | Xem trước KHÔNG ghi gì: với mỗi dòng xác định phòng-đơn rồi gọi CMD-04 `Mode` `Check` kèm `HotelId` của đơn. Ba mức: Hợp lệ (`Created`); Cảnh báo (`Existing` hoặc `Duplicate`: trùng hồ sơ có sẵn trong khách sạn này); Lỗi kèm mã. Bảng xem trước hiện số giấy tờ nguyên văn như trong tệp (D90) cho người được core cho vào màn đó. | BR-M06-141, CMD-04, D90 |
| R-06-13-10 | Khách trùng số giấy tờ ở khách sạn khác KHÔNG tính là trùng và không bị liên kết hay gộp (hồ sơ khách tách theo khách sạn, D75): CMD-04 chỉ tìm, chỉ cảnh báo trùng và chỉ tạo hồ sơ trong khách sạn của đơn. | BR-M06-173, D75, AC-M06-294 |
| R-06-13-11 | Có số giấy tờ mà thiếu hoặc sai Loại giấy tờ: dòng Lỗi `THIEU_LOAI_GIAY_TO` theo kết quả của CMD-04 (D88, MOD-03 bắt số và loại cùng có hoặc cùng trống). Dòng KHÔNG có số giấy tờ vẫn nhập được: khách được tạo không số giấy tờ và hiện Thiếu giấy tờ ở F-06-09, nên Check-in phòng-đơn đó bị chặn tới khi bổ sung giấy tờ hoặc tick Không có giấy tờ. | BR-M06-141, BR-M06-184, BR-M06-182, AC-M06-320 |
| R-06-13-12 | Cận của cột Giờ vào (BR-M06-200, cùng quy tắc giờ vào của khách ở F-06-09): phòng-đơn Checkin không sau giờ hiện tại UTC+7 và không trước 00:00 của ngày `ActualCheckInTime`; phòng-đơn Booked không trước 00:00 của ngày nhận dự kiến và không sau giờ trả dự kiến. Vi phạm: dòng Lỗi `SAI_GIO_VAO` với "Giờ vào không được sau giờ hiện tại", "Giờ vào không được sau giờ trả dự kiến của phòng-đơn" hoặc "Giờ vào không được trước ngày nhận phòng". Cận kiểm lại lúc áp dụng dưới khoá của TX-10. | BR-M06-200, BR-M06-145, BR-M06-216, OQ-M06-059 (đã đóng) |
| R-06-13-13 | Cột Giờ vào là `ReservationRoomCustomer.CheckInTime` riêng của khách theo đồng hồ UTC+7; trống thì theo BR-M06-098: giờ máy chủ với phòng-đơn Checkin, `CheckInTime` dự kiến của phòng-đơn với phòng-đơn Booked. Khách đã đang ở chính phòng-đơn của dòng (chưa có giờ rời) thì dòng Bỏ qua kèm lý do, không gán lần hai. | BR-M06-145, BR-M06-098, AC-M06-237 |
| R-06-13-14 | Chính sách trùng `DuplicatePolicy` bắt buộc chọn khi bấm Áp dụng, không có giá trị mặc định: `UseExisting` dùng hồ sơ đã có; `Hold` giữ dòng trùng chờ quyết định; `ForceCreate` chỉ có tác dụng ở dòng CMD-04 trả `Duplicate` (tạo hồ sơ mới). Dòng CMD-04 trả `Existing` (trùng cả số giấy tờ và quốc tịch) luôn dùng hồ sơ có sẵn và không bao giờ tạo hồ sơ mới, bất kể chính sách; MOD-06 KHÔNG gửi `ForceCreate` true cho nhánh `Existing`. | BR-M06-143, BR-M06-099, CMD-04, AC-M06-220 |
| R-06-13-15 | Áp dụng chạy bằng lô loại Nhập danh sách khách theo F-06-11: mỗi dòng gọi CMD-04 `Mode` `Apply` kèm `HotelId` của đơn, `DuplicatePolicy` và `RequestId` con, rồi ghi MỘT dòng `ReservationRoomCustomer` trong TX-10 (BR-M06-098); EV-19 loại vào mang `BatchId`. Mỗi dòng có kết quả Đã xử lý, Bỏ qua kèm lý do hoặc Lỗi kèm mã; dòng `Hold` lưu `Result` = 2 (Bỏ qua) kèm `ResultCode` = `HOLD` (không đổi CHECK của `EBatchItemResult`; giống R-06-11-28 của F-06-11), ở lại bảng kết quả chờ quyết định và hiện ở tổng "Chờ quyết định" chứ không đếm vào "Bỏ qua"; lô có dòng này vẫn tính Hoàn tất. Dòng có phòng-đơn đã sang nhóm Cuối nhận `ERR-STATE`, các dòng khác không bị ảnh hưởng. | BR-M06-143, BR-M06-107, XF-26, TX-10, TX-16, AC-M06-223, AC-M06-365; dòng `HOLD` theo C9 [AI đề xuất, Q-73] |
| R-06-13-16 | `CustomerId` do CMD-04 trả về không thuộc khách sạn của đơn là dòng Lỗi "Khách không thuộc khách sạn này", không ghi dòng khách; hồ sơ đã ẩn danh hoá là dòng Lỗi "Hồ sơ khách đã ẩn danh hoá, chọn khách khác". Máy chủ đọc khách theo cặp (`CustomerId`, `HotelId` của đơn) qua VW-09 dưới khoá chia sẻ `Customer`, kể cả gọi thẳng API. | BR-M06-173, BR-M06-098, INV-37 |
| R-06-13-17 | Dòng `Hold` (lưu `Result` = 2 Bỏ qua kèm `ResultCode` = `HOLD`, R-06-13-15) không chạy lại: ở bảng kết quả hiện nội dung dòng đọc lại từ tệp tạm theo số thứ tự dòng cho người được core cho vào màn đó; người dùng chọn hồ sơ rồi gán bằng F-06-09. Tệp tạm đã xoá thì dòng hiện "Dòng [n] giữ chờ quyết định; file nhập đã hết hạn lưu nên không còn nội dung dòng" và người dùng gán khách bằng F-06-09. | BR-M06-143, BR-M06-201, AC-M06-366; dòng `HOLD` theo C9 [AI đề xuất, Q-73] |
| R-06-13-18 | Tệp tạm chỉ nằm ở chỗ tạm của máy chủ (không phải bảng của MOD-06) và tự xoá khi hết CF-15 (`Hotel.GuestImportFileRetentionHours`, mặc định 24, 1..72 giờ, đọc qua VW-07) kể từ lúc tải lên, hoặc xoá sớm ngay khi lô kết thúc mà mọi dòng đã ở kết quả cuối (Đã xử lý hoặc Bỏ qua có `ResultCode` khác `HOLD`; không còn Lỗi, `Hold` hay Chưa xử lý). Tệp chứa số giấy tờ nên chỉ giữ ở chỗ tạm. Thời hạn lưu chờ pháp chế. | BR-M06-142, BR-M06-201, OQ-M06-020, PC-6 |
| R-06-13-19 | MOD-06 KHÔNG lưu số giấy tờ ở bảng nào của MOD-06 (kể cả `BatchOperationItem`), KHÔNG chép số giấy tờ vào nhật ký, thông báo lỗi hay file xuất: số giấy tờ trong tệp chỉ chuyển thẳng cho CMD-04. `BatchOperationItem` của lô nhập chỉ lưu số thứ tự dòng trong tệp (từ 1, không tính dòng tiêu đề, là `ItemNo`), mã phòng-đơn khi đã xác định, kết quả, mã khách khi đã gán và `HotelId`; KHÔNG lưu họ tên, số giấy tờ, ngày sinh hay nội dung nào khác của dòng tệp. | BR-M06-018, BR-M06-201, BR-M06-142, BR-M06-108 |
| R-06-13-20 | MOD-06 KHÔNG ghi `Customer`: hồ sơ khách do CMD-04 (MOD-03) tìm hoặc tạo; MOD-06 chỉ ghi `ReservationRoomCustomer` (và bảng lô). Dòng khách ghi mang `HotelId` của đơn, `CustomerId`, `CheckInTime` (R-06-13-13), `CheckOutTime` trống (đang ở), `NoIdDocument` false. | BR-M06-011, BR-M06-108, BR-M06-098 |
| R-06-13-21 | Tệp lớn hơn CF-10 dòng chia thành nhiều lô liên tiếp, mỗi lô tối đa CF-10 dòng, gộp kết quả vào MỘT bảng kết quả chung; lô thứ k (k từ 1 theo thứ tự dòng) mang `RequestId` sinh xác định từ (`RequestId` của lần xác nhận, k); mỗi lô chạy theo lô con CF-11. Gửi lại cùng `RequestId` của lần xác nhận thì tra từng lô con và chỉ xử lý dòng chưa có kết quả. Trần CF-10 của lô thuộc một đơn KHÔNG áp cho lô nhập. | BR-M06-146, BR-M06-128, DC-13, DC-14, AC-M06-222 |
| R-06-13-22 | `RequestId` của lô do giao diện sinh MỘT lần khi mở hộp nhập, giữ khi bấm lại hoặc tải lại, chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; mỗi dòng có `RequestId` con gửi CMD-04 và khoá con (`BatchId`, `ItemNo`) cho chống lặp (DC-08), KHÔNG dùng mã phòng-đơn (nhiều dòng có thể cùng phòng-đơn). `ERR-BUSY`, `ERR-DAY` và mọi từ chối khác không lưu theo `RequestId`. | BR-M06-007, BR-M06-143, DC-08, DC-13 |
| R-06-13-23 | Chạy theo số thứ tự dòng của tệp tăng dần (khoá con theo `ItemNo`) [AI đề xuất; SRS ghi theo mã phòng-đơn nhưng một phòng-đơn có thể có nhiều dòng], theo lô con CF-11, MỖI DÒNG MỘT GIAO DỊCH RIÊNG; một dòng lỗi KHÔNG hoàn lại dòng khác. Một phòng-đơn có thể nhận nhiều khách trong cùng tệp: mỗi dòng là một khách và một TX-10; khách có thể ở nhiều phòng-đơn của cùng đơn, mỗi lần gán một dòng riêng. | BR-M06-131, BR-M06-098, OQ-M06-016 (đã đóng) |
| R-06-13-24 | Mỗi dòng mang `ExpectedStatus` (trạng thái phòng-đơn giao diện đã đọc, 1 hoặc 3), `ExpectedDate` (ngày hệ thống lúc xác nhận) và `RequestId`; lệch trạng thái thì `ERR-STATE`, lệch ngày hệ thống thì `ERR-DAY` và lô Dừng (dòng chưa chạy "Chưa xử lý (ERR-DAY)", Tiếp tục sau khi xác nhận ngày mới); chờ khoá quá CF-31 cộng 5 giây thì Lỗi `ERR-BUSY` Thử lại được, không dừng lô. | BR-M06-143, BR-M06-008, BR-M06-130, DC-13 |
| R-06-13-25 | Thử lại dòng Lỗi hoặc Chưa xử lý là lệnh mới mang `RequestId` mới và `ExpectedDate` mới, chỉ chạy dòng Lỗi hoặc Chưa xử lý (đọc lại nội dung dòng từ tệp tạm theo số thứ tự dòng) trong chính `BatchOperation` đó; dòng Đã xử lý, Bỏ qua và `Hold` không chạy lại. Tệp tạm đã xoá thì dòng nhận Lỗi `TEP_DA_XOA` "File nhập đã hết hạn lưu. Hãy tải file lên lại để nhập tiếp." và không chạy. | BR-M06-201, BR-M06-133, AC-M06-365, AC-M06-366 |
| R-06-13-26 | Nhập danh sách khách là hành động nhạy cảm có mã `M06-F13-APPLY` (lý do không bắt buộc): nhật ký ghi vào `adm.Log` của lõi (A-67), cùng giao dịch, MỘT dòng cho cả lần nhập kèm người thực hiện, `HotelId` (`DepartmentId`), mã đơn và số dòng theo kết quả; KHÔNG ghi số giấy tờ, họ tên, ngày sinh, điện thoại, email hay giá trị bảy cột cá nhân của `Customer` (Q-62, A-67). Mỗi dòng Đã xử lý ghi thêm MỘT dòng nhật ký "gán khách" chỉ có mã phòng-đơn và mã khách [AI đề xuất; SRS chỉ đòi dòng nhật ký của lần nhập]. | BR-M06-144, BR-M06-010, A-67, Q-62 |
| R-06-13-27 | EV-19 loại vào (mã phòng-đơn, mã khách, thời điểm, `BatchId`) ghi vào hàng đợi sự kiện trong cùng giao dịch của dòng; mỗi lần lô kết thúc, kể cả sau Thử lại, phát một EV-26 mới sau cùng. Phát sự kiện qua outbox của lõi [chờ A-55]. | BR-M06-107, BR-M06-134, EV-19, EV-26, A-55 |
| R-06-13-28 | Quyền: mã truy vết SRS `M06-F13-UPLOAD` (tải và kiểm mẫu), `M06-F13-PREVIEW`, `M06-F13-APPLY`; Thử lại và Tiếp tục dùng `M06-F11-RETRY`, `M06-F11-RESUME` của khung lô; việc gán từng dòng theo quyền của F-06-09 (`M06-F09-ADD`, `M06-F09-ADD_NEW`). Giai đoạn 1 luồng phẳng: vai trò quản trị có tất cả quyền. | BR-M06-135, BR-M06-133, CR-04, CR-13, A-09, D12 |
| R-06-13-29 | Bảng xem trước và bảng kết quả phân trang 100 dòng [AI đề xuất, theo F-02-05]; lọc theo mức Hợp lệ, Cảnh báo, Lỗi; kết quả đọc tệp giữ trên màn hình tới khi bấm Áp dụng hoặc Đóng. Xem trước và kết quả KHÔNG tự chép số giấy tờ vào ô sao chép lỗi. | BR-M06-141, BR-M06-018 |
| R-06-13-30 | Cột kiểm toán: `ReservationRoomCustomer` là bảng nhật ký AUD2 chỉ có `CreatedDate`, `CreatedUser` (người chạy lô; dữ liệu nạp ghi 0, A-59); `BatchOperation` ghi `CreatedDate`, `CreatedUser` lúc xác nhận và `UpdatedDate`, `UpdatedUser` mỗi lần đổi trạng thái. Chức năng KHÔNG sửa giờ vào của dòng khách đã có (sửa ở F-06-09) và KHÔNG gỡ khách. | A-59, BR-M06-098 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là mã theo SRS (`BR-M06-192`) hoặc tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Tệp sai mẫu (không phải xlsx hoặc csv UTF-8, thiếu cột, sai tên hoặc thứ tự cột, không có dòng dữ liệu, quá 500 dòng, quá 2 MB) | IMPORT_FILE_INVALID | "File không đúng mẫu: [lý do]"; không xem trước, không ghi gì |
| Cả hai cột phòng trống hoặc cùng có giá trị; mã phòng hoặc thứ tự không thuộc đơn; thứ tự cho phòng-đơn đã có phòng | PHONG_KHONG_XAC_DINH | Dòng Lỗi; không chặn dòng khác |
| Phòng-đơn Checkout, Cancel hoặc NoShow | PHONG_DON_KHONG_HOP_LE | Dòng Lỗi; lúc chạy phòng-đơn sang nhóm Cuối là `ERR-STATE` |
| Thiếu họ tên | THIEU_HO_TEN | Dòng Lỗi |
| Giới tính, quốc tịch, ngày sinh sai | SAI_GIOI_TINH / SAI_QUOC_TICH / SAI_NGAY_SINH | Dòng Lỗi |
| Giờ vào sai định dạng hoặc ngoài cận | SAI_GIO_VAO | "Giờ vào không được sau giờ hiện tại" / "Giờ vào không được sau giờ trả dự kiến của phòng-đơn" / "Giờ vào không được trước ngày nhận phòng" |
| Có số giấy tờ mà thiếu hoặc sai loại | THIEU_LOAI_GIAY_TO | Dòng Lỗi theo CMD-04; không chặn dòng khác |
| Lỗi từ CMD-04 (độ dài, ngày sinh ngoài khoảng...) | mã của MOD-03 | Giữ nguyên mã và thông điệp của MOD-03 |
| Trùng hồ sơ có sẵn (`Existing`, `Duplicate`) | (cảnh báo) | Cảnh báo ở xem trước; khi áp dụng xử lý theo chính sách |
| Trùng trong chính tệp | TRUNG_TRONG_FILE | Cảnh báo kèm số dòng trùng |
| Chưa chọn chính sách trùng | POLICY_REQUIRED | Khoá nút Áp dụng; máy chủ từ chối lệnh thiếu chính sách [AI đề xuất tên mã] |
| Khách của hồ sơ không thuộc khách sạn của đơn | HOTEL_MISMATCH | "Khách không thuộc khách sạn này"; dòng Lỗi, không ghi dòng khách |
| Hồ sơ khách đã ẩn danh hoá | CUSTOMER_ANONYMIZED | "Hồ sơ khách đã ẩn danh hoá, chọn khách khác"; dòng Lỗi |
| Khách đã đang ở chính phòng-đơn của dòng | (Bỏ qua) | Dòng Bỏ qua kèm lý do |
| Phòng-đơn đã đổi trạng thái so với lúc mở | ERR-STATE | Dòng Lỗi: "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; giao diện sinh `RequestId` mới |
| Ngày hệ thống đổi giữa chừng | ERR-DAY | Lô Dừng do `ERR-DAY`; dòng chưa chạy "Chưa xử lý (ERR-DAY)"; không lưu theo `RequestId` |
| Chờ khoá quá hạn khi Đóng ngày đang giữ khoá | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; dòng Lỗi Thử lại được, không dừng lô |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Không hiện lỗi; trả bảng kết quả lần đầu, không ghi lần hai |
| Tệp tạm đã xoá khi Thử lại | TEP_DA_XOA | "File nhập đã hết hạn lưu. Hãy tải file lên lại để nhập tiếp."; dòng không chạy |
| Dòng `Hold` khi tệp tạm đã xoá | (thông báo) | "Dòng [n] giữ chờ quyết định; file nhập đã hết hạn lưu nên không còn nội dung dòng" |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá lệnh ghi [AI đề xuất tên mã] |
| Đơn hoặc phòng-đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân tải tệp, xem trước, áp dụng; Hệ thống gọi CMD-04 và chạy lô. Thấy và nhập khách vào đơn của khách sạn đang mở; không thấy khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Chức năng không phải key nên không có tên quyền ở tệp luồng; tên hành động [AI đề xuất]: `Reservation/ImportGuestsPreview`, `Reservation/ImportGuestsApply`. Mã truy vết SRS (không dùng làm tên quyền): M06-F13-UPLOAD, M06-F13-PREVIEW, M06-F13-APPLY.
- Số giấy tờ trong bảng xem trước, bảng kết quả và nội dung dòng `Hold` chỉ hiện cho người được core cho vào màn đó (D90).
- Tiếp tục kế thừa quyền chạy lô của F-06-11 (CR-13); Thử lại dùng mã `M06-F11-RETRY`.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `CheckInTime`, `CheckOutTime` — kiểm khách đang ở chính phòng-đơn (Bỏ qua) |
| `ReservationRoomCustomer` | INSERT | `ReservationRoomId`, `HotelId`, `CustomerId`, `CheckInTime`, `CheckOutTime` (trống), `NoIdDocument` (false), `CreatedDate`, `CreatedUser` — mỗi dòng Đã xử lý một dòng |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `Status`, `CheckInTime`, `CheckOutTime`, `ActualCheckInTime` — xác định phòng-đơn của dòng, kiểm Booked hoặc Checkin, cận giờ vào; khoá hàng khi chạy; KHÔNG ghi |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `Status` — đơn đang mở, thứ tự phòng-đơn trong đơn |
| `Room` | SELECT | `Id`, `HotelId`, `Code` — đối chiếu cột Mã phòng; KHÔNG ghi |
| `Customer` | SELECT | `Id`, `HotelId`, `IsAnonymized` — qua VW-09 kiểm cùng khách sạn và chưa ẩn danh hoá; số giấy tờ, họ tên, ngày sinh chỉ đi qua CMD-04; KHÔNG ghi (CMD-04 của MOD-03 tạo hồ sơ khi `Created`) |
| `Hotel` | SELECT | `MaxRoomsPerReservation` (CF-10), `BatchChunkSize` (CF-11), `GuestImportFileRetentionHours` (CF-15), `GateRunTimeoutSeconds` (CF-31) |
| `TimeSystem` | SELECT | `Date` (VW-01) — `ExpectedDate`, khoá chia sẻ |
| `BatchOperation` | INSERT / UPDATE | `HotelId`, `OperationType`, `Status`, `RequestId`, `ExpectedDate`, `AcknowledgedWarnings`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser`; **cột cần thêm bằng script migration khi sinh mã (CR-01, Q-63)**: `ReservationId int NULL` (đơn của lô); do AI đề xuất `ParamsJson nvarchar(max) NULL` (chính sách trùng `DuplicatePolicy` và khoá của tệp tạm để Thử lại; KHÔNG chứa nội dung dòng tệp), dùng chung với F-06-11 |
| `BatchOperationItem` | INSERT / UPDATE | `BatchId`, `ItemNo` (= số thứ tự dòng trong tệp), `TargetId` (mã phòng-đơn khi đã xác định), `Result`, `ResultCode`; **cột cần thêm bằng script migration khi sinh mã (CR-01, Q-63)**: `CustomerId int NULL` (mã khách đã gán); do AI đề xuất: `HotelId int NOT NULL` (BR-M06-201), `ResultDetail nvarchar(500) NULL` (số dòng trùng ở `TRUNG_TRONG_FILE`...), và đổi `TargetId` sang cho phép NULL (dòng `PHONG_KHONG_XAC_DINH` chưa có phòng-đơn); KHÔNG có cột họ tên, số giấy tờ, ngày sinh |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode`, `ReasonCode`, `ResultJson`, `CreatedDate` — tra `RequestId` của lô (và lô con) trước khi chạy, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | một dòng nhật ký cho lần nhập và một dòng gán khách mỗi dòng Đã xử lý (A-67); không có dữ liệu cá nhân (R-06-13-26) |

Tệp tạm của lần nhập nằm ở chỗ tạm của máy chủ, KHÔNG phải bảng (R-06-13-18). Chức năng không đụng tới bảng của ca, hoá đơn, kho, khiếu nại, thông báo; các bảng đó đã có ở `sql-table/` (A-72, A-74) và không khai ở `tables:`. Sự kiện EV-19 (mỗi dòng đã gán) và EV-26 (mỗi lần lô kết thúc) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS. Hồ sơ khách do MOD-03 ghi (F-03-03, K68) qua CMD-04.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ (D10): loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`, `wizard.md`); khuôn "hộp nhập hàng loạt ba trạng thái" lấy từ F-02-05 M3 (đã duyệt Q-56); tên cột, ô và nút lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F13`); thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI. Hộp nhập chung của lõi (`GImportDialog`) đã đọc: chỉ nhận `.xlsx`, hai mức Hợp lệ hoặc Lỗi, không ô chọn chính sách trùng, gọi API `import(file, dryRun)` của danh mục; vì vậy KHÔNG đủ cho chức năng này (xem UI-06-13-1).

**Màn và luồng.** Điểm vào: nút `Nhập danh sách khách` ở thanh hành động bảng Danh sách phòng của hộp thoại đơn (F-06-01), cạnh `Thao tác hàng loạt` của F-06-11; chỉ hiện khi đơn có phòng-đơn Booked hoặc Checkin. M1 Hộp nhập danh sách khách (`form-dialog`, `dialog-2xl`) có ba trạng thái: 1 Chọn tệp › 2 Xem trước › 3 Kết quả (dải chữ, không dùng `mat-stepper`). Từ trạng thái 2: bấm `Áp dụng` → M2 Xác nhận (`confirm`, `dialog-md`) → chạy lô → trạng thái 3. Từ dòng `Hold` ở trạng thái 3: nút `Chọn hồ sơ` mở F-06-09 chồng lên (không đóng M1). Không có màn xem riêng (D11): bảng xem trước và kết quả nằm trong hộp.

**M1 — Hộp nhập danh sách khách (`dialog-2xl`).** Đầu hộp: "Nhập danh sách khách — đơn [BookingReference]".
- *Trạng thái 1 — Chọn tệp.* Dải chỉ đọc: "Đơn có N phòng-đơn Booked hoặc Checkin · tối đa 500 dòng và 2 MB, xlsx hoặc csv UTF-8". Vùng thả tệp với nút `Chọn file` (hiện tên và dung lượng tệp sau khi chọn, nút gỡ). Nút `Tải tệp mẫu`. Mô tả chín cột theo thứ tự: Mã phòng · Thứ tự phòng-đơn · Họ tên · Giới tính · Quốc tịch · Số giấy tờ · Loại giấy tờ · Ngày sinh · Giờ vào, và câu "Mỗi dòng ghi đúng một trong hai cột Mã phòng hoặc Thứ tự phòng-đơn". Ghi chú nhỏ: "Tệp chứa số giấy tờ nên chỉ giữ tạm tới [giờ] (tối đa CF-15 giờ) và xoá ngay khi nhập xong". Lỗi cả tệp hiện `g-note` tông lỗi "File không đúng mẫu: [lý do]". Nút: `Xem trước` (chính; khoá khi chưa chọn tệp hoặc đang xử lý), `Đóng`.
- *Trạng thái 2 — Xem trước.* Dải tóm tắt "Hợp lệ N · Cảnh báo N · Lỗi N" kèm chip lọc theo mức. Bảng phân trang 100 dòng (≤ 8 cột hiện mặc định): Dòng tệp · Phòng-đơn (mã phòng, hoặc "Thứ tự n") · Họ tên · Giới tính · Quốc tịch · Giấy tờ (loại và số nguyên văn) · Kết quả (pill Hợp lệ xanh / Cảnh báo cam / Lỗi đỏ) · Lý do (thông điệp và mã); Ngày sinh và Giờ vào ẩn mặc định (bật ở Cấu hình cột). Dưới bảng: ô `Chính sách trùng*` (`choice` ba lựa chọn, không chọn sẵn): "Dùng hồ sơ có sẵn" · "Giữ dòng chờ quyết định" · "Tạo hồ sơ mới khi trùng số giấy tờ", kèm mô tả một dòng cho từng lựa chọn (lựa chọn ba: "Chỉ áp cho dòng trùng số giấy tờ khác quốc tịch; dòng trùng cả số giấy tờ và quốc tịch luôn dùng hồ sơ có sẵn"). Nút: `Quay lại` (giữ tệp), `Áp dụng` (chính; khoá khi chưa chọn chính sách, khi mọi dòng Lỗi hoặc đang xử lý), `Đóng`.
- *Trạng thái 3 — Kết quả.* Thanh tiến độ "Lô k/m · đã xử lý X/Y" khi chạy lâu; tổng "Đã xử lý N · Bỏ qua N · Lỗi N · Chờ quyết định N"; bảng phân trang 100 dòng: Dòng tệp · Phòng-đơn · Họ tên · Kết quả (pill) · Mã · Lý do · Tác vụ (`Chọn hồ sơ` ở dòng `Hold`). Họ tên và số giấy tờ ở dòng Lỗi hoặc `Hold` đọc từ tệp tạm theo số dòng khi tệp còn, hết hạn thì hiện câu của R-06-13-17. Nút: `Thử lại N dòng lỗi` (chỉ khi còn dòng Lỗi hoặc Chưa xử lý), `Tiếp tục` (chỉ khi Dừng do `ERR-DAY`, kèm hộp xác nhận ngày mới của F-06-11), `Sao chép danh sách lỗi` (chỉ dòng tệp, mã và thông điệp, KHÔNG chép số giấy tờ), `Đóng` (chính).

**M2 — Xác nhận (`confirm`, `dialog-md`).** Tiêu đề "Nhập [N] khách vào đơn [BookingReference]?"; câu hậu quả "Chính sách trùng: [tên]. [L] dòng Lỗi sẽ không được nhập; dòng Cảnh báo xử lý theo chính sách đã chọn."; nút `Nhập N khách` (chính, không phải nút nguy hiểm) / `Huỷ`.

**ĐỔI dev 2026-12-03 (nhóm B — decisions #93, `modules/Reservation/ui-review-ve-tinh-B.md` mục 5).** Hộp `dialog-2xl` (UI-06-13-10 — mã trước đó mở xl); dải bước «1 Chọn tệp › 2 Xem trước › 3 Kết quả»; bước 1 có dòng ngữ cảnh «Đơn có N phòng-đơn nhận khách», vùng thả có viền, dòng chín cột + chú thích luật «đúng một trong Mã phòng / Thứ tự phòng-đơn» và hạn giữ tệp; bước 2 lọc mức có số đếm, mức là pill theo tông, «Khi trùng hồ sơ*» bắt buộc không chọn sẵn (lỗi đỏ khi bấm Nhập); nút «Nhập N khách»; xác nhận đúng M2 («Nhập N khách vào đơn ‹BK›?», nêu số dòng Lỗi bị bỏ). Mục menu «Nhập khách từ tệp…».

**Hình phác (M1, trạng thái 2).**
```
 M1 (2xl)  Nhập danh sách khách — đơn BK-2026-00600
 1 Chọn tệp › [2 Xem trước] › 3 Kết quả          Hợp lệ 24 · Cảnh báo 4 · Lỗi 2
 Dòng Phòng-đơn  Họ tên          GT   Quốc tịch Giấy tờ                  Kết quả   Lý do
  2   401        Nguyễn Văn An   Nam  VN       CCCD 079123456701          Hợp lệ
  3   Thứ tự 3   Lê Hoa          Nữ   VN       —                          Hợp lệ
  5   402        Trần Thị Bình   Nữ   VN       CCCD 079123456702          Cảnh báo  Trùng hồ sơ có sẵn
  9   999        Phạm Văn C      Nam  VN       —                          Lỗi       PHONG_KHONG_XAC_DINH
 Chính sách trùng* ( ) Dùng hồ sơ có sẵn ( ) Giữ chờ quyết định ( ) Tạo hồ sơ mới khi trùng
                                                   [Đóng] [Quay lại] [Áp dụng]
```

**Điểm cần dev quyết** (đợt 3, Q-64)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-13-1 | Hộp TỰ DỰNG ba trạng thái (`form-dialog` `dialog-2xl`), không dùng `GImportDialog`: lõi chỉ nhận `.xlsx`, hai mức Hợp lệ hoặc Lỗi, gọi API danh mục `import(file, dryRun)` và không có ô chọn chính sách; SRS cần csv hoặc xlsx, ba mức, chính sách trùng và kết quả có `Hold`. Dùng lại kiểu dữ liệu `ImportRowResult` (số dòng, ok, message, giá trị) và ý "kiểm trước rồi nhập sau" nếu được (chưa kiểm) | Mở rộng `GImportDialog` ở lõi cho csv, ba mức và ô chọn tuỳ biến (việc của dev, R-fe.27, chưa làm); hoặc chỉ nhận `.xlsx` (trái SRS "xlsx hoặc csv") |
| UI-06-13-2 | Có nút `Tải tệp mẫu` (CSV UTF-8, chỉ dòng tiêu đề, không dòng ví dụ để tránh nhập nhầm) [AI đề xuất; SRS F13 không nêu, theo F-02-05] | Tải mẫu `.xlsx` có dòng ví dụ và ghi chú; hoặc cả hai định dạng trong menu; hoặc bỏ nút, chỉ liệt kê tên cột |
| UI-06-13-3 | Chính sách trùng chọn ở bước Xem trước, dưới bảng, bắt buộc, không chọn sẵn (SRS "không có giá trị mặc định"); nút Áp dụng khoá tới khi chọn, kể cả khi xem trước không có dòng Cảnh báo (vì trùng trong tệp chỉ lộ lúc chạy) | Ẩn ô và mặc định `UseExisting` khi xem trước không có Cảnh báo nào: trái chữ SRS, có thể bỏ sót trùng trong tệp |
| UI-06-13-4 | Số giấy tờ hiện NGUYÊN VĂN trong bảng xem trước và kết quả cho người được core cho vào màn (D90), nằm trong 8 cột hiện mặc định | Ẩn cột Giấy tờ mặc định (bật ở Cấu hình cột); hoặc che giữa số: trái D90 và làm người dùng không đối chiếu được lỗi |
| UI-06-13-5 | Dòng `Hold` có nút `Chọn hồ sơ` mở F-06-09 chồng lên (không đóng hộp), kèm nội dung dòng đọc từ tệp tạm | Không nút, chỉ chữ "gán bằng F-06-09": người dùng tự đóng hộp rồi mở F-06-09 |
| UI-06-13-6 | Điểm vào là nút ở thanh hành động bảng Danh sách phòng (khối III) vì tệp thuộc cả đơn nhiều phòng | Nút ở khối "Danh sách khách hàng" (khối IV, F-06-09): khối này gắn với MỘT phòng-đơn đang chọn nên không khớp tệp nhiều phòng |
| UI-06-13-7 | Bảng xem trước và kết quả phân trang 100 dòng (như F-02-05); tệp tối đa 500 dòng nên tối đa 5 trang | Phân trang 50 dòng, hoặc không phân trang và cuộn (500 dòng nặng) |
| UI-06-13-8 | Hiện dải ghi chú "Tệp được giữ tạm tới [giờ]" [AI đề xuất] để người dùng biết hạn Thử lại | Không hiện: người dùng chỉ biết hạn khi gặp `TEP_DA_XOA` |
| UI-06-13-9 | Chia lô lớn hơn CF-10 dòng hiện qua thanh tiến độ "Lô k/m" và MỘT bảng kết quả chung (đúng SRS); người dùng không phải chọn thủ công | Hiện từng lô là một thẻ riêng: rõ nhưng trái chữ "một bảng kết quả chung" |
| UI-06-13-10 | `dialog-2xl` vì bảng tám cột có số giấy tờ và họ tên; cột nào hẹp thì rút gọn | `dialog-xl` và ẩn thêm cột Giới tính, Quốc tịch |
| UI-06-13-11 | Không có Xuất file kết quả (SRS không đòi và file xuất của MOD-06 không được chứa số giấy tờ); `Sao chép danh sách lỗi` chỉ chép số dòng, mã và thông điệp | Thêm `Xuất danh sách lỗi` (csv không có cột số giấy tờ): thêm endpoint |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), đợt 3; mọi điểm "chưa kiểm" là chưa thử qua gate.
- **OQ-M06-020 (SRS, mở, chờ pháp chế):** thời hạn lưu tệp nhập danh sách khách ở chỗ tạm. Mặc định SRS: 24 giờ theo CF-15 (`Hotel.GuestImportFileRetentionHours`), xoá sớm khi lô kết thúc mà mọi dòng đã ở kết quả cuối (không còn Lỗi, `Hold`, Chưa xử lý); không lưu số giấy tờ ở bảng của MOD-06, kể cả `BatchOperationItem` (R-06-13-18, R-06-13-19).
- OQ-M06-073 (SRS, mở, thuộc F-06-09): hỏi có đổi cận giờ vào và giờ rời của khách (BR-M06-216) không, mặc định giữ nguyên. Cận của cột Giờ vào ở chức năng này (BR-M06-200, câu OQ-M06-059 đã đóng) cùng quy tắc với BR-M06-216 nên đổi theo nếu dev đổi cận; không đưa vào `open:` vì câu hỏi thuộc F-06-09.
- **A-81, cột bảng nền tảng:** cột cần thêm bằng script migration khi sinh mã (CR-01), không sửa `sql-table/`: `BatchOperation.ReservationId int NULL`; `BatchOperationItem.CustomerId int NULL` (mã khách đã gán). Cột do AI đề xuất thêm [AI đề xuất]: `BatchOperation.ParamsJson nvarchar(max) NULL` (chính sách trùng, khoá tệp tạm), `BatchOperationItem.HotelId int NOT NULL`, `BatchOperationItem.ResultDetail nvarchar(500) NULL`; và `BatchOperationItem.TargetId` đổi sang cho phép NULL. Bảng nền tảng không có cột nào cho họ tên, số giấy tờ, ngày sinh và sẽ không có.
- Mã kết quả của dòng `Hold`: `EBatchItemResult` chỉ có bốn giá trị (Chưa xử lý, Đã xử lý, Bỏ qua, Lỗi) mà SRS (BR-M06-142, BR-M06-201) coi `Hold` là trạng thái riêng (không phải Đã xử lý, Bỏ qua, Lỗi hay Chưa xử lý cần chạy lại). Đang lưu `Hold` ở `Result` = 2 (Bỏ qua) kèm `ResultCode` = `HOLD` (đã sửa theo soát chéo, A-81, theo C9; trước đó là `Result` = 0), Thử lại bỏ qua mã này, bảng kết quả tách dòng này thành "Chờ quyết định" và lô vẫn tính Hoàn tất khi chỉ còn dòng `Hold` [AI đề xuất]; không đổi CHECK của `EBatchItemResult`; GĐ 6 chốt hoặc thêm giá trị `Held` (chỉ thêm giá trị, CR-02).
- Cách đếm "Thứ tự phòng-đơn" (số thứ tự từ 1 của phòng-đơn trong đơn): SRS không nêu thứ tự; đang đếm trên mọi phòng-đơn của đơn theo mã phòng-đơn tăng dần (R-06-13-5) [AI đề xuất]; AC-M06-345 chỉ có một ví dụ.
- Thứ tự chạy theo số thứ tự dòng của tệp thay vì "theo mã phòng-đơn" của BR-M06-131 vì một phòng-đơn có thể có nhiều dòng khách (R-06-13-23) [AI đề xuất].
- `BatchOperation` tạo lúc xác nhận Áp dụng hay đã có từ lúc xem trước (SM-09 `EBatchStatus` 0): đang theo cách thứ nhất [AI đề xuất], giống F-06-11 và F-02-05; GĐ 6 chốt. `ExpectedDate` có ở lô này (SRS F13) dù cột `BatchOperation.ExpectedDate` ghi "trống ở lô khách (D75)": "lô khách" ở DDL là lô ẩn danh hoá khách của MOD-03, không phải lô nhập khách vào phòng-đơn.
- Nút `Tải tệp mẫu`, tên quyền `Reservation/ImportGuests*`, thứ tự đếm dòng và phân trang 100 dòng là [AI đề xuất]; SRS F13 không nêu.
- Hiệu năng xem trước tệp 500 dòng (mỗi dòng một lần gọi CMD-04 `Check`): SRS không đặt mục tiêu (chỉ F-06-11 đặt 60 giây cho 100 phòng-đơn Check-in hoặc Check-out); GĐ 6 cân nhắc gọi theo nhóm dòng.
- **ĐỢT 4 (A-104): không hiện thực ở đợt 1 của #28.**
