---
id: F-02-02
name: Khu vực
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F02_khu-vuc.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-10, A-59, A-60, A-65, OQ-M02-013, OQ-M02-051]
tables:
  - sql-table/Zone.sql | doc-ghi
  - sql-table/Floor.sql | chi-doc
  - sql-table/Room.sql | chi-doc
enums: [EZoneType]
open: []
---

# F-02-02 — Khu vực

## Mục tiêu
Quản lý các khu vực của MỘT khách sạn (khu phòng nghỉ, bếp, SPA, khu khác). Chỉ khu vực loại `Hotel` đang Sử dụng mới gán được cho phòng và mới hiện trên sơ đồ phòng; vì vậy khách sạn cần ít nhất một khu vực loại `Hotel` trước khi tạo phòng. Là danh mục cấu hình (không đổi trạng thái hồ sơ, không thuộc key nào ở tệp luồng).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở đã có `Id` (đã tạo ở F-02-01): client gửi `HotelId` trong mỗi request, máy chủ lọc theo `HotelId` và từ chối khách sạn khác (A-10).

## Luồng chính
**Xem danh sách** (M02-F02-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) của khu vực thuộc khách sạn đang mở, sắp theo `Code` tăng dần [theo mặc định OQ-M02-022, SRS còn mở].
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Ngừng sử dụng) hoặc `Type`, đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M02-F02-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, `Type` mặc định "Khác", công tắc Trạng thái bật.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, miền `Type`, rồi trùng `Code` và `Name` trong khách sạn; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; nếu `Type` là "Khác" thì hiện thêm cảnh báo mềm (không chặn); đóng hộp thoại và nạp lại danh sách (OQ-M02-021 đã đóng theo D89).

