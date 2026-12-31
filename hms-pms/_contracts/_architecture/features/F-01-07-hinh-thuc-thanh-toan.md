---
id: F-01-07
name: Hình thức thanh toán
module: SharedCatalog
module_no: 1
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-01_danh-muc-dung-chung/04_F07_hinh-thuc-thanh-toan.md, A-58, A-59, A-60, A-65, A-83, A-84, A-97]
tables:
  - sql-table/Payment.sql | doc-ghi
  - sql-table/Reservation.sql | chi-doc
enums: []
open: []
---

# F-01-07 — Hình thức thanh toán

## Mục tiêu
Quản lý danh mục hình thức thanh toán (Tiền mặt, Chuyển khoản, Thẻ…) của MỘT khách sạn, chọn khi tạo đơn đặt phòng của khách sạn đó; chỉ là nhãn tham khảo, không phải dịch vụ thanh toán. Danh mục riêng theo khách sạn (A-97).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở là khách sạn của vai trò đang dùng: máy chủ suy `HotelId` từ đơn vị của vai trò, client KHÔNG gửi (A-83); đơn vị chưa được gán khách sạn thì máy chủ chặn. Danh mục thuộc riêng khách sạn đó (A-97, thay BR-M01-015).

## Luồng chính
**Xem danh sách** (M01-F07-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) bản ghi của khách sạn đang mở, theo `Id` giảm dần.
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M01-F07-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, tập ký tự, rồi trùng `Code` và `Name` trong khách sạn đang mở; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi kèm `HotelId` của khách sạn đang mở, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách [chờ OQ-M01-005 của SRS: giữ mặc định này].

