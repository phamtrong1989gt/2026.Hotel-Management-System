---
id: F-02-03
name: Tầng
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F03_tang.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-10, A-59, A-60, A-65, OQ-M02-028]
tables:
  - sql-table/Floor.sql | doc-ghi
  - sql-table/Zone.sql | chi-doc
  - sql-table/Room.sql | chi-doc
enums: []
open: []
---

# F-02-03 — Tầng

## Mục tiêu
Quản lý các tầng của một khu vực trong khách sạn đang mở. Tầng là cấp trung gian giữa khu vực và phòng; thứ tự hiển thị do `Order` quyết định. Là danh mục cấu hình (không đổi trạng thái hồ sơ, không thuộc key nào ở tệp luồng).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở đã có `Id` (A-10) và có ít nhất một khu vực đang Sử dụng (F-02-02); tầng chỉ thêm dưới khu vực đang Sử dụng.

## Luồng chính
**Xem danh sách** (M02-F03-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) tầng của khách sạn đang mở, sắp theo `Order` tăng dần rồi `Code` [theo mặc định OQ-M02-022, SRS còn mở].
2. Người dùng lọc theo khu vực, tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Ngừng sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M02-F03-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống; `ZoneId` điền sẵn bằng khu vực đang lọc (nếu lưới đang lọc đúng một khu vực); `Order` điền sẵn bằng `Order` lớn nhất của các tầng cùng khu vực cộng 1 (1 khi khu vực chưa có tầng); công tắc Trạng thái bật.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ. Xoá trắng ô `Order` thì Lưu khoá và hệ thống không điền lại.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, miền `Order`, khu vực cùng khách sạn và đang Sử dụng, rồi trùng `Code` (theo khách sạn) và `Name` (theo khu vực); có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách (OQ-M02-021 đã đóng theo D89).

