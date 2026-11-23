---
part_of: MOD-10
file: 04_F05_danh-sach-ca-va-bao-cao-ban-giao-ca.md
kind: function
function: M10-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M10-F05 Danh sách ca và báo cáo bàn giao ca

#### Mục đích
Cho lễ tân, thu ngân, quản lý và kế toán xem danh sách ca của khách sạn và in báo cáo bàn giao ca: tiền mặt, nộp két và chi tiền mặt, tổng hợp theo phương thức thanh toán, chia theo ngày kinh doanh, kèm các lần sửa tiền đầu ca, số đếm lần đầu và số lần đếm lại.

#### Tác nhân và tiền điều kiện
Lễ tân; Thu ngân; Quản lý; Kế toán. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: đã đăng nhập qua core; khách sạn thuộc tập khách sạn được gán (INV-05).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M10-F05-VIEW | Bộ lọc Từ ngày, Đến ngày (theo giờ mở ca), Người dùng, Trạng thái (Tất cả, Chưa đóng, Đang mở, Chờ duyệt đóng, Đã đóng), Loại đóng (Tất cả, Thường, Cưỡng bức); phân trang (mặc định 50 dòng, tối đa 100 dòng mỗi trang); tiêu đề cột; dòng cảnh báo ca mở quá 24 giờ; nút Làm mới | Xem danh sách ca của khách sạn đang chọn; cột: Mã ca, Người dùng, Giờ mở, Giờ đóng, Trạng thái, Tiền đầu ca, Tiền kỳ vọng, Tiền đếm, Chênh lệch, Số lần đếm lại, Loại đóng, Người duyệt; ca chưa đóng thì ba cột Tiền kỳ vọng, Tiền đếm, Chênh lệch để trống với chính chủ ca (BR-M10-065) | Luôn hiện, chỉ đọc |
| M10-F05-VIEW_DETAIL | Nút Xem trên dòng | Mở báo cáo bàn giao ca của ca đã chọn | Luôn hiện trên mỗi dòng |
| M10-F05-PRINT | Nút In báo cáo bàn giao ca | In báo cáo bàn giao ca đang xem Có tuỳ chọn In kèm danh sách giao dịch của ca (BR-M10-096). | Chỉ hiện trong màn báo cáo bàn giao ca |
| - | Nút Đóng | Đóng màn báo cáo, về danh sách | Luôn hiện trong màn báo cáo |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `FromDate` | date | không | ngày đồng hồ UTC+7, lọc theo `OpenedAt`; xoá trống là không giới hạn đầu này; sai định dạng thì chặn "Ngày không hợp lệ."; bị bỏ qua khi Trạng thái là Chưa đóng, Đang mở hoặc Chờ duyệt đóng | 6 ngày trước ngày hiện tại | BR-M10-044 |
| `ToDate` | date | không | không nhỏ hơn `FromDate`, nhỏ hơn thì chặn "Đến ngày phải bằng hoặc sau Từ ngày."; xoá trống là không giới hạn đầu này; sai định dạng thì chặn "Ngày không hợp lệ."; bị bỏ qua khi Trạng thái là Chưa đóng, Đang mở hoặc Chờ duyệt đóng | ngày hiện tại | BR-M10-044 |
| `UserId` | int, mã người dùng của core | không | trống là mọi người dùng; danh sách chọn gồm người dùng của core được gán cho khách sạn đang chọn (khi core cung cấp) và mọi người dùng có ít nhất một ca ở khách sạn (đọc từ `Shift`), bỏ trùng (OQ-M10-030) | trống | BR-M10-050 |
| In kèm danh sách giao dịch | công tắc trên giao diện, không lưu | không | bật thì bản in thêm phụ lục bảng Giao dịch của ca (BR-M10-049); khoá với chủ ca của ca chưa đóng | tắt | BR-M10-096 |
| `Status` | tinyint | không | trống là tất cả; 0 Open; 1 Closed; 2 PendingClose; hoặc Chưa đóng (0 và 2), là đường dẫn xem đầy đủ của kiểm tra ca ở GATE-05; chọn Chưa đóng, Đang mở hoặc Chờ duyệt đóng thì `FromDate` và `ToDate` bị bỏ qua (BR-M10-044) | trống | BR-M10-003, BR-M10-083 |
| `CloseKind` | tinyint | không | trống là tất cả; 0 Normal; 1 Forced | trống | BR-M10-044 |
| `ShiftId` | int | có | mã ca của khách sạn đang chọn | dòng đã chọn | BR-M10-001 |
| `HotelName` | nvarchar | có, chỉ hiển thị | `Hotel.Name` đọc qua VW-07 | theo khách sạn | BR-M10-045 |
| `UserName` | nvarchar | có, chỉ hiển thị | tên chủ ca do core cung cấp theo `UserId` | theo ca | BR-M10-045 |
| `OpenedAt`, `ClosedAt` | datetime2 | có; `ClosedAt` trống khi ca chưa đóng | giờ Việt Nam UTC+7 | theo ca | BR-M10-006 |
| `OpeningCash`, `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash` | decimal(15,2) | có | theo BR-M10-009 và BR-M10-010; ca Closed dùng `ExpectedCash` đã lưu | theo ca | BR-M10-048, BR-M10-065 |
| `CountedCash`, `Difference`, `DifferenceReason` | decimal(15,2), decimal(15,2), nvarchar(500) | không | trống khi ca chưa đóng | theo ca | BR-M10-048, BR-M10-065 |
| `FirstCountedCash`, `RecountCount` | decimal(15,2), int | không | trống khi ca chưa đóng và chưa có lần Xem chênh lệch; `FirstCountedCash` để trống với chính chủ ca của ca chưa đóng (BR-M10-065), `RecountCount` luôn hiện | theo ca | BR-M10-045, BR-M10-073 |
| `CloseKind`, `ClosedByUserId`, `ApprovedByUserId`, `ForceReason` | tinyint, int, int, nvarchar(500) | không | trống khi ca chưa đóng | theo ca | BR-M10-045 |
| Bảng Tổng hợp theo phương thức | bảng, tính ra, không lưu | có | cột: Phương thức, Tiền mặt, Số giao dịch thu, Tổng thu, Số giao dịch chi, Tổng chi, Thu trừ chi; dòng `HasRealCash` bằng 0 hiện thành một dòng riêng "Sửa sổ" ngoài hàng tổng (BR-M10-046) | tính khi mở báo cáo | BR-M10-046 |
| Bảng Theo ngày kinh doanh | bảng, tính ra, không lưu | có | cột: Ngày, Thu tiền mặt, Chi tiền mặt, Sửa sổ, Thu không tiền mặt, Chi không tiền mặt | tính khi mở báo cáo | BR-M10-047 |
| Bảng Mốc đóng ngày trong ca | bảng, đọc từ `ShiftDayCut` | không | cột: Ngày kinh doanh, Thời điểm, Người đóng ngày | tính khi mở báo cáo | BR-M10-047 |
| Bảng Nộp két và chi tiền mặt | bảng, đọc từ `ShiftCashMovement`, in thành phần 5a Nộp két và phần 5b Chi tiền mặt | không | cột: Giờ ghi, Loại, Số tiền, Lý do, Trạng thái (Hiệu lực, Đã huỷ), Lý do huỷ, Trạng thái xác nhận (trống, Chờ xác nhận, Đã xác nhận, Bị từ chối), Người xác nhận, Ghi chú xác nhận | tính khi mở báo cáo | BR-M10-045, BR-M10-079, BR-M10-080 |
| Bảng Sửa tiền đầu ca | bảng, đọc từ `ShiftOpeningEdit`, in thành phần 5c | không | cột: Giờ sửa, Người sửa, Số cũ, Số mới, Lý do; sắp theo giờ sửa tăng dần | tính khi mở báo cáo | BR-M10-024, BR-M10-045 |
| Bảng Giao dịch của ca | bảng, đọc từ VW-05, phân trang, chỉ hiện trên màn hình | có | cột: Mã giao dịch, Giờ ghi, Ngày kinh doanh, Mã đơn, Phương thức, Mã tham chiếu (`PaymentRef`), Tiền mặt, Số tiền, Loại, Người ghi | tính khi mở báo cáo | BR-M10-049, BR-M10-072 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-004, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-008, BR-M10-009, BR-M10-010, BR-M10-011, BR-M10-012, BR-M10-013, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-064, BR-M10-065, BR-M10-072, BR-M10-091, BR-M10-103.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M10-044 | PHẢI | Danh sách mặc định lọc 7 ngày gần nhất theo `OpenedAt` (`FromDate` là 6 ngày trước ngày đồng hồ hiện tại, `ToDate` là ngày hiện tại), mọi người dùng, mọi trạng thái, sắp theo `OpenedAt` giảm dần, 50 dòng mỗi trang (DC-14, BR-M10-072). Khi bộ lọc Trạng thái là Chưa đóng, Đang mở hoặc Chờ duyệt đóng thì `FromDate` và `ToDate` bị bỏ qua: danh sách gồm mọi ca chưa đóng của khách sạn bất kể ngày mở, để ca quên đóng quá 7 ngày vẫn hiện. Xoá trống `FromDate` hoặc `ToDate` là không giới hạn đầu đó; ngày sai định dạng bị từ chối "Ngày không hợp lệ.". OQ-M10-011 đã đóng; số dòng mỗi trang đổi từ 20 sang 50 theo DC-14 của hợp đồng (OQ-M10-023 đã đóng). | điều phối viên chốt 2026-11-14; DC-14 |
| BR-M10-045 | PHẢI | Báo cáo bàn giao ca gồm sáu khối theo thứ tự: (1) tiêu đề, tên khách sạn, mã ca, chủ ca, giờ mở, giờ đóng, loại đóng; (2) tiền mặt: đầu ca lúc mở, số bàn giao `SuggestedOpeningCash` và số lệch (tiền đầu ca lúc mở trừ số bàn giao) kèm lý do khác số bàn giao `OpeningReason` khi có (BR-M10-104), tổng thu, tổng chi, nộp két, chi tiền mặt, kỳ vọng, đếm thực tế, số đếm lần đầu kèm thời điểm đếm (`FirstCountedAt`), số lần đếm lại, chênh lệch, lý do chênh lệch, người duyệt hoặc người đóng cưỡng bức kèm lý do; (3) tổng hợp theo phương thức thanh toán; (4) theo ngày kinh doanh kèm mốc đóng ngày; (5) bốn phần in riêng: 5a Nộp két (từng khoản kèm người nhận khi có, khoản đã huỷ kèm lý do huỷ, khoản ghi sau lần đếm đầu mang nhãn "Ghi sau lần đếm đầu"), 5b Chi tiền mặt (từng khoản kèm trạng thái xác nhận, người xác nhận hoặc từ chối và ghi chú; khoản Bị từ chối nêu riêng và không nằm trong tổng chi, khoản ghi sau lần đếm đầu mang nhãn "Ghi sau lần đếm đầu"), 5c Sửa tiền đầu ca (từng lần: giờ sửa, người sửa, số cũ, số mới, lý do; lấy từ `ShiftOpeningEdit`, lần sửa ghi sau lần đếm đầu mang nhãn "Ghi sau lần đếm đầu"), 5d giao dịch đảo dấu tiền mặt (`IsCash` true và `ReferentType` 1 hoặc 2, BR-M10-091; đảo dấu không tiền mặt không vào khối này): số giao dịch và tổng tiền của đảo dấu có tiền thật (`HasRealCash` bằng 1, đã vào tiền kỳ vọng) và danh sách "Sửa sổ" của đảo dấu không có tiền thật (`HasRealCash` bằng 0, không vào tiền kỳ vọng) kèm mã giao dịch, số tiền, giờ, người thực hiện và lý do (BR-M10-091); (6) khối chữ ký gồm Người giao ca (in sẵn tên chủ ca), Người nhận ca (để trống cho ký tay, hệ thống không ghi người nhận) và Quản lý; khi người dùng chọn In kèm danh sách giao dịch thì in thêm phụ lục (BR-M10-096). Nhãn "Ghi sau lần đếm đầu" và "Huỷ sau lần đếm đầu" ở 5a, 5b, 5c theo BR-M10-094. OQ-M10-012 đã đóng. | XF-12 bước 5; GAP-03; M14 mục 1 điểm 1; M2-09 |
| BR-M10-046 | PHẢI | Bảng tổng hợp theo phương thức có một dòng cho mỗi dịch vụ thanh toán có giao dịch trong ca (nhóm theo `ServiceId`; tên phương thức là tên dịch vụ `ServiceName` đã chép vào giao dịch, đọc qua VW-05, OQ-M10-006 đã đóng); `IsCash` true hiện Tiền mặt là "có". Giao dịch thu có `Total` âm, giao dịch chi có `Total` dương (DC-09); giao dịch đảo dấu tính theo dấu của chính nó. Dòng không tiền mặt hiển thị nhưng KHÔNG vào `ExpectedCash`. Hàng tổng của các dòng tiền mặt khớp `TotalCashIn` và `TotalCashOut`. Dòng `HasRealCash` bằng 0 (BR-M10-091) KHÔNG vào các cột Thu, Chi, Thu trừ chi của dòng dịch vụ và hàng tổng tiền mặt: chúng hiện thành một dòng riêng "Sửa sổ (không có tiền mặt thật)" nằm ngoài hàng tổng, có số giao dịch và tổng, nên cột Tổng chi của hàng tổng bằng `TotalCashOut` ở khối 2 và bản in không có hai số chi tiền mặt khác nhau (hợp đồng 0.4.43, D91). Với chủ ca của ca chưa đóng, các cột Thu, Chi, Thu trừ chi của dòng tiền mặt, hàng tổng tiền mặt và dòng Sửa sổ bị ẩn cho tới khi ca Closed (BR-M10-065). Nguồn đọc (VW-05 dạng gom theo `ShiftId` có khoá nhóm `ServiceId` tuỳ chọn, từ hợp đồng 0.4.44): MOD-10 tính bảng này từ dạng danh sách của VW-05 ở bước 6 của LF-M10-01 (từng trang tối đa 100 dòng, truyền cùng `ReadMark` ở mọi trang, cùng mốc với lần đọc dạng gom ở bước 2), rồi cộng dồn theo `ServiceId`, theo dấu của `Total` và theo `HasRealCash`; MOD-10 không dùng khoá nhóm `ServiceId` của dạng gom vì bảng cần số giao dịch thu và số giao dịch chi riêng, còn dạng gom chỉ trả hai tổng tách dấu và một số dòng chung của nhóm. | GAP-03; DC-05; DC-09; BR-M10-009 |
| BR-M10-047 | PHẢI | Bảng theo ngày kinh doanh nhóm giao dịch của ca theo `DateSystem`; tổng các nhóm bằng tổng giao dịch của ca (khoản nộp két và chi tiền mặt hiện ở khối riêng, không vào bảng này). Mốc đóng ngày là dòng `ShiftDayCut` loại Close có `CutAt` nằm trong khoảng từ `OpenedAt` đến `ClosedAt` (ca chưa đóng: đến giờ hiện tại) và chưa có dòng Reopen với `NightAuditLogId` lớn hơn liền sau nó; mốc hiện giữa các nhóm ngày dưới dạng "Ngày [ngày] được đóng lúc [giờ] bởi [người]". Giao dịch `HasRealCash` bằng 0 hiện ở cột riêng "Sửa sổ" và không vào hai cột Thu tiền mặt, Chi tiền mặt (BR-M10-091). Với chủ ca của ca chưa đóng, cột tiền của giao dịch tiền mặt bị ẩn cho tới khi ca Closed (BR-M10-065). | XF-12; XF-13 bước 6; GAP-28; BR-M10-013 |
| BR-M10-048 | PHẢI | Ca Closed: báo cáo dùng `ExpectedCash`, `CountedCash`, `Difference`, `FirstCountedCash`, `RecountCount` đã lưu; số theo phương thức và theo ngày tính từ VW-05 nên giống nhau ở mọi lần xem và lần in (ca Closed không nhận thêm giao dịch; khoản huỷ về sau nằm ở ca của người huỷ, BR-M10-012). Ca chưa đóng: bản tạm, tiêu đề ghi "Bản tạm, ca chưa đóng", số tính tại lúc xem; với chính chủ ca các số kỳ vọng, đếm và chênh lệch để trống (BR-M10-065). Phạm vi ẩn đầy đủ với chủ ca của ca chưa đóng theo BR-M10-065, gồm bảng tổng hợp theo phương thức, bảng theo ngày kinh doanh và bảng Giao dịch của ca. | INV-18; XF-12 bước 5 |
| BR-M10-049 | PHẢI | Bảng Giao dịch của ca liệt kê mọi giao dịch có `ShiftId` bằng mã ca, sắp theo `CreatedDate` tăng dần, chỉ đọc, phân trang ở máy chủ theo DC-14 (mặc định 50 dòng, tối đa 100; BR-M10-072) và chỉ hiện trên màn hình, KHÔNG nằm trong bản in sáu khối trừ khi người dùng chọn In kèm danh sách giao dịch (BR-M10-096); với chủ ca của ca chưa đóng, cột tiền của giao dịch tiền mặt bị ẩn cho tới khi ca Closed (BR-M10-065). Cột Loại: Thanh toán, Đặt cọc, Hoàn tiền, Công nợ đối tác theo `PaymentKind`; "Đảo dấu do huỷ" khi `ReferentType` bằng 1; "Đảo dấu (điều chỉnh)" khi `ReferentType` bằng 2; dòng `HasRealCash` bằng 0 mang thêm nhãn "Sửa sổ"; cột Mã đơn hiện `ReservationId` vì MOD-10 không đọc VW-04; cột Mã tham chiếu hiện `PaymentRef` của giao dịch (trống nếu không có) để đối chiếu chuyển khoản và máy POS. | VW-05; DC-09; DC-14; S2-35; M5-26 |
| BR-M10-050 | PHẢI | Mọi người dùng vào được chức năng đều xem được ca của mọi người dùng trong khách sạn đang chọn (luồng phẳng, D12); hạn chế xem theo người do core cấu hình sau. Danh sách chọn ở bộ lọc Người dùng gồm người dùng của core được gán cho khách sạn (khi core cung cấp) và mọi người dùng có ít nhất một ca ở khách sạn (đọc từ `Shift`), bỏ trùng, nên người đã rời khách sạn vẫn lọc được ca cũ [CẦN XÁC NHẬN: OQ-M10-030]. MOD-10 KHÔNG xuất file ở giai đoạn 1. | D12; XF-12 bước 5 |
| BR-M10-096 | PHẢI | In kèm danh sách giao dịch của ca (D89). Nút In có tuỳ chọn "In kèm danh sách giao dịch", mặc định tắt: bật thì sau sáu khối bản in thêm phụ lục là bảng Giao dịch của ca (BR-M10-049: loại, mã đơn, dịch vụ, số tiền, mã tham chiếu `PaymentRef`) để thu ngân đối chiếu phiếu POS và chuyển khoản trên giấy; phụ lục lấy từ VW-05 theo `ShiftId` với cùng `ReadMark` của lần xem, phân trang theo DC-14 khi dựng, và in hết các trang. Chủ ca của ca chưa đóng không chọn được tuỳ chọn này vì cột tiền của giao dịch tiền mặt luôn bị ẩn cho tới khi ca Closed (BR-M10-065). | XF-12 bước 5; DC-14; VW-05; D89 |
| BR-M10-100 | PHẢI | Cột Mã ca của danh sách ca (D89, ô Ca của báo cáo thanh toán của khách ở đợt 1 là ô nhập mã). Cột Mã ca (`ShiftId`) hiện ở mọi dòng của danh sách ca và ở tiêu đề báo cáo bàn giao ca, là số nguyên chọn và sao chép được; người dùng lấy mã ở đây rồi gõ vào ô Ca của báo cáo thanh toán của khách do MOD-15 làm chủ (ô Ca chỉ là ô nhập mã, không có danh sách chọn ca; MOD-15 không đọc danh sách ca của MOD-10). Cột không bị ẩn với chủ ca của ca chưa đóng vì mã ca không phải số tiền (BR-M10-065), có mặt dù bộ lọc đổi, và chỉ gồm ca của khách sạn đã chọn (BR-M10-001). | D89; BR-M10-044 |

