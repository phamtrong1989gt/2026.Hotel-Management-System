---
id: F-01-05
name: Ghi chú nâng cao
module: SharedCatalog
module_no: 1
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-01_danh-muc-dung-chung/04_F05_ghi-chu-nang-cao.md, A-58, A-59, A-60, A-65, A-83, A-84, A-97]
tables:
  - sql-table/AdvancedNote.sql | doc-ghi
  - sql-table/RoomAdvancedNote.sql | chi-doc
enums: [EAdvancedNoteType]
open: []
---

# F-01-05 — Ghi chú nâng cao

## Mục tiêu
Quản lý danh mục nhãn ghi chú nâng cao của MỘT khách sạn, gắn vào phòng của khách sạn đó (ví dụ "Phòng hướng biển", "Cần dọn kỹ"); mỗi nhãn có thể phân loại hiển thị cho khách hoặc chỉ nhân viên. Danh mục riêng theo khách sạn (A-97).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở là khách sạn của vai trò đang dùng: máy chủ suy `HotelId` từ đơn vị của vai trò, client KHÔNG gửi (A-83); đơn vị chưa được gán khách sạn thì máy chủ chặn. Danh mục thuộc riêng khách sạn đó (A-97, thay BR-M01-015).

## Luồng chính
**Xem danh sách** (M01-F05-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) bản ghi của khách sạn đang mở, theo `Id` giảm dần.
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), loại (`Type`) [AI đề xuất, OQ-M01-003], đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M01-F05-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật, loại (`Type`) trống = chưa phân loại.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, tập ký tự, rồi trùng `Code` và `Name` trong khách sạn đang mở; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi kèm `HotelId` của khách sạn đang mở, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách [chờ OQ-M01-005 của SRS: giữ mặc định này].
5. (Chỉ ở chức năng này) Người dùng có thể bấm **Lưu và tạo mới tiếp** thay cho Lưu: ghi như bước 3–4, rồi làm trống `Code` và `Name`, giữ hộp thoại mở.

