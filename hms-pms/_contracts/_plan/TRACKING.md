# Còn cách ngày lên thật bao xa — 48 module của PMS

> Cập nhật 27/12/2026 (A-238). **Sẵn sàng lên thật** = đủ bốn điều: đã bấm thử và ghi được dữ liệu thật (màn chỉ đọc thì đã xem trên dữ liệu thật) · có vai trò dùng được · nối bên ngoài thật, nếu module cần nối · sổ nợ không còn lỗi mở và không còn phần hoãn.

**Mã đã viết xong cả 48 module, nhưng mới 7 module đủ bốn điều** (#8 Zone, #9 Floor, #10 RoomType, #11 Room, #21 TicketPriceForDay, #22 TicketPriceForHour, #27 ShiftCashMovement). Còn thiếu nhiều nhất:

| Điều kiện | Đạt | Chưa đạt |
|---|---|---|
| Có mã, màn và test | 48 | 0 |
| Đã bấm thử | 23 (20 đã ghi thật, 3 báo cáo chỉ đọc) | 25 (24 mới mở màn, 1 chưa ghi nhận) |
| Có trong sáu vai trò mẫu | 35 | 13 (chỉ «Quản trị viên» dùng) |
| Nối bên ngoài thật hoặc không cần nối | 39 | 9 (đều đang giả lập) |
| Không còn lỗi mở trong sổ | 25 | 23 (64 lỗi) |

Đường găng là ba chỗ nối ngoài, chờ thông tin từ bên thứ ba: nhà cung cấp hoá đơn điện tử, cách nộp khai báo lưu trú, nhà cung cấp gửi email và tin nhắn.

## Từng module

| # | Module | Mã | Bấm thử | Vai trò mẫu dùng được | Nối bên ngoài | Lỗi mở | Còn thiếu để lên thật |
|---|---|---|---|---|---|---|---|
| 1 | GuestClass | đủ | mới mở màn: mở màn và hộp Thêm 25/12 | — (Quản trị viên) | không cần | 1 | bấm thử có ghi dữ liệu · 1 lỗi |
| 2 | MeasureUnit | đủ | mới mở màn: mở màn và hộp Thêm 25/12 | Quản lý, Kho | không cần | 1 | bấm thử có ghi dữ liệu · 1 lỗi |
| 3 | BookingStatus | đủ | mới mở màn: mở màn và hộp Thêm 25/12 | — (Quản trị viên) | không cần | 0 | bấm thử có ghi dữ liệu |
| 4 | AdvancedNote | đủ | mới mở màn: mở màn và hộp Thêm 25/12 | — (Quản trị viên) | không cần | 1 | bấm thử có ghi dữ liệu · 1 lỗi |
| 5 | ComplaintCategory | đủ | mới mở màn: mở màn và hộp Thêm 25/12 | — (Quản trị viên) | không cần | 0 | bấm thử có ghi dữ liệu |
| 6 | PaymentMethod | đủ | mới mở màn: mở màn và hộp Thêm 25/12 | — (Quản trị viên) | không cần | 0 | bấm thử có ghi dữ liệu |
| 7 | Hotel | đủ | đã ghi thật: lưu logo qua form 21/12; tạo khách sạn mới ở E2E | Quản lý (xem) | không cần | 0 | hoãn F-02-14, F-02-15 |
| 8 | Zone | đủ | đã ghi thật: tạo ở E2E | — (Quản trị viên) | không cần | 0 | **đủ** |
| 9 | Floor | đủ | đã ghi thật: tạo ở E2E | — (Quản trị viên) | không cần | 0 | **đủ** |
| 10 | RoomType | đủ | đã ghi thật: tạo ở E2E | Quản lý (xem) | không cần | 0 | **đủ** |
| 11 | Room | đủ | đã ghi thật: tạo phòng ở E2E; hai hộp «Phòng thông nhau», «Ghi chú» mới mở thử 10/12 | Quản lý (xem) | không cần | 0 | **đủ** |
| 12 | RoomBlock | đủ | chưa ghi nhận: review 25/12 ghi «chưa có ảnh hộp khoá phòng» | Lễ tân (xem), Quản lý | không cần | 0 | bấm thử |
| 13 | ServiceType | đủ | mới mở màn: mở hộp Thêm 13/12 | — (Quản trị viên) | không cần | 0 | bấm thử có ghi dữ liệu |
| 14 | Warehouse | đủ | mới mở màn: mở màn và hộp 10/12, 25/12 | Quản lý, Kho | không cần | 0 | bấm thử có ghi dữ liệu |
| 15 | Service | đủ | mới mở màn: mở hộp Thêm, hộp Đổi giá 10/12, 25/12 | Quản lý (xem) | không cần | 1 | bấm thử có ghi dữ liệu · 1 lỗi |
| 16 | Product | đủ | mới mở màn: mở hộp Thêm 09/12, 25/12 | Quản lý, Kho | không cần | 0 | bấm thử có ghi dữ liệu |
| 17 | TaxAndServiceCharge | đủ | mới mở màn: mở hộp Thêm 10/12, 25/12 | — (Quản trị viên) | không cần | 1 | bấm thử có ghi dữ liệu · 1 lỗi |
| 18 | PartnerGroup | đủ | mới mở màn: mở màn và hộp Thêm 11/12, 25/12 | Kế toán (xem), Quản lý | không cần | 0 | bấm thử có ghi dữ liệu |
| 19 | Partner | đủ | mới mở màn: mở màn và hộp Thêm 11/12, 25/12 | Lễ tân, Kế toán, Quản lý | không cần | 1 | bấm thử có ghi dữ liệu · 1 lỗi |
| 20 | Customer | đủ | đã ghi thật: khai khách mới ở E2E và luồng KS01; gộp khách, ẩn danh hoá chưa ghi nhận | Lễ tân, Thu ngân (xem), Kế toán (xem), Quản lý | không cần | 2 | 2 lỗi |
| 21 | TicketPriceForDay | đủ | đã ghi thật: khai bảng giá ở E2E | Lễ tân (xem), Quản lý | không cần | 0 | **đủ** |
| 22 | TicketPriceForHour | đủ | đã ghi thật: lưu hai thẻ trên màn thật 14/12 | Lễ tân (xem), Quản lý | không cần | 0 | **đủ** |
| 23 | TicketPriceEarlyLate | đủ | mới mở màn: mở hộp Thêm, Sửa 09/12, 10/12 | Lễ tân (xem), Quản lý | không cần | 0 | bấm thử có ghi dữ liệu |
| 24 | NightAudit | đủ | đã ghi thật: Đóng ngày ở E2E và luồng KS01 | Lễ tân, Thu ngân (xem), Kế toán (xem), Quản lý | không cần | 1 | 1 lỗi |
| 25 | ShiftDefinition | đủ | mới mở màn: mở màn 25/12 | Quản lý (xem) | không cần | 0 | bấm thử có ghi dữ liệu |
| 26 | Shift | đủ | đã ghi thật: mở ca, đóng ca ở E2E và luồng KS01; đóng cưỡng bức chưa ghi nhận | Lễ tân, Thu ngân, Kế toán (xem), Quản lý | không cần | 2 | 2 lỗi |
| 27 | ShiftCashMovement | đủ | đã ghi thật: nộp quỹ ở E2E | Lễ tân, Thu ngân, Kế toán (xem), Quản lý | không cần | 0 | **đủ** |
| 28 | Reservation | đủ | đã ghi thật: từ đặt tới trả phòng ở E2E và luồng KS01 | Lễ tân, Thu ngân (xem), Kế toán, Quản lý | không cần | 9 | 9 lỗi |
| 29 | RoomPlan | đủ | mới mở màn: mở lịch, bảng, hộp Tạo đơn 25/12 | Lễ tân, Thu ngân (xem), Quản lý, Buồng phòng (xem) | không cần | 5 | bấm thử có ghi dữ liệu · 5 lỗi |
| 30 | Housekeeping | đủ | đã ghi thật: đổi trạng thái buồng ở luồng KS01 | Lễ tân, Quản lý, Buồng phòng | không cần | 5 | 5 lỗi |
| 31 | Folio | đủ | đã ghi thật: ghi, thu, tính tiền phòng ở E2E và luồng KS01; hoàn, chuyển, chia qua API thật 26/12, 27/12 | Lễ tân, Thu ngân, Kế toán, Quản lý | không cần | 10 | 10 lỗi |
| 32 | PartnerReceipt | đủ | đã ghi thật: một phiếu thu ở luồng KS01 | Thu ngân (xem), Kế toán, Quản lý | không cần | 1 | 1 lỗi |
| 33 | EInvoiceProvider | đủ | đã ghi thật: nạp ánh xạ thuế ở E2E; bấm hộp Thêm cấu hình 09/12 | Kế toán (xem) | giả lập (tra cứu mã số thuế thì gọi thật) | 1 | nối ngoài thật · 1 lỗi · nút Kiểm tra kết nối: hoãn |
| 34 | EInvoice | đủ | đã ghi thật: phát hành hoá đơn 0000001 qua bộ giả lập ở luồng KS01, 24/12 | Thu ngân (xem), Kế toán, Quản lý | giả lập | 10 | nối ngoài thật · 10 lỗi |
| 35 | EInvoiceLog | đủ | mới mở màn: Kế toán, Quản lý mở được 27/12 | Kế toán, Quản lý (xem) | giả lập (theo #34) | 1 | bấm thử có ghi dữ liệu · nối ngoài thật · 1 lỗi · xem hoá đơn đã phát hành: hoãn |
| 36 | DeclarationSetting | đủ | mới mở màn: mở trang 09/12, 25/12 | — (Quản trị viên) | giả lập (theo #37) | 0 | bấm thử có ghi dữ liệu · nối ngoài thật |
| 37 | Declaration | đủ | đã ghi thật: làm mới hồ sơ ở E2E, lập 9 hồ sơ ở luồng KS01; tệp nộp thật chưa có | Lễ tân, Quản lý | giả lập (tệp mẫu chạy thử) | 0 | nối ngoài thật |
| 38 | Stock | đủ | đã ghi thật: một phiếu nhập kho ở luồng KS01 | Kế toán, Quản lý, Kho | không cần | 2 | 2 lỗi |
| 39 | StockCount | đủ | mới mở màn: mở hộp Lập phiếu 09/12, 25/12; đếm, duyệt chưa ghi nhận | Kế toán (xem), Quản lý, Kho | không cần | 3 | bấm thử có ghi dữ liệu · 3 lỗi |
| 40 | StockTransfer | đủ | mới mở màn: mở hộp Chuyển kho 09/12 | Kế toán (xem), Quản lý, Kho | không cần | 0 | bấm thử có ghi dữ liệu |
| 41 | Complaint | đủ | đã ghi thật: một khiếu nại có đền bù ở luồng KS01 | Lễ tân, Quản lý | không cần | 1 | 1 lỗi |
| 42 | NotificationTemplate | đủ | mới mở màn: mở hộp Thêm 09/12, 25/12 | — (Quản trị viên) | giả lập (theo #45) | 0 | bấm thử có ghi dữ liệu · nối ngoài thật |
| 43 | NotificationRule | đủ | mới mở màn: mở hộp Thêm 09/12, 25/12 | — (Quản trị viên) | giả lập (theo #45) | 0 | bấm thử có ghi dữ liệu · nối ngoài thật · đợt 2 chưa làm: thông báo cho khách theo sự kiện (đặt phòng, nhận phòng, huỷ, hoá đơn) |
| 44 | NotificationSetting | đủ | mới mở màn: mở trang 09/12, 25/12 | — (Quản trị viên) | giả lập (theo #45) | 0 | bấm thử có ghi dữ liệu · nối ngoài thật |
| 45 | NotificationLog | đủ | mới mở màn: mở ba trang 25/12 | Lễ tân, Quản lý | giả lập (chế độ gửi mặc định `Fake`) | 0 | bấm thử có ghi dữ liệu · nối ngoài thật |
| 46 | RevenueReport | đủ | chỉ đọc, đã xem: xem 7 báo cáo trên dữ liệu KS01 25/12 | Kế toán, Quản lý | không cần | 1 | 1 lỗi |
| 47 | OperationsReport | đủ | chỉ đọc, đã xem: xem 4 báo cáo và Dashboard 25/12; «Kiểm soát nội bộ» chưa ghi nhận | Kế toán, Quản lý | không cần | 3 | 3 lỗi |
| 48 | GuestReport | đủ | chỉ đọc, đã xem: xem 6 báo cáo 25/12 | Kế toán, Quản lý | không cần | 1 | 1 lỗi |

## Ngoài 48 module

| Phần | Tình trạng |
|---|---|
| Kênh bán phòng trực tuyến (MOD-16) | Mới có hàng đợi ghi lại thay đổi phòng, giá (A-211). Chưa có kết nối, chưa có màn thật; bản đầu gồm ba màn Cấu hình, Đơn, Đồng bộ, đang chờ dev chốt trên bản mẫu. Máy chủ không cho bật công tắc tới khi nối được (A-251) |
| Cho thuê hội trường (A-186) | Đã có mã. Phần loại sảnh khỏi báo cáo công suất đang làm ở A-238 mục 5 |
| Trung tâm «Báo cáo», «Quản lý báo cáo» | Của lõi. Kế toán và Quản lý mở được 27/12; «Quản lý báo cáo» chỉ «Quản trị viên» có quyền |

## Đọc bảng thế nào

- **Mã**: có controller, có thư mục màn, có thư mục test. Không nói gì về chất lượng.
- **E2E**: công cụ `scripts/e2e/e2e.mjs` cài một CSDL trống rồi chạy hai ngày của một khách sạn mới. Lượt đầy đủ gần nhất đạt cả: 83/83 bước, 27/12/2026 21:55 (`.local/e2e/20261227-215522`). Các bước ghi gọi thẳng API, không bấm nút trên màn.
- **Luồng KS01**: dữ liệu thật của khách sạn mẫu KS01, chạy từ 22 đến 24/12/2026 qua API; 321 ảnh màn chụp trên dữ liệu đó ngày 25/12 (`.local/review-20261225/snap`).
- **Vai trò mẫu**: theo [vai-tro-mau.json](vai-tro-mau.json) (`sso-143`). Ngày 27/12 đã đăng nhập lần lượt sáu vai trò và mở các màn của mình (`.local/e2e/vai-tro-20261227-222340`). Danh mục không có trong sáu vai trò thì «Quản trị viên» (vai trò có từ trước) khai.
- **Nối bên ngoài**: hoá đơn dùng `EInvoiceSimulatorAdapter`, tệp khai báo dùng bộ «Mặc định (chạy thử)», gửi tin dùng chế độ `Fake`.
- **Lỗi mở**: đếm bằng máy theo chữ trong sổ `_session/backlog.md` của module (cộng sổ phụ), nên là con số gần đúng; mục nợ kỹ thuật, mục chờ dev và chờ lõi không tính ở đây.

Bản này không còn sinh bằng `scripts/module-status.mjs`. Chạy công cụ đó với `--md _contracts/_plan/TRACKING.md` sẽ ghi đè và mất các cột mới; chạy không có `--md` thì chỉ in ra màn hình.