**Sửa** (M01-F07-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt: đếm tham chiếu; lớn hơn 0 thì hiện cảnh báo, người dùng xác nhận mới ghi, từ chối thì giữ hộp thoại sửa.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Xoá** (M01-F07-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống đếm bản ghi đang tham chiếu trong khách sạn đang mở.
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

**Xuất Excel** (M01-F07-EXPORT)
1. Bấm Xuất Excel: máy chủ tạo tệp gồm TOÀN BỘ bản ghi của khách sạn đang mở khớp bộ lọc / tìm kiếm đang áp (không chỉ trang đang xem), cột Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa.

**Nhập Excel** (M01-F07-IMPORT)
1. Bấm Nhập Excel: hộp thoại có nút tải tệp mẫu, chọn tệp, hệ thống kiểm toàn bộ trước (báo lỗi theo số dòng), người dùng xác nhận thì mới ghi, mọi bản ghi vào khách sạn đang mở.

**Thao tác hàng loạt** (M01-F07-BULK)
1. Chọn nhiều dòng bằng ô chọn ở đầu lưới (trong trang hiện tại), mở menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt.
2. Xử lý theo từng dòng; kết quả từng dòng (thành công / lỗi và lý do) hiện ở bảng kết quả.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-01-07-1 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu; chỉ gồm chữ không dấu, chữ số, gạch dưới, gạch nối, không có khoảng trắng giữa (kiểm ở máy chủ, kể cả gọi thẳng API). | BR-M01-001, BR-M01-047, BR-M01-048 |
| R-01-07-2 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu; độ dài tính sau khi bỏ khoảng trắng. | BR-M01-003, BR-M01-047 |
| R-01-07-3 | `Code` duy nhất vĩnh viễn trong MỘT khách sạn (theo cặp `HotelId`, `Code`), không phân biệt hoa thường, kể cả bản ghi đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`); "a1" trùng "A1"; hai khách sạn khác nhau được dùng cùng `Code`. | BR-M01-002, BR-M01-005, A-97 |
| R-01-07-4 | `Name` duy nhất vĩnh viễn trong MỘT khách sạn (theo cặp `HotelId`, `Name`), không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả bản ghi Ngừng sử dụng; hai khách sạn khác nhau được dùng cùng `Name`. Trong cùng khách sạn, mã hoặc tên của bản ghi đã xoá thật được dùng lại; của bản ghi chỉ Ngừng sử dụng thì không. | BR-M01-004, BR-M01-005, A-97 |
| R-01-07-5 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; chỉ so với bản ghi của khách sạn đang mở; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M01-006, BR-M01-007, A-97 |
| R-01-07-6 | Khi sửa, Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. Các trường còn lại sửa được (bản ghi khác tham chiếu theo `Id`); riêng `HotelId` không phải ô nhập và bất biến sau khi tạo (R-01-07-16). | BR-M01-008, A-97 (phần «Code sửa được» bị thay), dev 2026-12-09 |
| R-01-07-7 | `Status` mặc định true (Sử dụng) khi thêm. Bản ghi Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M01-009, BR-M01-010 |
| R-01-07-8 | Đổi `Status` từ true sang false rồi Lưu: gọi hàm đếm tham chiếu (DC-12) trong khách sạn đang mở; đếm lớn hơn 0 thì hiện cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. Trong số đó còn đơn đặt phòng đang mở (Booked hoặc In-house) thì dòng ghi thêm phần đang mở: "N, trong đó M … đang mở" (dev 2026-12-28). | BR-M01-039, A-97, A-241 |
| R-01-07-9 | Xoá: đếm tham chiếu trong khách sạn đang mở trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M01-011, BR-M01-012 |
| R-01-07-10 | Giá trị của `Payment` KHÔNG điều khiển logic và KHÔNG tạo hay đổi giao dịch: đổi hình thức thanh toán của đơn không làm đổi giao dịch hay số dư công nợ. | BR-M01-029, D15 |
| R-01-07-11 | Chặn xoá khi còn `Reservation` của cùng khách sạn tham chiếu `PaymentId`; chỉ được Ngừng sử dụng. Bảng `Reservation` ở MOD-06 đã có ở `sql-table/` (A-70). Đếm cả `ChannelConnection.PaymentId`: đang làm mặc định cho đơn từ Hotel Link thì cũng không xoá được (R-16-02-9). | BR-M01-030, DC-12, A-255 |
| R-01-07-12 | Khi tạo đơn ở MOD-06, người dùng PHẢI chọn một hình thức thanh toán từ danh mục này của khách sạn của đơn; chỉ bản ghi `Status` true cùng `HotelId` được chọn (MOD-01 chỉ cung cấp danh sách, kiểm bắt buộc và kiểm cùng khách sạn khi lưu đơn là việc của MOD-06). | BR-M01-031, D15, A-97 |
| R-01-07-13 | Script cài đặt KHÔNG nạp dữ liệu khởi tạo (lúc cài đặt chưa có khách sạn). "Khách sạn mới tự tạo danh mục mặc định" — LÀM SAU (A-97); tới lúc đó danh mục của khách sạn mới trống, quản trị viên tự tạo. Danh sách giá trị giữ để dùng: `TIEN_MAT` "Tiền mặt", `CHUYEN_KHOAN` "Chuyển khoản", `THE` "Thẻ"; khi đã tạo là bản ghi thường. | D88, A-97 |
| R-01-07-14 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Dữ liệu nạp khởi tạo ghi `CreatedUser` = 0 (A-59). | BR-M01-013, BR-M01-036, A-59 |
| R-01-07-15 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M01-014, Q-08 CO-7 |
| R-01-07-16 | Bảng có `HotelId int NOT NULL` (khách sạn sở hữu bản ghi), ghi lúc tạo từ khách sạn đang mở và bất biến sau đó; xem, thêm, sửa, ngừng, xoá, xuất, nhập và hàng loạt chỉ xử lý bản ghi của khách sạn đang mở: máy chủ lọc theo `HotelId` và từ chối bản ghi của khách sạn khác, kể cả gọi thẳng API theo `Id` (H1, `IHotelScoped`); không có ô chọn khách sạn; không dùng cache danh mục dùng chung của lõi. | A-97 (thay BR-M01-015 và phần danh mục của A-10), A-83, A-84 |
| R-01-07-17 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang; thứ tự mặc định `Id` giảm dần; danh sách chọn của module khác (VW-10) sắp theo `Name` tăng dần theo bảng so sánh tiếng Việt. Danh sách, đếm tổng và VW-10 (ô chọn, tra theo `Id`) chỉ trả bản ghi của khách sạn trong lời gọi [AI đề xuất: lời gọi VW-10 mang `HotelId`, SRS chưa ghi]; bản ghi dùng danh mục (khoá ngoại) PHẢI cùng `HotelId`, máy chủ kiểm trước khi lưu. | BR-M01-040, BR-M01-050, A-97, A-84 |
| R-01-07-18 | Không còn hiệu lực ở script cài đặt (A-97): script KHÔNG ghi dòng khởi tạo nào của `Payment` và KHÔNG ghi `SeedLedger`. Cách nạp danh mục mặc định cho khách sạn mới (chống nạp lại, xử lý trùng tên, khoá của `SeedLedger` theo khách sạn) quyết ở lượt "khách sạn mới tự tạo danh mục mặc định" (làm sau). | A-97 (thay phần nạp lúc cài đặt của BR-M01-034, BR-M01-035, BR-M01-049), OQ-M01-014 |
| R-01-07-19 | Xuất Excel xuất TOÀN BỘ bản ghi của khách sạn đang mở khớp bộ lọc và tìm kiếm đang áp, theo thứ tự đang sắp, cột Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa; cần quyền `Export` (quyền riêng, không dùng `Index`). | dev 2026-11-21 (gen-module 03 → áp cho module #6 theo lệnh "như #3 cho cả 5"), R83 |
| R-01-07-20 | Nhập Excel (cần quyền `Edit`): tệp mẫu có ba cột Mã · Tên · Trạng thái; hệ thống kiểm toàn bộ tệp trước khi ghi, mỗi dòng áp đúng R-01-07-1 đến R-01-07-5 (bỏ khoảng trắng đầu / cuối, tập ký tự, độ dài, không trùng `Code` / `Name` với bản ghi của khách sạn đang mở trong CSDL VÀ giữa các dòng trong tệp, kể cả bản ghi Ngừng sử dụng); `Status` để trống = true. Chỉ THÊM mới vào khách sạn đang mở (tệp không có cột khách sạn), không cập nhật bản ghi có sẵn; lỗi báo kèm số dòng; mỗi bản ghi nhập ghi nhật ký như thêm tay (R-01-07-15) và điền `CreatedDate` / `CreatedUser`. | dev 2026-11-21 (gen-module 03 → áp cho module #6 theo lệnh "như #3 cho cả 5"), RD-74 |
| R-01-07-21 | Thao tác hàng loạt chỉ áp cho bản ghi của khách sạn đang mở (máy chủ từ chối bản ghi khách sạn khác, A-97), xử lý TỪNG dòng, độc lập nhau, kết quả từng dòng hiện ở bảng kết quả hàng loạt; mỗi dòng đổi ghi nhật ký như thao tác đơn (R-01-07-15); theo quyền của hành động đơn tương ứng (Xoá = `Delete`, Đặt Sử dụng / Ngừng sử dụng = `Edit`, Xuất đã chọn = `Export`). | dev 2026-11-21 (gen-module 03 → áp cho module #6 theo lệnh "như #3 cho cả 5") |
| R-01-07-22 | Xoá hàng loạt: kiểm tham chiếu từng dòng theo R-01-07-9; dòng còn `Reservation` tham chiếu thì chặn (IN_USE) và giữ nguyên, các dòng khác vẫn xoá; hộp xác nhận có ô "Tôi hiểu…" (mục phá huỷ của menu hàng loạt). | dev 2026-11-21 (gen-module 03 → áp cho module #6 theo lệnh "như #3 cho cả 5"), R-01-07-9 |
| R-01-07-23 | Đặt Ngừng sử dụng hàng loạt: đếm tham chiếu (trong khách sạn đang mở) của các dòng đang Sử dụng đã chọn; tổng đếm lớn hơn 0 thì hiện MỘT hộp xác nhận chung nêu tổng số bản ghi đang tham chiếu và số theo từng dòng (R-01-07-8); xác nhận thì áp cho mọi dòng đã chọn, từ chối thì không ghi gì. Mỗi dòng ghi thêm phần đang mở như R-01-07-8 (dev 2026-12-28). Đặt Sử dụng hàng loạt không cần xác nhận. | dev 2026-11-21 (gen-module 03 → áp cho module #6 theo lệnh "như #3 cho cả 5"), R-01-07-8, A-241 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Mã không được để trống" / "Tên không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" dưới trường, không ghi |
| `Code` sai tập ký tự | CODE_CHARSET | "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" dưới trường `Code` |
| Trùng `Code` hoặc `Name` trong khách sạn đang mở | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| Bản ghi hoặc tham chiếu thuộc khách sạn khác | HOTEL_MISMATCH [AI đề xuất tên mã; H1 trả 403] | Từ chối ở máy chủ, không ghi |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Nhập Excel: dòng sai định dạng / trùng (trong khách sạn đang mở hoặc trong tệp) | IMPORT_ROW_INVALID | báo theo số dòng và đúng mã lỗi của dòng (REQUIRED / LENGTH / CODE_CHARSET / DUPLICATE); chưa xác nhận thì không ghi dòng nào |
| Nhập Excel: tệp rỗng hoặc sai mẫu | IMPORT_FILE_INVALID | "Tệp không đúng mẫu hoặc không có dữ liệu", không ghi |
| Hàng loạt: dòng không còn / còn tham chiếu | NOT_FOUND / IN_USE | ghi lý do vào kết quả của dòng đó; các dòng khác vẫn xử lý |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; thay luật «Code sửa được»] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi bản ghi của khách sạn đang mở; không thấy bản ghi của khách sạn khác (A-97, A-84). Xuất, nhập và hàng loạt cùng phạm vi này.
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M01-F07-VIEW, -ADD, -EDIT, -DELETE. Xuất / nhập / hàng loạt do dev thêm 2026-11-21 (chưa có mã SRS): quyền `Export` / `Edit` / `Delete` theo R-01-07-19…R-01-07-21.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Payment` | SELECT | `Id`, `Code`, `Name`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `Payment` | INSERT | `HotelId`, `Code`, `Name`, `Status`, `CreatedDate`, `CreatedUser` |
| `Payment` | UPDATE | `Code`, `Name`, `Status`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`) |
| `Payment` | DELETE | một dòng theo `Id` thuộc khách sạn đang mở, chỉ khi không còn tham chiếu (cũng áp cho từng dòng của xoá hàng loạt) |
| `Payment` | INSERT (nhập Excel) | `HotelId`, `Code`, `Name`, `Status`, `CreatedDate`, `CreatedUser` — mỗi dòng hợp lệ của tệp |
| `Payment` | UPDATE (đặt Sử dụng / Ngừng sử dụng hàng loạt) | `Status`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`) |
| `Reservation` (MOD-06, bảng đã có ở `sql-table/`, A-70) | SELECT COUNT | `PaymentId` — đếm tham chiếu trong khách sạn đang mở khi xoá hoặc ngừng sử dụng |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định; riêng xuất / nhập Excel, ô chọn dòng và hành động hàng loạt: dev chốt 2026-11-21 (UI-01-07-2 và UI-01-07-4): chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F07_hinh-thuc-thanh-toan`). **SRS không có mockup hay yêu cầu giao diện** nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách hình thức thanh toán (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Nút **Lịch sử** ở đầu trang mở nhật ký thao tác (popup lịch sử của lõi). Nút **Nhập Excel** mở M5 Nhập Excel (hộp thoại nhập của lõi: tải tệp mẫu, chọn tệp, kiểm trước, nhập sau). Chọn dòng bằng ô chọn rồi mở menu **Hành động (N)**: Xuất đã chọn tải tệp ngay; Đặt Sử dụng ghi ngay; Đặt Ngừng sử dụng mở M6 (`confirm`, `dialog-md`) khi còn tham chiếu; Xoá hàng loạt mở hộp xác nhận có ô "Tôi hiểu…" của lõi; mọi thao tác hàng loạt xong thì hiện bảng kết quả từng dòng (hộp kết quả hàng loạt của lõi). Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách hình thức thanh toán.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Xuất Excel`, `Nhập Excel`, `Lịch sử`, trợ giúp. Cột đầu là ô chọn dòng (trước STT); chọn xong hiện menu "Hành động (N)" và "✕ Bỏ chọn". Hàng chip trạng thái: *Tất cả · Sử dụng · Không sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột (Mã, Tên, Trạng thái); sắp xếp mặc định `Id` giảm dần; phân trang 50 dòng (tối đa 100). Trạng thái hiện bằng pill có viền ("Sử dụng" / "Ngừng sử dụng"). Rỗng chưa có dữ liệu: "Chưa có hình thức thanh toán" + nút "Thêm hình thức thanh toán"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Ô: Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô; khi thêm, công tắc Trạng thái bật sẵn.

**M5 — Nhập Excel** (hộp thoại nhập của lõi, không tự thiết kế): tải tệp mẫu (Mã · Tên · Trạng thái), chọn tệp, bảng kiểm lỗi theo số dòng, nút xác nhận nhập. **M6 — Xác nhận đặt Ngừng sử dụng hàng loạt** (`confirm`, `dialog-md`, Xác nhận / Từ chối): nêu tổng số bản ghi đang tham chiếu và số của từng dòng.

**Hình phác (M1 / M2).**
```
 M1                                              M2 (md)
 [Thêm mới][Xuất][Nhập][Lịch sử]  Tất cả | Sử dụng | Ngừng     Hình thức thanh toán
 STT Mã            Tên            Trạng thái          Mã*   [ THE ]
  1  THE           Thẻ            Sử dụng             Tên*  [ Thẻ ]
  2  CHUYEN_KHOAN  Chuyển khoản   Sử dụng             Trạng thái (●)
  ...                                                 [Xoá]    [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-01-07-1 | Tìm ở **tiêu đề cột** (Mã, Tên) — thay "ô tìm nhanh" chung của SRS (LF-M01-01 bước 2); tìm theo `Code` hoặc `Name` vẫn làm được | Thêm một ô "Tìm nhanh" chung: trái luật L4 của khung FE (cấm ô tìm riêng ngoài lưới), cần ngoại lệ có tên |
| UI-01-07-2 | **CÓ** Xuất Excel, Nhập Excel, ô chọn dòng và menu "Hành động (N)" (Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt) — dev chọn 2026-11-21 (gen-module 03, áp "như #3"), thay mặc định "không có" của SRS MOD-01 | Bỏ xuất / nhập / hàng loạt: theo mặc định cũ (`listStandard.exclude: [export, import]` + lý do) |
| UI-01-07-4 | Đặt Ngừng sử dụng hàng loạt: MỘT hộp xác nhận chung nêu tổng số bản ghi còn tham chiếu (R-01-07-23) — dev chốt 2026-11-21 | Xác nhận từng dòng (nhiều hộp) hoặc bỏ qua dòng còn tham chiếu và chỉ ngừng các dòng khác |
| UI-01-07-3 | Lưu xong đóng hộp thoại và nạp lại danh sách (SRS OQ-M01-005 đang mở) | Giữ hộp thoại mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |


## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- Đếm tham chiếu qua `Reservation` (MOD-06): bảng đã có ở `sql-table/` (A-70) và được khai ở `tables:` là chỉ đọc; hàm đếm DC-12 tính được khoá ngoại này.
- OQ-M01-005 (và OQ-M01-014 vì danh mục có dữ liệu khởi tạo): SRS còn ghi mở; dev duyệt đợt 1 theo mặc định (A-67). Mặc định đang dùng: Lưu xong đóng hộp thoại và nạp lại danh sách (OQ-M01-005). OQ-M01-014 (nạp dữ liệu khởi tạo, `SeedLedger`) không còn áp cho script cài đặt từ A-97; xem lại ở lượt "khách sạn mới tự tạo danh mục mặc định" (R-01-07-18).
- A-97 (2026-11-26): danh mục chuyển sang theo khách sạn. Việc ngoài chức năng này: chép dữ liệu đang có cho MỌI khách sạn đang có và trỏ lại tham chiếu theo `Code` (script chuyển dữ liệu); mã đã sinh theo bản dùng chung phải sửa; tệp luồng chờ dev duyệt sửa.
- Đã bổ sung R-01-07-18 theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev duyệt gộp ở bước kế).
