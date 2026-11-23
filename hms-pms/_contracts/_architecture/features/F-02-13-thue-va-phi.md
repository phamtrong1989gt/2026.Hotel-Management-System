---
id: F-02-13
name: Thuế và phí
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F13_thue-va-phi.md, A-10, A-59, A-60, A-62, A-65, OQ-M02-005, OQ-M02-007, OQ-M02-008]
tables:
  - sql-table/TaxAndServiceCharge.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
enums: [ETaxServiceChargeType]
open: []
---

# F-02-13 — Thuế và phí

## Mục tiêu
Quản lý danh sách các mức phần trăm thuế và phí dịch vụ của MỘT khách sạn để chọn nhanh khi cấu hình thuế suất (`TaxRate`) và phí dịch vụ (`ServiceCharge`) của dịch vụ, tránh gõ tay lặp lại. Mỗi khách sạn tự cấu hình riêng; khi tạo khách sạn, hệ thống sao chép ba mức mặc định (việc của F-02-01).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở đã có `Id`; client gửi `HotelId` trong mỗi request (A-10). Chức năng mở bằng hộp thoại nhỏ từ nút Mức thuế phí ở thanh công cụ khung dịch vụ (tab 2); nút luôn hiện, kể cả khi chưa chọn loại dịch vụ nào.
- Ba mức mặc định (thuế 8, thuế 10, phí dịch vụ 5) do F-02-01 tạo cùng khách sạn; không có màn quản lý bộ mặc định của hệ thống.

## Luồng chính
**Xem danh sách** (M02-F13-VIEW)
1. Người dùng bấm Mức thuế phí: hộp thoại mở, hiện trang đầu các mức của khách sạn đang mở, sắp theo `Type` rồi `Percentage` tăng dần [AI đề xuất].
2. Người dùng lọc `Type` (Tất cả, Thuế, Phí dịch vụ) và Trạng thái (Tất cả, Sử dụng, Ngừng sử dụng), đổi trang hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng. Không có ô tìm theo mã hay tên vì bảng không có `Code`, `Name`.
3. Khi hộp thoại được mở từ hộp thoại dịch vụ Revenue (thêm dịch vụ hoặc đổi giá, thuế, phí), mỗi dòng đang Sử dụng đúng `Type` đang điền có nút Chọn nhanh: bấm thì đóng hộp thoại và điền số phần trăm của mức vào ô thuế hoặc phí của dịch vụ.