**Sửa** (M02-F03-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại; ô khu vực chỉ đọc.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Nếu công tắc Trạng thái đổi từ tắt sang bật: chỉ bật lại được khi khu vực đang Sử dụng. Nếu đổi từ bật sang tắt: còn phòng đang Sử dụng thì chặn (kèm lối "Ngừng sử dụng các phòng của tầng"); không còn thì đếm tham chiếu, lớn hơn 0 thì hiện cảnh báo nêu số theo từng bảng, người dùng xác nhận mới ghi.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Ngừng sử dụng các phòng của tầng** (lối từ BR-M02-097)
1. Khi tầng còn phòng đang Sử dụng, người dùng bấm "Ngừng sử dụng các phòng của tầng".
2. Hệ thống mở màn Phòng (F-02-05) đã lọc theo khu vực và tầng này, chọn sẵn mọi phòng đang Sử dụng của tầng (nhiều hơn CF-10 phòng thì tự chia lô) và đặt sẵn thao tác Ngừng sử dụng hàng loạt; việc ngừng chạy ở F-02-05.

**Xoá** (M02-F03-DELETE)
1. Bấm Xoá: hệ thống đếm bản ghi đang tham chiếu (phòng) bằng hàm đếm của nền tảng (DC-12).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng chuyển sang Ngừng sử dụng.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, nạp lại danh sách; từ chối thì không xoá.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-03-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với bản ghi và từ chối khi sai (kể cả gọi thẳng API); `HotelId` không đổi sau khi tạo. | BR-M02-001, BR-M02-002, A-10 |
| R-02-03-2 | `ZoneId` bắt buộc, phải là khu vực cùng `HotelId`; điền sẵn bằng khu vực đang chọn và KHÔNG đổi được sau khi tạo, kể cả khi sửa. | BR-M02-003, BR-M02-027 |
| R-02-03-3 | `Code` bắt buộc, tối đa 50 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. | BR-M02-005, BR-M02-151 |
| R-02-03-4 | `Code` duy nhất theo `HotelId` (không theo khu vực), không phân biệt hoa thường, tính cả tầng Ngừng sử dụng. Còn mở: SRS hỏi duy nhất theo khách sạn hay theo khu vực; mặc định theo chữ của hợp đồng (theo khách sạn, khách sạn nhiều toà đặt `Code` có tiền tố toà). | BR-M02-005, OQ-M02-028 |
| R-02-03-5 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. | BR-M02-006, BR-M02-151 |
| R-02-03-6 | `Name` duy nhất theo (`HotelId`, `ZoneId`): hai khu vực của cùng khách sạn có thể cùng có tầng "Tầng 5" nhưng một khu vực không có hai tầng cùng tên; so sánh không phân biệt hoa thường, bỏ khoảng trắng đầu cuối, tính cả tầng Ngừng sử dụng ("TẦNG 5 " trùng "Tầng 5"). Trùng thì "Tên đã tồn tại" dưới ô `Name`. | BR-M02-006, BR-M02-095, INV-10 |
| R-02-03-7 | Mã hoặc tên của tầng đã xoá thật được dùng lại; của tầng chỉ Ngừng sử dụng thì KHÔNG được dùng lại. Trùng `Code` thì "Mã đã tồn tại" dưới ô `Code`; khi sửa, kiểm trùng loại trừ chính bản ghi. | BR-M02-007, BR-M02-008 |
| R-02-03-8 | `Order` bắt buộc, số nguyên từ 0 đến 9999, không bắt buộc duy nhất; ngoài khoảng bị từ chối "Thứ tự phải là số nguyên từ 0 đến 9999" ở giao diện lẫn máy chủ. | BR-M02-028, BR-M02-151 |
| R-02-03-9 | Khi mở dòng thêm, `Order` điền sẵn bằng `Order` lớn nhất của các tầng cùng khu vực cộng 1 (1 khi khu vực chưa có tầng) và người dùng sửa được; hệ thống chỉ điền sẵn lúc mở, KHÔNG tự tăng khi lưu và KHÔNG điền lại khi người dùng xoá trắng ô. | BR-M02-028, OQ-M02-050 (đã đóng, D91) |
| R-02-03-10 | `Floor` KHÔNG có cột `Type`. | BR-M02-029 |
| R-02-03-11 | Thêm tầng dưới khu vực đang Ngừng sử dụng bị từ chối "Khu vực [Code] đã ngừng sử dụng"; bật lại `Status` true của tầng khi khu vực đang Ngừng sử dụng bị từ chối "Hãy dùng lại khu vực [Code] trước". Máy chủ đọc lại `Status` của khu vực trong chính giao dịch ghi và giữ khoá hàng khu vực tới khi ghi xong. | BR-M02-152 |
| R-02-03-12 | Chặn Ngừng sử dụng (tắt `Status`) khi tầng còn phòng đang Sử dụng; kèm lối "Ngừng sử dụng các phòng của tầng": mở màn Phòng đã lọc theo khu vực và tầng, chọn sẵn mọi phòng đang Sử dụng (nhiều hơn CF-10 phòng thì tự chia lô), đặt sẵn thao tác Ngừng sử dụng hàng loạt; tắt công tắc tầng chỉ lưu được khi tầng không còn phòng đang Sử dụng. | BR-M02-012, BR-M02-097, DC-13 |
| R-02-03-13 | Ngừng sử dụng khi hàm đếm tham chiếu (DC-12) lớn hơn 0 (còn phòng đã Ngừng sử dụng): hiện cảnh báo nêu số theo từng bảng, chỉ ghi khi người dùng xác nhận. | BR-M02-010, DC-12 |
| R-02-03-14 | Xoá: đếm tham chiếu trước; lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M02-010, BR-M02-011 |
| R-02-03-15 | `Status` mặc định true khi thêm. Tầng Ngừng sử dụng bị ẩn khỏi danh sách chọn tầng khi tạo phòng và ở module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử. | BR-M02-009 |
| R-02-03-16 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; dữ liệu nạp ghi `CreatedUser` = 0. | BR-M02-013, A-59 |
| R-02-03-17 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004 |
| R-02-03-18 | Danh sách phân trang, lọc khu vực, tìm `Code` hoặc `Name`, lọc `Status`, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100; thứ tự mặc định `Order` tăng dần rồi `Code` (SRS còn mở). | LF-M02-01, DC-14, OQ-M02-022 |
| R-02-03-19 | Không có dữ liệu khởi tạo cho `Floor`: quản trị viên tự tạo tầng của từng khu vực. | A-58 |
| R-02-03-20 | Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. | dev 2026-12-09, A-60 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Mã không được để trống" / "Tên không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" dưới trường, không ghi [AI đề xuất câu chữ] |
| `Order` trống, ngoài 0..9999 hoặc không nguyên | ORDER_INVALID | "Thứ tự phải là số nguyên từ 0 đến 9999" dưới ô `Order`, không ghi |
| Trùng `Code` (theo khách sạn) hoặc `Name` (theo khu vực) | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| `ZoneId` thuộc khách sạn khác hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Gửi lệnh sửa có đổi `ZoneId` | ZONE_IMMUTABLE | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Thêm tầng dưới khu vực Ngừng sử dụng | PARENT_INACTIVE | "Khu vực [Code] đã ngừng sử dụng", không ghi |
| Bật lại tầng khi khu vực Ngừng sử dụng | PARENT_INACTIVE | "Hãy dùng lại khu vực [Code] trước", không ghi |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Ngừng sử dụng khi còn phòng đang Sử dụng | CHILD_ACTIVE | Chặn, nêu số phòng đang Sử dụng, kèm lối "Ngừng sử dụng các phòng của tầng" [AI đề xuất câu chữ] |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; luật mới] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi tầng của khách sạn đang mở; không thấy tầng của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F03-VIEW, -ADD, -EDIT, -DELETE. Lối "Ngừng sử dụng các phòng của tầng" chạy bằng mã hành động của F-02-05 (`M02-F05-BULK_DISABLE`) [AI đề xuất, suy từ BR-M02-097].

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Floor` | SELECT | `Id`, `ZoneId`, `Code`, `Name`, `Order`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `Floor` | INSERT | `HotelId`, `ZoneId`, `Code`, `Name`, `Order`, `Status`, `CreatedDate`, `CreatedUser` |
| `Floor` | UPDATE | `Code`, `Name`, `Order`, `Status`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`, `ZoneId`) |
| `Floor` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Zone` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `Status` — danh sách khu vực để lọc và để chọn khi thêm; đọc lại `Status` của khu vực trong giao dịch ghi và giữ khoá hàng (BR-M02-152) |
| `Room` | SELECT COUNT | `FloorId` — đếm phòng đang Sử dụng (chặn Ngừng sử dụng) và đếm tham chiếu (DC-12) |

Bảng của module khác tham chiếu tới `Floor` (nếu có) do hàm đếm DC-12 của nền tảng tính, đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký (A-60: không có khoá ngoại vật lý); bảng của các module đó đã có ở `sql-table/` (A-68, A-70, A-72, A-74), theo DDL hiện tại chỉ `Room` mang `FloorId` và đã khai ở `tables:` là chỉ đọc. Không phát sự kiện.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F03_tang`); vị trí tab lấy từ bố cục 7 tab ở `00_index` của SRS. **SRS chỉ mô tả bằng chữ (thanh tab ngang theo khu vực, nút, cột), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách tầng (`list`, nội dung của tab 4 "Tầng" trong hộp cấu hình khách sạn của F-02-01) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung) → **Xoá** (hộp sửa hoặc menu dòng) → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi chỉ còn tham chiếu đã ngừng → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`). Tắt công tắc khi còn phòng đang Sử dụng: hộp M2 giữ mở, hiện lỗi và nút **Ngừng sử dụng các phòng của tầng** → chuyển sang màn Phòng (F-02-05 M1) đã lọc theo khu vực và tầng. Nút **Lịch sử** mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách tầng.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Khu vực · Thứ tự · Mã · Tên · Trạng thái (pill có viền) · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột: Khu vực (chọn nhiều, thay thanh tab khu vực của SRS — xem UI-02-03-2), Mã, Tên, Trạng thái; sắp xếp mặc định `Order` tăng dần rồi `Code`; phân trang 50 dòng (tối đa 100). Cột tác vụ: `Sửa`; menu ⋮: "Ngừng sử dụng các phòng của tầng" (chỉ khi tầng còn phòng Sử dụng), `Lịch sử`, `Xoá` (cuối, đỏ). Rỗng chưa có dữ liệu: "Chưa có tầng" + nút "Thêm tầng" (nếu khách sạn chưa có khu vực đang Sử dụng thì nút khoá kèm "Hãy tạo khu vực trước"); rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Form 5 ô chia 2 nhóm có tiêu đề (khung form-dialog). Nhóm "Thông tin chính": Khu vực* (ô chọn, chỉ khu vực đang Sử dụng của khách sạn; điền sẵn khi lưới đang lọc đúng một khu vực; **chỉ đọc khi sửa**, có dòng gợi ý "Không đổi được sau khi tạo"), Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200). Nhóm "Thiết lập": Thứ tự* (số nguyên 0–9999; điền sẵn lớn nhất của khu vực cộng 1; xoá trắng thì Lưu khoá), Trạng thái (công tắc, bật sẵn). Khi công tắc bị chặn vì còn phòng đang Sử dụng: `g-note` nêu số phòng và nút phụ `Ngừng sử dụng các phòng của tầng`. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng`, `Xoá` (chỉ khi sửa), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô.

