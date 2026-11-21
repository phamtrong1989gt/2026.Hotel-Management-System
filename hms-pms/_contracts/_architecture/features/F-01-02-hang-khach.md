---
id: F-01-02
name: Hạng khách
module: SharedCatalog
module_no: 1
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-01_danh-muc-dung-chung/04_F02_hang-khach.md, A-58, A-59, A-60, A-65]
tables:
  - sql-table/GuestClass.sql | doc-ghi
  - sql-table/Customer.sql | chi-doc
enums: []
open: []
---

# F-01-02 — Hạng khách

## Mục tiêu
Quản lý danh mục phân hạng khách (ví dụ Thường, VIP, VVIP) gán cho khách hàng. Hạng chỉ là nhãn CRM, không ảnh hưởng giá; hạng bật cờ nổi bật là điều kiện để MOD-06 hiện banner nổi bật khi mở đơn hoặc Check-in.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Không cần chọn khách sạn: danh mục dùng chung (BR-M01-015).

## Luồng chính
**Xem danh sách** (M01-F02-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) theo `Id` giảm dần.
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M01-F02-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật, cờ Nổi bật tắt (`IsHighlighted` mặc định false).
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, tập ký tự, rồi trùng `Code` và `Name`; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách [chờ OQ-M01-005 của SRS: giữ mặc định này].