#### Luồng
Áp dụng LF-M10-01 ở bước 4 của luồng xem báo cáo. Luồng xem danh sách và báo cáo:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Danh sách ca với khách sạn đã chọn | Hiện danh sách theo bộ lọc mặc định (BR-M10-044) |
| 2 | Người dùng | Đổi bộ lọc, đổi trang hoặc bấm tiêu đề cột | Danh sách tải lại; chỉ ca của khách sạn đang chọn (BR-M10-001) |
| 3 | Người dùng | Bấm Xem trên một dòng | Mở màn báo cáo bàn giao ca của ca đó |
| 4 | Hệ thống | Tính số liệu theo LF-M10-01; đọc `ShiftDayCut` để dựng mốc đóng ngày, `ShiftCashMovement` và `ShiftOpeningEdit` để dựng phần 5a, 5b, 5c | Ca chưa đóng: bản tạm; ca Closed: số đã lưu (BR-M10-047, BR-M10-048) |
| 5 | Hệ thống | Hiện sáu khối của báo cáo và bảng Giao dịch của ca | BR-M10-045, BR-M10-046, BR-M10-049 |
| 6 | Người dùng | Bấm In báo cáo bàn giao ca | Mở hộp thoại in của trình duyệt với bố cục sáu khối (BR-M10-045) |
| 7 | Người dùng | Bấm Đóng | Về danh sách |