**M3 / M4.** M3: "Xoá tầng [Tên] của [Khu vực]?", câu hậu quả "Tầng chưa có phòng nào; xoá xong mã và tên dùng lại được", nút `Xoá` / `Huỷ`. M4: "Ngừng sử dụng tầng [Tên]?", nêu số bản ghi còn tham chiếu theo từng bảng, nút `Ngừng sử dụng` / `Huỷ`.

**Hình phác (M1 / M2).**
```
 M1                                                          M2 (md)
 [Thêm mới] [Lịch sử]     Tất cả | Sử dụng | Ngừng            Tầng
 STT Khu vực  Thứ tự Mã    Tên      Trạng thái                 -- Thông tin chính --
  1  Toà A    1      A_T1  Tầng 1   Sử dụng                    Khu vực* [ Toà A      v ]
  2  Toà A    2      A_T2  Tầng 2   Sử dụng                    Mã*      [ A_T3         ]
  3  Toà B    1      B_T1  Tầng 1   Sử dụng                    Tên*     [ Tầng 3       ]
  ...                                                          -- Thiết lập --
                                                               Thứ tự*  [ 3            ]
                                                               Trạng thái (●)
                                                               [Xoá]            [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-03-1 | Thêm / sửa bằng hộp thoại `form-dialog` `dialog-md` (điểm chung C4), thay "dòng sửa tại chỗ" của SRS; khung FE không có kiểu sửa tại chỗ trên dòng (đã tìm, không thấy) | Giữ sửa tại chỗ: dựng điều khiển mới, cần ngoại lệ có tên (chưa kiểm khả thi) |
| UI-02-03-2 | Khu vực là **cột** "Khu vực" có ô lọc chọn nhiều ở tiêu đề cột; trong hộp thêm là ô chọn, điền sẵn theo bộ lọc. Lý do: luật L4 cấm tab / nút phạm vi riêng ngoài lưới | Hàng tab ngang theo khu vực đúng chữ SRS (`ZoneId` điền sẵn bằng tab đang chọn, BR-M02-027): dựng bằng `g-tabs` kiểu chỉ-đầu-tab (mẫu `port-statistics`, lõi chưa có input `headerOnly`, chưa kiểm cho trường hợp này), cần ngoại lệ có tên với luật L4 |
| UI-02-03-3 | Tìm ở **tiêu đề cột** (Mã, Tên) — thay "ô tìm nhanh" của SRS (điểm chung C1) | Thêm ô "Tìm nhanh" chung: trái luật L4, cần ngoại lệ có tên |
| UI-02-03-4 | Không có Xuất / Nhập Excel (điểm chung C3) | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` |
| UI-02-03-5 | `Order` điền sẵn lúc mở hộp thêm theo khu vực đang chọn; nếu người dùng đổi khu vực trong hộp thêm khi chưa sửa tay `Order` thì tính lại theo khu vực mới [AI đề xuất] | Chỉ điền một lần theo khu vực đang lọc, đổi khu vực trong hộp không tính lại (đúng chữ BR-M02-028 "chỉ điền lúc mở") |
| UI-02-03-6 | Nút "Ngừng sử dụng các phòng của tầng" có ở hộp sửa (khi công tắc bị chặn) và ở menu ⋮ của dòng; mở F-02-05 M1 đã lọc khu vực và tầng, "chọn theo bộ lọc" (xem UI-02-05-6) | Chỉ đặt ở hộp sửa |
| UI-02-03-7 | M1 là nội dung của tab 4 trong hộp cấu hình khách sạn; vị trí cuối do F-02-01 quyết | Màn riêng trong menu: F-02-01 phải bỏ tab này |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- **OQ-M02-028** (SRS) — `Floor.Code` duy nhất theo khách sạn hay theo khu vực: đang dùng mặc định "theo khách sạn" (đúng DDL `UX_Floor_HotelId_Code`; `Name` duy nhất theo khu vực, `UX_Floor_HotelId_ZoneId_Name`); đổi sang theo khu vực thì phải sửa chỉ mục ở `sql-table/Floor.sql` và R-02-03-4. Vì còn câu này nên `trang_thai: de-xuat`.
- OQ-M02-022 (SRS, thứ tự sắp xếp mặc định) còn mở nhưng không làm đổi `trang_thai` theo A-65; đang dùng `Order` tăng dần rồi `Code`.
- Đã sửa theo soát chéo 2026-11-21 (A-81, mặc định ◐ của AI): nhãn bộ lọc "Ngừng sử dụng"; DC-12 đếm qua danh sách tham chiếu logic, không phải khoá ngoại vật lý (A-60).
