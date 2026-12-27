# Sáu vai trò mẫu của PMS — bản dev duyệt 27/12/2026

> 27/12/2026, A-237 mục 1. Chưa cấp quyền cho ai. Bảng này sinh từ [vai-tro-mau.json](vai-tro-mau.json), đã đối chiếu với quyền thật trong mã. Việc tiếp: viết script tạo vai trò và cấp quyền ở SSO, rồi đăng nhập thử từng vai trò.

Phần mềm dùng **một vai trò tại một thời điểm**: người kiêm nhiều việc phải đổi vai trò ở thanh trên, quyền không cộng dồn. Vì vậy mỗi vai trò phải tự đủ cho công việc của nó.

## Bốn điểm đã chốt

| # | Câu hỏi | Đã chốt |
|---|---|---|
| 1 | Lễ tân có thu tiền và có ca riêng không? | Có. Khách trả phòng ở quầy lễ tân; không có quyền này thì phải gọi thu ngân cho mỗi lần trả phòng |
| 2 | Lễ tân có được Đóng ngày không? | Có, vì ca đêm thường chỉ có lễ tân. Mở lại ngày và sửa ngày hệ thống thì chỉ Quản lý |
| 3 | Ai được huỷ giao dịch đã ghi trên Folio? | Thu ngân và Quản lý. Lễ tân ghi sai thì phải nhờ, nên khách sạn không có thu ngân riêng cần cấp thêm cho Lễ tân |
| 4 | Ai được giảm giá toàn đơn, ghi đền bù, sửa giá đêm? | Chỉ Quản lý |

## Việc nhạy cảm: ai được làm

| Việc | Lễ tân | Thu ngân | Kế toán | Quản lý | Buồng phòng | Kho |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Huỷ giao dịch trên Folio |  | ✔ |  | ✔ |  |  |
| Ghi giảm giá toàn đơn |  |  |  | ✔ |  |  |
| Ghi đền bù |  |  |  | ✔ |  |  |
| Thanh toán thay khách bỏ đi |  |  |  | ✔ |  |  |
| Điều chỉnh sau Check-out hoặc sau đóng ngày |  |  | ✔ | ✔ |  |  |
| Sửa giá theo đêm |  |  |  | ✔ |  |  |
| Hoàn tác Check-out | ✔ |  |  | ✔ |  |  |
| Ghi đền bù bằng tiền từ khiếu nại |  |  |  | ✔ |  |  |
| Duyệt chênh lệch đóng ca |  |  |  | ✔ |  |  |
| Đóng cưỡng bức ca của người khác |  |  |  | ✔ |  |  |
| Xác nhận khoản chi vượt hạn mức |  |  |  | ✔ |  |  |
| Đóng ngày | ✔ |  |  | ✔ |  |  |
| Mở lại ngày |  |  |  | ✔ |  |  |
| Sửa ngày hệ thống |  |  |  | ✔ |  |  |
| Phát hành hoá đơn điện tử |  |  | ✔ |  |  |  |
| Huỷ hoá đơn đã phát hành |  |  | ✔ |  |  |  |
| Thu công nợ đối tác |  |  | ✔ |  |  |  |
| Đảo phiếu thu công nợ |  |  | ✔ |  |  |  |
| Sửa bảng giá |  |  |  | ✔ |  |  |
| Khoá phòng |  |  |  | ✔ |  |  |
| Huỷ phiếu nhập kho |  |  |  | ✔ |  | ✔ |
| Duyệt phiếu kiểm kê |  |  |  | ✔ |  |  |
| Xem đủ số giấy tờ của khách | ✔ | ✔ | ✔ | ✔ |  |  |
| Xuất Excel danh sách khách |  |  |  | ✔ |  |  |
| Ẩn danh hoá khách |  |  |  |  |  |  |
| Gộp khách |  |  |  |  |  |  |
| Xem báo cáo doanh thu |  |  | ✔ | ✔ |  |  |
| Xem Dashboard và báo cáo vận hành |  |  | ✔ | ✔ |  |  |

«Quản trị viên» (đã có) giữ mọi quyền còn lại, gồm tạo khách sạn, danh mục, cấu hình, ẩn danh hoá và gộp khách.

## Chi tiết từng vai trò

### Lễ tân