**Sửa** (M01-F05-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt: đếm tham chiếu; lớn hơn 0 thì hiện cảnh báo, người dùng xác nhận mới ghi, từ chối thì giữ hộp thoại sửa.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Xoá** (M01-F05-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống đếm bản ghi đang tham chiếu trong khách sạn đang mở.
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

**Thao tác hàng loạt** (M01-F05-BULK)
1. Chọn nhiều dòng bằng ô chọn ở đầu lưới (trong trang hiện tại), mở menu "Hành động (N)": Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt.
2. Xử lý theo từng dòng; kết quả từng dòng (thành công / lỗi và lý do) hiện ở bảng kết quả.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-01-05-1 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu; chỉ gồm chữ không dấu, chữ số, gạch dưới, gạch nối, không có khoảng trắng giữa (kiểm ở máy chủ, kể cả gọi thẳng API). | BR-M01-001, BR-M01-047, BR-M01-048 |
| R-01-05-2 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu; độ dài tính sau khi bỏ khoảng trắng. | BR-M01-003, BR-M01-047 |
| R-01-05-3 | `Code` duy nhất vĩnh viễn trong MỘT khách sạn (theo cặp `HotelId`, `Code`), không phân biệt hoa thường, kể cả bản ghi đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`); "a1" trùng "A1"; hai khách sạn khác nhau được dùng cùng `Code`. | BR-M01-002, BR-M01-005, A-97 |
| R-01-05-4 | `Name` duy nhất vĩnh viễn trong MỘT khách sạn (theo cặp `HotelId`, `Name`), không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả bản ghi Ngừng sử dụng; hai khách sạn khác nhau được dùng cùng `Name`. Trong cùng khách sạn, mã hoặc tên của bản ghi đã xoá thật được dùng lại; của bản ghi chỉ Ngừng sử dụng thì không. | BR-M01-004, BR-M01-005, A-97 |
| R-01-05-5 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; chỉ so với bản ghi của khách sạn đang mở; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M01-006, BR-M01-007, A-97 |
| R-01-05-6 | Khi sửa, Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. Các trường còn lại sửa được (bản ghi khác tham chiếu theo `Id`); riêng `HotelId` không phải ô nhập và bất biến sau khi tạo (R-01-05-17). | BR-M01-008, A-97 (phần «Code sửa được» bị thay), dev 2026-12-09 |
| R-01-05-7 | `Status` mặc định true (Sử dụng) khi thêm. Bản ghi Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M01-009, BR-M01-010 |
| R-01-05-8 | Đổi `Status` từ true sang false rồi Lưu: gọi hàm đếm tham chiếu (DC-12) trong khách sạn đang mở; đếm lớn hơn 0 thì hiện cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. | BR-M01-039, A-97 |
| R-01-05-9 | Xoá: đếm tham chiếu trong khách sạn đang mở trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M01-011, BR-M01-012 |
| R-01-05-10 | `Type` không bắt buộc, chỉ nhận trống, 0 (GuestFacing) hoặc 1 (InternalOnly). Giai đoạn 1 chưa có màn hình cho khách dùng giá trị này: MOD-01 chỉ lưu và công bố `Type` qua VW-10, không tự ẩn hay hiện nhãn theo `Type`. | BR-M01-026 |
| R-01-05-11 | Chặn xoá khi còn `RoomAdvancedNote` tham chiếu (còn phòng của cùng khách sạn gắn nhãn; bảng nối không có `HotelId`, đếm theo `AdvancedNoteId` của nhãn thuộc khách sạn đang mở); chỉ được Ngừng sử dụng. | BR-M01-027, A-97 |
| R-01-05-12 | Danh sách lọc được theo `Type` (kể cả "Chưa phân loại"), thêm vào ô tìm theo khuôn chung [AI đề xuất — SRS OQ-M01-003 còn mở]. | OQ-M01-003 |
| R-01-05-13 | Nút **Lưu và tạo mới tiếp** chỉ hiện khi thêm: lưu bản ghi rồi làm trống `Code` và `Name`, giữ hộp thoại mở để nhập tiếp; khoá khi form chưa hợp lệ hoặc đang xử lý. | M01-F05-SAVE_AND_NEW |
| R-01-05-14 | Không có dữ liệu khởi tạo: quản trị viên tự tạo nhãn cho từng khách sạn (khách sạn mới có danh mục trống). | D88, A-97 |
| R-01-05-15 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Dữ liệu nạp khởi tạo ghi `CreatedUser` = 0 (A-59). | BR-M01-013, BR-M01-036, A-59 |
| R-01-05-16 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M01-014, Q-08 CO-7 |
| R-01-05-17 | Bảng có `HotelId int NOT NULL` (khách sạn sở hữu bản ghi), ghi lúc tạo từ khách sạn đang mở và bất biến sau đó; xem, thêm, sửa, ngừng, xoá và hàng loạt chỉ xử lý bản ghi của khách sạn đang mở: máy chủ lọc theo `HotelId` và từ chối bản ghi của khách sạn khác, kể cả gọi thẳng API theo `Id` (H1, `IHotelScoped`); không có ô chọn khách sạn; không dùng cache danh mục dùng chung của lõi. | A-97 (thay BR-M01-015 và phần danh mục của A-10), A-83, A-84 |
| R-01-05-18 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang; thứ tự mặc định `Id` giảm dần; danh sách chọn của module khác (VW-10) sắp theo `Name` tăng dần theo bảng so sánh tiếng Việt. Danh sách, đếm tổng và VW-10 (ô chọn, tra theo `Id`) chỉ trả bản ghi của khách sạn trong lời gọi [AI đề xuất: lời gọi VW-10 mang `HotelId`, SRS chưa ghi]; bản ghi dùng danh mục (`RoomAdvancedNote`: phòng và nhãn) PHẢI cùng khách sạn, máy chủ kiểm trước khi lưu. | BR-M01-040, BR-M01-050, A-97, A-84 |
| R-01-05-19 | Không còn hiệu lực: chức năng KHÔNG có Xuất Excel (không nút, không endpoint, không quyền `Export`). | dev chốt 2026-11-22 (module AdvancedNote, `_session/decisions.md` #1: không xuất, nhập Excel; đảo UI-01-05-2) |
| R-01-05-20 | Không còn hiệu lực: chức năng KHÔNG có Nhập Excel (không nút, không tệp mẫu, không endpoint). | dev chốt 2026-11-22 (module AdvancedNote, `_session/decisions.md` #1) |
| R-01-05-21 | Thao tác hàng loạt chỉ áp cho bản ghi của khách sạn đang mở (máy chủ từ chối bản ghi khách sạn khác, A-97), xử lý TỪNG dòng, độc lập nhau, kết quả từng dòng hiện ở bảng kết quả hàng loạt; mỗi dòng đổi ghi nhật ký như thao tác đơn (R-01-05-16); theo quyền của hành động đơn tương ứng (Xoá = `Delete`, Đặt Sử dụng / Ngừng sử dụng = `Edit`; không có "Xuất đã chọn", dev chốt 2026-11-22). Không có hành động đổi Loại hàng loạt. | dev 2026-11-21 (gen-module 04, "chốt" — như #3 BookingStatus) |
| R-01-05-22 | Xoá hàng loạt: kiểm tham chiếu từng dòng theo R-01-05-9; dòng còn `RoomAdvancedNote` tham chiếu thì chặn (IN_USE) và giữ nguyên, các dòng khác vẫn xoá; hộp xác nhận có ô "Tôi hiểu…" (mục phá huỷ của menu hàng loạt). | dev 2026-11-21 (gen-module 04, "chốt" — như #3 BookingStatus), R-01-05-9, R-01-05-11 |
| R-01-05-23 | Đặt Ngừng sử dụng hàng loạt: đếm tham chiếu (trong khách sạn đang mở) của các dòng đang Sử dụng đã chọn; tổng đếm lớn hơn 0 thì hiện MỘT hộp xác nhận chung nêu tổng số bản ghi đang tham chiếu và số theo từng dòng (R-01-05-8); xác nhận thì áp cho mọi dòng đã chọn, từ chối thì không ghi gì. Đặt Sử dụng hàng loạt không cần xác nhận. | dev 2026-11-21 (gen-module 04, "chốt" — như #3 BookingStatus), R-01-05-8 |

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
| `Type` ngoài trống / 0 / 1 | TYPE_INVALID | "Loại không hợp lệ", không ghi |
| Hàng loạt: dòng không còn / còn tham chiếu | NOT_FOUND / IN_USE | ghi lý do vào kết quả của dòng đó; các dòng khác vẫn xử lý |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; thay luật «Code sửa được»] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi bản ghi của khách sạn đang mở; không thấy bản ghi của khách sạn khác (A-97, A-84). Hàng loạt cùng phạm vi này.
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M01-F05-VIEW, -ADD, -EDIT, -DELETE, -SAVE_AND_NEW. Hàng loạt do dev thêm 2026-11-21 (chưa có mã SRS): quyền `Edit` / `Delete` theo R-01-05-21. Không có quyền `Export` (không xuất, nhập Excel, dev chốt 2026-11-22).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `AdvancedNote` | SELECT | `Id`, `Code`, `Name`, `Type`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `AdvancedNote` | INSERT | `HotelId`, `Code`, `Name`, `Type`, `Status`, `CreatedDate`, `CreatedUser` |
| `AdvancedNote` | UPDATE | `Code`, `Name`, `Type`, `Status`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`) |
| `AdvancedNote` | DELETE | một dòng theo `Id` thuộc khách sạn đang mở, chỉ khi không còn tham chiếu (cũng áp cho từng dòng của xoá hàng loạt) |
| `AdvancedNote` | UPDATE (đặt Sử dụng / Ngừng sử dụng hàng loạt) | `Status`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`) |
| `RoomAdvancedNote` | SELECT COUNT | `AdvancedNoteId` của nhãn thuộc khách sạn đang mở — đếm tham chiếu khi xoá hoặc ngừng sử dụng |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định; riêng ô chọn dòng và hành động hàng loạt: dev chốt 2026-11-21 (UI-01-05-5); bỏ xuất / nhập Excel: dev chốt 2026-11-22 (UI-01-05-2 đã đảo): chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F05_ghi-chu-nang-cao`). **SRS không có mockup hay yêu cầu giao diện** nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách ghi chú nâng cao (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Nút **Lịch sử** ở đầu trang mở nhật ký thao tác (popup lịch sử của lõi). Chọn dòng bằng ô chọn rồi mở menu **Hành động (N)**: Đặt Sử dụng ghi ngay; Đặt Ngừng sử dụng mở M6 (`confirm`, `dialog-md`) khi còn tham chiếu; Xoá hàng loạt mở hộp xác nhận có ô "Tôi hiểu…" của lõi; mọi thao tác hàng loạt xong thì hiện bảng kết quả từng dòng (hộp kết quả hàng loạt của lõi). Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách ghi chú nâng cao.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Cột đầu là ô chọn dòng (trước STT); chọn xong hiện menu "Hành động (N)" và "✕ Bỏ chọn". Ở hộp thoại **thêm** có thêm nút `Lưu và tạo mới tiếp`. Hàng chip trạng thái: *Tất cả · Sử dụng · Không sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Loại (Chưa phân loại / Khách thấy được / Chỉ nhân viên thấy) · Trạng thái · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột (Mã, Tên, Trạng thái, Loại); sắp xếp mặc định `Id` giảm dần; phân trang 50 dòng (tối đa 100). Trạng thái hiện bằng pill có viền ("Sử dụng" / "Ngừng sử dụng"). Rỗng chưa có dữ liệu: "Chưa có ghi chú nâng cao" + nút "Thêm ghi chú nâng cao"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Ô: Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Loại (ô chọn: Chưa phân loại · Khách thấy được · Chỉ nhân viên thấy; trống sẵn), Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô; khi thêm, công tắc Trạng thái bật sẵn.

**M5** — không còn (bỏ Nhập Excel, dev chốt 2026-11-22). **M6 — Xác nhận đặt Ngừng sử dụng hàng loạt** (`confirm`, `dialog-md`, Xác nhận / Từ chối): nêu tổng số bản ghi đang tham chiếu và số của từng dòng.

**Hình phác (M1 / M2).**
```
 M1                                              M2 (md)
 [Thêm mới][Lịch sử]              Tất cả | Sử dụng | Ngừng     Ghi chú nâng cao
 STT Mã      Tên            Loại             Trạng thái   Mã*   [ HUONG_BIEN ]
  1  HBIEN   Hướng biển     Khách thấy được  Sử dụng      Tên*  [ Hướng biển ]
  2  DONKY   Cần dọn kỹ     Chỉ nhân viên    Sử dụng      Loại  [ v          ]
  ...                                                     Trạng thái (●)
                                       [Xoá] [Đóng] [Lưu và tạo mới tiếp] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-01-05-1 | Tìm ở **tiêu đề cột** (Mã, Tên) — thay "ô tìm nhanh" chung của SRS (LF-M01-01 bước 2); tìm theo `Code` hoặc `Name` vẫn làm được | Thêm một ô "Tìm nhanh" chung: trái luật L4 của khung FE (cấm ô tìm riêng ngoài lưới), cần ngoại lệ có tên |
| UI-01-05-2 | **KHÔNG** Xuất / Nhập Excel; **CÓ** ô chọn dòng và menu "Hành động (N)" (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt) — dev chốt 2026-11-22, đảo lựa chọn 2026-11-21 (`listStandard.exclude: [export, import]` + lý do) | Xuất / Nhập Excel như #3: thêm endpoint `Export` / nhập và quyền `Export` |
| UI-01-05-3 | Lưu xong đóng hộp thoại và nạp lại danh sách (SRS OQ-M01-005 đang mở) | Giữ hộp thoại mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |
| UI-01-05-4 | Bộ lọc **Loại** là ô chọn ở hàng tìm của cột Loại (chọn một hoặc nhiều giá trị, có "Chưa phân loại") — theo mặc định của SRS OQ-M01-003 | Không lọc theo Loại: giữ khuôn chung, người dùng chỉ tìm theo Mã / Tên |
| UI-01-05-5 | Đặt Ngừng sử dụng hàng loạt: MỘT hộp xác nhận chung nêu tổng số bản ghi còn tham chiếu (R-01-05-23) — dev chốt 2026-11-21 | Xác nhận từng dòng (nhiều hộp) hoặc bỏ qua dòng còn tham chiếu và chỉ ngừng các dòng khác |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- A-97 (2026-11-26): danh mục chuyển sang theo khách sạn. Việc ngoài chức năng này: chép dữ liệu đang có cho MỌI khách sạn đang có và trỏ lại tham chiếu theo `Code` (script chuyển dữ liệu); mã đã sinh theo bản dùng chung phải sửa; tệp luồng chờ dev duyệt sửa.
- **OQ-M01-003** (SRS) — cột `Type` có lọc được không và cách tìm: đang dùng mặc định "khuôn chung + lọc theo `Type`"; chờ dev xác nhận. Vì còn câu này nên `trang_thai: de-xuat`.
