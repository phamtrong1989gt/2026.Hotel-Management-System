---
id: F-02-09
name: Loại dịch vụ
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F09_loai-dich-vu.md, A-10, A-59, A-60, A-62, A-65]
tables:
  - sql-table/ServiceType.sql | doc-ghi
  - sql-table/Service.sql | chi-doc
enums: [EServiceNature, EPaymentKind]
open: []
---

# F-02-09 — Loại dịch vụ

## Mục tiêu
Quản lý các loại dịch vụ và loại thanh toán của MỘT khách sạn (ví dụ "Phòng", "Minibar", "Thanh toán tiền", "Đặt cọc", "Hoàn tiền"). Loại quyết định bản chất (`Nature`), việc mọi dịch vụ thuộc loại có bắt buộc gắn phòng hay không (`RequireRoom`) và, với thanh toán, dấu của số tiền (`PaymentKind`). Không có bảng nhóm dịch vụ: nhóm dịch vụ chính là `Nature` cộng các loại do khách sạn tự cấu hình.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở trong hộp thoại cấu hình khách sạn đã có `Id` (đã lưu ở tab 1, tab 2 hết khoá). Client gửi `HotelId` của khách sạn đang mở trong mỗi request (A-10); khách sạn đã chọn không đổi trong hộp thoại.
- Chức năng không có dữ liệu khởi tạo: quản trị viên tự tạo loại dịch vụ khi cấu hình ban đầu (LF-M02-05 bước 5).

## Luồng chính
**Xem danh sách** (M02-F09-VIEW)
1. Người dùng mở tab "Mã giao dịch - Dịch vụ": khung trái hiện trang đầu danh sách loại dịch vụ của khách sạn đang mở, sắp theo `Code` tăng dần [theo mặc định OQ-M02-022 của SRS].
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Bản chất (Tất cả, Revenue, Payment) và Trạng thái (Tất cả, Sử dụng, Ngừng sử dụng), đổi trang / số dòng hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.
3. Người dùng chọn một dòng: khung phải nạp dịch vụ của loại đó (F-02-10); loại đang chọn là loại cha của dịch vụ thêm mới.

**Thêm** (M02-F09-ADD)
1. Người dùng bấm Thêm loại: hộp thoại trống, công tắc Trạng thái bật; phải chọn `Nature` trước vì nó quyết định các trường hiện ở dịch vụ con (BR-M02-056).
2. Chọn `Nature` = Payment: ô `PaymentKind` hiện với giá trị Payment, ô `RequireRoom` điền sẵn Không. Chọn `Nature` = Revenue: ô `PaymentKind` ẩn và để trống, ô `RequireRoom` KHÔNG điền sẵn (phải chọn Có hoặc Không).
3. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
4. Bấm Lưu: máy chủ kiểm khách sạn, bắt buộc, độ dài, miền giá trị, rồi trùng `Code` và `Name`; có lỗi thì hiện dưới đúng trường, không ghi.
5. Hợp lệ: ghi bản ghi kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại khung trái.