Đặt phòng, nhận và trả phòng, thu tiền của khách, mở và đóng ca của mình, khai báo lưu trú, ghi khiếu nại, đóng ngày ca đêm.

| Chức năng | Được làm |
|---|---|
| Đặt phòng | đủ, trừ: sửa giá theo đêm |
| Sơ đồ phòng | đủ |
| Buồng phòng | đủ |
| Khoá phòng | chỉ xem danh sách |
| Khách hàng | đủ, trừ: xuất Excel; ẩn danh hoá khách; gộp khách |
| Đối tác | xem danh sách; sửa |
| Folio | xem danh sách; xem chi tiết; lưu thông tin khách của bill; xoá thông tin khách của mọi bill của đơn; ghi giao dịch dịch vụ và bán sản phẩm; ghi thanh toán, đặt cọc, hoàn tiền, công nợ đối tác; thanh toán các bill còn số dư của đơn; tính tiền phòng hàng loạt; chuyển trang / chuyển Folio các giao dịch; xem Phiếu thanh toán Folio; in Phiếu thanh toán Folio (ghi nhận lần in); xem điều kiện trả phòng của Folio |
| Ca làm việc | xem danh sách; xem chi tiết; mở ca và sửa tiền đầu ca; đóng ca; rút yêu cầu đóng ca |
| Nộp két và chi tiền mặt | đủ, trừ: xác nhận khoản chi tiền mặt vượt hạn mức; từ chối khoản chi tiền mặt vượt hạn mức |
| Khai báo lưu trú | đủ |
| Khiếu nại | đủ, trừ: ghi đền bù bằng tiền từ khiếu nại; gắn / gỡ gắn đền bù và hoàn tiền |
| Ngày hệ thống | xem danh sách; xem chi tiết; đóng ngày |
| Nhật ký gửi thông báo | xem danh sách; xem chi tiết; gửi lại thông báo |
| Giá theo ngày | chỉ xem danh sách |
| Giá theo giờ | chỉ xem danh sách |
| Phụ phí đến sớm và về muộn | chỉ xem danh sách |

### Thu ngân

Ghi dịch vụ, tính tiền phòng, thu và hoàn tiền, huỷ giao dịch ghi sai, mở và đóng ca của mình. Chỉ xem đơn đặt phòng.

| Chức năng | Được làm |
|---|---|
| Đặt phòng | chỉ xem |
| Sơ đồ phòng | chỉ xem danh sách |
| Khách hàng | chỉ xem |
| Folio | xem danh sách; xem chi tiết; lưu thông tin khách của bill; xoá thông tin khách của mọi bill của đơn; ghi giao dịch dịch vụ và bán sản phẩm; ghi thanh toán, đặt cọc, hoàn tiền, công nợ đối tác; huỷ giao dịch; chuyển trang / chuyển Folio các giao dịch; xem Phiếu thanh toán Folio; in Phiếu thanh toán Folio (ghi nhận lần in); xem điều kiện trả phòng của Folio; thanh toán các bill còn số dư của đơn; tính tiền phòng hàng loạt |
| Ca làm việc | xem danh sách; xem chi tiết; mở ca và sửa tiền đầu ca; đóng ca; rút yêu cầu đóng ca |
| Nộp két và chi tiền mặt | đủ, trừ: xác nhận khoản chi tiền mặt vượt hạn mức; từ chối khoản chi tiền mặt vượt hạn mức |
| Hoá đơn điện tử | chỉ xem |
| Công nợ đối tác | chỉ xem |
| Ngày hệ thống | chỉ xem danh sách |

### Kế toán

Lập, ký, phát hành và huỷ hoá đơn điện tử; thu công nợ đối tác; điều chỉnh sổ sau trả phòng hoặc sau đóng ngày; xem mọi báo cáo.

