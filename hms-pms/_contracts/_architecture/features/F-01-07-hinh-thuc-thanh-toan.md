---
id: F-01-07
name: Hình thức thanh toán
module: SharedCatalog
module_no: 1
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-01_danh-muc-dung-chung/04_F07_hinh-thuc-thanh-toan.md, A-58, A-59, A-60, A-65]
tables:
  - sql-table/Payment.sql | doc-ghi
  - sql-table/Reservation.sql | chi-doc
enums: []
open: []
---

# F-01-07 — Hình thức thanh toán

## Mục tiêu
Quản lý danh mục hình thức thanh toán (Tiền mặt, Chuyển khoản, Thẻ…) chọn khi tạo đơn đặt phòng; chỉ là nhãn tham khảo, không phải dịch vụ thanh toán.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Không cần chọn khách sạn: danh mục dùng chung (BR-M01-015).

## Luồng chính
**Xem danh sách** (M01-F07-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) theo `Id` giảm dần.
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M01-F07-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, tập ký tự, rồi trùng `Code` và `Name`; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách [chờ OQ-M01-005 của SRS: giữ mặc định này].

**Sửa** (M01-F07-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt: đếm tham chiếu; lớn hơn 0 thì hiện cảnh báo, người dùng xác nhận mới ghi, từ chối thì giữ hộp thoại sửa.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Xoá** (M01-F07-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống đếm bản ghi đang tham chiếu.
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-01-07-1 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu; chỉ gồm chữ không dấu, chữ số, gạch dưới, gạch nối, không có khoảng trắng giữa (kiểm ở máy chủ, kể cả gọi thẳng API). | BR-M01-001, BR-M01-047, BR-M01-048 |
| R-01-07-2 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu; độ dài tính sau khi bỏ khoảng trắng. | BR-M01-003, BR-M01-047 |
| R-01-07-3 | `Code` duy nhất vĩnh viễn trong toàn hệ thống, không phân biệt hoa thường, kể cả bản ghi đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`); "a1" trùng "A1". | BR-M01-002, BR-M01-005 |
| R-01-07-4 | `Name` duy nhất vĩnh viễn trong toàn hệ thống, không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả bản ghi Ngừng sử dụng. Mã hoặc tên của bản ghi đã xoá thật được dùng lại; của bản ghi chỉ Ngừng sử dụng thì không. | BR-M01-004, BR-M01-005 |
| R-01-07-5 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M01-006, BR-M01-007 |
| R-01-07-6 | Khi sửa không trường nào bị khoá sau khi tạo, kể cả `Code` (bản ghi khác tham chiếu theo `Id`). | BR-M01-008 |
| R-01-07-7 | `Status` mặc định true (Sử dụng) khi thêm. Bản ghi Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M01-009, BR-M01-010 |
| R-01-07-8 | Đổi `Status` từ true sang false rồi Lưu: gọi hàm đếm tham chiếu (DC-12); đếm lớn hơn 0 thì hiện cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. | BR-M01-039 |
| R-01-07-9 | Xoá: đếm tham chiếu trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M01-011, BR-M01-012 |
| R-01-07-10 | Giá trị của `Payment` KHÔNG điều khiển logic và KHÔNG tạo hay đổi giao dịch: đổi hình thức thanh toán của đơn không làm đổi giao dịch hay số dư công nợ. | BR-M01-029, D15 |
| R-01-07-11 | Chặn xoá khi còn `Reservation` tham chiếu `PaymentId`; chỉ được Ngừng sử dụng. Bảng `Reservation` ở MOD-06 đã có ở `sql-table/` (A-70). | BR-M01-030, DC-12 |
| R-01-07-12 | Khi tạo đơn ở MOD-06, người dùng PHẢI chọn một hình thức thanh toán từ danh mục này; chỉ bản ghi `Status` true được chọn (MOD-01 chỉ cung cấp danh sách, kiểm bắt buộc là việc của MOD-06). | BR-M01-031, D15 |
| R-01-07-13 | Dữ liệu khởi tạo ba hình thức: `TIEN_MAT`, `CHUYEN_KHOAN`, `THE`; là bản ghi thường. | D88 |
| R-01-07-14 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Dữ liệu nạp khởi tạo ghi `CreatedUser` = 0 (A-59). | BR-M01-013, BR-M01-036, A-59 |
| R-01-07-15 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M01-014, Q-08 CO-7 |
| R-01-07-16 | Bảng KHÔNG có `HotelId` và chức năng KHÔNG yêu cầu chọn khách sạn. | BR-M01-015, A-10 |
| R-01-07-17 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang; thứ tự mặc định `Id` giảm dần; danh sách chọn của module khác (VW-10) sắp theo `Name` tăng dần theo bảng so sánh tiếng Việt. | BR-M01-040, BR-M01-050 |
| R-01-07-18 | Ba dòng khởi tạo do script cài đặt ghi, cùng giao dịch cơ sở dữ liệu với dòng `SeedLedger` tương ứng (`CatalogTable` = `Payment`, `SeedKey` = `Code` của dòng khởi tạo, so không phân biệt hoa thường); KHÔNG do màn hình tạo. Khi nạp lại, dòng đã có trong `SeedLedger` thì bỏ qua, kể cả khi bản ghi đã bị xoá hoặc đã đổi `Code` / `Name`, và không ghi đè giá trị nào của bản ghi đang có. Dòng chưa có trong `SeedLedger` mà `Name` trùng bản ghi khác `Code` thì bỏ qua, ghi "trùng tên" vào kết quả nạp và KHÔNG ghi `SeedLedger` (mặc định của SRS, OQ-M01-014 còn mở). | BR-M01-034, BR-M01-035, BR-M01-049, A-58, A-60 [AI đề xuất: tách thành quy tắc riêng theo soát chéo, Q-73] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Mã không được để trống" / "Tên không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" dưới trường, không ghi |
| `Code` sai tập ký tự | CODE_CHARSET | "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" dưới trường `Code` |
| Trùng `Code` hoặc `Name` | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi bản ghi; không lọc theo khách sạn (danh mục dùng chung).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M01-F07-VIEW, -ADD, -EDIT, -DELETE.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Payment` | SELECT | `Id`, `Code`, `Name`, `Status`, `CreatedDate`, `UpdatedDate` |
| `Payment` | INSERT | `Code`, `Name`, `Status`, `CreatedDate`, `CreatedUser` |
| `Payment` | UPDATE | `Code`, `Name`, `Status`, `UpdatedDate`, `UpdatedUser` |
| `Payment` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Reservation` (MOD-06, bảng đã có ở `sql-table/`, A-70) | SELECT COUNT | `PaymentId` — đếm tham chiếu khi xoá hoặc ngừng sử dụng |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F07_hinh-thuc-thanh-toan`). **SRS không có mockup hay yêu cầu giao diện** nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách hình thức thanh toán (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Nút **Lịch sử** ở đầu trang mở nhật ký thao tác (popup lịch sử của lõi). Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách hình thức thanh toán.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Không sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột (Mã, Tên, Trạng thái); sắp xếp mặc định `Id` giảm dần; phân trang 50 dòng (tối đa 100). Trạng thái hiện bằng pill có viền ("Sử dụng" / "Ngừng sử dụng"). Rỗng chưa có dữ liệu: "Chưa có hình thức thanh toán" + nút "Thêm hình thức thanh toán"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Ô: Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô; khi thêm, công tắc Trạng thái bật sẵn.

**Hình phác (M1 / M2).**
```
 M1                                              M2 (md)
 [Thêm mới] [Lịch sử]    Tất cả | Sử dụng | Ngừng     Hình thức thanh toán
 STT Mã            Tên            Trạng thái          Mã*   [ THE ]
  1  THE           Thẻ            Sử dụng             Tên*  [ Thẻ ]
  2  CHUYEN_KHOAN  Chuyển khoản   Sử dụng             Trạng thái (●)
  ...                                                 [Xoá]    [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-01-07-1 | Tìm ở **tiêu đề cột** (Mã, Tên) — thay "ô tìm nhanh" chung của SRS (LF-M01-01 bước 2); tìm theo `Code` hoặc `Name` vẫn làm được | Thêm một ô "Tìm nhanh" chung: trái luật L4 của khung FE (cấm ô tìm riêng ngoài lưới), cần ngoại lệ có tên |
| UI-01-07-2 | Không có Xuất / Nhập Excel (SRS MOD-01: không có xuất file hay in) | Thêm `Xuất Excel` theo chuẩn list của khung FE (R83): thêm endpoint `Export` |
| UI-01-07-3 | Lưu xong đóng hộp thoại và nạp lại danh sách (SRS OQ-M01-005 đang mở) | Giữ hộp thoại mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |


## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- Đếm tham chiếu qua `Reservation` (MOD-06): bảng đã có ở `sql-table/` (A-70) và được khai ở `tables:` là chỉ đọc; hàm đếm DC-12 tính được khoá ngoại này.
- OQ-M01-005 (và OQ-M01-014 vì danh mục có dữ liệu khởi tạo): SRS còn ghi mở; dev duyệt đợt 1 theo mặc định (A-67). Mặc định đang dùng: Lưu xong đóng hộp thoại và nạp lại danh sách (OQ-M01-005); dòng khởi tạo "trùng tên" không ghi `SeedLedger`, lần nạp sau thử lại, và không có công cụ xoá `SeedLedger` (OQ-M01-014, R-01-07-18).
- Đã bổ sung R-01-07-18 theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev duyệt gộp ở bước kế).
