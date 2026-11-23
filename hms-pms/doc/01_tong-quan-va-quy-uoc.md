---
id: SRS-OVERVIEW
type: overview
title: Tổng quan, phạm vi và quy ước của SRS PT.Hotel
version: 0.4
status: draft
updated: 2026-11-17
---

# Tổng quan, phạm vi và quy ước của SRS PT.Hotel

- Trạng thái: bản nháp, viết cùng bản mẫu `modules/MOD-01_danh-muc-dung-chung/` để người dùng duyệt cách trình bày; cập nhật 2026-11-17 theo hợp đồng luồng bản 0.4.16 và 15 module đã chỉnh theo bản đó (thuật ngữ bill, đơn hoàn tất, lô, rời sớm, giờ ra đã dùng và các thuật ngữ mới ở mục 6).
- Ngày lập: 2026-11-14
- Người đọc chính: kỹ sư và tác tử lập trình triển khai SRS (đầu vào của quy trình BMAD-lite). Đây là giả định theo D19, cần xác nhận.
- Tự chứa: toàn bộ thư mục `SRS/` là đầu vào của BMAD-lite (D18). Tài liệu trong `docs/` phải đọc được mà không cần thư mục `Source/` (bản cũ nằm ngoài thư mục này). Các đường dẫn `Source/...` nếu xuất hiện chỉ là nguồn gốc tham khảo. Mã `QĐ #n` tra ở `_session/sources/QUYET_DINH_CAN_CHOT.md.md`; bản tóm lược các tài liệu của SRS cũ nằm ở `_session/sources/`, bảng tra ở `_session/SOURCES.md`.

## 1. Mục đích và bối cảnh