| Chức năng | Được làm |
|---|---|
| Hoá đơn điện tử | đủ |
| Tra cứu hoá đơn điện tử | đủ, trừ: xem nội dung gửi và nhận với nhà cung cấp |
| Cấu hình hoá đơn điện tử | chỉ xem danh sách |
| Công nợ đối tác | đủ |
| Đối tác | xem danh sách; sửa; xuất Excel |
| Nhóm đối tác | chỉ xem danh sách |
| Folio | xem danh sách; xem chi tiết; lưu thông tin khách của bill; điều chỉnh sau Check-out hoặc sau đóng ngày; xem Phiếu thanh toán Folio; in Phiếu thanh toán Folio (ghi nhận lần in); xem điều kiện trả phòng của Folio |
| Đặt phòng | xem danh sách; xem chi tiết; xuất Excel |
| Khách hàng | chỉ xem |
| Ca làm việc | chỉ xem |
| Nộp két và chi tiền mặt | chỉ xem |
| Ngày hệ thống | chỉ xem |
| Doanh thu | đủ |
| Vận hành | đủ |
| Khách | đủ |
| Trung tâm báo cáo | đủ |
| Tồn kho | xem |
| Sổ biến động | đủ |
| Phiếu nhập kho | chỉ xem |
| Đối soát kho | đủ |
| Kiểm kê | chỉ xem |
| Chuyển kho | chỉ xem |

### Quản lý

Mọi việc của lễ tân, thu ngân và kho, cộng phần duyệt và các việc nhạy cảm: duyệt ca, giảm giá, sửa giá đêm, mở lại ngày, khoá phòng, sửa bảng giá. Xem mọi báo cáo.

| Chức năng | Được làm |
|---|---|
| Đặt phòng | đủ |
| Sơ đồ phòng | đủ |
| Buồng phòng | đủ |
| Khoá phòng | đủ |
| Khách hàng | đủ, trừ: ẩn danh hoá khách; gộp khách |
| Đối tác | đủ |
| Nhóm đối tác | xem danh sách; sửa; xuất Excel |
| Folio | đủ, trừ: sửa cấu hình số trang Folio |
| Ca làm việc | đủ, trừ: sửa |
| Nộp két và chi tiền mặt | đủ |
| Khai báo lưu trú | đủ |
| Khiếu nại | đủ |
| Ngày hệ thống | đủ |
| Nhật ký gửi thông báo | đủ |
| Hoá đơn điện tử | xem danh sách; xem chi tiết; xuất Excel |
| Tra cứu hoá đơn điện tử | chỉ xem |
| Công nợ đối tác | xem danh sách; xem chi tiết; xuất Excel |
| Doanh thu | đủ |
| Vận hành | đủ |
| Khách | đủ |
| Trung tâm báo cáo | đủ |
| Tồn kho | xem |
| Sổ biến động | đủ |
| Phiếu nhập kho | đủ |
| Đối soát kho | đủ |
| Kiểm toàn vẹn kho | xem |
| Kiểm kê | đủ |
| Chuyển kho | đủ |
| Ngưỡng duyệt kiểm kê | đặt ngưỡng duyệt kiểm kê |
| Giá theo ngày | xem danh sách; sửa |
| Giá theo giờ | xem danh sách; sửa |
| Phụ phí đến sớm và về muộn | xem danh sách; sửa |
| Khách sạn | chỉ xem |
| Phòng | chỉ xem danh sách |
| Loại phòng | chỉ xem danh sách |
| Dịch vụ | chỉ xem danh sách |
| Sản phẩm | đủ, trừ: xoá |
| Kho | xem danh sách; sửa |
| Đơn vị tính | xem danh sách; sửa |
| Danh mục ca | chỉ xem danh sách |

### Buồng phòng

Xem phòng nào cần dọn và đổi trạng thái buồng. Không thấy tiền; ở Sơ đồ phòng vẫn thấy tên khách và số điện thoại người đặt.

| Chức năng | Được làm |
|---|---|
| Buồng phòng | đủ |
| Sơ đồ phòng | chỉ xem danh sách |

### Kho

Nhập kho, chuyển kho, kiểm kê, khai sản phẩm. Không tự duyệt phiếu kiểm kê của mình.

| Chức năng | Được làm |
|---|---|
| Tồn kho | xem |
| Sổ biến động | đủ |
| Phiếu nhập kho | đủ |
| Đối soát kho | đủ |
| Kiểm toàn vẹn kho | xem |
| Chuyển kho | đủ |
| Kiểm kê | đủ, trừ: duyệt phiếu kiểm kê (người thứ hai); từ chối phiếu kiểm kê (người thứ hai) |
| Sản phẩm | xem danh sách; sửa; xuất Excel |
| Kho | xem danh sách; sửa |
| Đơn vị tính | xem danh sách; sửa |
