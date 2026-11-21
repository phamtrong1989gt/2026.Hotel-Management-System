---
id: F-01-03
name: Đơn vị tính
module: SharedCatalog
module_no: 1
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-01_danh-muc-dung-chung/04_F03_don-vi-tinh.md, A-58, A-59, A-60, A-65]
tables:
  - sql-table/Unit.sql | doc-ghi
  - sql-table/Service.sql | chi-doc
  - sql-table/Product.sql | chi-doc
enums: []
open: []
---

# F-01-03 — Đơn vị tính

## Mục tiêu
Quản lý danh mục đơn vị đo (Cái, Chai, Lon, Đêm, Giờ, Phần…) gán cho dịch vụ và sản phẩm. Dùng chung vì đơn vị đo không khác nhau giữa các khách sạn.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Không cần chọn khách sạn: danh mục dùng chung (BR-M01-015).

## Luồng chính
**Xem danh sách** (M01-F03-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) theo `Id` giảm dần.
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M01-F03-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, tập ký tự, rồi trùng `Code` và `Name`; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách [chờ OQ-M01-005 của SRS: giữ mặc định này].

**Sửa** (M01-F03-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
2b. Nếu `Name` đổi và đơn vị còn bản ghi tham chiếu: hiện cảnh báo đổi tên (nêu tổng và số theo từng bảng); Xác nhận thì gửi `ConfirmUnitRename` = true và tiếp tục, Từ chối thì không ghi, giữ hộp thoại sửa.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt: đếm tham chiếu; lớn hơn 0 thì hiện cảnh báo, người dùng xác nhận mới ghi, từ chối thì giữ hộp thoại sửa.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Xoá** (M01-F03-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống đếm bản ghi đang tham chiếu.
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-01-03-1 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu; chỉ gồm chữ không dấu, chữ số, gạch dưới, gạch nối, không có khoảng trắng giữa (kiểm ở máy chủ, kể cả gọi thẳng API). | BR-M01-001, BR-M01-047, BR-M01-048 |
| R-01-03-2 | `Name` bắt buộc, tối đa 100 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu; độ dài tính sau khi bỏ khoảng trắng. | BR-M01-003, BR-M01-047 |
| R-01-03-3 | `Code` duy nhất vĩnh viễn trong toàn hệ thống, không phân biệt hoa thường, kể cả bản ghi đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`); "a1" trùng "A1". | BR-M01-002, BR-M01-005 |
| R-01-03-4 | `Name` duy nhất vĩnh viễn trong toàn hệ thống, không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả bản ghi Ngừng sử dụng. Mã hoặc tên của bản ghi đã xoá thật được dùng lại; của bản ghi chỉ Ngừng sử dụng thì không. | BR-M01-004, BR-M01-005 |
| R-01-03-5 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M01-006, BR-M01-007 |
| R-01-03-6 | Khi sửa không trường nào bị khoá sau khi tạo, kể cả `Code` (bản ghi khác tham chiếu theo `Id`). | BR-M01-008 |
| R-01-03-7 | `Status` mặc định true (Sử dụng) khi thêm. Bản ghi Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M01-009, BR-M01-010 |
| R-01-03-8 | Đổi `Status` từ true sang false rồi Lưu: gọi hàm đếm tham chiếu (DC-12); đếm lớn hơn 0 thì hiện cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. | BR-M01-039 |
| R-01-03-9 | Xoá: đếm tham chiếu trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M01-011, BR-M01-012 |
| R-01-03-10 | Chặn xoá khi còn `Service` hoặc `Product` tham chiếu `UnitId`; chỉ được Ngừng sử dụng. | BR-M01-023 |
| R-01-03-11 | Đổi `Name` (giá trị sau khi bỏ khoảng trắng khác giá trị đang lưu; chỉ đổi hoa thường hay dấu cũng là đổi) khi đơn vị còn bản ghi tham chiếu: hiện cảnh báo "Đơn vị tính đang được N bản ghi khác sử dụng: [bảng] n; [bảng] n. Đổi tên làm các bản ghi đó hiển thị tên mới đi kèm số lượng đã ghi. Xác nhận đổi tên?"; chỉ ghi khi người dùng xác nhận. Không đổi `Name` hoặc đếm bằng 0 thì không cảnh báo. | BR-M01-056, D91, DC-12 |
| R-01-03-12 | Lệnh sửa mang tham số `ConfirmUnitRename` (bit, đầu vào của lệnh, không lưu ở `Unit`, mặc định false). Máy chủ TỪ CHỐI đổi `Name` của đơn vị còn tham chiếu khi tham số khác true, kể cả gọi thẳng API ("Đơn vị tính đang được sử dụng, cần xác nhận đổi tên"), không ghi gì. Đổi `Code` không cảnh báo vì bản ghi khác tham chiếu theo `Id`. | BR-M01-056, BR-M01-008 |
| R-01-03-13 | Một lần Lưu vừa đổi `Name` vừa tắt `Status`: hộp thoại đổi tên (BR-M01-056) hiện trước hộp thoại ngừng sử dụng (BR-M01-039); từ chối ở hộp nào cũng không ghi gì. | BR-M01-056, OQ-M01-017 (đã đóng, D91) |
| R-01-03-14 | Dữ liệu khởi tạo sáu đơn vị: `CAI`, `CHAI`, `LON`, `DEM`, `GIO`, `PHAN`; là bản ghi thường. | D88 |
| R-01-03-15 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Dữ liệu nạp khởi tạo ghi `CreatedUser` = 0 (A-59). | BR-M01-013, BR-M01-036, A-59 |
| R-01-03-16 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M01-014, Q-08 CO-7 |
| R-01-03-17 | Bảng KHÔNG có `HotelId` và chức năng KHÔNG yêu cầu chọn khách sạn. | BR-M01-015, A-10 |
| R-01-03-18 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang; thứ tự mặc định `Id` giảm dần; danh sách chọn của module khác (VW-10) sắp theo `Name` tăng dần theo bảng so sánh tiếng Việt. | BR-M01-040, BR-M01-050 |
| R-01-03-19 | Sáu dòng khởi tạo do script cài đặt ghi, cùng giao dịch cơ sở dữ liệu với dòng `SeedLedger` tương ứng (`CatalogTable` = `Unit`, `SeedKey` = `Code` của dòng khởi tạo, so không phân biệt hoa thường); KHÔNG do màn hình tạo. Khi nạp lại, dòng đã có trong `SeedLedger` thì bỏ qua, kể cả khi bản ghi đã bị xoá hoặc đã đổi `Code` / `Name`, và không ghi đè giá trị nào của bản ghi đang có. Dòng chưa có trong `SeedLedger` mà `Name` trùng bản ghi khác `Code` thì bỏ qua, ghi "trùng tên" vào kết quả nạp và KHÔNG ghi `SeedLedger` (mặc định của SRS, OQ-M01-014 còn mở). | BR-M01-034, BR-M01-035, BR-M01-049, A-58, A-60 [AI đề xuất: tách thành quy tắc riêng theo soát chéo, Q-73] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Mã không được để trống" / "Tên không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 100 ký tự" dưới trường, không ghi |
| `Code` sai tập ký tự | CODE_CHARSET | "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" dưới trường `Code` |
| Trùng `Code` hoặc `Name` | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Đổi `Name` đơn vị còn tham chiếu khi chưa xác nhận | UNIT_RENAME_UNCONFIRMED | "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên", không ghi (kể cả gọi thẳng API) |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi bản ghi; không lọc theo khách sạn (danh mục dùng chung).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M01-F03-VIEW, -ADD, -EDIT, -DELETE.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Unit` | SELECT | `Id`, `Code`, `Name`, `Status`, `CreatedDate`, `UpdatedDate` |
| `Unit` | INSERT | `Code`, `Name`, `Status`, `CreatedDate`, `CreatedUser` |
| `Unit` | UPDATE | `Code`, `Name`, `Status`, `UpdatedDate`, `UpdatedUser` |
| `Unit` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Service` | SELECT COUNT | `UnitId` — đếm tham chiếu khi xoá, ngừng sử dụng, đổi tên |
| `Product` | SELECT COUNT | `UnitId` — như trên |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F03_don-vi-tinh`). **SRS không có mockup hay yêu cầu giao diện** nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách đơn vị tính (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Đổi `Name` của đơn vị còn tham chiếu → M5 Cảnh báo đổi tên (`confirm`, `dialog-md`; nêu tổng và số theo từng bảng; hiện **trước** M4 khi vừa đổi tên vừa tắt trạng thái). Nút **Lịch sử** ở đầu trang mở nhật ký thao tác (popup lịch sử của lõi). Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách đơn vị tính.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Không sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột (Mã, Tên, Trạng thái); sắp xếp mặc định `Id` giảm dần; phân trang 50 dòng (tối đa 100). Trạng thái hiện bằng pill có viền ("Sử dụng" / "Ngừng sử dụng"). Rỗng chưa có dữ liệu: "Chưa có đơn vị tính" + nút "Thêm đơn vị tính"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Ô: Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 100), Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô; khi thêm, công tắc Trạng thái bật sẵn.

**Hình phác (M1 / M2).**
```
 M1                                              M2 (md)
 [Thêm mới] [Lịch sử]    Tất cả | Sử dụng | Ngừng     Đơn vị tính
 STT Mã     Tên     Trạng thái   Ngày tạo            Mã*   [ CHAI ]
  1  PHAN   Phần    Sử dụng      ...                 Tên*  [ Chai ]
  2  GIO    Giờ     Sử dụng      ...                 Trạng thái (●)
  ...                                                [Xoá]    [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-01-03-1 | Tìm ở **tiêu đề cột** (Mã, Tên) — thay "ô tìm nhanh" chung của SRS (LF-M01-01 bước 2); tìm theo `Code` hoặc `Name` vẫn làm được | Thêm một ô "Tìm nhanh" chung: trái luật L4 của khung FE (cấm ô tìm riêng ngoài lưới), cần ngoại lệ có tên |
| UI-01-03-2 | Không có Xuất / Nhập Excel (SRS MOD-01: không có xuất file hay in) | Thêm `Xuất Excel` theo chuẩn list của khung FE (R83): thêm endpoint `Export` |
| UI-01-03-3 | Lưu xong đóng hộp thoại và nạp lại danh sách (SRS OQ-M01-005 đang mở) | Giữ hộp thoại mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |
| UI-01-03-4 | Cảnh báo đổi tên (M5) là hộp xác nhận hai nút "Xác nhận đổi tên" / "Từ chối", nội dung nêu tổng N và số theo từng bảng (`Service`, `Product`) | Chỉ hiện một dòng tổng, không chia theo bảng: ít thông tin hơn SRS BR-M01-056 |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- OQ-M01-005 (và OQ-M01-014 vì danh mục có dữ liệu khởi tạo): SRS còn ghi mở; dev duyệt đợt 1 theo mặc định (A-67). Mặc định đang dùng: Lưu xong đóng hộp thoại và nạp lại danh sách (OQ-M01-005); dòng khởi tạo "trùng tên" không ghi `SeedLedger`, lần nạp sau thử lại, và không có công cụ xoá `SeedLedger` (OQ-M01-014, R-01-03-19).
- Đã bổ sung R-01-03-19 theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev duyệt gộp ở bước kế).