**Sửa** (M02-F02-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi; đổi `Type` sang giá trị khác `Hotel` khi khu vực còn phòng thì từ chối.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt: máy chủ kiểm còn tầng hoặc phòng đang Sử dụng thì chặn (kèm lối "Ngừng sử dụng các phòng của khu vực"); không còn thì đếm tham chiếu, lớn hơn 0 thì hiện cảnh báo nêu số theo từng bảng, người dùng xác nhận mới ghi.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Ngừng sử dụng các phòng của khu vực** (lối từ BR-M02-096)
1. Khi khu vực còn phòng đang Sử dụng, người dùng bấm "Ngừng sử dụng các phòng của khu vực" (ở hộp sửa khi công tắc bị chặn, hoặc ở menu của dòng).
2. Hệ thống mở màn Phòng (F-02-05) đã lọc theo khu vực này, chọn sẵn mọi phòng đang Sử dụng của khu vực (nhiều hơn CF-10 phòng thì tự chia lô) và đặt sẵn thao tác Ngừng sử dụng hàng loạt; việc ngừng chạy ở F-02-05.
3. Sau khi các phòng và tầng đã Ngừng sử dụng, người dùng quay lại tắt công tắc khu vực.

**Xoá** (M02-F02-DELETE)
1. Bấm Xoá: hệ thống đếm bản ghi đang tham chiếu (tầng, phòng) bằng hàm đếm của nền tảng (DC-12).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng chuyển sang Ngừng sử dụng (theo điều kiện của Sửa bước 3).
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, nạp lại danh sách; từ chối thì không xoá.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-02-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi và từ chối khi sai (kể cả gọi thẳng API); `HotelId` ghi lúc tạo và không đổi sau đó. | BR-M02-001, BR-M02-002, A-10 |
| R-02-02-2 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu. | BR-M02-005, BR-M02-151 |
| R-02-02-3 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. | BR-M02-006, BR-M02-151 |
| R-02-02-4 | `Code` duy nhất theo `HotelId` và `Name` duy nhất theo `HotelId`; so sánh không phân biệt hoa thường sau khi bỏ khoảng trắng đầu và cuối, tính cả khu vực đã Ngừng sử dụng (chỉ mục duy nhất thường, không lọc theo `Status`). | BR-M02-005, BR-M02-006, A-60 |
| R-02-02-5 | Mã hoặc tên của khu vực đã xoá thật được dùng lại; của khu vực chỉ Ngừng sử dụng thì KHÔNG được dùng lại. | BR-M02-007 |
| R-02-02-6 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M02-008 |
| R-02-02-7 | `Type` bắt buộc, chỉ nhận 0 (Hotel), 1 (Kitchen), 2 (SPA) hoặc 3 (Other), mặc định 3; máy chủ kiểm miền giá trị. | BR-M02-023, BR-M02-151 |
| R-02-02-8 | Khi lưu khu vực có `Type` là 3 (Other) hiện cảnh báo mềm "Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng" và vẫn lưu; `Type` 0, 1, 2 không hiện cảnh báo này. Có nên cảnh báo cả Kitchen và SPA: SRS còn mở, mặc định giữ như trên. | BR-M02-024, OQ-M02-051 |
| R-02-02-9 | Chỉ khu vực có `Type` 0 (Hotel) và `Status` true mới được chọn khi tạo phòng và mới hiện trên sơ đồ phòng; khu vực Kitchen, SPA, Other không gán cho phòng ở. | BR-M02-025 |
| R-02-02-10 | Khu vực còn phòng (`Room`) tham chiếu KHÔNG được đổi `Type` sang giá trị khác 0 (Hotel): "Khu vực đang có phòng, không thể đổi sang loại khác Hotel". Quy tắc do SRS suy ra, còn mở: mặc định chặn cứng. | BR-M02-026, OQ-M02-013 |
| R-02-02-11 | Chặn Ngừng sử dụng (tắt `Status`) khi khu vực còn tầng hoặc phòng đang Sử dụng; người dùng ngừng sử dụng lần lượt từng con rồi mới tới khu vực. | BR-M02-012 |
| R-02-02-12 | Khi bị chặn vì còn phòng đang Sử dụng, thông báo kèm lối "Ngừng sử dụng các phòng của khu vực": mở màn Phòng đã lọc theo khu vực, chọn sẵn mọi phòng đang Sử dụng (nhiều hơn CF-10 phòng thì tự chia lô) và đặt sẵn thao tác Ngừng sử dụng hàng loạt; tắt công tắc khu vực chỉ lưu được khi khu vực không còn tầng và phòng đang Sử dụng. | BR-M02-096, DC-13 |
| R-02-02-13 | Ngừng sử dụng khi hàm đếm tham chiếu (DC-12) lớn hơn 0 (còn tầng hoặc phòng đã Ngừng sử dụng): hiện cảnh báo nêu số theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. | BR-M02-010, DC-12 |
| R-02-02-14 | Xoá: đếm tham chiếu trước; lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M02-010, BR-M02-011 |
| R-02-02-15 | `Status` mặc định true (Sử dụng) khi thêm. Khu vực Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở chức năng và module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử đã gắn nó. | BR-M02-009 |
| R-02-02-16 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Dữ liệu nạp ghi `CreatedUser` = 0 (A-59). | BR-M02-013, A-59 |
| R-02-02-17 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004 |
| R-02-02-18 | Danh sách phân trang, tìm theo `Code` hoặc `Name`, lọc `Status` và `Type`, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang; thứ tự mặc định `Code` tăng dần (SRS còn mở). | LF-M02-01, DC-14, OQ-M02-022 |
| R-02-02-19 | Không có dữ liệu khởi tạo cho `Zone`: quản trị viên tự tạo khu vực của từng khách sạn. | A-58 |
| R-02-02-20 | Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. | dev 2026-12-09, A-60 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Mã không được để trống" / "Tên không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" dưới trường, không ghi [AI đề xuất câu chữ] |
| `Type` ngoài 0, 1, 2, 3 | TYPE_INVALID | "Loại khu vực không hợp lệ", không ghi [AI đề xuất câu chữ] |
| Trùng `Code` hoặc `Name` trong khách sạn | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| `HotelId` của lệnh khác khách sạn của bản ghi | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Đổi `Type` sang khác Hotel khi còn phòng | ZONE_HAS_ROOMS | "Khu vực đang có phòng, không thể đổi sang loại khác Hotel", không ghi |
| Ngừng sử dụng khi còn tầng hoặc phòng đang Sử dụng | CHILD_ACTIVE | Chặn, nêu số tầng và số phòng đang Sử dụng; kèm lối "Ngừng sử dụng các phòng của khu vực" khi còn phòng [AI đề xuất câu chữ] |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Lưu khu vực `Type` 3 | (cảnh báo mềm) | "Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng"; vẫn lưu |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; luật mới] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi khu vực của khách sạn đang mở; không thấy khu vực của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F02-VIEW, -ADD, -EDIT, -DELETE. Lối "Ngừng sử dụng các phòng của khu vực" chạy bằng mã hành động của F-02-05 (`M02-F05-BULK_DISABLE`), nên người dùng cần quyền đó [AI đề xuất, suy từ BR-M02-096: việc ngừng chạy ở chức năng Phòng].

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Zone` | SELECT | `Id`, `Code`, `Name`, `Type`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `Zone` | INSERT | `HotelId`, `Code`, `Name`, `Type`, `Status`, `CreatedDate`, `CreatedUser` |
| `Zone` | UPDATE | `Code`, `Name`, `Type`, `Status`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`) |
| `Zone` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Floor` | SELECT COUNT | `ZoneId` — đếm tầng đang Sử dụng (chặn Ngừng sử dụng) và đếm tham chiếu (DC-12) |
| `Room` | SELECT COUNT | `ZoneId` — đếm phòng đang Sử dụng, đếm phòng khi đổi `Type`, đếm tham chiếu (DC-12) |

Bảng của module khác tham chiếu tới `Zone` (nếu có) do hàm đếm DC-12 của nền tảng tính, đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký (A-60: không có khoá ngoại vật lý); bảng của các module đó đã có ở `sql-table/` (A-68, A-70, A-72, A-74), theo DDL hiện tại chỉ `Floor` và `Room` mang `ZoneId` và cả hai đã khai ở `tables:` là chỉ đọc; MOD-02 chỉ nhận kết quả đếm. Không phát sự kiện.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F02_khu-vuc`); vị trí tab lấy từ bố cục 7 tab ở `00_index` của SRS. **SRS chỉ mô tả bằng chữ (tab, nút, cột), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách khu vực (`list`, là nội dung của tab 3 "Khu vực" trong hộp cấu hình khách sạn của F-02-01) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa) → bấm **Xoá** (ở hộp sửa hoặc ở menu của dòng) → M3 Xác nhận xoá (`confirm`, `dialog-sm`); tắt công tắc Trạng thái khi chỉ còn tham chiếu đã ngừng → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Tắt công tắc khi còn tầng hoặc phòng đang Sử dụng: hộp M2 giữ mở, hiện lỗi và nút **Ngừng sử dụng các phòng của khu vực** → chuyển sang màn Phòng (F-02-05 M1) đã lọc theo khu vực. Nút **Lịch sử** ở đầu trang mở nhật ký thao tác (popup lịch sử của lõi). Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách khu vực.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Loại (pill xám có icon: Khu phòng nghỉ / Bếp / SPA / Khác) · Trạng thái (pill có viền "Sử dụng" / "Ngừng sử dụng") · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột (Mã, Tên, Loại chọn nhiều, Trạng thái); sắp xếp mặc định `Code` tăng dần; phân trang 50 dòng (tối đa 100). Cột tác vụ: `Sửa`; menu ⋮: "Ngừng sử dụng các phòng của khu vực" (chỉ hiện khi khu vực còn phòng đang Sử dụng), `Lịch sử`, `Xoá` (cuối, đỏ). Rỗng chưa có dữ liệu: "Chưa có khu vực" + nút "Thêm khu vực" (kèm câu nhắc "Cần ít nhất một khu vực loại Hotel để tạo phòng"); rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Ô: Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Loại* (ô chọn: Khu phòng nghỉ (Hotel) · Bếp (Kitchen) · SPA · Khác (Other); mặc định Khác), Trạng thái (công tắc, bật sẵn). Khi Loại là "Khác": dải `g-note` tông cảnh báo ngay dưới ô Loại "Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng" (không chặn); sau khi lưu thành công với Loại "Khác" hiện thêm toast cảnh báo cùng câu đó. Khi sửa: nếu khu vực còn phòng, đổi Loại sang khác Hotel hiện lỗi dưới ô Loại; tắt công tắc bị chặn thì hiện `g-note` nêu số tầng, số phòng đang Sử dụng và nút phụ `Ngừng sử dụng các phòng của khu vực`. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô.