**Thêm** (M02-F13-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật.
2. Chọn `Type`, nhập `Percentage` (`Type` Tax chọn trong 0, 5, 8, 10; `Type` ServiceCharge nhập số từ 0 đến 100); biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm khách sạn, `Type`, miền của `Percentage`, rồi trùng cặp (`Type`, `Percentage`); có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại thêm và nạp lại danh sách.

**Sửa** (M02-F13-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại. Không trường nào bị khoá, trừ mức đang là mặc định của khách sạn.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi. Mức đang là mặc định của khách sạn mà đổi `Type`, `Percentage` hoặc tắt Trạng thái thì bị chặn (R-02-13-10).
3. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách. Dịch vụ đã dùng mức cũ giữ nguyên số phần trăm đã lưu.

**Xoá** (M02-F13-DELETE)
1. Bấm Xoá trong hộp thoại sửa: mức đang là mặc định của khách sạn thì chặn (R-02-13-10).
2. Các mức khác: không có khoá ngoại tới mức nên số tham chiếu luôn bằng 0; hiện hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
> **Giai đoạn bộ sinh #17 (dev chốt 2026-11-23 — `_session/decisions.md` A-92):** MÀN RIÊNG route `tax-and-service-charge` thay cho hộp mở từ khung dịch vụ (bỏ «Chọn nhanh»); giữ thuế 0 / 5 / 8 / 10; danh sách chuẩn đầy đủ (Xuất · Nhập · hàng loạt). Quy tắc dưới đây GIỮ NGUYÊN làm nguồn chân lý.

| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-13-1 | Mọi truy vấn và lệnh mang `HotelId` của khách sạn đang mở; máy chủ từ chối bản ghi của khách sạn khác (kể cả gọi thẳng API). `HotelId` không đổi sau khi tạo. | BR-M02-001, BR-M02-002, A-10 |
| R-02-13-2 | `Type` bắt buộc, chỉ nhận 0 (Tax, thuế) hoặc 1 (ServiceCharge, phí dịch vụ). | BR-M02-085 |
| R-02-13-3 | `Percentage` bắt buộc, là số phần trăm (5 nghĩa là 5%). Mức `Type` Tax chỉ nhận 0, 5, 8 hoặc 10, khác thì từ chối "Thuế suất chỉ nhận 0, 5, 8 hoặc 10", không ghi. | BR-M02-085, BR-M02-163, BR-M02-151 |
| R-02-13-4 | Mức `Type` ServiceCharge nhận từ 0 đến 100, nhập tối đa 2 chữ số thập phân (cột lưu 3 chữ số); ngoài khoảng hoặc quá 2 chữ số thập phân bị máy chủ từ chối "Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân", không ghi. Độ chính xác chờ kế toán thuế xác nhận [OQ-M02-005: giữ mặc định này]. | BR-M02-085, BR-M02-151, OQ-M02-005 |
| R-02-13-5 | Bảng KHÔNG có `Code`, `Name` nên các quy tắc trùng và duy nhất theo mã, tên không áp dụng; bảng KHÔNG có trường `taxPrice` (bản giao diện cũ có trường trùng nghĩa với `Percentage`, đã bỏ). | BR-M02-085, 04_F13 bảng Trường dữ liệu |
| R-02-13-6 | Trong một khách sạn, cặp (`Type`, `Percentage`) là duy nhất; thêm hoặc sửa tạo mức trùng thì từ chối "Mức này đã tồn tại", không ghi; khi sửa, kiểm trùng loại trừ chính bản ghi. [OQ-M02-008: giữ mặc định chặn.] | BR-M02-087, OQ-M02-008 |
| R-02-13-7 | Mức là danh sách chọn nhanh: dịch vụ lưu số phần trăm đã chọn vào `TaxRate` hoặc `ServiceCharge`, KHÔNG có khoá ngoại tới bảng này. Form dịch vụ chỉ liệt kê mức `Status` true theo đúng `Type` (Tax cho `TaxRate`, ServiceCharge cho `ServiceCharge`). | BR-M02-086 |
| R-02-13-8 | Sửa, Ngừng sử dụng hoặc xoá một mức không đổi dịch vụ đã có và không đổi giao dịch đã ghi. Vì không có khoá ngoại nên số tham chiếu luôn bằng 0: xoá tự do sau hộp xác nhận, Ngừng sử dụng chỉ ẩn mức khỏi danh sách chọn nhanh [OQ-M02-007: giữ mặc định này]. | BR-M02-086, BR-M02-010, OQ-M02-007 |
| R-02-13-9 | `Status` mặc định true (Sử dụng) khi thêm. Mức Ngừng sử dụng bị ẩn khỏi danh sách chọn nhanh khi tạo mới và vẫn hiển thị đúng ở danh sách mức. | BR-M02-009 |
| R-02-13-10 | Mức đang là mặc định của khách sạn (mức `Type` Tax có `Percentage` bằng `Hotel.DefaultTaxRate`, hoặc mức `Type` ServiceCharge có `Percentage` bằng `Hotel.DefaultServiceCharge`) KHÔNG được xoá, KHÔNG được Ngừng sử dụng và KHÔNG được đổi `Type` hay `Percentage`: máy chủ từ chối, không ghi gì, báo "Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước" (hoặc "mức phí dịch vụ mặc định"). Kiểm theo cặp (`Type`, `Percentage`) trong cùng khách sạn vì hai cột mặc định không phải khoá ngoại. | BR-M02-138, BR-M02-136, CF-42 |
| R-02-13-11 | Thuế suất chỉ nhận 0, 5, 8, 10 áp cho `TaxAndServiceCharge.Percentage` của mức Tax (cùng `Hotel.DefaultTaxRate`; `Service.TaxRate` tự do 0–100 từ 2026-11-22 — dev, xem R-02-10-10); phí dịch vụ không đổi (0 đến 100). Bảng có CHECK cùng điều kiện ở CSDL làm lưới an toàn; máy chủ vẫn kiểm trước. | BR-M02-163, A-62 |
| R-02-13-12 | Ba mức mặc định khi thêm khách sạn (thuế 8, thuế 10, phí dịch vụ 5) do F-02-01 tạo trong cùng giao dịch; khách sạn chỉnh được ở chức năng này (trừ mức đang là mặc định). Không có màn hình quản lý bộ mức mặc định của hệ thống. | BR-M02-016, GAP-10, OQ-M02-003 (đã đóng) |
| R-02-13-13 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. `CreatedUser` luôn có giá trị (dữ liệu nạp ghi 0). | BR-M02-013, A-59 |
| R-02-13-14 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004, Q-08 CO-7 |
| R-02-13-15 | Danh sách phân trang, lọc `Type` và Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang [AI đề xuất, theo BR-M01-040]; thứ tự mặc định `Type` rồi `Percentage` tăng dần [AI đề xuất; OQ-M02-022 của SRS đặt `Code` tăng dần nhưng bảng này không có `Code`]. | LF-M02-01, OQ-M02-022, [AI đề xuất] |
| R-02-13-16 | Mức là đầu vào chọn nhanh của công thức thuế phí; công thức tính và làm tròn thuộc MOD-08 (DC-04); MOD-02 chỉ lưu danh sách mức. | DC-04, CF-42 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Type` hoặc `Percentage` trống | REQUIRED | "[Tên trường] không được để trống" dưới trường, không ghi |
| `Type` ngoài 0 và 1 | TYPE_INVALID | "Loại không hợp lệ", không ghi |
| `Percentage` của mức Tax ngoài 0, 5, 8, 10 | TAX_RATE_INVALID | "Thuế suất chỉ nhận 0, 5, 8 hoặc 10", không ghi |
| `Percentage` của mức ServiceCharge ngoài 0 đến 100 hoặc quá 2 chữ số thập phân | PERCENT_RANGE | "Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân", không ghi |
| Trùng cặp (`Type`, `Percentage`) | DUPLICATE_LEVEL | "Mức này đã tồn tại", không ghi |
| Xoá, ngừng sử dụng hoặc đổi `Type` / `Percentage` của mức đang là mặc định | DEFAULT_LEVEL_LOCKED | "Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước" (hoặc "mức phí dịch vụ mặc định"), không ghi |
| Lệnh mang `HotelId` khác, hoặc sửa / xoá mức của khách sạn khác | HOTEL_MISMATCH | Từ chối, không ghi |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi mức của khách sạn đang mở; không thấy mức của khách sạn khác (A-10). Giai đoạn 1 mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F13-VIEW, -ADD, -EDIT, -DELETE. Chức năng không có hành động nhạy cảm riêng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `TaxAndServiceCharge` | SELECT | `Id`, `Type`, `Percentage`, `Status`, `CreatedDate`, `UpdatedDate` (lọc theo `HotelId`) |
| `TaxAndServiceCharge` | INSERT | `HotelId`, `Type`, `Percentage`, `Status`, `CreatedDate`, `CreatedUser` |
| `TaxAndServiceCharge` | UPDATE | `Type`, `Percentage`, `Status`, `UpdatedDate`, `UpdatedUser` |
| `TaxAndServiceCharge` | DELETE | một dòng theo `Id` |
| `Hotel` | SELECT | `DefaultTaxRate`, `DefaultServiceCharge` — nhận ra mức đang là mặc định của khách sạn |

Không có cột nào của `Service` hay bảng khác tham chiếu tới `TaxAndServiceCharge` (danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký không có cột nào trỏ tới bảng này; A-60: không có khoá ngoại vật lý); hàm đếm tham chiếu DC-12 luôn trả 0 cho bảng này. Ba dòng mặc định do F-02-01 chèn khi thêm khách sạn không thuộc thao tác của chức năng này.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `detail-dialog.md` mục "Footer theo cỡ hộp"); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F13_thue-va-phi`). **SRS không có mockup** nhưng có mô tả vị trí (hộp thoại nhỏ mở từ nút Mức thuế phí ở khung dịch vụ), cột và bộ lọc, nên bố cục còn lại là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Hộp thoại "Mức thuế phí" (danh sách có thao tác, `dialog-lg`, footer chỉ có nút Đóng) mở từ nút **Mức thuế phí** ở thanh công cụ khung dịch vụ của tab 2, hoặc từ nút "Chọn mức" trong hộp thoại dịch vụ (chế độ chọn nhanh) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa; mở chồng lên M1) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`). Ngừng sử dụng không có hộp cảnh báo vì số tham chiếu luôn bằng 0. Nút **Lịch sử** ở đầu danh sách mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11). Hộp danh sách có lưới thêm, sửa, xoá bên trong (lưới con kiểu `child-grid` trong hộp) là khuôn chưa có mẫu biên dịch sống (`master-detail-dialog` mới ở mức scaffold; chưa kiểm bằng gate); xem UI-02-13-1.

**M1 — Hộp thoại Mức thuế phí.** Đầu hộp: tiêu đề "Mức thuế phí" kèm dòng "Các mức dùng để chọn nhanh thuế và phí dịch vụ của khách sạn này"; nút `Thêm mới` (chính, cỡ `sm`), `Lịch sử`. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Loại · Mức (%) · Trạng thái · Ngày tạo · Ngày sửa · thao tác. Hàng tìm ở tiêu đề cột (Loại là ô chọn Thuế / Phí dịch vụ; Mức (%) là ô số; Trạng thái); không có ô tìm theo mã hay tên. Sắp xếp mặc định Loại rồi Mức tăng dần; phân trang 50 dòng (tối đa 100). Loại hiện pill xám "Thuế" / "Phí dịch vụ"; Trạng thái là pill có viền; dòng đang là mức mặc định hiện pill nhỏ "Mặc định của khách sạn" cạnh Mức. Ở chế độ chọn nhanh, dòng Sử dụng đúng loại đang điền có thêm nút `Chọn`, các dòng còn lại làm mờ. Rỗng chưa có dữ liệu: "Chưa có mức thuế phí" + nút "Thêm mức"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Footer: `Đóng`.

**M2 — Hộp thoại thêm / sửa (`dialog-md`, một lưới vì dưới 5 ô).** Ô: Loại* (ô chọn hai giá trị cố định: Thuế / Phí dịch vụ), Mức (%)* (khi Loại là Thuế: ô chọn 0% · 5% · 8% · 10%; khi Loại là Phí dịch vụ: ô số từ 0 đến 100, tối đa 2 chữ số thập phân; đổi Loại thì ô Mức làm trống), Trạng thái (công tắc, bật sẵn). Mức đang là mặc định của khách sạn: ba ô khoá thật (`disabled`) kèm ghi chú "Mức này đang là mức thuế mặc định của khách sạn; muốn đổi hoặc bỏ, hãy chọn mức mặc định khác ở tab Thông tin chung trước", nút Xoá ẩn. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô ("Mức này đã tồn tại" hiện dưới ô Mức).

**M3 — Xác nhận xoá (`confirm`, `dialog-sm`).** Tiêu đề "Xoá mức thuế phí?"; thân nêu đối tượng ("Thuế 8%") và hậu quả "Dịch vụ đã dùng mức này giữ nguyên số phần trăm đã lưu"; nút `Xoá` và `Huỷ`.

**Hình phác (M1 / M2).**
```
 M1 (lg)  Mức thuế phí                      [Thêm mới] [Lịch sử]       Tất cả | Sử dụng | Ngừng
 STT Loại         Mức (%)  Trạng thái  Ngày tạo    Ngày sửa
  1  Thuế         8        Sử dụng     21/11/2026              [Chọn] [Sửa]
  2  Thuế         10       Sử dụng     21/11/2026  (Mặc định của khách sạn)   [Chọn] [Sửa]
  3  Phí dịch vụ  5        Sử dụng     21/11/2026  (Mặc định của khách sạn)   [Chọn] [Sửa]
                                                                                 [Đóng]

 M2 (md)  Mức thuế phí
   Loại*  (o) Thuế  ( ) Phí dịch vụ        Mức (%)*  [ 10 v ]        Trạng thái (●)
   [Xoá]                                                 [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-13-1 | Hộp danh sách `dialog-lg` có lưới và nút Thêm / Sửa bên trong, mở chồng hộp thêm / sửa `md` | `dialog-md` đúng chữ "hộp thoại nhỏ" của SRS, bỏ hai cột Ngày tạo, Ngày sửa; hoặc đặt danh sách thành khối trong tab 2 (không dùng hộp chồng hộp) |
| UI-02-13-2 | Chế độ chọn nhanh dùng lại chính hộp M1, thêm nút `Chọn` ở dòng, mở từ nút "Chọn mức" cạnh ô thuế / phí của hộp dịch vụ | Ô thuế và ô phí của hộp dịch vụ là ô chọn nạp thẳng từ danh sách mức (không mở hộp): ít bước hơn nhưng người dùng không thêm mức mới được ngay tại chỗ |
| UI-02-13-3 | Ô Mức đổi theo Loại: Thuế là ô chọn bốn giá trị, Phí dịch vụ là ô số | Một ô số cho cả hai, báo lỗi "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" lúc Lưu: gõ sai mới biết |
| UI-02-13-4 | Mức đang là mặc định hiện pill "Mặc định của khách sạn" và khoá sẵn ô, ẩn nút Xoá, kèm lý do | Để mở hết, chỉ chặn lúc Lưu hoặc Xoá bằng thông báo của R-02-13-10: người dùng thử rồi mới biết bị chặn |
| UI-02-13-5 | Lọc ở **tiêu đề cột** (Loại, Mức, Trạng thái), không có ô tìm; không có Xuất / Nhập Excel (điểm chung C1, C3) | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export`, ít giá trị với vài dòng |
| UI-02-13-6 | Lưu xong đóng hộp thêm / sửa và nạp lại danh sách (SRS OQ-M02-021 đã đóng) | Giữ hộp mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); sáu điểm UI-02-13-1 đến -6 ở trên.
- **OQ-M02-005** (SRS) — đơn vị và độ chính xác của `Percentage` (cột lưu 3 chữ số thập phân, dịch vụ lưu 2). Đang dùng: phần trăm, nhập tối đa 2 chữ số thập phân; từ D92 thuế suất chỉ nhận 0, 5, 8, 10 nên phần thập phân chỉ còn áp cho phí dịch vụ.
- **OQ-M02-007** (SRS) — điều kiện xoá mức ("đang được khách sạn hoặc dịch vụ tham chiếu" nhưng không có khoá ngoại). Đang dùng: không có tham chiếu nên xoá tự do sau xác nhận; Ngừng sử dụng chỉ ẩn mức khỏi danh sách chọn nhanh.
- **OQ-M02-008** (SRS) — có chặn thêm hai mức cùng (`Type`, `Percentage`) không. Đang dùng: chặn ("Mức này đã tồn tại"); khớp chỉ mục duy nhất của `sql-table/TaxAndServiceCharge.sql`.
- Vì còn ba câu OQ trên nên `trang_thai: de-xuat`.
- Đã sửa theo soát chéo 2026-11-21 (A-81, mặc định ◐ của AI): DC-12 nói theo danh sách tham chiếu logic, không phải khoá ngoại vật lý (A-60); nhãn bộ lọc "Ngừng sử dụng".
- Ghi chú: SRS (`08_diem-mo`) còn ghi OQ-M02-022 (thứ tự sắp xếp mặc định) ở trạng thái mở; bảng này không có `Code` nên tệp dùng thứ tự `Type` rồi `Percentage` [AI đề xuất].