PT.Hotel là phần mềm quản lý khách sạn nhiều khách sạn: một công ty sở hữu và vận hành nhiều khách sạn trên một hệ thống, không phải dịch vụ bán tài khoản riêng cho từng khách hàng độc lập (QĐ #1). Chỉ dùng một loại tiền là VND. Khách sạn mục tiêu có quy mô nhỏ và vừa, vận hành trực tiếp qua lễ tân, không phải hệ thống đặt phòng tự động nhiều kênh. SRS này mô tả hệ thống mới được thiết kế lại toàn bộ cơ sở dữ liệu và logic; nguồn là SRS và thiết kế cũ cùng mã nguồn của bản cũ. Hệ thống mới bắt đầu bằng cơ sở dữ liệu trắng, không chuyển dữ liệu cũ sang (QĐ #35).

## 2. Phạm vi

SRS gồm 15 module chức năng, tất cả thuộc Giai đoạn 1 (`00_danh-sach-module.md`). Tài khoản và phân quyền không thuộc SRS vì người dùng có sẵn core (mục 3). Phạm vi không làm, đã chốt từ SRS cũ: bảng giá tách biệt theo kênh (Rate Plan), giới hạn đặt phòng theo số đêm hoặc đóng bán (Rate restriction), danh sách chờ (Waitlist), đặt phòng theo đoàn và giữ phòng hàng loạt (Group và Block booking), bảo đảm đặt chỗ bằng thẻ và tự tính phí huỷ (Guarantee và Cancellation Policy; phí huỷ vẫn có, nhưng do người dùng nhập số tiền khi Huỷ hoặc NoShow và ghi bằng dịch vụ thường, xem thuật ngữ Phí huỷ ở mục 6), đa tiền tệ, kho nâng cao, quản lý kênh bán, dự báo công suất, so sánh cùng kỳ, thông báo đẩy trên ứng dụng di động.

## 3. Giả định và phụ thuộc

- Core của người dùng cung cấp đăng nhập, phân quyền theo chức năng và nút, nhật ký thao tác và nhật ký trước/sau khi sửa (D7, D14). Nhật ký của core không xoá và không che được (D32). Chi tiết ở `00_danh-sach-module.md` mục 5.1.
- Giai đoạn này chạy luồng phẳng: mọi người dùng có mọi quyền; phân quyền cấu hình sau (D12).
- Core của người dùng không quy định định dạng riêng; core tự đọc các tài liệu có sẵn và tổng hợp, và hiểu SRS này dễ hơn khi có cấu trúc rõ (người dùng xác nhận 2026-11-14). Mọi file theo chuẩn `02_chuan-md.md` (D20).
- Mỗi chức năng riêng theo khách sạn làm việc với một khách sạn đã chọn (D13, mục 5.2 của `00_danh-sach-module.md`).
- Ranh giới cơ sở dữ liệu là công ty (cùng chủ): một bản phần mềm và một cơ sở dữ liệu phục vụ các khách sạn của một công ty, phân biệt bằng `HotelId`; khách sạn thuộc chủ khác chạy bản phần mềm và cơ sở dữ liệu khác (D74).
- Quy mô (D31): một khách sạn có thể có vài trăm phòng; một đơn có thể có tới 100 phòng-đơn (CF-10, khách sạn đặt lại được). Đơn 1 phòng và đơn 100 phòng dùng cùng một form và cùng một hộp thoại đơn. Mọi danh sách phân trang, lọc và đếm ở máy chủ (DC-14); thao tác trên nhiều phòng-đơn chạy theo lô (DC-13).
- SRS trung lập công nghệ (D27). Bản cũ dùng .NET 8 cho backend, Angular 19.0.0 cho frontend và SQL Server; kiến trúc một khối với một cơ sở dữ liệu là đủ cho quy mô vài khách sạn (`M13_HaTangDevOps.md`). Hợp đồng luồng chỉ đòi cơ sở dữ liệu quan hệ có giao dịch và khoá hàng, và giao ít nhất một lần cho sự kiện không đồng bộ.

## 4. Nguyên tắc thiết kế xuyên suốt

Bảy nguyên tắc từ SRS cũ áp dụng cho mọi module (`M0_TongQuan.md` mục 2):
1. Sổ cái chỉ ghi thêm. Không sửa hoặc xoá dữ liệu tài chính đã ghi; điều chỉnh, huỷ, trả hàng là một dòng mới mang dấu ngược lại.
2. Chốt giá tại thời điểm phát sinh. Giá phòng và thông tin người đặt lưu đúng lúc phát sinh, không đổi khi dữ liệu gốc sửa sau.
3. Không tạo dữ liệu giả để né quan hệ đúng. Khoá tham chiếu cho phép trống đúng bản chất thay vì phòng giả.
4. Phân loại nghiệp vụ bằng dữ liệu cấu hình, hạn chế hằng số cố định trong code. Chỉ giữ hằng số cố định khi ảnh hưởng logic hệ thống, ví dụ `Nature` (Revenue hoặc Payment) quyết định dấu tiền.
5. Tính ra thay vì lưu khi có thể. Số dư công nợ và tồn kho hiện tại là giá trị tính từ tổng các dòng sổ cái.
6. Giữ tối giản, không làm trước điều chưa cần.
7. Không xoá cứng dữ liệu đã có lịch sử; chỉ chuyển sang trạng thái ngừng sử dụng.

## 5. Quy ước tài liệu và mã

Toàn bộ quy ước (khung file module, khối YAML đầu file, mã định danh, bảng chuẩn, quy tắc viết, kiểm tra tự động) nằm ở một nơi: `02_chuan-md.md`. Tài liệu này không lặp lại để hai bản không lệch nhau (D20). Cách các module bàn giao cho nhau (luồng, máy trạng thái, sự kiện, khung nhìn, lệnh, cổng chặn, bất biến) nằm ở một nơi: `03_luong-xuyen-module.md` (bản 0.4.37); mỗi file module khai `contract: SRS-FLOWS@x.y.z` ở khối YAML và công cụ kiểm tra so khớp phiên bản (D23).

## 6. Thuật ngữ

| Thuật ngữ | Nghĩa |
|---|---|
| Module (`MOD-xx`) | Nhóm chức năng của SRS mới; ranh giới bám một controller của hệ thống cũ |
| Core | Nền tảng có sẵn của người dùng: đăng nhập, phân quyền, nhật ký; nhật ký không xoá và không che được (D32) |
| Ngữ cảnh khách sạn | Khách sạn đang được chọn trong một chức năng (mục 5.2 của `00_danh-sach-module.md`) |
| Snapshot | Giá trị chốt tại thời điểm phát sinh, không đổi theo dữ liệu gốc |
| `Nature` | Phân loại dịch vụ: Revenue (khách dùng) hoặc Payment (thanh toán); quyết định dấu tiền |
| `RequireRoom` | Cờ của loại dịch vụ: bắt buộc gắn một phòng cụ thể khi ghi giao dịch hay không |
| Folio | Tập giao dịch của một đơn có cùng `FolioReservationRoomId` (phòng-đơn chịu ghi nợ): mỗi phòng-đơn một Folio, cộng sổ quỹ chung là Folio có `FolioReservationRoomId` trống; không phải bảng riêng. Mỗi Folio chia thành các bill theo trang (DC-15) |
| `Balance` | Số dư công nợ, tính ra từ tổng `Transaction.Total` và không lưu (INV-02): tính theo bill (một trang của một Folio), theo Folio và theo đơn; dương là khách còn nợ, âm là khách đang thừa tiền. Check-out, Huỷ, NoShow, trạng thái cuối của đơn và lập hoá đơn kiểm theo từng bill, không chỉ theo tổng Folio (DC-03, DC-16) |
| Ngày hệ thống (business date) | Ngày làm việc hiện tại của một khách sạn, có thể trễ hơn ngày thực nếu chưa đóng ngày |
| Append-only | Chỉ ghi thêm, không sửa, không xoá |
| `BP-xx` | Mã quy trình nghiệp vụ của SRS cũ |
| `QĐ #n` | Quyết định thứ n trong `QUYET_DINH_CAN_CHOT.md` của SRS cũ |
| Phòng-đơn | Một dòng `ReservationRoom`: một phòng trong một đơn (`Reservation`). Một đơn có từ một phòng-đơn đến CF-10 phòng-đơn (mặc định 100) |
| Sổ quỹ chung | Folio có `FolioReservationRoomId` trống, chứa khoản thu chi không gắn một phòng-đơn, ví dụ cọc cấp đơn, hoặc mọi ghi tiền khi công tắc `Reservation.AutoMoveToMain` của đơn bật (DC-17) |
| Trang (`Page`) | Số do người ghi chọn từ 1 đến số trang tối đa của khách sạn (CF-08, mặc định 6, cận trên 99); trang 100 dành riêng cho giao dịch đã huỷ và tự bằng 0 (DC-15, D36) |
| Bill | Một trang (`Page`) của một Folio của một đơn; khoá là (`ReservationId`, `FolioReservationRoomId`, `Page`). Số dư bill là tổng `Total` của các giao dịch hiệu lực của bill. Trang cùng số ở hai Folio là hai bill khác nhau. Hệ thống không sinh trang theo số khách và không gắn trang với khách (DC-15, D36) |
| Đơn hoàn tất | Đơn thoả đồng thời ba điều kiện: mọi phòng-đơn thuộc nhóm Cuối của SM-01 (Checkout, Cancel, NoShow); tổng `Total` của đơn bằng 0; mọi bill của đơn bằng 0. Là hàm kiểm duy nhất cho mọi chỗ nói "đơn đã xong": Check-out phòng cuối, Huỷ hoặc NoShow phòng cuối, đóng sổ Folio, lập hoá đơn. Ngày hoàn tất là ngày hệ thống lúc đơn thoả điều kiện (`StatusDateSystem` lớn nhất của các phòng-đơn); hoàn tác Check-out, Huỷ hoặc NoShow làm đơn hết hoàn tất (DC-16, INV-17) |
| Thông tin khách của bill | Phần chữ nhập tay của từng bill để in Phiếu thanh toán Folio: tên người nhận, địa chỉ, mã số thuế, điện thoại, email, ghi chú; đều không bắt buộc; lưu theo bill (`FolioPageInfo`), không liên kết hồ sơ khách (`Customer`) và không sinh theo số khách; điền sẵn ô người mua khi lập hoá đơn từ bill, người dùng sửa được (D37) |
| Phiếu thanh toán Folio | Phiếu in của MOD-08 cho một Folio và một trang (hoặc tất cả trang) để đưa khách đối chiếu, kèm thông tin khách của bill. Không phải hoá đơn: bản cũ gọi nhầm là "In hoá đơn" |
| Phí huỷ | Dịch vụ Revenue thường gán mã `CANCEL_FEE` (CF-01). Người dùng nhập số tiền khi Huỷ hoặc NoShow (có thể 0), mặc định ghi vào bill của cọc; cọc (Deposit, âm) trừ vào phí, phần cọc dư hoàn bằng Refund, phần phí còn thiếu khách thanh toán. Hệ thống không tự tách giữ cọc và hoàn cọc, không có chế độ Kết hợp (GAP-13, GAP-37, D33) |
| Hoá đơn lập theo bill | Hoá đơn điện tử được lập bằng cách chọn một hoặc nhiều bill của một hoặc nhiều đơn hoàn tất cùng khách sạn; gồm các giao dịch Revenue của bill đã chọn; không lấy trang 100; thanh toán không vào hoá đơn; một bill chỉ nằm trong một hoá đơn còn hiệu lực. Không chọn từng giao dịch lẻ và không lập trước khi đơn hoàn tất (GATE-10, INV-13, D35) |
| Lô (thao tác hàng loạt) | Một lần thao tác trên một tập dòng: phòng-đơn của một đơn; phòng-đơn của nhiều đơn khi tính tiền phòng hoặc ghi dịch vụ theo số phòng ở phạm vi khách sạn; phòng khi thao tác hàng loạt trên phòng ở cấu hình khách sạn hoặc khi cập nhật buồng phòng nhiều phòng; hoặc khách khi ẩn danh hoá theo lô. Tối đa CF-10 dòng mỗi lô (mặc định 100), chạy theo lô con CF-11 (mặc định 50); tập chọn lớn hơn CF-10 thì lô thuộc một đơn bị chặn, mọi lô khác tự chia thành nhiều lô (xem Lô tự chia). Mỗi dòng một giao dịch riêng nên một dòng lỗi không hoàn lại dòng khác; mỗi dòng có kết quả Đã xử lý, Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã); lưu ở `BatchOperation` và `BatchOperationItem` (DC-13, XF-26, SM-09) |
| Kênh bán | Nơi khách đặt phòng ngoài quầy (Booking.com, Agoda...), kết nối qua nhà cung cấp trung gian Hotel Link; chỉ chạy khi khách sạn bật kết nối (MOD-16, giai đoạn 2, D50, D51) |
| Đơn kênh | Đơn đặt phòng đến từ kênh bán, mang mã đơn của kênh ở `Reservation.OnlineCode` |
| Dòng thay đổi đi | Một dòng trong bảng thay đổi riêng của MOD-16: phòng trống hoặc giá của một loại phòng trong một khoảng ngày cần đẩy lên kênh; job gộp rồi đẩy, luồng chính không gọi kênh |
| Hộp thư đến (kênh) | Bảng riêng của MOD-16 giữ đơn kéo về từ kênh, chống trùng theo mã đơn và phiên bản, trước khi áp vào đơn đặt phòng |
| Cần xử lý (đơn kênh) | Đơn kênh không tự áp được (không ánh xạ được, hết phòng, đơn đã Check-in bị sửa hoặc huỷ...), chờ nhân viên xử lý |
| Bộ chuyển đổi (adapter) | Lớp giao tiếp riêng với Hotel Link, tách khỏi đặc tả nghiệp vụ vì chưa có tài liệu giao diện lập trình |
| Stop Sell (đóng bán) | Tạm ngừng bán một loại phòng trong khoảng ngày trên kênh |
| Giờ thực | Giờ vào và giờ ra thực tế của phòng-đơn: `ActualCheckInTime` do Check-in tự ghi, `ActualCheckOutTime` do Check-out tự ghi, bằng giờ máy chủ UTC+7; giờ rời thực mặc định là giờ máy chủ lúc mở hộp thoại Check-out; sửa khác giờ máy chủ cần lý do và bị chặn khi phòng-đơn còn giao dịch `ROOM_HOUR`, `EAL_OUT` hoặc `EAL_IN` hiệu lực (xem Giờ ra đã dùng). Là mốc tính giá giờ, phụ phí đến sớm và về muộn (so với giờ chuẩn sao vào phòng-đơn lúc tạo: `StdCheckInTime`, `StdCheckOutTime`) và hạn khai báo lưu trú. Giờ thực trống thì dùng `CheckInTime` và `CheckOutTime` của phòng-đơn (GAP-36, CR-14) |
| Khoảng đệm dọn phòng | Số phút dọn phòng giữa hai phòng-đơn liền nhau cùng một phòng, theo từng khách sạn (CF-17, mặc định 0 phút); khoảng chiếm của phòng-đơn tính theo phút kèm khoảng đệm khi kiểm trùng lịch (GATE-01, INV-15) |
| Phiếu kiểm kê | Phiếu nhiều dòng của MOD-12 (`StockCount` và `StockCountLine`), mỗi dòng một sản phẩm theo dõi kho, để đưa tồn hệ thống khớp tồn thực tế. Trạng thái: Nháp, Chờ duyệt, Đã ghi, Từ chối. Dòng có lệch sinh một dòng Adjustment ở sổ biến động kho; phiếu có dòng lệch vượt ngưỡng CF-21 chờ người thứ hai duyệt |
| Số đếm | Tồn thực tế người dùng đếm được của một dòng phiếu kiểm kê (`CountedQuantity`). Người dùng không nhập mức lệch: hệ thống tính lệch bằng số đếm trừ tồn lúc ghi |
| Tồn lúc bắt đầu đếm | Tồn hệ thống của sản phẩm (`StockCountLine.ExpectedStock`) tính ra tại ngày hệ thống lúc thêm dòng, lúc Lấy lại tồn hoặc lúc xác nhận tồn mới; chỉ đọc, có thể âm; dùng để hiện lệch dự kiến. Tồn lúc ghi tính lại dưới khoá; hai tồn khác nhau thì dòng báo Tồn đã đổi và hiện lại để xác nhận |
| Người thứ hai duyệt | Một người dùng khác người thao tác đầu duyệt hoặc từ chối việc cần kiểm soát hai người: đóng ca có chênh lệch vượt ngưỡng CF-05 (người duyệt khác chủ ca); khoản Chi tiền mặt vượt hạn mức CF-19 (người xác nhận khác người chi); phiếu kiểm kê có dòng lệch vượt CF-21 (người duyệt khác người lập). Chỉ áp khi khách sạn đã đặt ngưỡng; chưa đặt thì không bắt buộc. Đền bù không có người duyệt thứ hai (D32) |
| Thu công nợ đối tác | Ghi khoản đối tác trả công nợ (giao dịch Receivable, tức ghi công nợ đối tác) bằng phiếu thu `PartnerReceipt` không gắn đơn, phân bổ (`PartnerReceiptAllocation`) vào các giao dịch Receivable cũ nhất theo đơn, người dùng sửa được. Chỉ dùng dịch vụ Payment không tiền mặt. Công nợ còn lại của đối tác bằng tổng Receivable trừ tổng phiếu thu; tuổi nợ 0 đến 30, 31 đến 60, 61 đến 90, trên 90 ngày. Phiếu chỉ ghi thêm; ghi sai thì ghi phiếu đảo kèm lý do (XF-30, CMD-06, VW-20) |
| Hoàn tác Check-out | Đưa phòng-đơn đã Checkout về Checkin trong cùng ngày hệ thống (`StatusDateSystem` bằng ngày hệ thống), lý do bắt buộc, ghi nhật ký. Chặn khi phòng đã bị phòng-đơn khác giữ trong khoảng của phòng-đơn, hoặc khi đơn có bill nằm trong hoá đơn còn hiệu lực. Folio của phòng-đơn mở sổ lại. Hoàn tác sau khi rời sớm không khôi phục ngày trả đã cắt: muốn khách ở tiếp thì kéo dài ngày trả bằng sửa đơn (XF-21). Sau khi ngày đã đổi thì xử lý bằng điều chỉnh sau Check-out (XF-27, XF-10 bước 2, XF-22, GATE-12) |
| Gộp khách | Gộp hai hồ sơ khách trùng thành một: hồ sơ bị gộp được che như khi ẩn danh hoá và trỏ `MergedIntoId` tới hồ sơ giữ; đồng ý nhận thông báo lấy giá trị chặt nhất của mỗi kênh; lý do bắt buộc; không hoàn tác. Chặn khi một hồ sơ đang ở phòng-đơn Checkin hoặc có hồ sơ khai báo lưu trú ở trạng thái Sẵn sàng, Đã xuất hoặc Lỗi (XF-29, CMD-07, GATE-11) |
| Khách trong nước | Khách mang quốc tịch có cờ `Nationality.IsDomestic` true (MOD-01), khởi tạo true cho mã `VN` và `VNM`. Module khác nhận biết khách trong nước bằng cờ này qua VW-10, không dùng danh sách mã quốc tịch cố định; dùng để chọn hạn khai báo lưu trú (CF-04) |
| Rời sớm | Check-out của phòng-đơn đang Checkin thuê ngày khi ngày trả lớn hơn ngày hệ thống cộng 1. Hệ thống cắt ngày trả về ngày hệ thống cộng 1, giữ tối thiểu một đêm (không bao giờ cắt xuống 0 đêm) và đặt không còn hiệu lực các đêm bị cắt (`ReservationRoomPrice.IsEffective` false, không xoá dòng). Lý do rút ngày trả bắt buộc (hành động nhạy cảm). Đêm bị cắt đã có tiền phòng thì chặn Check-out và phải huỷ giao dịch tiền phòng đó trước. Phòng-đơn thuê giờ không có đêm để cắt nên không áp rời sớm. Ngày trả bằng ngày hệ thống hoặc ngày hệ thống cộng 1 là Check-out thường; ngày trả nhỏ hơn ngày hệ thống bị chặn (XF-10 bước 2, GAP-30) |
| Giờ ra đã dùng | Giờ ra mà MOD-08 đã dùng để tính tiền lưu, lưu ở `Transaction.ChargedToTime`; chỉ có ở giao dịch `ROOM_HOUR` và `EAL_OUT`. VW-06 công bố giờ ra đã dùng của phòng-đơn (giao dịch `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực mới nhất theo `UseReservationRoomId`, trống khi chưa có). Khi còn `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực, hộp thoại Check-out hiện giờ rời thực chỉ đọc bằng giờ này (VW-05, VW-06, XF-06, XF-10 bước 1, GAP-36) |
| Lô tự chia | Cách xử lý lô không thuộc một đơn khi tập chọn lớn hơn CF-10 dòng: không bị chặn mà tự chia thành nhiều lô tối đa CF-10 dòng, mỗi lô chạy theo lô con CF-11. Áp cho tính tiền phòng và ghi dịch vụ theo số phòng ở phạm vi khách sạn, cập nhật buồng phòng nhiều phòng, thao tác trên phòng của cấu hình khách sạn, ẩn danh hoá khách theo lô, sao chép danh mục sang khách sạn khác và nhập danh sách khách từ file. Trần CF-10 chỉ chặn (`ERR-LIMIT`) với lô thuộc một đơn chọn từ hộp thoại đơn, kể cả khi chọn tất cả theo bộ lọc (DC-13, DC-14, XF-26 bước 1, CF-10, CF-11) |
