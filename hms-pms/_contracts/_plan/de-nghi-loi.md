# Đề nghị cho lõi — gom từ 51 sổ nợ của PMS

Tệp này gom mọi việc PMS không tự làm được vì phải sửa ở khung dùng chung (`0.Core`). Dev dùng nó để lập phiếu ở lõi một lần, thay vì đọc 51 sổ. Phiên PMS không ghi vào lõi nên ở đây chỉ đề nghị, chưa có phiếu nào được tạo.

Đối chiếu ngày 2026-12-27 với lõi 7.3.0 (bản PMS đang ghim ở `core-version.json`) và mã lõi hiện tại. Quyết định: A-238 (10).

**Cách dùng**
- Mỗi nhóm có một số. Mục trong sổ module mang dấu `[→]` và chỉ ghi «chờ lõi: nhóm N».
- Lõi làm xong một nhóm: sửa dòng nhóm đó thành «lõi đã có từ bản …», rồi mở lại việc «PMS chuyển sang dùng» ở sổ của module chủ.
- Mức **chặn** = có việc nghiệp vụ không làm được hoặc có rủi ro mất dữ liệu / an ninh. **Nên có** = PMS đang chạy được bằng cách tự bù.
- Chữ gốc của từng mục nằm ở «Phụ lục» cuối tệp.

## Tóm tắt

| Nhóm | Lõi cần có | Mức | Tình trạng ở lõi (27/12/2026) |
|---|---|---|---|
| 1 | Hộp sự kiện gửi / nhận có thử lại | **chặn** | chưa có |
| 2 | Hàng đợi việc nền theo khách sạn | nên có | chưa có |
| 3 | Hàm khoá hàng dùng chung | nên có | **đã có từ 7.2.0**; còn thiếu phần chống gửi trùng lệnh đơn |
| 4 | Xuất Excel có đầu tệp, nhiều trang tính, CSV | nên có | chưa có |
| 5 | Danh sách người dùng theo đơn vị / khách sạn | **chặn** khi mở từ hai khách sạn trở lên | chưa có |
| 6 | Sổ đăng ký tham chiếu để đếm khi xoá danh mục | nên có | chưa có; PMS đã tự khoá bằng test (A-238) |
| 7 | Ô lọc chọn theo API nạp sẵn danh sách | nên có | có một phần (ô nhập đã có từ 7.2.3, ô lọc cột chưa) |
| 8 | Ô nhập và chân hộp thoại | nên có | có một phần (7.2.3 và 7.3.0) |
| 9 | Khung nhập Excel | nên có | có phần lớn (7.1.0, 7.2.0); còn trùng theo cặp cột |
| 10 | Thao tác hàng loạt | nên có | có phần lớn (7.2.0, 7.2.3); còn ba điểm nhỏ |
| 11 | An ninh | **chặn** (hai điểm) | gửi POST ở ô chọn **đã có từ 7.3.0**; phần còn lại chưa |
| 12 | Từ vựng `screens.yaml` và cổng kiểm | nên có | có một phần (7.2.0) |
| 13 | Báo ngược thư trả lại cho phần mềm | nên có | có một nửa: lõi nhận webhook nhưng không báo sang phần mềm |
| 14 | Hạ tầng, test, in ấn | nên có | chưa có |
| 15 | Bảng và danh sách | nên có | có một phần (7.2.3) |

## Việc của PMS vì lõi đã có

Các mục này không còn chờ lõi. Chúng nằm ở sổ của module chủ, mở đầu bằng «PMS chuyển sang dùng» hoặc «Lõi đã có».

| Lõi đã có | Từ bản | PMS cần đổi ở đâu | Sổ chủ |
|---|---|---|---|
| `RowLockExtensions.LockRowsAsync` (khoá chia sẻ / độc quyền, có thời hạn) | 7.2.0 | bốn tệp còn tự viết SQL khoá: `ShiftRepository`, `StockCountRepository`, `StockTransferRepository`, `TimeSystemRepository` (`*.Locks.cs`) | Stock |
| `AccentInsensitiveFilter` (tìm không dấu) | 7.2.0 | `Persistence/AccentInsensitiveSearch.cs` ở hai màn giá | TicketPriceForHour |
| `ct-select-for-api` gửi POST | 7.3.0 | ô «Khách cũ», ô tìm người đặt: số giấy tờ đang nằm trên URL (an ninh) | Reservation, Customer |
| `ct-checkbox [ariaLabel]` | 7.3.0 | ba chỗ đang dùng chữ ẩn `g-sr-only` | EInvoice |
| `g-dialog-header [canClose]` | có trong 7.3.0 | nút × vẫn đóng được hộp lúc đang lưu | Stock |
| Ô lọc: chọn nhiều theo API, mục trống, nhãn riêng cho đúng / sai | 7.2.0 | cột «Loại dịch vụ», «Khu vực», «Loại ghi chú», trạng thái mẫu và quy tắc thông báo | Service, Floor, AdvancedNote, NotificationTemplate, NotificationRule, MeasureUnit |
| `ct-select-for-api-multi` | có trong 7.3.0 | hộp Sản phẩm đang tự ghép ô chọn nhiều | Product |
| `cellTagChips` (gộp «+N») | 7.2.0 | cột «Dịch vụ liên kết» | Product |
| Dòng mở rộng của `g-simple-table` | 7.2.3 | dòng con sản phẩm ở báo cáo khách | GuestReport |
| Nhập Excel: mức cảnh báo riêng | 7.2.0 | hộp nhập Đối tác | Partner |
| Nhập Excel: `CellResolver` giữ kiểu số | 7.1.0 | hộp nhập Mức thuế phí | TaxAndServiceCharge |
| Hàng loạt: preset `SetValue`, khoá chống trùng băm cả giá trị | 7.2.0 | đổi thuế / phí nhiều dịch vụ; đổi loại phòng nhiều phòng | Service, Room |
| Hàng loạt: preset Bật / Tắt cho cột đúng-sai, hộp đếm-trước `count-confirm` | 7.2.0 | khai lại khi sinh lại các danh mục | BookingStatus, Warehouse, ComplaintCategory |

## Từng nhóm

### Nhóm 1 — Hộp sự kiện gửi / nhận có thử lại (A-55) · chặn
- **Lõi thiếu:** bảng gửi / nhận sự kiện ghi cùng giao dịch, tự thử lại, chống nhận trùng. Lõi hiện chỉ có hộp gửi riêng cho đăng xuất của SSO.
- **PMS đang tự bù:** `Application/Events/InProcessEventPublisher.cs` gọi bên nhận ngay trong tiến trình. Bên nhận lỗi thì chỉ ghi log rồi mất. Mốc chia ca bị hụt phải chèn bù bằng script (sổ Shift). Riêng kênh bán có hàng đợi riêng (A-211, A-212).
- **Mong lõi làm:** một hộp sự kiện dùng chung cho phần mềm: ghi cùng giao dịch, giao lại có giãn cách, khoá theo mã sự kiện, màn xem sự kiện chưa giao.
- **Hệ quả khi chưa có:** năm loại thông báo cho khách chưa có bên xử lý; hoá đơn và khai báo lưu trú không tự cập nhật khi đơn đổi; kiểm «còn sự kiện chưa giao» lúc Đóng ngày luôn đạt.
- **Sổ nguồn:** Folio (3), NightAudit (2), Shift, Housekeeping, Stock, Customer, Complaint, NotificationLog, NotificationRule, EInvoice, Declaration, TicketPriceEarlyLate, TicketPriceForDay, TicketPriceForHour.
- **Lựa chọn khác, không cần lõi:** dùng lại mẫu hàng đợi kênh bán của PMS cho nhóm mốc ca và nhóm thông báo khách (báo cáo K6-4). Cần dev chọn.