**Sửa** (M02-F09-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại"), đếm tham chiếu (DC-12) để biết ba thuộc tính khoá có đang bị khoá không [AI đề xuất], rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Đổi `Nature`, `RequireRoom` hoặc `PaymentKind` khi loại đã có dịch vụ (đếm lớn hơn 0): máy chủ chặn bằng thông báo của BR-M02-059 kèm danh sách bảng và số lượng, không ghi.
4. Nếu công tắc Trạng thái đổi từ bật sang tắt: còn dịch vụ đang Sử dụng thì chặn (BR-M02-012); không còn nhưng đếm tham chiếu lớn hơn 0 thì hiện cảnh báo nêu số lượng theo từng bảng, người dùng xác nhận mới ghi, từ chối thì giữ hộp thoại sửa.
5. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại khung trái.

**Xoá** (M02-F09-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống gọi hàm đếm tham chiếu (DC-12).
2. Có tham chiếu (mọi dịch vụ thuộc loại, kể cả đã Ngừng sử dụng): chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng chỉ có thể Ngừng sử dụng, khi mọi dịch vụ con đã ngừng.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại khung trái và đưa khung phải về trạng thái chưa chọn loại; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-09-1 | Mọi truy vấn và lệnh của chức năng mang `HotelId` của khách sạn đang mở; máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và từ chối khi sai (kể cả gọi thẳng API, không chỉ ẩn nút). `HotelId` không đổi sau khi tạo. | BR-M02-001, BR-M02-002, A-10 |
| R-02-09-2 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu; thiếu thì "Mã không được để trống". | BR-M02-005, BR-M02-151 |
| R-02-09-3 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu; thiếu thì "Tên không được để trống". | BR-M02-006, BR-M02-151 |
| R-02-09-4 | `Code` duy nhất vĩnh viễn theo `HotelId`, không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả bản ghi đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`). | BR-M02-005, A-60 |
| R-02-09-5 | `Name` duy nhất vĩnh viễn theo `HotelId`, cùng phạm vi và cùng cách so sánh với `Code`. | BR-M02-006, A-60 |
| R-02-09-6 | Mã hoặc tên của bản ghi đã xoá thật được dùng lại; của bản ghi chỉ Ngừng sử dụng thì không. | BR-M02-007 |
| R-02-09-7 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M02-008 |
| R-02-09-8 | `Nature` bắt buộc, chỉ nhận 0 (Revenue: dịch vụ khách dùng và ghi doanh thu) hoặc 1 (Payment: thanh toán); là ô chọn đầu tiên của hộp thoại vì quyết định các trường hiện ở dịch vụ con. | BR-M02-056 |
| R-02-09-9 | `RequireRoom` bắt buộc chọn Có hoặc Không: true nghĩa là giao dịch của mọi dịch vụ thuộc loại PHẢI gắn một phòng-đơn cụ thể, false nghĩa là có thể để trống (loại Đặt cọc dùng false). Chọn `Nature` 1 thì điền sẵn false; chọn `Nature` 0 thì KHÔNG điền sẵn. | BR-M02-056, BR-M02-154 |
| R-02-09-10 | `PaymentKind` bắt buộc khi `Nature` là 1 (0 Payment, 1 Deposit, 2 Refund, 3 Receivable), mặc định 0; khi `Nature` là 0 thì ô ẩn và để trống. Máy chủ từ chối thiếu `PaymentKind` ở loại Payment, có `PaymentKind` ở loại Revenue, hoặc giá trị ngoài 0 đến 3 (cùng điều kiện với CHECK của bảng). | BR-M02-057, A-62 |
| R-02-09-11 | Giá trị `PaymentKind` mới chỉ thêm ở cuối, không đổi số cũ. MOD-02 chỉ lưu và công bố `PaymentKind`; dấu của số tiền theo `PaymentKind` do MOD-08 gán (DC-09). | BR-M02-057, CR-02, DC-09 |
| R-02-09-12 | `Nature`, `RequireRoom` và `PaymentKind` là thuộc tính khoá: khi DC-12 đếm tham chiếu tới loại lớn hơn 0 (mọi dịch vụ thuộc loại, kể cả đã Ngừng sử dụng) thì KHÔNG đổi được ba thuộc tính này; loại chưa có dịch vụ nào thì đổi tự do. | BR-M02-058, DC-12, INV-10 |
| R-02-09-13 | Khi việc đổi bị chặn theo R-02-09-12, máy chủ trả "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng" kèm danh sách bảng và số lượng do DC-12 trả về, và không ghi; kiểm ở máy chủ kể cả gọi thẳng API. | BR-M02-059, DC-12 |
| R-02-09-14 | Thêm loại dịch vụ và phương thức thanh toán mới bằng dữ liệu cấu hình, không sửa mã; loại Payment thiếu `PaymentKind` được hiểu là 0 (Payment) khi đọc, nhưng chỉ áp cho dữ liệu cũ: `CK_ServiceType_PaymentKind` cấm trống `PaymentKind` khi `Nature` là 1 nên dữ liệu ghi qua chức năng này không bao giờ thiếu; hệ thống KHÔNG có bảng `ServiceGroup`. | BR-M02-060, EP-01, GAP-19, A-62 [AI đề xuất: giới hạn câu "hiểu là 0" cho dữ liệu cũ, soát chéo Q-73] |
| R-02-09-15 | `Status` mặc định true (Sử dụng) khi thêm. Loại Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở mọi chức năng và module khác, và vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M02-009 |
| R-02-09-16 | Loại còn dịch vụ `Status` true thì KHÔNG ĐƯỢC chuyển sang Ngừng sử dụng; người dùng ngừng sử dụng lần lượt từng dịch vụ rồi mới tới loại. | BR-M02-012, OQ-M02-025 (đã đóng) |
| R-02-09-17 | Ngừng sử dụng khi mọi dịch vụ con đã Ngừng nhưng DC-12 đếm lớn hơn 0: hiện cảnh báo nêu số lượng theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. | BR-M02-010 |
| R-02-09-18 | Bật lại loại (`Status` true) làm được ngay, không có điều kiện cha. Loại đang Ngừng sử dụng không nhận dịch vụ mới và không cho bật lại dịch vụ con (quy tắc nằm ở F-02-10). | BR-M02-152 |
| R-02-09-19 | Xoá: đếm tham chiếu (DC-12) trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M02-010, BR-M02-011 |
| R-02-09-20 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. `CreatedUser` luôn có giá trị (dữ liệu nạp ghi 0). | BR-M02-013, A-59 |
| R-02-09-21 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004, Q-08 CO-7 |
| R-02-09-22 | Danh sách phân trang, tìm, lọc Bản chất và Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang [AI đề xuất, theo BR-M01-040]; thứ tự mặc định `Code` tăng dần. | LF-M02-01, OQ-M02-022, [AI đề xuất] |
| R-02-09-23 | Không có dữ liệu khởi tạo loại dịch vụ. Cấu hình ban đầu của khách sạn cần ít nhất một loại Revenue có `RequireRoom`, các loại Payment, Deposit, Refund (thiếu Đặt cọc hoặc Hoàn tiền thì số dư âm lúc Check-out không có đường về 0) và tuỳ chọn loại Receivable; do quản trị viên tự tạo. | LF-M02-05 bước 5, BR-M02-145 |
| R-02-09-24 | Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. | dev 2026-12-09, A-60 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code`, `Name`, `Nature` hoặc `RequireRoom` trống | REQUIRED | "[Tên trường] không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" dưới trường, không ghi |
| Trùng `Code` hoặc `Name` | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| `PaymentKind` thiếu, thừa hoặc ngoài 0 đến 3 | PAYMENT_KIND_INVALID | "Loại thanh toán không hợp lệ" dưới ô, không ghi |
| Lệnh mang `HotelId` khác khách sạn đang mở, hoặc sửa / xoá loại của khách sạn khác | HOTEL_MISMATCH | Từ chối, không ghi, không lộ dữ liệu khách sạn khác |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Đổi `Nature`, `RequireRoom` hoặc `PaymentKind` khi loại đã có dịch vụ | KEY_ATTRIBUTE_LOCKED | "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng", kèm bảng và số lượng; không ghi |
| Ngừng sử dụng khi còn dịch vụ đang Sử dụng | HAS_ACTIVE_CHILD | Chặn, nêu số dịch vụ còn Sử dụng [thông điệp do AI soạn, SRS chưa nêu] |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; luật mới] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi loại dịch vụ của khách sạn đang mở; không thấy loại của khách sạn khác (A-10). Giai đoạn 1 mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F09-VIEW, -ADD, -EDIT, -DELETE. Chức năng không có hành động nhạy cảm riêng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ServiceType` | SELECT | `Id`, `Code`, `Name`, `Nature`, `RequireRoom`, `PaymentKind`, `Status`, `CreatedDate`, `UpdatedDate` (lọc theo `HotelId`) |
| `ServiceType` | INSERT | `HotelId`, `Code`, `Name`, `Nature`, `RequireRoom`, `PaymentKind`, `Status`, `CreatedDate`, `CreatedUser` |
| `ServiceType` | UPDATE | `Code`, `Name`, `Status`, `UpdatedDate`, `UpdatedUser`; `Nature`, `RequireRoom`, `PaymentKind` chỉ khi chưa có tham chiếu |
| `ServiceType` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Service` | SELECT COUNT | `ServiceTypeId` — đếm tham chiếu (DC-12) khi xoá, ngừng sử dụng, đổi thuộc tính khoá; `Status` — đếm dịch vụ còn Sử dụng (BR-M02-012) |

Hiện chỉ `Service.ServiceTypeId` là cột tham chiếu có tệp bảng tới `ServiceType`; hàm đếm DC-12 đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký (A-60: không có khoá ngoại vật lý) nên khi module sau thêm cột tham chiếu tới `ServiceType` thì nền tảng đăng ký thêm cột đó (không có ở hợp đồng hiện tại).

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm`, `multi-tab-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `multi-tab-dialog.md`, `tree-manager.md` cho `.g-split`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F09_loai-dich-vu`). **SRS không có mockup** nhưng có mô tả bố cục (tab 2, hai khung trái / phải, cột và bộ lọc), nên phần còn lại là thiết kế mới của AI (D10).

**Màn và luồng.** Chức năng nằm ở tab 2 "Mã giao dịch - Dịch vụ" của hộp thoại cấu hình khách sạn (do F-02-01 dựng: `multi-tab-dialog`, `dialog-fullscreen`, bảy tab; tab 2 bị khoá cho tới khi khách sạn có `Id`). Tab 2 chia hai khung `.g-split`: trái là chức năng này, phải là dịch vụ của loại đang chọn (F-02-10). M1 Khung trái Loại dịch vụ (lưới danh sách nhúng trong tab, chọn được từng dòng) → bấm **Thêm loại**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-lg`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Các lỗi chặn (còn dịch vụ đang Sử dụng, đổi thuộc tính khoá) hiện ngay trong M2, giữ hộp thoại. Nút **Lịch sử** ở thanh công cụ khung mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11). Khung chưa có tiền lệ: "lưới trái chọn dòng, lưới phải nạp theo dòng" — `.g-split` đã có ở `tree-manager` (cây trái, chi tiết phải) nhưng `list.md` L5 chỉ cho màn chia đôi khi dev duyệt kèm ghi chú `SPLIT-OK` (chưa kiểm bằng gate); xem UI-02-09-1.