#### Hậu điều kiện
Chức năng chỉ đọc: không dữ liệu nào đổi, không phát sự kiện, không giữ khoá ghi. Báo cáo của ca Closed cho cùng một bộ số ở mọi lần xem và in.

#### Nghiệm thu
AC-M10-031, AC-M10-032, AC-M10-033, AC-M10-034, AC-M10-035, AC-M10-036, AC-M10-037, AC-M10-064, AC-M10-065, AC-M10-082, AC-M10-085, AC-M10-086, AC-M10-105, AC-M10-106, AC-M10-115, AC-M10-114, AC-M10-120, AC-M10-129, AC-M10-130, AC-M10-131, AC-M10-132, AC-M10-143, AC-M10-145.

#### Nguồn
Hợp đồng luồng XF-12 bước 5, GAP-03 (báo cáo bàn giao ca tổng hợp theo phương thức thanh toán), GAP-28, VW-05, DC-05; `M14_VanHanhThucChien.md` mục 1 điểm 1 (in báo cáo bàn giao ca). Giao diện cũ (`UX_PhanTichManHinh.md`, bốn phần) không có màn hình ca hay từ khoá ca, tiền mặt, bàn giao: bố cục danh sách và báo cáo là thiết kế mới của người viết. Bản 0.4.0: báo cáo in riêng nộp két, chi tiền mặt, sửa tiền đầu ca, số đếm lần đầu và số lần đếm lại (phát hiện review M2-09), thêm cột `PaymentRef` (S2-35), phân trang theo DC-14 (M5-26). Bản 0.8 (hợp đồng 0.4.43, D91, đợt sửa R10): chủ ca chỉ thấy số ở màn Đóng ca (BR-M10-065); dòng Sửa sổ tách khỏi hàng tổng (BR-M10-046, BR-M10-047); số bàn giao và số lệch ở khối 2 (BR-M10-104); bỏ lọc ngày khi xem ca chưa đóng (BR-M10-044).