### Nhóm 2 — Hàng đợi việc nền theo khách sạn · nên có
- **Lõi thiếu:** nơi xếp một việc dài chạy nền kèm khách sạn, tiến độ, nút dừng. Lõi mới có sổ theo dõi tác vụ nền (`IBackgroundJobRegistry`, 7.0.0). Cũng chưa có «ngữ cảnh khách sạn» cho tác vụ không có người dùng.
- **PMS đang tự bù:** rà soát dữ liệu và lô buồng phòng chạy trong một lần gọi; tác vụ gửi thông báo dựng ngữ cảnh giả từ tài khoản dịch vụ.
- **Mong lõi làm:** xếp việc + đọc tiến độ + dừng, và một ngữ cảnh khách sạn chính thức cho tác vụ nền.
- **Sổ nguồn:** NightAudit, Housekeeping, NotificationLog.

### Nhóm 3 — Khoá hàng · lõi đã có từ 7.2.0
- Hàm khoá hàng dùng chung đã có; phần PMS chuyển sang dùng nằm ở sổ Stock.
- **Còn thiếu:** chống gửi trùng cho lệnh ĐƠN (khoá chống trùng của lõi chỉ có ở lệnh hàng loạt). PMS tự làm bằng bảng `CommandRequest` và `CommandRequestGuard.cs`. Mong lõi nhận mẫu này. Sổ nguồn: RoomBlock.

### Nhóm 4 — Xuất Excel có đầu tệp, nhiều trang tính, CSV · nên có
- **Lõi thiếu:** `IExportService.ExportRowsAsync` chỉ đổ một bảng; không có khối đầu (tên khách sạn, bộ lọc, giờ lấy số, người lập), không có trang tính thứ hai, không có CSV. Hàm còn tự ghi thêm một dòng nhật ký nên mỗi lần xuất có hai dòng.
- **PMS đang tự bù:** không bù; tệp xuất của các báo cáo và danh sách khách nộp công an thiếu tên khách sạn và người lập.
- **Mong lõi làm:** thêm tham số khối đầu, nhiều trang tính, định dạng CSV, và cờ tắt dòng nhật ký tự ghi.
- **Sổ nguồn:** OperationsReport, RevenueReport (2), GuestReport, NightAudit, Declaration.

### Nhóm 5 — Danh sách người dùng theo đơn vị / khách sạn · chặn khi có từ hai khách sạn
- **Lõi thiếu:** API cho phần mềm hỏi «ai đang làm ở đơn vị này» (kể cả người đã khoá, cho báo cáo). `UsersController` chỉ có tìm chung cho màn quản trị.
- **PMS đang tự bù:** đọc thẳng bảng người dùng của lõi, chỉ lọc «chưa khoá». Ô «Người phụ trách», «Nhân viên chăm sóc», «Người ghi» liệt kê người của mọi khách sạn, và chỉ trả 10–20 người đầu.
- **Mong lõi làm:** một API đọc người dùng theo đơn vị, có từ khoá, có phân trang, có cờ gồm người đã khoá.
- **Sổ nguồn:** Complaint, Customer (2), GuestReport.

### Nhóm 6 — Sổ đăng ký tham chiếu khi xoá danh mục (QP-5) · nên có
- **Lõi thiếu:** nơi khai «cột nào trỏ về danh mục nào» để tự đếm trước khi xoá.
- **PMS đang tự bù:** mỗi danh mục tự khai danh sách `ReferenceColumns`; từ 27/12/2026 có test `Architecture/CatalogReferenceColumnsTests.cs` đọc DDL và báo đỏ khi quên khai (A-238 (3)). Rủi ro đã được chặn nên các mục ở tám sổ danh mục đã đóng.
- **Mong lõi làm:** nhận mẫu này cho các phần mềm khác. Không gấp.

### Nhóm 7 — Ô lọc chọn theo API nạp sẵn danh sách · nên có
- **Lõi thiếu:** ô nhập đã có `loadInitial` (7.2.3) nhưng ô lọc ở đầu cột (`findSelectApi`, `g-cell-find`) không truyền xuống, nên mở ra rỗng tới khi gõ chữ. Ô lọc phụ thuộc hai ô khác cũng chưa có. Ở hàng lọc của bảng, ô chọn theo API vẽ theo cỡ ô form.
- **PMS đang tự bù:** tự nạp danh sách ở từng màn rồi dùng `find: { type: 'select', items }`; lớp `.pms-find-sm` cho cỡ ô.
- **Mong lõi làm:** cho `findSelectApi` nhận `loadInitial`; thêm vào từ vựng `screens.yaml`; cỡ ô lọc đúng.
- **Sổ nguồn:** Reservation (2), Housekeeping, Room, Folio, NotificationRule.

### Nhóm 8 — Ô nhập và chân hộp thoại · nên có
- **Lõi đã có:** lỗi của ô chọn tự hiện (7.3.0), `ct-money` khai bộ kiểm (7.2.3), `ct-choice-group` vẽ lỗi, `ct-radio-group` có dấu * (7.3.0), `g-dialog-footer [confirmData]` (7.2.0).
- **Lõi thiếu, gom theo chỗ sửa:**
  - Chân hộp `g-dialog-footer`: đổi nhãn nút «Lưu và thêm mới» (đầu hộp đã có `saveNewLabel`), chỗ đặt nút phụ trước nút chính, trả tiêu điểm về nút sau khi bấm «Quay lại».
  - `ct-select-for-api`: dải lỗi đè nhãn hàng dưới; cỡ `input-sm` cao 36px trong khi `ct-date` 32px; dòng «＋ Tạo mới», tự mở.
  - Ô chữ / ô số: câu bắt buộc riêng (`requiredWithMessage`) bị câu chung đè khi ô có `[required]`.
  - Ô tiền: biểu tượng lỗi đè chữ «đ» và đè số trong ô bảng hẹp; chưa đổi được câu từ chối theo ô.
  - `g-image-picker`: không vẽ lỗi máy chủ trả về.
  - Ô chọn nhiều `ct-select-for-storage`: chữ bị cắt mà không có chú thích khi rê chuột.
  - Nút chính bấm khi chỉ có lỗi cấp nhóm thì im lặng.
  - Nhỏ: lớp `.g-col-3`, icon cuối nút, `.icon-sm` bị đè, `ct-info` giữ xuống dòng, cảnh báo NG01354 ở `ct-textbox`.
- **PMS đang tự bù:** ghi chú giải thích trong hộp, độ rộng riêng, lớp riêng của module.
- **Sổ nguồn:** Stock (2), StockTransfer (3), NotificationRule (2), NotificationTemplate, NotificationSetting, Shift, TicketPriceForHour, Folio (2), Hotel, GuestReport, OperationsReport, RoomPlan, EInvoiceLog, Reservation (B51, B52).

### Nhóm 9 — Khung nhập Excel · nên có
- **Lõi thiếu:** `CatalogImportBase.WithDuplicateCheck` chỉ nhận một cột nên không bắt trùng theo cặp (Loại, Mức); và nhớ cả giá trị của dòng đã bị loại nên lượt «Kiểm tra» lệch lượt «Nhập».
- **PMS đang tự bù:** kiểm trùng hai cột ngay trong `BuildImportSpec` của Mức thuế phí.
- **Mong lõi làm:** nhận nhiều cột làm khoá trùng; bỏ dòng đã loại khỏi bộ nhớ trùng.
- **Sổ nguồn:** Partner, TaxAndServiceCharge.

### Nhóm 10 — Thao tác hàng loạt · nên có
- **Lõi thiếu:** (a) nhật ký từng trường theo từng dòng của lô; (b) bỏ theo dõi thực thể sau mỗi dòng, lô 5.000 dòng giữ hết trong bộ nhớ; (c) điểm kiểm trong giao dịch cho cả lô khi lô ghi từng dòng; (d) `runBulk` ở FE chưa có cờ bận.
- **PMS đang tự bù:** tự ghi nhật ký trong hàm lô của từng dịch vụ.
- **Sổ nguồn:** BookingStatus, Customer, NotificationTemplate, ComplaintCategory.