**M1 — Khung trái Loại dịch vụ.** Đầu khung (thanh công cụ trong tab, nút cỡ `sm`): tiêu đề "Loại dịch vụ" kèm một dòng giải thích ("Chọn một loại để xem và thêm dịch vụ"), nút `Thêm loại` (chính), `Lịch sử`. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái. Hàng tìm ở tiêu đề cột (Mã, Tên; Bản chất là ô chọn Revenue / Payment); sắp xếp mặc định `Code` tăng dần; phân trang 50 dòng (tối đa 100), thanh phân trang gọn vì khung hẹp. Bản chất hiện bằng pill "Doanh thu" / "Thanh toán" (xám, không màu mạnh vì là cột phân loại); Gắn phòng hiện Có / Không; Loại thanh toán hiện Thanh toán / Đặt cọc / Hoàn tiền / Ghi công nợ đối tác và "-" ở loại Doanh thu; Trạng thái là pill có viền ("Sử dụng" / "Ngừng sử dụng"). Dòng đang chọn tô nền nhẹ. Rỗng chưa có dữ liệu: "Khách sạn chưa có loại dịch vụ" + nút "Thêm loại"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Khung phải chưa chọn loại thì hiện hướng dẫn (xem F-02-10).

**M2 — Hộp thoại thêm / sửa (`dialog-lg`, hai nhóm có tiêu đề vì ≥ 5 ô).** Nhóm "Bản chất" (đứng đầu để chọn trước): Bản chất* (ô chọn hai giá trị cố định: Dịch vụ khách dùng (doanh thu) / Thanh toán), Gắn phòng* (ô chọn Có / Không; nhãn "Yêu cầu gắn phòng"; ghi chú dưới ô "Có: mọi giao dịch của loại này phải gắn một phòng. Không: có thể để trống, ví dụ Đặt cọc"), Loại thanh toán* (ô chọn Thanh toán / Đặt cọc / Hoàn tiền / Ghi công nợ đối tác; chỉ hiện khi Bản chất là Thanh toán, mặc định Thanh toán). Nhóm "Thông tin": Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Trạng thái (công tắc, bật sẵn). Khi sửa và loại đã có dịch vụ: ba ô Bản chất, Gắn phòng, Loại thanh toán khoá thật (`disabled`), kèm ghi chú dưới ô "Đã có N dịch vụ thuộc loại này nên không đổi được; muốn đổi hãy tạo loại và dịch vụ mới". Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô.