**Sửa** (M01-F02-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt: đếm tham chiếu; lớn hơn 0 thì hiện cảnh báo, người dùng xác nhận mới ghi, từ chối thì giữ hộp thoại sửa.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Xoá** (M01-F02-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống đếm bản ghi đang tham chiếu.
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-01-02-1 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu; chỉ gồm chữ không dấu, chữ số, gạch dưới, gạch nối, không có khoảng trắng giữa (kiểm ở máy chủ, kể cả gọi thẳng API). | BR-M01-001, BR-M01-047, BR-M01-048 |
| R-01-02-2 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu; độ dài tính sau khi bỏ khoảng trắng. | BR-M01-003, BR-M01-047 |
| R-01-02-3 | `Code` duy nhất vĩnh viễn trong toàn hệ thống, không phân biệt hoa thường, kể cả bản ghi đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`); "a1" trùng "A1". | BR-M01-002, BR-M01-005 |
| R-01-02-4 | `Name` duy nhất vĩnh viễn trong toàn hệ thống, không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả bản ghi Ngừng sử dụng. Mã hoặc tên của bản ghi đã xoá thật được dùng lại; của bản ghi chỉ Ngừng sử dụng thì không. | BR-M01-004, BR-M01-005 |
| R-01-02-5 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M01-006, BR-M01-007 |
| R-01-02-6 | Khi sửa không trường nào bị khoá sau khi tạo, kể cả `Code` (bản ghi khác tham chiếu theo `Id`). | BR-M01-008 |
| R-01-02-7 | `Status` mặc định true (Sử dụng) khi thêm. Bản ghi Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M01-009, BR-M01-010 |
| R-01-02-8 | Đổi `Status` từ true sang false rồi Lưu: gọi hàm đếm tham chiếu (DC-12); đếm lớn hơn 0 thì hiện cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. | BR-M01-039 |
| R-01-02-9 | Xoá: đếm tham chiếu trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M01-011, BR-M01-012 |
| R-01-02-10 | `Note` không bắt buộc, tối đa 2000 ký tự, ô nhập nhiều dòng. | BR-M01-019 |
| R-01-02-11 | Hạng khách KHÔNG ảnh hưởng giá phòng hay giá dịch vụ; chỉ là nhãn CRM. | BR-M01-020 |
| R-01-02-12 | `IsHighlighted` là cột bit, mặc định false khi thêm, công bố cho module khác qua VW-10; khách thuộc hạng bật cờ thì MOD-06 hiện banner nổi bật khi mở đơn hoặc Check-in. MOD-01 chỉ lưu và công bố cờ, không hiển thị banner. | BR-M01-021, QĐ #5 |
| R-01-02-13 | Chặn xoá khi còn `Customer` tham chiếu `GuestClassId`; chỉ được Ngừng sử dụng. Bảng `Customer` ở MOD-03 đã có ở `sql-table/` (A-68): hàm đếm DC-12 tính khoá ngoại này. | BR-M01-022, DC-12 |
| R-01-02-14 | Dữ liệu khởi tạo ba hạng (`THUONG`, `VIP`, `VVIP`; hai hạng sau bật `IsHighlighted`) nạp bằng script cài đặt, là bản ghi thường: sửa, ngừng, xoá được; nạp lại không ghi đè. | BR-M01-046, D88 |
| R-01-02-15 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Dữ liệu nạp khởi tạo ghi `CreatedUser` = 0 (A-59). | BR-M01-013, BR-M01-036, A-59 |
| R-01-02-16 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M01-014, Q-08 CO-7 |
| R-01-02-17 | Bảng KHÔNG có `HotelId` và chức năng KHÔNG yêu cầu chọn khách sạn. | BR-M01-015, A-10 |
| R-01-02-18 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang; thứ tự mặc định `Id` giảm dần; danh sách chọn của module khác (VW-10) sắp theo `Name` tăng dần theo bảng so sánh tiếng Việt. | BR-M01-040, BR-M01-050 |
| R-01-02-19 | Ba dòng khởi tạo do script cài đặt ghi, cùng giao dịch cơ sở dữ liệu với dòng `SeedLedger` tương ứng (`CatalogTable` = `GuestClass`, `SeedKey` = `Code` của dòng khởi tạo, so không phân biệt hoa thường); KHÔNG do màn hình tạo. Khi nạp lại, dòng đã có trong `SeedLedger` thì bỏ qua, kể cả khi bản ghi đã bị xoá hoặc đã đổi `Code` / `Name`, và không ghi đè giá trị nào của bản ghi đang có. Dòng chưa có trong `SeedLedger` mà `Name` trùng bản ghi khác `Code` thì bỏ qua, ghi "trùng tên" vào kết quả nạp và KHÔNG ghi `SeedLedger` (mặc định của SRS, OQ-M01-014 còn mở). | BR-M01-034, BR-M01-035, BR-M01-049, A-58, A-60 [AI đề xuất: tách thành quy tắc riêng theo soát chéo, Q-73] |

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
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M01-F02-VIEW, -ADD, -EDIT, -DELETE.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `GuestClass` | SELECT | `Id`, `Code`, `Name`, `Note`, `IsHighlighted`, `Status`, `CreatedDate`, `UpdatedDate` |
| `GuestClass` | INSERT | `Code`, `Name`, `Note`, `IsHighlighted`, `Status`, `CreatedDate`, `CreatedUser` |
| `GuestClass` | UPDATE | `Code`, `Name`, `Note`, `IsHighlighted`, `Status`, `UpdatedDate`, `UpdatedUser` |
| `GuestClass` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Customer` (MOD-03, bảng đã có ở `sql-table/`, A-68) | SELECT COUNT | `GuestClassId` — đếm tham chiếu khi xoá hoặc ngừng sử dụng |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F02_hang-khach`). **SRS không có mockup hay yêu cầu giao diện** nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách hạng khách (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Nút **Lịch sử** ở đầu trang mở nhật ký thao tác (popup lịch sử của lõi). Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách hạng khách.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Không sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Ghi chú (cắt, rê chuột xem đủ) · Nổi bật (dấu ✓) · Trạng thái · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột (Mã, Tên, Trạng thái); sắp xếp mặc định `Id` giảm dần; phân trang 50 dòng (tối đa 100). Trạng thái hiện bằng pill có viền ("Sử dụng" / "Ngừng sử dụng"). Rỗng chưa có dữ liệu: "Chưa có hạng khách" + nút "Thêm hạng khách"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Ô: Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Ghi chú (nhiều dòng, ≤ 2000), Nổi bật (công tắc, tắt sẵn), Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô; khi thêm, công tắc Trạng thái bật sẵn.

**Hình phác (M1 / M2).**
```
 M1                                              M2 (md)
 [Thêm mới] [Lịch sử]    Tất cả | Sử dụng | Ngừng     Hạng khách
 STT Mã     Tên    Ghi chú   Nổi bật  Trạng thái      Mã*      [ VIP        ]
  1  VVIP   VVIP             ✓       Sử dụng        Tên*     [ VIP        ]
  2  VIP    VIP              ✓       Sử dụng        Ghi chú  [            ]
  3  THUONG Thường                   Sử dụng        Nổi bật  (●) Trạng thái (●)
                                                     [Xoá]            [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-01-02-1 | Tìm ở **tiêu đề cột** (Mã, Tên) — thay "ô tìm nhanh" chung của SRS (LF-M01-01 bước 2); tìm theo `Code` hoặc `Name` vẫn làm được | Thêm một ô "Tìm nhanh" chung: trái luật L4 của khung FE (cấm ô tìm riêng ngoài lưới), cần ngoại lệ có tên |
| UI-01-02-2 | Không có Xuất / Nhập Excel (SRS MOD-01: không có xuất file hay in) | Thêm `Xuất Excel` theo chuẩn list của khung FE (R83): thêm endpoint `Export` |
| UI-01-02-3 | Lưu xong đóng hộp thoại và nạp lại danh sách (SRS OQ-M01-005 đang mở) | Giữ hộp thoại mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |
| UI-01-02-4 | Công tắc **Nổi bật** đặt dưới ô Ghi chú, nhãn "Nổi bật (hiện banner khi mở đơn / Check-in)" | Hiện kèm chú thích dài: tốn chỗ ở hộp `md` |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); điểm chung C1–C5 và bảng "Điểm cần dev quyết" ở mục Giao diện.
- Đếm tham chiếu qua `Customer` (MOD-03): bảng đã có ở `sql-table/` (A-68) và được khai ở `tables:` là chỉ đọc; hàm đếm DC-12 tính được khoá ngoại này.
- OQ-M01-005 (và OQ-M01-014 vì danh mục có dữ liệu khởi tạo): SRS còn ghi mở; dev duyệt đợt 1 theo mặc định (A-67). Mặc định đang dùng: Lưu xong đóng hộp thoại và nạp lại danh sách (OQ-M01-005); dòng khởi tạo "trùng tên" không ghi `SeedLedger`, lần nạp sau thử lại, và không có công cụ xoá `SeedLedger` (OQ-M01-014, R-01-02-19).
- Đã bổ sung R-01-02-19 theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev duyệt gộp ở bước kế).