### Nhóm 11 — An ninh · chặn ở hai điểm đầu
- **Người dùng của khách sạn này đọc được dữ liệu khách sạn khác** khi sau này mở phân quyền theo khách sạn: hàm đọc chéo (`GetAllFromHotelAsync`) không kiểm vai trò ở khách sạn nguồn. Hôm nay chưa lộ vì mỗi vai trò gắn một khách sạn. Cần lõi cho hỏi «tài khoản này có vai trò ở đơn vị kia không». Sổ: PartnerGroup.
- **Chặn gọi địa chỉ nội bộ (`SsrfGuard`) chưa đủ:** phân giải tên miền hai lần, bỏ sót vài dạng IPv6 nhúng IPv4 và địa chỉ 168.63.129.16. PMS tự vá ở `EInvoiceTaxLookupAddressRules` và `EInvoiceTaxLookupHttp`. Sổ: EInvoice.
- **Hai lần đăng nhập cùng tài khoản gần như cùng lúc thì một lần báo lỗi** (SSO, `AccountService.LoginAsync`). Chưa kiểm lại với bản 7.3.0. Sổ: EInvoice.
- **Giới hạn số lần gọi theo tài khoản khoảng 20 lần / phút** chưa có mức riêng; «Tra cứu mã số thuế» đang dùng mức 30. Sổ: EInvoice.
- **Kiểm quyền theo mã ngay trong dịch vụ** (để ẩn vài cột khi thiếu quyền). Sổ: Folio.

### Nhóm 12 — Từ vựng `screens.yaml` và cổng kiểm · nên có
- **Lõi thiếu khi khai màn:** loại màn cho trang thao tác nhiều khối; dải trạng thái trong màn phân tích; nhóm con trong một form; ô ảnh; ghi chú dưới ô; khoá ô theo dữ liệu dòng; cỡ hộp theo loại; cột ẩn mặc định; bảng con có ô nhập; hàng tab thay tiêu đề; hai controller trong một bộ đặc tả; mã lỗi của module; sắp danh mục theo tên tiếng Việt.
- **Lõi thiếu ở cổng kiểm:** lớp nền các gate chuẩn cho phần mềm vệ tinh (phân quyền controller, độ dài cột, bí mật mã hoá…); vài cổng báo nhầm (chip trạng thái C38, `g-table`, radio, dấu mũi tên trong lệnh).
- **PMS đang tự bù:** khai tạm loại gần nhất kèm ghi chú. Sinh lại màn từ đặc tả sẽ mất phần làm tay.
- **Sổ nguồn:** Shift, OperationsReport, DeclarationSetting, Hotel, GuestClass (2), MeasureUnit, EInvoiceProvider (2), StockCount (3), Stock, Complaint, PartnerGroup, Service (3), ServiceType, RoomPlan (2), Warehouse, Floor, AdvancedNote.

### Nhóm 13 — Báo ngược thư trả lại · nên có
- **Lõi có một nửa:** `SendGridWebhookService` (7.0.0) nhận thư trả lại và ghi vào bảng gửi tin của lõi, nhưng không báo sang phần mềm.
- **PMS đang tự bù:** không; nhật ký gửi vẫn hiện «Đã gửi» dù khách không nhận được.
- **Mong lõi làm:** một điểm nối cho phần mềm nhận kết quả theo mã tin của nhà cung cấp.
- **Sổ nguồn:** NotificationLog.

### Nhóm 14 — Hạ tầng, test, in ấn · nên có
- **Cơ sở dữ liệu:** `ITransactionExecutor` chưa có chế độ chạy lại khi bế tắc khoá (PMS có `Application/DeadlockRetry.cs`); bộ đệm phân tán chưa có «đặt nếu chưa có»; khoá lạc quan theo giờ sửa (`CatalogEditStamp.cs`) mới ở PMS.
- **Giao diện:** lỗi máy chủ 500 luôn đưa cả ứng dụng sang trang lỗi, kể cả khi màn xin tự xử lý (`error.interceptor.ts`); menu trái tính lại quyền ở mỗi lượt vẽ (đo 90 lần gọi, khoảng 2,3 ms mỗi lượt); hộp chặn xoá không nhận danh sách bảng đang dùng; chưa phân biệt «chưa đăng ký chức năng» với «thiếu quyền».
- **In và chữ:** kiểu in dùng chung (`@media print`); số tiền bằng chữ.
- **Test:** `HttpContextStub` dùng chung một ngữ cảnh nên test chạy song song có lúc đỏ; trợ giúp test SQL Server thật đang để `internal`.
- **Sổ nguồn:** TicketPriceEarlyLate, TicketPriceForHour, NightAudit, GuestClass, Housekeeping, OperationsReport, RoomType, Warehouse, Customer (2), Folio, EInvoice, StockTransfer.

### Nhóm 15 — Bảng và danh sách · nên có
- **Lõi thiếu:** `searchPage()` coi phong bì lỗi hệ thống (HTTP 200, `status: false`, `errorCode` 2) là danh sách rỗng nên màn ghi «Chưa có …» khi máy chủ lỗi; chân bảng nhiều dòng và vẫn hiện khi bảng rỗng; cột ẩn cho `g-simple-table`; ô hai dòng; nút trên dòng có trạng thái khoá; cột chữ không khai độ rộng bị ép gần 0; vạch hở 1px giữa hai cột ghim phải; hai thanh cuộn chồng nhau trong hộp; «Bộ lọc nâng cao» cho danh sách trong hộp; lớp «hàng lọc xuất sổ» dùng chung; vào trang bằng đường dẫn có tham số thì «trang sau» về trang 1 (suy từ mã, chưa chạy thử).
- **PMS đang tự bù:** `features/shared/list-load-error.interceptor.ts` đổi lỗi hệ thống của lượt nạp danh sách thành lỗi (A-245); `features/main/report-filter/report-filter.scss` cho ba báo cáo; độ rộng cột riêng; ô vẽ tay bằng `[content]`.
- **Sổ nguồn:** Folio, RevenueReport (2), OperationsReport, GuestReport (2), Reservation, Partner (3), NotificationTemplate, EInvoice, Customer, Shift, Declaration.

## Phụ lục — chữ gốc của từng mục

Chép nguyên văn từ sổ nợ của module trước khi thay bằng dòng trỏ (27/12/2026). Mục đã chuyển thành việc của PMS không nằm ở đây.

### Nhóm 1