**Dev 2026-12-09 «ưu tiên dễ nhập, dễ sử dụng» (ghi đè chữ M2 trên về control và chỗ đặt ghi chú; không đổi quy tắc `R-…`):** Bản chất và Gắn phòng là nút chọn tròn như hình phác (không phải ô chọn). Loại thanh toán vẫn là ô chọn. Khi ba ô bị khoá, câu «Đã có N dịch vụ…» hiện MỘT lần ở dòng chú giải dưới nhóm «Bản chất» (thay chỗ câu giải thích Gắn phòng nên hộp không đổi chiều cao), không lặp dưới từng ô. **Mã chỉ nhập khi thêm:** hộp Sửa khoá ô Mã (icon ổ khoá) dù loại đã có dịch vụ hay chưa; gõ sai mã thì xoá khi chưa dùng rồi tạo lại. Đây là khoá ở GIAO DIỆN: máy chủ vẫn nhận `Code` ở lệnh Sửa (cột UPDATE ở trên giữ nguyên).

**Hình phác (M1 / M2).**
```
 Tab 2 · Mã giao dịch - Dịch vụ        [khung trái: loại]  |  [khung phải: dịch vụ của loại đang chọn]
 M1  Loại dịch vụ   [Thêm loại] [Lịch sử]    Tất cả | Sử dụng | Ngừng
 STT Mã      Tên        Bản chất   Gắn phòng  Loại thanh toán   Trạng thái
  1  PHONG   Phòng      Doanh thu  Có         -                 Sử dụng   <- đang chọn
  2  MINIBAR Minibar    Doanh thu  Có         -                 Sử dụng
  3  TIENMAT Thanh toán Thanh toán Không      Thanh toán        Sử dụng
  4  DATCOC  Đặt cọc    Thanh toán Không      Đặt cọc           Sử dụng

 M2 (lg)  Loại dịch vụ
  -- Bản chất --      Bản chất*  (o) Dịch vụ khách dùng  ( ) Thanh toán      Gắn phòng*  (o) Có  ( ) Không
                      Loại thanh toán*  [ Thanh toán v ]        (chỉ hiện khi chọn Thanh toán)
  -- Thông tin --     Mã*  [ PHONG ]     Tên*  [ Phòng ]     Trạng thái (●)
  [Xoá]                                                              [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-09-1 | Tab 2 chia hai khung trái / phải đúng SRS (`.g-split`, mỗi khung tự cuộn), khai ngoại lệ `SPLIT-OK` ở mã và ghi quyết định vào `decisions.md` của module (`list.md` L5) | Một lưới Dịch vụ cả khách sạn có cột "Loại dịch vụ" lọc ở tiêu đề cột, còn loại dịch vụ quản lý ở hộp thoại `dialog-xl` mở bằng nút "Loại dịch vụ": không cần ngoại lệ, nhưng lệch SRS (chọn loại thì khung phải nạp dịch vụ) và form thêm dịch vụ phải có ô chọn loại |
| UI-02-09-2 | Mở tab: chưa chọn dòng nào, khung phải hiện hướng dẫn "Chọn một loại dịch vụ ở khung bên trái"; bấm một lần để chọn, bấm đúp hoặc nút Sửa để mở hộp thoại | Tự chọn dòng đầu tiên khi tab mở xong: ít thao tác hơn nhưng khung phải luôn nạp dữ liệu dù người dùng chỉ muốn sửa loại |
| UI-02-09-3 | Hộp thoại `dialog-lg` hai nhóm, ô Bản chất đứng đầu (đúng BR-M02-056 "chọn Nature trước") | `dialog-md` một cột (SRS gọi là "hộp thoại nhỏ"): khi Bản chất là Thanh toán có 6 ô, vượt ngưỡng 5 ô của điểm chung C4 |
| UI-02-09-4 | Mở hộp thoại sửa thì máy chủ trả luôn số tham chiếu và khoá sẵn ba ô thuộc tính khoá kèm lý do | Để ba ô mở, chỉ chặn lúc Lưu bằng thông báo BR-M02-059: ít một lần gọi đếm khi mở nhưng người dùng đổi xong mới biết không được |
| UI-02-09-5 | Tìm ở **tiêu đề cột** (Mã, Tên) thay "ô tìm nhanh" của SRS; Bản chất lọc bằng ô chọn ở cột; không có Xuất / Nhập Excel (điểm chung C1, C3) | Thêm ô "Tìm nhanh" chung (trái luật L4 của khung FE, cần ngoại lệ có tên) hoặc thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` |
| UI-02-09-6 | Lưu xong đóng hộp thoại và nạp lại khung trái (SRS LF-M02-02 bước 6, OQ-M02-021 đã đóng) | Giữ hộp thoại mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); sáu điểm UI-02-09-1 đến -6 ở trên.
- Ghi chú, không phải câu hỏi mở của chức năng: SRS (`08_diem-mo`) còn ghi **OQ-M02-022** (thứ tự sắp xếp mặc định của danh sách) ở trạng thái mở; tệp này dùng mặc định của SRS (`Code` tăng dần) và không đưa vào `open:` theo A-65. SRS MOD-02 không nêu tập ký tự của `Code` (MOD-01 có, BR-M01-048); tệp không đặt thêm quy tắc tập ký tự.
- Đã sửa theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev đã duyệt gộp theo mặc định ngày 2026-11-21 (A-81)): R-02-09-14 chỉ áp câu "thiếu `PaymentKind` hiểu là 0" cho dữ liệu cũ; DC-12 đếm qua danh sách tham chiếu logic, không phải khoá ngoại vật lý (A-60); nhãn bộ lọc "Ngừng sử dụng".