**M3 / M4.** M3: tiêu đề "Xoá khu vực [Mã]?", câu nêu hậu quả "Khu vực chưa có tầng hay phòng nào; xoá xong mã và tên dùng lại được", nút `Xoá` (nguy hiểm, không nhận focus mặc định) / `Huỷ`. M4: tiêu đề "Ngừng sử dụng khu vực [Mã]?", câu nêu số bản ghi còn tham chiếu theo từng bảng (Tầng n; Phòng n), nút `Ngừng sử dụng` / `Huỷ`.

**Hình phác (M1 / M2).**
```
 M1                                                         M2 (md)
 [Thêm mới] [Lịch sử]    Tất cả | Sử dụng | Ngừng           Khu vực
 STT Mã    Tên          Loại        Trạng thái  Ngày tạo    Mã*    [ TOA_A        ]
  1  TOA_A Toà A        Khu phòng   Sử dụng     ...         Tên*   [ Toà A        ]
  2  BEP   Bếp          Bếp         Sử dụng     ...         Loại*  [ Khác       v ]
  ...                                                       (!) Khu vực loại khác Hotel
                                                                sẽ không hiện trên sơ đồ phòng
                                                            Trạng thái (●)
                                                            [Xoá]            [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-02-1 | Thêm / sửa bằng hộp thoại `form-dialog` `dialog-md` (điểm chung C4), thay "dòng sửa tại chỗ" với nút Thêm dòng, Lưu dòng, Huỷ của SRS (LF-M02-02, LF-M02-03). Khung FE không có kiểu sửa tại chỗ trên dòng (đã tìm trong `ux/kinds/*.md` và `fe-ui-catalog.yaml`, không thấy) | Giữ sửa tại chỗ: phải dựng điều khiển mới và xin ngoại lệ có tên (chưa kiểm khả thi); đổi theo mọi danh mục MOD-02 dùng cùng cách |
| UI-02-02-2 | Tìm ở **tiêu đề cột** (Mã, Tên, Loại) — thay "ô tìm nhanh" của SRS (LF-M02-01 bước 2); tìm theo `Code` hoặc `Name` vẫn làm được (điểm chung C1, luật L4) | Thêm ô "Tìm nhanh" chung: trái luật L4 của khung FE, cần ngoại lệ có tên |
| UI-02-02-3 | Không có Xuất / Nhập Excel (SRS MOD-02: không có xuất file hay in; điểm chung C3) | Thêm `Xuất Excel` theo chuẩn list của khung FE (R83): thêm endpoint `Export` |
| UI-02-02-4 | Cảnh báo loại Khác là `g-note` dưới ô Loại cộng toast cảnh báo sau khi lưu, không chặn (đúng chữ "cảnh báo không chặn", BR-M02-024) | Hộp xác nhận hai nút "Vẫn lưu" / "Quay lại": thêm một bước và biến cảnh báo mềm thành xác nhận. Nếu dev muốn cảnh báo cả Kitchen và SPA (OQ-M02-051): chỉ đổi điều kiện hiện `g-note` và toast |
| UI-02-02-5 | Nút "Ngừng sử dụng các phòng của khu vực" có ở hộp sửa (khi công tắc bị chặn) và ở menu ⋮ của dòng khi khu vực còn phòng Sử dụng; bấm thì rời hộp, mở F-02-05 M1 đã lọc khu vực và chọn sẵn mọi phòng Sử dụng ("chọn theo bộ lọc", xem UI-02-05-6) | Chỉ đặt ở hộp sửa: ít điểm vào hơn |
| UI-02-02-6 | M1 là nội dung của tab 3 trong hộp cấu hình khách sạn (bố cục 7 tab ở `00_index` của SRS); vị trí cuối do F-02-01 quyết | Màn riêng trong menu: F-02-01 phải bỏ tab này |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- **OQ-M02-013** (SRS) — có cho đổi `Type` của khu vực đang có phòng sang loại khác Hotel không: đang dùng mặc định "chặn cứng với thông báo nêu lý do" (R-02-02-10); chờ dev xác nhận. Vì còn câu này nên `trang_thai: de-xuat`.
- **OQ-M02-051** (SRS) — cảnh báo "khác Hotel" chỉ cho loại Other hay cả Kitchen và SPA: đang dùng mặc định "chỉ Other" (R-02-02-8); chờ dev xác nhận.
- OQ-M02-022 (SRS, thứ tự sắp xếp mặc định của danh sách) còn mở nhưng không làm đổi `trang_thai` theo A-65; đang dùng `Code` tăng dần.
- Đã sửa theo soát chéo 2026-11-21 (A-81, mặc định ◐ của AI): nhãn bộ lọc "Ngừng sử dụng"; DC-12 đếm qua danh sách tham chiếu logic, không phải khoá ngoại vật lý (A-60).