- **Complaint:** EV-15 — phát sự kiện «khiếu nại được ghi nhận» qua outbox của lõi khi A-55 xong (R-13-01-16) · LÕI · BE
- **Customer:** **EV-29 qua outbox** (A-55) — LÕI — BE: hiện phát đồng bộ qua `IEventPublisher`, chưa có bên nhận.
- **Declaration:** Nối bên nhận EV-03 (`ReservationRoomCheckedInEvent`), EV-19 (`ReservationGuestChangedEvent`), EV-29 (`CustomerIdentityChangedEvent`), EV-04/08/20/25/27/28 qua `DeclarationRefresher` khi có outbox / inbox của lõi (A-55) hoặc khi dev chốt cho chạy đồng bộ có cô lập lỗi (decisions #9); EV-25 cần thêm nhánh `CheckinRevertedAt` + tiền tố «Cần huỷ khai báo; » (R-07-01-31, 32) · VIBE · BE. — 2026-12-13 dev chốt CHƯA nối lúc này (decisions #9).
- **EInvoice:** Nối hộp sự kiện lõi (A-55): cài `IEInvoiceEventHandler` (EV-11 R-09-01-41, EV-24 R-09-01-42, EV-30 R-09-01-44, phong bì thiếu mã R-09-01-45) và thay `NoOpEInvoiceIssuedPublisher` bằng outbox (EV-12 R-09-02-16) · VIBE · BE
- **Folio:** EV-05 (RoomPlan #29, trừ kho #38) và EV-06 (huỷ trả kho): phát ĐỒNG BỘ trong cùng giao dịch khi có bên nhận; EV-26 (lô) khi có hộp sự kiện lõi (A-55) · VIBE · BE
- **Folio:** EV-07 (chuyển trang / Folio) khi có bên nhận / hộp sự kiện lõi (A-55) · VIBE · BE
- **Folio:** EV-26 (lô kết thúc) và EV-05 tới MOD-12 ngoài điểm nối kho K59 chưa phát (chờ A-55); GATE-09 phần hoá đơn MOD-09 (BILL_TRONG_HOA_DON) chờ #34 · VIBE · BE
- **Housekeeping:** EV-10 không đồng bộ + `EventInbox` khoá `EventId` khi lõi có outbox (A-55) — hiện chạy đồng bộ trong TX-08 (decisions #7) · LÕI · BE
- **NightAudit:** [waiting A-55] EV-10 / EV-11 phát SAU commit (A-123(1)); bên nhận lỗi (vd `HousekeepingDayClosedHandler` #30) chỉ ghi log — CHƯA thử lại / chống trùng; EV-23 chưa chống trùng theo (khách sạn, ngày, mã). Làm khi có outbox lõi A-55 · LÕI / VIBE. [2026-12-23, gộp 7 mục sửa thẳng #1: phát SAU commit nay dùng `CancellationToken.None` (đóng tab / huỷ yêu cầu sau commit KHÔNG còn làm mất EV-10 / EV-11; test `NightAuditPublishAfterCommitTests`); thử lại / chống trùng vẫn chờ outbox A-55]
- **NightAudit:** NA-33 thật (đếm sự kiện chưa giao DC-18) khi có outbox lõi (A-55) — hiện trả Đạt vì bộ phát đồng bộ (decisions #21) · LÕI.
- **NotificationLog:** Hộp sự kiện lõi (A-55): thay `NotificationEventScope` đồng bộ bằng inbox — giao lại khi lỗi (R-14-04-29) · LÕI · BE
- **NotificationRule:** Đợt 2: xử lý sự kiện R-14-02-31…71 (người nhận, đồng ý, vùng đệm `NotificationBatchItem`, gộp lô) — VIBE · BE · HOÃN (A-102), chờ #28, #34, #45 và hộp sự kiện của lõi (A-55).
- **Shift:** `EventId` thật + thử lại / hộp nhận khi lõi có outbox (A-55): thay mã tất định `EV-10|EV-11:{HotelId}:{NightAuditLogId}` (#23). **Xử lý vận hành tới khi có outbox** — khi bên nhận ghi mốc THẤT BẠI (log Error «Ca nhận mốc đóng ngày: sự kiện {EventId} lỗi khi ghi ShiftDayCut», hoặc `EVENT_ENVELOPE_INVALID` / `HOTEL_MISMATCH`): (1) lấy `EventId` trong log ⇒ suy ra loại (EV-10 = Close 0, EV-11 = Reopen 1), `HotelId`, `NightAuditLogId`; (2) đọc dòng `NightAuditLog` cùng Id để có `Date` (= `BusinessDate`), `CreatedDate` (= `CutAt`), `UserId` (= `CutByUserId`); (3) chèn BÙ đúng MỘT dòng `ShiftDayCut` (`EventId` y hệt log, `CreatedDate` = giờ chèn) bằng script có `@DryRun` do điều phối chạy — hai chỉ mục duy nhất chặn chèn trùng nên chạy lại an toàn; (4) chưa chèn bù thì báo cáo bàn giao thiếu mốc đó, và Mở lại ngày có thể nhận `CA_CHUA_NHAN_SU_KIEN` (Cảnh báo khi khách sạn chưa có mốc nào — A-126; Chặn khi mốc mới nhất là Reopen — #27) · LÕI + VẬN HÀNH · BE / SQL
- **Stock:** Khi outbox / inbox của lõi có (A-55): đổi điểm nối `IFolioStockSink` sang EV-05 / EV-06 thật (quy tắc R-12-05-4…19 không đổi) · VIBE · BE.
- **TicketPriceEarlyLate:** EV-22 chờ outbox của lõi (A-55) · SPEC · BE
- **TicketPriceForDay:** EV-22 chuyển sang outbox của lõi khi A-55 xong — BE.
- **TicketPriceForHour:** EV-22 chờ outbox của lõi (A-55) · SPEC · BE

### Nhóm 2

- **Housekeeping:** Lô chạy nền + thăm dò tiến độ (thanh «Đã xử lý X/Y · lô a/b» thật) khi lõi có hàng đợi việc nền cho DC-13 (decisions #6) · LÕI · BE+FE
- **NightAudit:** (decisions #31) Rà soát chạy nền + tiến độ + Dừng (R-11-06-23, 26) khi lõi có hàng đợi việc nền theo khách sạn — hiện chạy đồng bộ trong request · LÕI / VIBE.
- **NotificationLog:** Job nền cần «ngữ cảnh khách sạn hệ thống» ở H1 (thay tài khoản dịch vụ dựng HttpContext) · LÕI/H1 · BE

### Nhóm 3

- **RoomBlock:** [lõi] Không có cơ chế chống gửi trùng cho lệnh đơn lẻ (chỉ `BatchActionRequest.IdempotencyKey`) — module tự làm bằng `CommandRequest`; nếu lõi bổ sung sau thì chuyển sang lõi — LÕI.

### Nhóm 4

- **Declaration:** Khối đầu tệp Excel F-07-07 (tên / địa chỉ / MST khách sạn, tiêu đề, người lập, chữ ký — R-07-07-28): `IExportService.ExportRowsAsync` của lõi chỉ đổ bảng; cần mẫu `export.xlsx` vẽ sẵn hoặc lõi hỗ trợ khối đầu · LÕI · BE.
- **GuestReport:** Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính — decisions #17 · LÕI · BE
- **NightAudit:** (decisions #33) Xuất CSV của Rà soát (R-11-06-30) — `IExportService` của lõi chỉ Excel · LÕI.
- **OperationsReport:** Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính (F-15-12 cần trang «Điều chỉnh kiểm kê» — R-15-12-34) — decisions #16 · LÕI · BE
- **RevenueReport:** Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính (F-15-08 R-15-08-30) — decisions #10 · LÕI · BE
- **RevenueReport:** Lõi: `ExportRowsAsync` tự ghi thêm một dòng nhật ký «Kết xuất dữ liệu» ⇒ mỗi lần Xuất có HAI dòng (PMS + lõi) trong khi R-15-01-39 nói MỘT dòng · LÕI · BE

### Nhóm 5

- **Complaint:** SearchAssignees trả MỌI người dùng SSO chưa khoá (luồng phẳng giai đoạn 1, decisions #16) — giới hạn theo khách sạn khi bật phân quyền (cần API người dùng theo đơn vị của lõi, CO-4) · LÕI · BE (review #41 mục 9)
- **Customer:** **Tra tên người dùng** (ô «Nhân viên chăm sóc», người đổi đồng ý, `SearchCareStaff`) — BE: đọc bảng người dùng của lõi, chỉ lọc «chưa khoá», chưa giới hạn theo đơn vị của khách sạn.
- **Customer:** (2026-12-24, dev chốt review UX) **Cần BE / lõi — chưa làm:** ô lọc cột «Nhân viên chăm sóc» (`findSelectApi` + `SearchCareStaff`) mở ra rỗng: máy chủ chỉ trả tối đa 10 người dùng chưa khoá THEO TỪ KHOÁ, không theo khách sạn, không có danh sách đầy đủ ⇒ chưa nạp sẵn được; cần API «danh sách nhân viên của khách sạn» (hoặc `SearchCareStaff` trả đủ khi từ khoá trống) rồi đổi sang ô lọc nạp sẵn · BE + FE
- **GuestReport:** Lõi / OQ-M15-046: danh sách người dùng của khách sạn cho ô Người ghi F-15-17 (kể cả người đã khoá) — BE chỉ nhận `CreatedUserIds` · LÕI · FE

### Nhóm 7

- **Folio:** (S7) Cột lọc «Đối tác» của danh sách đơn: nạp sẵn danh sách thì phải có API trả TOÀN BỘ đối tác của khách sạn; `SearchPartners` chỉ trả ≤ 20 (`MaxLookupItems`), `RevenueReport.GetPartners` thuộc module khác (quyền khác) ⇒ giữ `findSelectApi` · cần BE (API liệt kê đối tác dùng chung) hoặc lõi · FE
- **Housekeeping:** 2026-12-11 (decisions #25) Đề xuất phiếu lõi (chờ dev): ô lọc cột và «Bộ lọc nâng cao» với `find: select-api` không truyền `loadInitial` nên mở ra chỉ có «Tất cả» tới khi gõ ≥ 2 ký tự; module đang tránh bằng danh sách nạp sẵn.
- **Reservation:** **B100** `framework` (đề xuất lõi, chưa có phiếu): `findSelectApi` thiếu `loadInitial` ⇒ ô lọc cột «Đối tác» mở ra rỗng (cột «Nhóm đối tác» đã nạp sẵn bằng `find: { type: 'select', items }`); `SearchPartnerGroups` trả tối đa 20 nhóm — nhiều hơn cần ô tìm · LÕI
- **Reservation:** **B84** Chưa có phiếu (chờ dev gật): `ct-select-for-api` / `-multi` của lõi không có chế độ ô lọc ⇒ ở hàng lọc bảng vẽ cỡ ô form, mũi tên ▼ thay phễu. App đang đỡ bằng `.g-fields-sm` + `.pms-find-sm` (chỉ danh sách đơn; danh sách Folio, Phòng, Tầng… còn lệch). Lõi sửa xong thì xoá `.pms-find-sm`. (#135) · LÕI
- **Room:** **[LÕI — đề xuất, không tự vá] `screens.yaml` chưa biểu diễn được ô lọc «chọn từ danh sách nạp sẵn qua API» (`find: select` bắt buộc `key` categoryData — screens-check C14)** — LÕI — LÕI — Đang khai `find: select-api` + ghi chú; FE tự nạp sẵn. Hỏi lõi thêm kiểu `find: select` có `apiUrl` nạp sẵn.

### Nhóm 8

- **EInvoiceLog:** LÕI (đề xuất, đợt 5): `/e-invoice-log/locks` báo cảnh báo console NG01354 (`ct-textbox` dùng `ngModel` không có tên form) — lỗi ở control lõi, PMS chưa vá.
- **Folio:** (2026-12-08) Sau «Lưu & đóng» → câu xác nhận → «Quay lại», tiêu điểm rơi ra `body` (chân hộp của lõi khoá nút đang giữ tiêu điểm trong lúc hỏi) · LÕI (chưa mở phiếu — chờ dev) · FE
- **Folio:** (2026-12-10, #62) ĐỀ XUẤT phiếu lõi, CHƯA mở, chờ dev: lớp `.g-col-3`; `g-button` có icon cuối / mũi tên menu; `.icon-sm` bị `.mat-icon` đè (hộp 24 × 24, giả thuyết chưa thử). Có rồi thì bỏ `.fo-pc__span-3`, `.fo-menuic`, `.fo-t2ic` · LÕI · FE
- **GuestReport:** Lõi: ô chọn nhiều cắt chữ «…» KHÔNG có tooltip khi mặc định chọn sẵn nhiều giá trị ⇒ ô «Loại» (Thanh toán của khách) phải rộng 27rem để hiện đủ bốn loại (`--rpt-w-wide`); khi lõi có tooltip / đếm «n mục đã chọn» thì bỏ cỡ rộng riêng · LÕI · FE
- **Hotel:** **[LÕI — đề xuất, không tự vá] `g-image-picker` không hiện khoá lỗi `server` / `control.errors` của ô** — LÕI — lỗi máy chủ theo trường `LogoImage` (ảnh sai chữ ký / base64 hỏng) được `placeServerFieldError` đặt lên control nhưng ô chọn ảnh không vẽ ⇒ người dùng không thấy lý do Lưu thất bại. Cách tạm ở FE: `rejectUnsupportedLogo` chặn SỚM loại khác PNG / JPEG và đặt câu ở `error` của chính ô chọn ảnh (ca hiếm còn lại — tệp mang đuôi PNG nhưng hỏng — vẫn vô hình). Đề xuất lõi: ô chọn ảnh hiện `control.errors.server` như các ô `ct-*`.
- **NotificationRule:** LÕI (đề xuất, đợt 5): `ct-select-for-api` — dải lỗi dưới ô có thể đè nhãn của hàng kế tiếp khi ô Mẫu báo lỗi; chưa vá ở PMS (không chạm lõi).
- **NotificationRule:** LÕI (đề xuất, đợt 5, bằng chứng ui-snap 20261209-1648): `requiredWithMessage` / khoá `required` mang `messageKey` KHÔNG hiện trên ô chữ / ô số (ct-textbox, ct-textarea, ct-numberbox): ô nhập có `[required]` nên RequiredValidator của Angular đứng SAU validator của ô và ghi đè `required: true` ⇒ ô trống hiện câu chung «Thông tin này bắt buộc», không phải câu riêng của đặc tả. PMS vẫn khai câu riêng sẵn (hiện ngay khi lõi sửa). Việc cho lõi: không để `[required]` ghi đè khoá `required` đã mang messageKey.
- **NotificationSetting:** Đề xuất lõi (chờ điều phối xác minh): `ct-numberbox` hiện câu `validate.required` chung trước lỗi mang câu nên ô muốn câu bắt buộc theo tên ô phải bỏ dấu *; SLS không có nhóm con trong một block `form` một command · LÕI · FE / spec.
- **NotificationTemplate:** LÕI (đề xuất, đợt 5, bằng chứng ui-snap 20261209-1648): `requiredWithMessage` / khoá `required` mang `messageKey` KHÔNG hiện trên ô chữ / ô số (ct-textbox, ct-textarea, ct-numberbox): ô nhập có `[required]` nên RequiredValidator của Angular đứng SAU validator của ô và ghi đè `required: true` ⇒ ô trống hiện câu chung «Thông tin này bắt buộc», không phải câu riêng của đặc tả. PMS vẫn khai câu riêng sẵn (hiện ngay khi lõi sửa). Việc cho lõi: không để `[required]` ghi đè khoá `required` đã mang messageKey.
- **OperationsReport:** (2026-12-26, xem màn thật) Lõi: `ct-select-for-api` cỡ `input-sm` cao 36px, `ct-date` cùng cỡ cao 32px («Đối tác» và «Đến ngày» ở Sổ công nợ lệch 4px) · LÕI · FE · chờ dev
- **RoomPlan:** 2026-12-10 (dev #22 hộp Chi tiết phòng, rà độc lập): thẻ «Buồng phòng» nhãn nằm TRÊN giá trị, ba thẻ kia (đơn · khoá · vị trí) nhãn CÙNG HÀNG — muốn đồng nhất phải có lõi `ct-info`: giữ xuống dòng ở giá trị (`.detail-value__text` chưa `pre-line`) + chip nhãn xuống dòng (`cellTagChips` đang cắt «…»). Chưa mở phiếu lõi — hỏi dev. Thẻ này GIỮ dựng tay (hành vi dev đã chốt: ghi chú giữ xuống dòng, nhãn ghi chú nâng cao xuống dòng).
- **Shift:** [LÕI] `ct-field type="money"` khi lỗi: biểu tượng lỗi vẽ đè lên hậu tố «đ» (mọi ô tiền) — cần phiếu lõi · FE
- **Stock:** (UI/UX đợt 4, 2026-12-09) NỢ LÕI (ghi nhận, không vá ở PMS): (1) `ct-select-for-api` — dải lỗi dưới ô chồng lên nhãn của hàng ô bên dưới; (2) `ct-select-for-api` kèm `[fieldControl]` hiện lỗi `{server}` ngay khi mở hộp (PMS đã đổi sang `{required:{messageKey}}`); (3) bấm nút chính `[jumpToInvalid]` khi chỉ có lỗi cấp NHÓM (group validator) thì không hiện gì — hộp Nhập kho đã có ghi chú giải thích · LÕI · FE.
- **Stock:** (2026-12-13) CHỜ DEV: `g-dialog-footer` của lõi không cho đổi nhãn nút «Lưu và thêm mới» và không có khe đặt nút phụ TRƯỚC nút chính — «Nhập và nhập tiếp» đang nằm SAU nút «Nhập kho» (khe `ng-right`) · LÕI · FE.
- **StockTransfer:** (UI/UX đợt 4, 2026-12-09) Cùng nợ lõi với Stock (`ct-select-for-api` dải lỗi chồng nhãn hàng dưới; lỗi `{server}` hiện ngay khi có `[fieldControl]`; bấm nút chính khi chỉ có lỗi nhóm thì im lặng) — xem backlog Stock · LÕI · FE.
- **StockTransfer:** (review UX 2026-12-24) Nhãn nút phụ của `g-dialog-footer` là «Lưu và thêm mới» cố định (header có Input `saveNewLabel`, footer chưa có) — dev muốn «Chuyển và chuyển tiếp» · LÕI · FE — đề xuất thêm Input `saveNewLabel` cho footer.
- **StockTransfer:** Ô số của lõi (`ct-money`) không cho đổi câu từ chối theo ô — module đổi `messageKey` của lỗi `moneyInput` trong mã (loại LÕI · FE).
- **TicketPriceForHour:** Lõi: hộp lỗi nổi + biểu tượng lỗi của ô `ct-money` / `ct-field` đè lên số trong ô bảng hẹp; màn này tự ẩn (decisions #51) — lõi nên có chế độ cho ô lưới · LÕI · FE

### Nhóm 9

- **Partner:** `CatalogImportBase.WithDuplicateCheck` ghi nhớ giá trị của cả dòng bị loại vì lỗi khác ⇒ lượt Kiểm tra lệch lượt Nhập · LÕI · BE
- **TaxAndServiceCharge:** **LÕI (điều phối nộp `_pending` sau xác minh)** — `CatalogImportBase.WithDuplicateCheck` chỉ nhận MỘT cột chuỗi: UNIQUE theo CẶP cột (Loại, Mức) phải tự kiểm ở `BuildImportSpec(dryRun)` (RD-76-OPTOUT + resolver hai cột; cần cờ `DefaultValue` làm dấu để resolver chạy cả ô trống) — đề xuất hàm khung nhận nhiều cột.

### Nhóm 10

- **Customer:** **Bỏ theo dõi thực thể sau mỗi dòng lô** (perf, review minor) — repository có phạm vi không lộ ChangeTracker / Detach (A-84 mục 5) ⇒ chưa làm; lô lớn (5000) giữ nhiều thực thể trong bộ nhớ — LÕI / đo tải.

### Nhóm 11

- **EInvoice:** [lõi] Hai lần đăng nhập CÙNG tài khoản gần đồng thời (cách 42 ms) ⇒ một lần lỗi `DbUpdateConcurrencyException`, người dùng thấy «Thao tác không thành công» (nhật ký SSO 2026-12-10 10:02:13Z, `AccountService.LoginAsync`) · LÕI
- **EInvoice:** (2026-12-15, soát bảo mật) **[lõi] `SsrfGuard` dùng một mình chưa đủ:** DNS bị phân giải HAI lần (kiểm xong rồi `HttpClient` phân giải lại ⇒ DNS-rebinding); IPv6 nhúng IPv4 (SIIT `::ffff:0:a.b.c.d`, ISATAP `…:5efe:a.b.c.d`) bị coi là công khai; không có luật cổng; 168.63.129.16 (máy chủ ảo Azure) không bị chặn. PMS tự vá bằng `EInvoiceTaxLookupAddressRules` + `EInvoiceTaxLookupHttp.ConnectCheckedAsync` (phân giải lại + nối thẳng địa chỉ đã kiểm, có test tiêm bộ phân giải). Đề xuất đưa vào lõi (phiếu `_bmad/_pending` do phiên điều phối lập; module KHÔNG ghi vào lõi; dev chưa yêu cầu tạo phiếu — chỉ giữ dòng này, decisions #51) · LÕI
- **EInvoice:** (2026-12-15, soát bảo mật) Lõi chưa có chính sách giới hạn gọi THEO TÀI KHOẢN ≈ 20 lần / phút: «Tra cứu mã số thuế» đang dùng `read-user` (30 lần / phút / tài khoản / endpoint), decisions #48 · LÕI
- **Folio:** `ReceiptView` kèm thông tin khách của bill mà không kiểm quyền `Folio/Index` ở máy chủ (decisions #35): cấp kèm hai quyền; xin lõi hàm kiểm quyền theo mã trong dịch vụ nếu cần ẩn 6 cột · LÕI · BE
- **PartnerGroup:** **NỢ BẢO MẬT lõi (A-84 vòng ba mục 6a)** — LÕI / BE: `GetAllFromHotelAsync` đọc BẤT KỲ khách sạn nguồn mà không kiểm vai trò ở khách sạn đó — hợp lệ giai đoạn 1 (D12 luồng phẳng); khi có PHÂN QUYỀN THEO KHÁCH SẠN, `PartnerGroupService.ResolveViewHotelAsync` PHẢI kiểm tài khoản giữ vai trò ở đơn vị của khách sạn nguồn TRƯỚC khi đọc chéo (và `SearchHotels` chỉ trả khách sạn được phép). Hiện `SearchHotels` trả MỌI khách sạn Sử dụng (A-93).

### Nhóm 12

- **Complaint:** **[LÕI]** `screens-check` C38 không cho khai chip trạng thái khi cột trạng thái không có ô lọc ⇒ `screens.yaml` thiếu khối `statusChips`, sinh lại theo đặc tả sẽ mất chip · LÕI · spec
- **DeclarationSetting:** Đề xuất lõi (chờ điều phối xác minh): SLS không có nhóm con trong một block `form` một command; chưa có `control: time`; ô số đếm chưa có trạng thái «đang tải» không cần CSS · LÕI · spec / FE.
- **EInvoiceProvider:** LÕI: một module spec hai controller (C26 / C34 / R84) — hiện dùng thư mục con `EInvoiceTaxRateMap/` · LÕI · spec
- **EInvoiceProvider:** LÕI: `_bmad` nhắc gate `EncryptedColumnRulesTests` (App.Tests) nhưng không có lớp nền / mẫu cho phần mềm vệ tinh — bản của PMS ở `BE/Tests/App.Tests.PMS/Architecture/EncryptedColumnRulesTests.cs` · LÕI · test
- **GuestClass:** Đề xuất cho lõi / khung: (a) ~~`listStandard.exclude` nhận thêm `bulk`~~ — KHÔNG phải điểm kẹt: lỗi prep-prompt của điều phối, đã sửa; (b) khoá spec cho cỡ trang mặc định / tối đa của list (BE nay ép ở `NormalizePageSize`); (c) `trigger` của `confirm` cho hộp mở từ hộp sửa; (d) khoá công bố interface DI VW-10; (e) `APIResponse` có khoá trường cho lỗi nghiệp vụ "dưới đúng ô" (R-01-02-5) thay vì chỉ `Message`; (f) `[CategorySql]` nhận `transform` sắp Name tăng dần theo bảng so sánh tiếng Việt (R-01-02-18; (f) hết áp cho GuestClass từ A-97 vì không còn `[CategorySql]`) · LÕI · spec (xem `decisions.md` #1, #2, #4, #9, #12, #16)
- **GuestClass:** Gate chuẩn CHƯA thêm vì lõi chưa có lớp nền / mẫu cho phần mềm vệ tinh (xem `App.Tests.PMS/README.md` mục "Chưa có"): `ControllerAuthCoverage` · `PermissionControllerName` · `ProjectModulesOperationalRole` · `AppApiRules` · `AppStartupPipeline` · `AppApiComposition` · `AppMethodDoc` · `CommandMaxLengthVsDb` · `QueryListBinderRules` · `ImplicitRequiredBinding` · `SqlTableSource` · `AppSearchPredicateRules` · `AppHandWrittenPagingOrdering` · `ActivityLogRules` (L1/L8) — đề xuất cho lõi: lớp nền `*Base` tham số theo phần mềm; tra: `grep -rl "class <Tên>" E:/CongViec/0.Core/src/Core/Tests _bmad/custom/templates` (0 kết quả 2026-11-21) · LÕI · test
- **Hotel:** **[LÕI — đề xuất, không tự vá] `ctFieldTypes` / `screens.yaml` thiếu loại ô «ảnh» (`g-image-picker`)** — LÕI — hiện khai `control: text` làm chỗ giữ + comment; hỏi lõi thêm loại `image` để `screens-check` và bộ sinh biết ô chọn ảnh.
- **MeasureUnit:** Đề xuất cho lõi / khung (điều phối xác minh trước khi ghi `_pending`): (a) chỗ khai đầu vào lệnh không phải cột ngoài `model.yaml` (decisions #5); (b) khoá / enum mã lỗi chuỗi của module (decisions #6); (c) `trigger` của `confirm` cho hộp mở từ hộp sửa (decisions #4); (d) `[CategorySql]` nhận `transform` sắp Name tăng dần (decisions #11) · LÕI · spec
- **OperationsReport:** Lõi: catalog `screens.yaml` chưa cho `status-band` / khối số-theo-mốc (`meta-list`, `chart-card`) ở `analytics-dashboard` — M9 đang khai bằng `detail`; đề xuất thêm vào catalog · LÕI · SPEC
- **PartnerGroup:** **GAP khung G4 — khoá node `field` không có hint / note** — LÕI / FE: chú thích dưới ô tick «Nhóm OTA» và dải `g-note` chế độ chỉ đọc dựng tay (screens.yaml không có khoá).
- **RoomPlan:** RP2-14 (khung, ngoài module): hook `core-write-guard` chặn nhầm lệnh ghi scratchpad khi heredoc có dấu mũi tên — cần phiếu lõi nếu dev đồng ý · LÕI
- **RoomPlan:** 2026-12-10 (khung, đề xuất lõi): `_bmad/custom/fe/ux/kinds/detail-dialog.md` bảng «`ct-info` trong hộp / tab CHỈ ĐỌC» chưa nêu rõ ca «`ct-info` trong THẺ NHÓM `g-card` của hộp `dialog-xl`» — cách đọc «trong thẻ nhóm = inline» là của điều phối (`multi-tab-dialog.md` dùng `g-card` + `ct-info` inline) ⇒ đề xuất lõi thêm một dòng cho bảng. Ngoài ra `ct-info` inline nhiều cột không có trần bề ngang / xuống dòng cho nhãn như `table` / `bordered` (nhãn dài hơn `labelWidth` đẩy lệch giá trị ô đó) — chỉ ghi nhận.
- **Service:** **`dialog.size` theo `Nature`** — LÕI — FE: khung chỉ cho MỘT cỡ cố định ⇒ `dialog-xl` cho cả Revenue và Payment (GAP G2).
- **Service:** **`deleteGate` một khoá** `service.deleteBlocked` (câu «đang được gán cho cấu hình [BindingCode]» của máy chủ không tới FE) — chấp nhận hoặc đề xuất lõi cho `deleteGate` nhận BindingCode · LÕI
- **ServiceType:** **(2026-12-09)** Công cụ thăm dò form không tính `radio` là ô nên báo nhầm «con trỏ không ở ô lỗi đầu» ở hộp Thêm — đề xuất lõi · LÕI.
- **Shift:** [LÕI] Catalog `screenKinds` chưa có loại cho TRANG thao tác nhiều khối: `screens.yaml` ShiftMine khai tạm `settings-page` · spec
- **Stock:** `g-header` của lõi chưa có khe đặt hàng tab THAY tiêu đề trang (UI-12-01-1) — đang đặt `g-tabs headerOnly` dưới đầu trang · LÕI · FE.
- **StockCount:** Probe r84 đọc quyền theo MỘT controller / spec — endpoint gác bằng controller khác (`SetThreshold` ⇒ `StockSetting/Edit`) không được kiểm RA3 · LÕI · spec.
- **StockCount:** Khung `child-grid` chưa có ô nhập số tại chỗ (UI-12-04-2: Số đếm / Ghi chú dòng nhập trong lưới, lưu theo trang) — cần ngoại lệ có tên cho «lưới có ô nhập» · LÕI · FE.
- **StockCount:** Cổng `check:controls` chỉ bắt `g-table-lite` viết tay, không bắt lớp `g-table` · LÕI · FE.

### Nhóm 13

- **NotificationLog:** K75 thư trả lại: ⚠️ STUB — lõi chưa có điểm báo ngược (webhook nhà cung cấp → PMS); khi có: tìm dòng Sent theo (ProviderCode, ProviderMessageId), ghi Bounced `#BOUNCE` (R-14-04-43, 44) · LÕI + VIBE · BE

### Nhóm 14

- **Customer:** **Ca test dùng chung `HttpContextStub` của lõi có thể đỏ ngẫu nhiên** — LÕI / test: một `DefaultHttpContext` tĩnh dùng chung, `Request.RouteValues` khởi tạo trễ không an toàn đa luồng (thấy 1 lần `NullReferenceException` ở `LogService.WriteAsync` khi chạy song song, 2026-11-27).
- **Customer:** **Khoá giả khi chưa chạy SSO** — LÕI (khung): chưa chạy `sso-081` thì quyền khai ở màn nhận khoá giả (fail-closed) nên nút bị ẩn / khoá; không có thông báo «chưa đăng ký chức năng» để phân biệt với thiếu quyền.
- **EInvoice:** (2026-12-15, vibe #35–#41) **Lõi thiếu số tiền bằng chữ dùng chung (`moneyInWords`):** màn chi tiết chỉ hiện «bằng chữ» khi tổng khớp lần dựng thử của máy chủ; sau khi sửa tay tổng khác thì để trống thay vì tự ghép chữ ở FE (dev chốt 2026-12-15: giữ, decisions #51) · LÕI · FE
- **Folio:** IN PHIẾU (M20) dùng `window.print()` in cả khung ứng dụng: thiếu `@media print` DÙNG CHUNG của lõi (cùng cách Shift đang làm); xin lõi thêm kiểu in dùng chung rồi bỏ nợ UI-08-07-1 · LÕI · FE
- **GuestClass:** Đề xuất LÕI (điều phối chốt sau review A-140): `BE/Modules/App.Modules.PMS/Application/CatalogEditStamp.cs` (khoá lạc quan `ExpectedUpdatedDate` + `StateChanged<T>` + `Next` luôn tăng) và `FE/src/app/features/shared/catalog-edit-stamp.util.ts` ở lại PMS; đưa vào lõi khi có app thứ hai cần · LÕI · BE + FE
- **Housekeeping:** 2026-12-09 (rà độc lập vòng 2): lượt đọc lại sau «Thử lại» / «Tiếp tục» (`reloadResult`, `sayAndReload`) vẫn dùng `getBatch` mặc định; nhánh 500 của `error.interceptor` (lõi) không xét `RAW_ERROR` nên lỗi 500 ở BẤT KỲ lệnh lô nào, kể cả `reloadBatch`, đưa cả app sang trang /error và mất hộp — muốn tránh cần phiếu lõi cho cờ ở nhánh 500 (chờ dev đồng ý) · PHIẾU LÕI
- **NightAudit:** (decisions #37) Dấu «đang chạy» nguyên tử (một lượt mỗi người dùng × khách sạn trên nhiều máy chủ) — `IDistributedCache` không có «đặt nếu chưa có» · LÕI.
- **OperationsReport:** (2026-12-26, đo màn thật) Lõi: menu trái tính lại quyền ở MỖI lượt vẽ — `platform/layout/menu/vertical-menu/vertical-menu.component.ts:170` `checkRole` quét 285 quyền cho từng mục (90 lần gọi, khoảng 2,3 ms mỗi lượt), ảnh hưởng mọi màn; tính một lần khi quyền đổi là đủ · LÕI · FE · chờ dev
- **Reservation:** (2026-12-28, A-238) `adm.Log` chưa có cột cho dữ liệu máy đọc kèm dòng nhật ký: PMS phải đặt dấu `[#12]` / `[page=3]` ngay trong câu để tab «Lịch sử» lọc theo phòng, tab này gỡ dấu trước khi hiện nhưng màn «Nhật ký hoạt động» của lõi thì hiện nguyên. Xin lõi thêm cột phụ hoặc cho màn đó gỡ dấu · LÕI · BE.
- **RoomType:** **[LÕI — đề xuất, không tự vá] Hộp xác nhận xoá của lõi (`count-confirm`) chỉ truyền `{n}` vào chữ chặn xoá** — LÕI — LÕI — FE đã bọc `countApi` ở 5 hộp Sửa (RoomType, Floor, Zone, PaymentMethod, GuestClass) để dựng câu «…đang được dùng ở: {bảng}» (`blockingTablesOf`); nếu lõi truyền sẵn danh sách bảng cho `blockedKey` thì bỏ được phần bọc này.
- **StockTransfer:** (2026-12-14) Lõi để `SsoSyncSqlServerDatabase` là `internal` nên test trên chép lại phần «chỉ nhận máy cục bộ»; cần trợ giúp test SQL Server dùng chung · LÕI · BE.
- **TicketPriceEarlyLate:** Lõi: `ITransactionExecutor` chưa có chế độ chạy lại khi 1205; `DeadlockRetry` đang đặt ở module PMS, module khác cần thì chuyển lên lõi · LÕI · BE
- **TicketPriceForHour:** Lõi / test: `HttpContextStub` dùng chung một `DefaultHttpContext` tĩnh ⇒ chạy song song có lúc hỏng `FeatureCollection` và đỏ dây chuyền (đã ghi ở backlog module Customer) · LÕI · BE
- **Warehouse:** (review UX 2026-12-24) Hàm `deleteBlockedList` có 3 bản sao (warehouse / measure-unit / product) vì không sửa được `features/shared` — nên gom về shared hoặc cho `count-confirm` của lõi nhận nhãn loại · LÕI · FE.

### Nhóm 15

- **Chung (A-245):** (2026-12-28, thử trên 36 màn và 5 hộp) `BaseMainModuleComponent.searchPage()` chỉ đặt `loadError` ở nhánh lỗi HTTP; `GlobalExceptionHandler` và `LogErrorAndReturn` trả lỗi hệ thống bằng HTTP 200 + `ResponseCode.ServerError` (2) ⇒ lưới rỗng, không báo gì, kể cả khi đang có dữ liệu mà bấm tải lại. Đề nghị: phong bì `ServerError` thì đặt `loadError` (hiện «Thử lại»); từ chối bộ lọc giữ `showSearchRejection` như cũ · LÕI · FE. Lõi có rồi thì PMS bỏ `list-load-error.interceptor.ts`.
- **Customer:** (2026-12-28) Cho một action POST khai «chỉ đọc» để nhận bộ lọc nâng cao: `SearchFilterActionFilter` chỉ cho GET hoặc action tên «Export…», nên danh sách tìm bằng POST (số giấy tờ không được nằm trên địa chỉ) bị trả 400. PMS đang tự bù bằng hai đường GET `AdvancedSearchPaged` / `AdvancedCount`; khi đang dùng bộ lọc nâng cao, họ tên / điện thoại / email vì thế vẫn nằm trên địa chỉ (A-243) · LÕI · BE
- **Customer:** (2026-12-11) Phiếu lõi (chờ dev gật mới tạo): cho dựng «Bộ lọc nâng cao» ở danh sách `isChangeUrl = false` — hiện màn Khách hàng phải bật tạm hai cờ lúc khởi tạo (customer.component.ts `initSettings`).
- **Declaration:** LÕI: vào trang bằng liên kết có tham số thì thiếu pageSize, bấm «trang sau» về trang 1 (`base-main-module.component.ts:824, 946` — suy từ mã, chưa chạy).
- **EInvoice:** (2026-12-10) M10: hai thanh cuộn chồng nhau (khung hộp 691, nội dung tràn 853). Do `caption.g-sr-only` của `g-simple-table` (absolute) neo ra khung hộp; thử `position: relative` cho `mat-dialog-content` ⇒ hết. Chờ dev duyệt sửa; đề xuất kèm phiếu lõi · FE
- **Folio:** (2026-12-25, cần LÕI nếu dev muốn) Chân bảng BA dòng «Tiền DV · Tiền thanh toán · Còn nợ»: `g-simple-table` chỉ vẽ một dòng chân (`footer` là một đối tượng) ⇒ phiếu `_bmad/_pending` cho lõi. Dev đã chọn bản một dòng.
- **GuestReport:** Lõi: chưa có lớp dùng chung «hàng lọc xuất sổ» — xem `report-filter/report-filter.scss` (dùng chung với RevenueReport / OperationsReport); khi lõi có thì bỏ tệp này · LÕI · FE
- **NotificationTemplate:** LÕI (đề xuất, không tự vá): ô chọn kho cục bộ có đầu nhóm; ô lưới hai dòng (tên + mã nhỏ bên dưới).
- **OperationsReport:** Lõi: chưa có lớp dùng chung «hàng lọc xuất sổ» — xem `report-filter/report-filter.scss` (dùng chung với RevenueReport / GuestReport); ô chọn nhiều của lõi cắt chữ «…» không có tooltip nên ô «Trạng thái» (Khách đến) phải rộng 27rem để hiện đủ bốn trạng thái · LÕI · FE
- **Partner:** Khung chưa có kiểu ô lưới HAI DÒNG («Mã / MST») — module vẽ bằng `[content]` · LÕI · FE
- **Partner:** Nút tác vụ trên dòng chưa có trạng thái khoá (chỉ ẩn / hiện) — chế độ chỉ đọc phải ẩn nút Sửa · LÕI · FE
- **Partner:** Lõi: cột lưới không khai `width` (vd cột Tên) bị ép về ~0px khi tổng các cột còn lại đã ≥ bề ngang khung (Partner / PartnerGroup / Floor / RoomType / AdvancedNote đều gặp ở 1366px; đã chữa ở PMS bằng độ rộng riêng + xuống dòng) — đề nghị lõi đặt độ rộng tối thiểu cho cột chữ · LÕI · FE
- **Reservation:** **B83** Lưới của lõi: hai cột ghim phải (Số dư Folio + nút tác vụ) hở một vạch ~1 px, thấy mẩu chữ của cột đang cuộn bên dưới (ảnh `res-134b`, #134). Chưa tìm nguyên nhân trong lõi. · LÕI · FE
- **RevenueReport:** Lõi: `g-simple-table` vẽ hàng Tổng chỉ khi có dòng (đặc tả MOD-15 muốn «hàng Tổng 0» khi rỗng) và không có cấu hình cột ẩn / `title` tiêu đề cột; `g-table-template` không có hàng Tổng chân bảng · LÕI · FE
- **RevenueReport:** Lõi: chưa có lớp dùng chung «hàng lọc xuất sổ» (hàng ô rộng theo nội dung + hàng nút) — hiện dùng `FE/src/app/features/main/report-filter/report-filter.scss` cục bộ cho ba báo cáo; khi lõi có thì bỏ tệp này · LÕI · FE
- **Shift:** «Bộ lọc nâng cao» không có ở danh sách trong hộp: lõi `BaseMainModuleComponent.initAdvancedSearch` bỏ qua khi có `MatDialogRef` (#53). Cột đã lọc được Loại đóng / Người dùng (#54); «Người duyệt» chưa có ô lọc (#33) — có đề nghị lõi bật không · XIN CHỐT · lõi
