# UI/UX — Service (bản thiết kế cho màn PHỨC TẠP) — LƯỢT THỬ M2 (+ ghi chú M1)

> **Trạng thái:** đề xuất của `pt-agent-dev-ui-designer` 2026-11-21, CHỜ dev duyệt (chỉ ghi `[dev duyệt …]` sau khi dev nói «chốt»). Đây là tệp LƯỢT THỬ: module `Service` (#15) chưa có thư mục spec, nên tệp nằm ở `_plan/ui-design-trials/`, không ở `modules/Service/`.
> **Nguồn:** `features/F-02-10-dich-vu.md` (R-02-10-1…41, mục Giao diện UI-02-10-1…8 [dev duyệt 2026-11-21]), DDL `sql-table/Service.sql` (23 cột) + `ServiceType.sql`, `Unit.sql`, `Warehouse.sql`, `Hotel.sql` (`DefaultTaxRate`, `DefaultServiceCharge`), `TaxAndServiceCharge.sql`; `_plan/MODULES.md` §9.15; luật `_bmad/custom/fe/ux/**` (ux-global U1–U23 + mục «Không trang mới», form-dialog E1–E10, detail-dialog D1/D2, list L7/L8); `fe-ui-catalog.yaml` v1.9; mẫu sống `src/Core/FE/platform/{ui/forms,doc-v3/examples/form}`; module mẫu `GuestClass` (`screens.yaml` + `guest-class-edit`).
> **Nhìn ảnh thật: KHÔNG** — thiết kế từ mô tả, mẫu sống và hiểu biết chung, chưa nhìn ảnh nào. Chưa dựng thử.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|
| M2 Thêm / sửa dịch vụ, loại **Doanh thu** (`Nature` 0) | > 12 ô · ≥ 3 nhóm · ô phụ thuộc (Kho xuất theo `BillType`; ngày hiệu lực, giá và `BillType` theo `IsDiscountTrans`; khối giá chỉ đọc khi Sửa) | 14 ô nhập · 3 nhóm · 0 tab · 5 phụ thuộc |
| M2 Thêm / sửa dịch vụ, loại **Thanh toán** (`Nature` 1) | ô phụ thuộc (`RequirePaymentRef` theo `IsCash` / `PaymentKind`) | 5 ô nhập · 2 nhóm · 0 tab · 2 phụ thuộc |

Hai biến thể là **MỘT** component (dùng chung thêm và sửa, đổi phần hiện theo `Nature` của loại cha, R-02-10-7). Theo luật cứng mới của dev (2026-11-21, `ui-design.prompt.md` bất biến 6, `ux-global.md` «Không trang mới…», `form-dialog.md` E1 mở rộng), màn phức tạp mở bằng **modal toàn màn hình `dialog-fullscreen` theo chuẩn EDIT FULL MODAL**, không có trang hay route riêng. Bản này đã đổi theo luật đó (xem §3 D-1).

## 1. Người dùng và việc chính
- **Actor:** Quản trị viên (`QUAN_TRI`), cấu hình MỘT khách sạn đang mở (A-10). Đây không phải lễ tân và không làm việc này ở quầy đông khách.
- **Việc chính:** khai báo danh mục dịch vụ khi khởi tạo khách sạn (tiền phòng, minibar, giặt là, giảm giá toàn đơn; các phương thức Tiền mặt, Chuyển khoản, Đặt cọc, Hoàn tiền, Ghi công nợ, R-02-10-41). Về sau thì thỉnh thoảng sửa: đổi tên, ngừng dùng, đổi kho xuất.
- **Tần suất:** dồn rất nhiều lúc khởi tạo (vài chục dịch vụ liên tiếp, nên cần «Lưu và thêm tiếp»), về sau hiếm khi dùng.
- **Lỗi hay gặp (suy từ quy tắc):** (1) hiểu sai `IsNET`: giá nhập là giá khách trả hay giá trước thuế (R-02-10-14). Đây là lỗi tốn tiền nhất vì sai mọi giao dịch về sau. (2) Chọn thuế suất chưa có trong mức của khách sạn nên hoá đơn điện tử không ánh xạ được (R-02-10-13). (3) Quên chọn «Vào tiền mặt của ca» hoặc chọn sai, làm lệch quỹ ca (R-02-10-24, 27). (4) Bật Giao dịch Discount rồi không hiểu vì sao giá và cách ghi bill bị khoá (R-02-10-22). (5) Trùng mã hoặc tên (R-02-10-3, 4). (6) Muốn đổi giá ngay trong hộp sửa nhưng thấy ô bị khoá (R-02-10-15).

## 1b. Bối cảnh và chuẩn ngành
- **Loại phần mềm:** PMS khách sạn (Property Management System: đặt phòng, lễ tân, buồng phòng, ghi tiền / folio, ca thu ngân, hoá đơn điện tử, kho, báo cáo; MODULES.md §1–2). `Service` là **mã giao dịch** (transaction code / charge code) mà folio (MOD-08) ghi. Một dịch vụ quyết định giá niêm yết, thuế, phí phục vụ, cách tính gộp hay cộng thêm, cách ghi lên bill và tiền có vào quỹ ca hay không.
- **Đối tượng và ngữ cảnh:** quản trị hoặc kế toán khách sạn, ngồi máy bàn màn hình rộng (≥ 1366px), nhập bằng bàn phím và chuột, hiểu nghiệp vụ thuế phí ở mức kế toán. Việc cần nhất là **chính xác và hiểu hệ quả**. Tốc độ chỉ quan trọng lúc khởi tạo hàng loạt.
- **Mẫu thiết kế thường gặp ở phần mềm cùng loại** `[AI-PROPOSED]` (không viện dẫn sản phẩm cụ thể):

| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được ở khung này? | Cách áp dụng / vì sao không |
|---|---|---|---|
| Form mã giao dịch chia 3 phần: *Định danh* · *Giá và thuế* · *Cách ghi / hạch toán* | Người cấu hình nghĩ theo đúng ba câu hỏi: là gì, giá bao nhiêu, ghi thế nào | Có | 3 nhóm `section.g-fg` (C30), thành 3 cột ở bố cục wide (E2) |
| Chọn **«giá đã gồm thuế, phí / thuế, phí cộng thêm»** bằng 2 nút loại trừ đặt ngay cạnh ô giá, thay cho một công tắc | Hai nhãn nói thẳng nghĩa của con số đang nhập. Công tắc «Giá NET» buộc người dùng nhớ thuật ngữ | Có | `ct-field type="choice"` 2 giá trị (`ct-choice-group`, giá trị true / false) + `hideLabel` (E8, U15). Dự phòng: `toggle` như bản đã duyệt (UI-10-B) |
| **Câu diễn giải ngay dưới ô giá** theo số vừa nhập («Khách trả 500.000 đ, đã gồm 10% thuế và 5% phí») | Người dùng thấy hệ quả của `IsNET` mà không cần tính | Một phần | Ghi chú nổi `.g-field__note--float` CHỈ ghép chữ từ ba ô, KHÔNG tính tiền tách ngược: công thức và làm tròn thuộc MOD-08 (R-02-10-14, DC-04). Bảng «trước thuế / thuế / phí / tổng» như nhiều PMS có thì KHÔNG làm, vì sẽ lặp công thức của MOD-08 |
| Ô tiền có **phân tách nghìn** và đơn vị «đ» cuối ô | Tránh gõ thừa hoặc thiếu số 0, lỗi rất hay gặp với giá VND 6–9 chữ số | Chưa | `ct-numberbox` là `<input type="number">`, không phân tách nghìn ⇒ §5 «CẦN CONTROL MỚI» `ct-money`. Phương án vòng: `suffixText: 'đ'` + ghi chú nổi hiện số đã định dạng («= 1.500.000 đ») |
| Thuế suất là **danh sách đóng** theo luật thuế (0 / 5 / 8 / 10), đánh dấu mức «của khách sạn» | Không gõ sai được. Thấy trước mức nào sẽ bị cảnh báo hoá đơn điện tử | Có | `select` 4 giá trị (UI-02-10-4 đã duyệt). Nhãn từng mục tính tại chỗ: «10%» / «8% · chưa có trong mức của khách sạn» (R-02-10-13), báo trước khi Lưu thay vì chỉ hỏi ở M7 |
| Ô phụ thuộc **thụt lề ngay dưới ô quyết định**, ẩn khi không áp dụng (tiết lộ dần) | Form ngắn với dịch vụ thường, chỉ dài ra khi người dùng bật tính năng | Có | `g-fg-indent` (doc-v3 `fg-indent`) + `@if` (formRules «conditional field @if»). Ô ẩn bị `disable()` thật |
| Cờ «mã giảm giá» là **một kiểu dịch vụ** đặt sớm trong form; bật lên thì giá về 0 và khoá, ghi rõ «số tiền nhập lúc ghi giao dịch» | Người dùng hiểu ngay vì sao ô giá bị khoá | Có | Công tắc «Giao dịch Discount» để CUỐI nhóm 1, TRƯỚC nhóm giá và nhóm ghi bill mà nó khoá (E7: công tắc quyết định đứng trước). Câu lý do khoá nằm dưới ô bị khoá |
| Phương thức thanh toán: chọn **«Vào quỹ tiền mặt của ca: Có / Không»** bắt buộc, không chọn sẵn, mỗi lựa chọn kèm câu hệ quả | Buộc quyết định có ý thức (R-02-10-24, D92). Câu hệ quả giảm chọn sai | Có | `ct-radio-group` hàng ngang (`direction="row"`, giá trị null lúc mở). Mục radio KHÔNG có mô tả riêng nên câu hệ quả là ghi chú `.g-field__note` dưới nhóm, đổi theo lựa chọn |
| Hộp sửa có **nút «Đổi giá, thuế, phí» ngay ở khối giá** (khối hiện chỉ đọc), mở hộp đổi giá chồng lên | Người đang sửa dịch vụ không phải đóng hộp, tìm dòng rồi bấm lại | Có, cần dev quyết | Nút ở tiêu đề nhóm (doc-v3 «Nút ở tiêu đề», `g-cluster--between` + `g-button size="sm"`), gọi ĐÚNG hàm mở M4 của danh sách (E5, U17). Bản đã duyệt UI-02-10-5 chỉ để nút ở dòng ⇒ UI-10-A |
| Lưu một bản rồi **thêm tiếp ngay** khi khởi tạo hàng loạt | Khởi tạo hàng chục dịch vụ | Có | Nút phụ «Lưu và thêm tiếp» ở đầu hộp (E3, tự làm `resetForNext`: việc lõi C3). Giữ loại cha, đặt lại ô về giá trị mặc định khi mở |
| Ô tìm danh mục lớn, có chọn nhanh theo mã | Đơn vị tính, kho | Có | `select` của lõi đã có ô tìm khi > 15 mục (E8) |

## 2. Thiết kế từng màn

### 2.1 M2 — Thêm / sửa dịch vụ, loại Doanh thu (`form-dialog`, modal TOÀN MÀN `dialog-fullscreen` theo EDIT FULL MODAL, không trang mới; 3 phần: wide 3 cột · anchor-bar 3→2 cột · accordion 1 cột)

**Thứ bậc thông tin:**
1. Đầu hộp (tối đa 2 dòng, E4): tiêu đề + nút.
2. Dải tóm tắt chỉ đọc: Loại dịch vụ (đã khoá, R-02-10-5) và nhãn trạng thái của bản ghi.
3. Phần 1 «Thông tin chính»: định danh (Mã, Tên, Đơn vị, Trạng thái) và công tắc quyết định Giao dịch Discount.
4. Phần 2 «Giá, thuế, phí».
5. Phần 3 «Cách ghi giao dịch».

Ô hiếm dùng (Kho xuất, hai ngày hiệu lực) chỉ hiện khi bật tính năng cha (tiết lộ dần). Bố cục này không cần nhóm «Nâng cao» thu gọn.

**Hình phác (ASCII), bố cục wide ≥ 1600px, chế độ THÊM:**
```
┌───────────────────────────────────────────────────────────────────────────────────────────────────────────────┐
│ [icon] Thêm dịch vụ                                         ( Lưu và thêm tiếp )  [ Thêm dịch vụ ]        ×   │
├───────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Loại dịch vụ: Minibar  (Doanh thu)  🔒 loại lấy từ khung trái, không đổi được            * Trường bắt buộc    │
├───────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ ┌ g-card ───────────────────────────────────────────────────────────────────────────────────────────────────┐ │
│ │ ① Thông tin chính                      │ ② Giá, thuế, phí                   │ ③ Cách ghi giao dịch          │ │
│ │ Mã* [# MB_BIA          ] Tên* [ Bia lon (Minibar)      ]   │ Giá niêm yết* [ 30000        đ ]   │ ( Một dòng theo dịch vụ |    │ │
│ │                                                             │   = 30.000 đ                       │   Theo từng sản phẩm )        │ │
│ │ Đơn vị tính* [ Lon       v ]  Trạng thái (●) Sử dụng        │ ( Giá đã gồm thuế, phí |           │ ┊ Kho xuất khi bán            │ │
│ │                                                             │   Thuế, phí cộng thêm )            │ ┊ [ Mặc định: Kho chính  v ]  │ │
│ │ Giao dịch Discount ( ) dịch vụ giảm giá toàn đơn            │ Thuế suất* [ 10%   v ]             │ ┊  Kho mới chỉ áp dụng cho    │ │
│ │ ┊ Có hiệu lực từ [dd/mm/yyyy]  đến [dd/mm/yyyy]             │ Phí dịch vụ* [ 5        % ][≡]     │ ┊  giao dịch sau khi lưu      │ │
│ │ ┊  (chỉ hiện khi bật Giao dịch Discount)                    │  Khách trả 30.000 đ, đã gồm 10%    │ Cho sửa giá khi ghi (●)       │ │
│ │                                                             │  thuế và 5% phí                    │                               │ │
│ └─────────────────────────────────────────────────────────────┴────────────────────────────────────┴───────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
  ┊ = g-fg-indent (ô phụ thuộc, ẩn khi không áp dụng) · [≡] = nút chọn mức phí (M9) · ( a | b ) = ct-choice-group
```
**Chế độ SỬA:** đầu hộp và khối giá đổi. Khối giá chỉ đọc theo R-02-10-15; KHÔNG vẽ ô nhập mờ (E4):
```
│ [icon] Sửa dịch vụ — MB_BIA          [Lịch sử] [⋮]  ( Xoá )  [ Lưu thay đổi ]                           ×   │
│ Loại dịch vụ: Minibar (Doanh thu) 🔒 · [Chưa gắn sản phẩm]  · Cập nhật 18/11/2026 09:12      * Trường bắt buộc │
│ ② Giá, thuế, phí                         ( Đổi giá, thuế, phí )  ← chỉ khi UI-10-A = có và có quyền riêng   │
│   Giá niêm yết     30.000 đ                                                                                   │
│   Cách tính giá    Giá đã gồm thuế, phí                                                                       │
│   Thuế suất        10%        Phí dịch vụ   5%                                                                │
│   🔒 Đổi giá, thuế, phí bằng nút «Đổi giá, thuế, phí» (giá mới chỉ áp cho giao dịch sau khi lưu)              │
```
**Bố cục anchor-bar (600–1599px, E2):** ba phần xếp dọc trong một `g-card`. Thanh neo «Thông tin chính · Giá, thuế, phí · Cách ghi giao dịch» cố định dưới dải tóm tắt. Lưới 3 → 2 cột theo bề ngang THẬT của hộp (container query). **Accordion (< 600px):** 1 cột. Thẻ đóng hiện giá trị chính («MB_BIA · Bia lon», «30.000 đ · 10% · 5%», «Một dòng theo dịch vụ»). Mặc định mở phần 1 và phần còn ô bắt buộc trống.

**Nhóm và thứ tự ô (biến thể Doanh thu)**
| # | Nhóm | Ô | Control (tên thật trong catalog) | `controlOptions` / input | Nhãn VI | Gợi ý / ví dụ | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Thông tin chính | `code` | `ct-textbox` (như GuestClass, để chiếu `<mat-error>` khi cần) | `required`, `maxLength 50`, `prefixIcon: tag` | Mã | placeholder «VD: MB_BIA» | ✔ | — | R-02-10-2/3/4; DDL `Code nvarchar(50)` |
| 2 | Thông tin chính | `name` | `ct-textbox` | `required`, `maxLength 200`, `prefixIcon: label` | Tên dịch vụ | «VD: Bia lon (Minibar)» | ✔ | — | R-02-10-2/3/4 |
| 3 | Thông tin chính | `unitId` | `ct-field type="select"` | `required`; `[dataSource]` đơn vị đang Sử dụng; `optionFormat '{name}'` | Đơn vị tính | — | ✔ | — | R-02-10-8; key `units` [AI-PROPOSED, keyFromRelation; NEEDS CONFIRMATION: tên khoá categoryData của MeasureUnit] |
| 4 | Thông tin chính | `status` | `ct-field type="toggle"` trong `.ct-toggle-field` | `[label]` «Sử dụng» / «Ngừng sử dụng» | Trạng thái | — | — (mặc định bật) | Sửa, bật→tắt ⇒ đếm tham chiếu và M6; tắt→bật ⇒ máy chủ kiểm loại cha và kho | R-02-10-35/36, R-02-10-6, R-02-10-31 |
| 5 | Thông tin chính | `isDiscountTrans` | `ct-field type="toggle"` | ghi chú nổi «Dịch vụ giảm giá toàn đơn; số tiền nhập lúc ghi» | Giao dịch Discount | — | — (mặc định tắt) | Bật ⇒ `price` = 0 và khoá, `billType` = 0 và khoá, hiện #6–7; tắt ⇒ mở `billType`, xoá #6–7 | R-02-10-22/23; E7 (công tắc trước ô nó khoá) |
| 6–7 | Thông tin chính (`g-fg-indent`) | `validFrom` · `validTo` | 2 × `ct-field type="date"` CÙNG MỘT hàng | validator nhóm `dateOrder('validFrom','validTo')`; câu lỗi «Ngày hết hiệu lực không được trước ngày bắt đầu hiệu lực» | Có hiệu lực từ ngày · đến ngày | ghi chú «Để trống = luôn có hiệu lực» | — | chỉ khi #5 bật | R-02-10-32; E7/U14/UL11 |
| 8 | Giá, thuế, phí | `price` | `ct-field type="number"` (`g-col-2` ở bố cục 3 cột) | `required`, `min 0`, `max 9999999999999`, `suffixText: 'đ'`; validator số nguyên (`numberValidator` hoặc pattern) | Giá niêm yết | ghi chú nổi = số đã định dạng «= 30.000 đ» | ✔ | khoá (= 0) khi #5 bật, lý do dưới ô; chỉ đọc khi Sửa | R-02-10-9/15/22 |
| 9 | Giá, thuế, phí | `isNET` | `ct-field type="choice"` + `[hideLabel]="true"` + `ariaLabel` «Cách tính giá» | dataSource `[{id:true, name:'Giá đã gồm thuế, phí'}, {id:false, name:'Thuế, phí cộng thêm'}]` | (aria) Cách tính giá | — | ✔ (mặc định true khi Thêm) | chỉ đọc khi Sửa | R-02-10-12/14/18 |
| 10 | Giá, thuế, phí | `taxRate` | `ct-field type="select"` | `required`; dataSource tính tại chỗ 0/5/8/10, nhãn thêm « · chưa có trong mức của khách sạn» với mức không thuộc Tax đang Sử dụng; `suffixText '%'` không cần (nhãn đã có %) | Thuế suất | — | ✔ (điền sẵn `Hotel.DefaultTaxRate`) | chỉ đọc khi Sửa | R-02-10-10/12/13; UI-02-10-4 |
| 11 | Giá, thuế, phí | `serviceCharge` | `ct-field type="number"` | `required`, `min 0`, `max 100`, `suffixText '%'`; validator ≤ 2 chữ số thập phân; `suffixIcon 'list'` bấm được ⇒ M9 chọn nhanh (xem GAP-3) | Phí dịch vụ | ghi chú nổi diễn giải (xem dưới bảng) | ✔ (điền sẵn `Hotel.DefaultServiceCharge`) | chỉ đọc khi Sửa | R-02-10-11/12; UI-02-10-4 |
| 12 | Cách ghi giao dịch | `billType` | `ct-field type="choice"` + `hideLabel` + `ariaLabel` «Cách ghi bill» | dataSource enum `EBillType` (key `serviceBillTypes` [AI-PROPOSED theo keyFromEnum]) nhãn «Một dòng theo dịch vụ» / «Theo từng sản phẩm» | (aria) Cách ghi bill | ghi chú nổi «Theo từng sản phẩm: ghi mỗi sản phẩm một dòng» | ✔ (mặc định 0) | khoá khi #5 bật (lý do dưới ô); máy chủ chặn đổi khi còn sản phẩm liên kết | R-02-10-19/20/22/23; E8; enumToSelect (choice vẫn là ô chọn một, không phải toggle) |
| 13 | Cách ghi giao dịch (`g-fg-indent`) | `warehouseId` | `ct-field type="select"` | dataSource = «Mặc định: Kho chính» (giá trị null) + kho `IsActive` của khách sạn | Kho xuất khi bán | ghi chú nổi «Kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu» | — | chỉ khi #12 = 1; về null khi #12 về 0 | R-02-10-30/31; nguồn kho xem Q-3 |
| 14 | Cách ghi giao dịch | `isAllowEditPrice` | `ct-field type="toggle"` | — | Cho sửa giá khi ghi giao dịch | ghi chú nổi «Khi #5 bật: không có tác dụng» (chỉ hiện lúc #5 bật) | — (mặc định tắt) | — | R-02-10-21/22 |

**Ghi chú nổi diễn giải giá `[AI-PROPOSED]`** (một câu cố định theo chế độ, dưới cặp ô thuế–phí, CHỈ ghép chữ, không tính): `IsNET` true ⇒ «Khách trả {giá} đ, đã gồm {thuế}% thuế và {phí}% phí dịch vụ.»; false ⇒ «Khách trả {giá} đ cộng {thuế}% thuế và {phí}% phí dịch vụ.» Ô trống ⇒ «Nhập giá, thuế và phí để xem diễn giải». Câu luôn có mặt nên không làm form nhảy (U9).

**Trạng thái:**
- **Rỗng (Thêm):** điền sẵn theo R-02-10-12: thuế và phí lấy mặc định của khách sạn (trống nếu khách sạn chưa đặt), `IsNET` = Giá đã gồm thuế, phí, `BillType` = Một dòng, Trạng thái bật, Discount tắt. Ô Mã tự lấy tiêu điểm (E10).
- **Đang tải (Sửa):** `g-skeleton` thân hộp, nút Lưu khoá. Nạp lại bản ghi theo `Id`; nếu không còn bản ghi thì `g-error-state` «Dữ liệu không tồn tại».
- **Lỗi:**
  - Lỗi của một ô hiện dưới đúng ô đó: trùng Mã hoặc Tên do footer, hoặc hàm lưu ở đầu hộp, đặt khoá `server` lên ô.
  - Lỗi máy chủ của ô KHÔNG phải chữ / số (`billType`, `isCash`, `warehouseId`, `status`) thì màn tự chiếu `<mat-error>` hoặc `g-field__note--warn` (form-dialog «Lỗi MÁY CHỦ theo trường»).
  - Lỗi chung (DISCOUNT_CONFLICT do gán cấu hình, BOUND_TO_CONFIG, PARENT_INACTIVE…) hiện bằng toast cảnh báo, hộp giữ mở.
  - Bấm Lưu khi còn lỗi thì cuộn tới ô lỗi đầu và mở thẻ accordion chứa ô đó (việc lõi C5 chưa có, hộp tự làm).
- **Chỉ xem (không quyền Sửa):** mở bằng bấm đúp vẫn được (L7). Mọi ô `disabled`, ẩn Lưu / Xoá / Đổi giá, chỉ còn «Lịch sử» và ×.
- **Đang lưu:** nút chính `[loading]`, các nút khác khoá, × không đóng được (E3).
- **Lưu một phần:** không áp dụng, vì lệnh ghi là một giao dịch.
- **Thứ tự hỏi khi Lưu** (UI-02-10-6, mỗi hộp từ chối thì dừng, không ghi): (1) Sửa có Trạng thái bật→tắt ⇒ đếm tham chiếu ⇒ M6. (2) Thuế suất chưa có trong mức ⇒ M7. Chỉ Doanh thu.

**Nút (E3, E5):**
- **Thêm:** «Lưu và thêm tiếp» (`outlined sm pill`) rồi đến nút chính DUY NHẤT «Thêm dịch vụ». Lưu xong thì toast «Đã thêm dịch vụ MB_BIA» rồi đóng; với «Lưu và thêm tiếp» thì đặt lại form theo giá trị lúc mở, giữ loại cha, tiêu điểm về Mã.
- **Sửa:** «Lịch sử» (chuẩn khung, mở chồng; U16 a), menu ⋮ («Tải lại»), «Xoá» (`color="danger"` viền; M3 qua đếm tham chiếu, R-02-10-37), rồi nút chính «Lưu thay đổi». Tối đa 5 nút (D2).
- **Đóng:** × hoặc Esc qua `closeWithGuard`, hỏi «Bỏ thay đổi chưa lưu?». Đóng hộp không đóng hộp cha (tab cấu hình khách sạn).
- Không có phím tắt riêng ngoài Esc. Enter không lưu ngầm, vì form có select và ngày.

**Chữ giao diện (khoá i18n gợi ý, prefix `service`):**
- **Tiêu đề hộp:** `modal-create` «Thêm dịch vụ», `modal-edit` «Sửa dịch vụ».
- **Tiêu đề nhóm:** `sectionCode` «Thông tin chính», `sectionPrice` «Giá, thuế, phí», `sectionBillType` «Cách ghi giao dịch». Hậu tố = Pascal(ô đầu của block), SLS §3.1.
- **Dải tóm tắt:** `summary.serviceType` «Loại dịch vụ», `summary.lockedType` «loại lấy từ khung trái, không đổi được», `summary.updated` «Cập nhật».
- **Lý do khoá:**
  - `lock.priceDiscount` «Dịch vụ giảm giá: số tiền nhập lúc ghi giao dịch»
  - `lock.billTypeDiscount` «Dịch vụ giảm giá không thể gắn sản phẩm»
  - `lock.pricingEdit` «Đổi giá, thuế, phí bằng nút Đổi giá, thuế, phí; giá mới chỉ áp cho giao dịch sau khi lưu»
- **Nút:** `btn.create` «Thêm dịch vụ», `btn.createNext` «Lưu và thêm tiếp», `btn.save` «Lưu thay đổi», `btn.editPricing` «Đổi giá, thuế, phí».
- **Chính tả:** viết «Xoá» theo cách viết ở F-02-10. i18n lõi dùng «Xóa» (`g-dialog-footer`, «Xóa bộ lọc») ⇒ Q-5.

**Tiếp cận:**
- Thứ tự DOM = thứ tự thị giác = thứ tự Tab: phần 1 → 2 → 3, trong phần thì trái → phải, trên → dưới.
- Ô ẩn được gỡ khỏi DOM (`@if`) và control bị `disable()`. Không có trường hợp ô chỉ mờ mà Tab vẫn vào được.
- Nhóm `choice` có `ariaLabel`. Nút icon chọn mức có `title`; mat-icon bấm được chưa nhận Tab ⇒ GAP-3.
- Lỗi gắn với ô qua `mat-error`. Màu chỉ dùng token theme; pill trạng thái luôn kèm chữ.

### 2.2 M2 — Thêm / sửa dịch vụ, loại Thanh toán (cùng component; modal TOÀN MÀN `dialog-fullscreen`, không trang mới; 2 phần: wide 2 cột · anchor-bar 2 cột · accordion 1 cột)

**Thứ bậc thông tin:** dải tóm tắt nêu loại cha kèm *loại thanh toán* («Đặt cọc», «Hoàn tiền», «Thanh toán», «Ghi công nợ»), vì `PaymentKind` quyết định câu hỏi tiền mặt. Phần 1 là định danh. Phần 2 là cách tiền vào quỹ.

```
│ [icon] Thêm dịch vụ                                          ( Lưu và thêm tiếp )  [ Thêm dịch vụ ]   ×  │
│ Loại dịch vụ: Đặt cọc khách lẻ (Thanh toán · Đặt cọc) 🔒                         * Trường bắt buộc       │
│ ┌ g-card ──────────────────────────────────────┬──────────────────────────────────────────────────────┐ │
│ │ ① Thông tin chính                            │ ② Tiền mặt và mã tham chiếu                          │ │
│ │ Mã* [# COC_CK      ]  Tên* [ Đặt cọc CK  ]   │ Vào tiền mặt của ca*   ( ) Có   ( ) Không            │ │
│ │ Trạng thái (●) Sử dụng                       │   Chọn Có hoặc Không — không có giá trị chọn sẵn      │ │
│ │                                              │ ┊ Bắt buộc mã tham chiếu thanh toán (●)              │ │
│ │                                              │ ┊  Lễ tân phải nhập mã giao dịch ngân hàng / thẻ     │ │
│ └──────────────────────────────────────────────┴──────────────────────────────────────────────────────┘ │
```
| # | Nhóm | Ô | Control | `controlOptions` / input | Nhãn VI | Gợi ý | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Thông tin chính | `code` | `ct-textbox` | như 2.1 | Mã | «VD: COC_CK» | ✔ | — | R-02-10-2/3/4 |
| 2 | Thông tin chính | `name` | `ct-textbox` | như 2.1 | Tên dịch vụ | «VD: Đặt cọc chuyển khoản» | ✔ | — | R-02-10-2/3/4 |
| 3 | Thông tin chính | `status` | `ct-field type="toggle"` | như 2.1 | Trạng thái | — | — | như 2.1 | R-02-10-35/36 |
| 4 | Tiền mặt và mã tham chiếu | `isCash` | `ct-radio-group` (`ct-field type="radio"`), `direction="row"` | `required` khi Thêm; giá trị đầu = null; dataSource `[{id:true,name:'Có'},{id:false,name:'Không'}]` | Vào tiền mặt của ca | ghi chú `.g-field__note` đổi theo lựa chọn: chưa chọn «Chọn Có hoặc Không cho ô Vào tiền mặt của ca»; Có «Số tiền cộng vào quỹ tiền mặt của ca»; Không «Ghi nhận ngoài quỹ tiền mặt (chuyển khoản, thẻ…)» | ✔ (khi Thêm) | ẩn khi `PaymentKind` 3 (Ghi công nợ); máy chủ khoá khi đã có tham chiếu (R-02-10-26) | R-02-10-24/25/26/27 |
| 5 | Tiền mặt và mã tham chiếu (`g-fg-indent`) | `requirePaymentRef` | `ct-field type="toggle"` | mặc định true khi Thêm | Bắt buộc mã tham chiếu thanh toán | ghi chú nổi «Lễ tân phải nhập mã tham chiếu khi ghi tiền» | — | hiện khi `isCash` = Không, hoặc ngay từ đầu ở loại Ghi công nợ; ẩn khi Có | R-02-10-28/29 |

- **Thứ tự hỏi khi Lưu:** (1) Trạng thái bật→tắt ⇒ M6. (2) `PaymentKind` 1/2 và `isCash` = Không (khi Thêm, hoặc khi Sửa đổi Có→Không) ⇒ M8 «Dịch vụ này không vào tiền mặt của ca» [Xác nhận / Quay lại] (R-02-10-27).
- **Trạng thái, nút, tiếp cận:** như 2.1.
- **Một điểm riêng:** nút chính khoá khi `isCash` chưa chọn. Tooltip trên nút: «Chọn Có hoặc Không cho ô Vào tiền mặt của ca» (U-§3 tooltip nói lý do khoá).

### 2.3 Ghi chú M1 — khung phải danh sách Dịch vụ (ngoài phạm vi chính, chỉ những điểm đáng nêu)
- **L7:** nút «Thêm dịch vụ» ở `g-empty-state` chỉ hiện khi có quyền Sửa (`[actionLabel]="hasRole(roleKey.Edit) ? … : ''"`). Nó cũng khoá kèm tooltip khi loại cha Ngừng sử dụng (F-02-10 M1).
- **L8 / U23:** cột Mã KHÔNG được cắt «…». `Code` dài tối đa 50 ký tự, nhưng mã thật thường ngắn ⇒ mặc định ≥ 190px («không biết độ dài») và khai `// CODE-LEN:` khi có dữ liệu thật (Q-4).
- **Hàng chip trạng thái** (`statusChips: { field: status }`, find bool) như GuestClass. Tìm ở tiêu đề cột (L4/U19).
- **Nhiều nhãn sau Tên** (Giao dịch Discount · Chưa hiệu lực · Hết hiệu lực · Chưa gắn sản phẩm, UI-02-10-7): `cellName suffixText` chỉ nhận MỘT trường chuỗi ⇒ GAP-2.
- **Hành động dòng** «Đổi giá, thuế, phí» (`rowBtn`, `show` = dịch vụ Doanh thu, `role` = action riêng EDIT_PRICING). Bấm đúp ⇒ M2 toàn màn hình (không route).
- **Vị trí M1:** F-02-10 đặt khung phải trong tab 2 của hộp cấu hình khách sạn (F-02-01, module Hotel #7, luồng ◐). MODULES §9.15 lại cho `Service` thư mục FE riêng `features/main/service`. Nơi gắn M1 do điều phối / `/analyst` chốt; M2 không phụ thuộc chỗ này, vì mở chồng như nhau.

## 3. Khác với khuôn mặc định (`ux/kinds`)
| Điểm | Khuôn mặc định | Đề xuất | Lý do | Luật liên quan |
|---|---|---|---|---|
| D-1 Cỡ hộp M2 | Bản F-02-10 đã duyệt (UI-02-10-3): `dialog-xl` cho Doanh thu, `dialog-md` cho Thanh toán, có footer | `dialog-fullscreen` cho CẢ HAI biến thể theo EDIT FULL MODAL, KHÔNG footer, nút ở đầu hộp | Luật cứng mới của dev 2026-11-21: màn phức tạp (> 12 ô / ≥ 3 nhóm / ô phụ thuộc) luôn là modal toàn màn. Luật này đến SAU lần duyệt UI-02-10-3 nên thắng. Cần ghi lại vào `F-02-10` mục Giao diện (việc của điều phối hoặc `/vibe` lớp kiến trúc, không phải agent này) | E1 (mở rộng), E3, UL10, UL14, `ux-global` «Không trang mới» |
| D-2 Biến thể Thanh toán chỉ 5 ô vẫn toàn màn | E1 cũ: dưới 25 ô thì md + footer | Toàn màn hình, 2 cột ở bố cục wide | Đủ tiêu chí «ô phụ thuộc». Một component phục vụ cả hai biến thể. Hệ quả: hộp thưa ⇒ đề xuất SỬA LUẬT: «màn phức tạp chỉ vì 1–2 ô phụ thuộc mà ≤ 6 ô thì được giữ `md`» (dev quyết, UI-10-C) | bất biến 6, E1 |
| D-3 Khối giá chỉ đọc khi Sửa nằm TRONG phần 2, không ở dải tóm tắt | E4: thông tin chỉ đọc lên dải tóm tắt một hàng | `ct-info layout="table"` trong phần «Giá, thuế, phí», câu lý do khoá hiện MỘT lần dưới khối | 4 giá trị cộng loại cha cộng nhãn thì dải một hàng (~40px) không chứa nổi. Giữ phần 2 cũng giữ được thanh neo và cột ở bố cục wide. Vẫn đúng ý E4: không ô nhập mờ, lý do hiện một lần | E4, U7 |
| D-4 `IsNET` là nhóm 2 nút | Bản duyệt: công tắc «Giá đã gồm thuế phí» | `ct-field type="choice"` bool hai nhãn | Nhãn tự nói nghĩa, giảm lỗi tốn tiền nhất (§1). catalog «toggle/bool CHỈ cho bool thật» là luật cấm điều ngược lại (enum vẽ thành toggle), không cấm choice cho bool. Chưa có mẫu sống choice giá trị bool (UI-10-B) | E8, U15, enumToSelect_REQUIRED |
| D-5 `BillType` là nhóm 2 nút | Bản duyệt: ô chọn có nhãn | `choice` + `hideLabel` (tiêu đề nhóm «Cách ghi giao dịch» đã cho ngữ cảnh) | Hai lựa chọn luôn thấy, đổi một lần bấm, Kho xuất hiện ngay dưới (tiết lộ dần) | E8, UL12 |
| D-6 «Giao dịch Discount» chuyển từ nhóm 3 lên CUỐI nhóm 1, hai ngày hiệu lực đi theo | Bản duyệt: nhóm «Cách ghi giao dịch» | Cuối nhóm «Thông tin chính» | Cờ này khoá ô Giá (nhóm 2) và Cách ghi bill (nhóm 3) ⇒ phải đứng TRƯỚC chúng (E7). Nhóm 1 có 7 ô, vẫn trong trần ≤ 7 | E7 |
| D-7 Nút «Đổi giá, thuế, phí» trong hộp Sửa | Bản duyệt UI-02-10-5: chỉ ở dòng | MẶC ĐỊNH giữ như bản duyệt. KHUYẾN NGHỊ thêm nút ở tiêu đề phần 2 gọi ĐÚNG hàm mở M4 của danh sách, M4 mở chồng | E5 cho phép thao tác ghi từ hộp Sửa nếu dùng đúng hộp của danh sách. Đỡ thao tác (§1b). Không đổi quy tắc: vẫn hành động riêng, vẫn có quyền riêng (UI-10-A) | E5, U17, R-02-10-15/16 |
| D-8 Thuế suất báo mức «chưa có trong mức của khách sạn» ngay trong danh sách chọn | Bản duyệt: chỉ hỏi M7 khi Lưu | Giữ M7, thêm nhãn trong danh sách | Phòng lỗi từ trước. Không đổi quy tắc cảnh báo mềm (R-02-10-13). Cần dữ liệu mức Tax của khách sạn ở FE (MISSING) | U-§3, R-02-10-13 |
| D-9 Lưu ở đầu hộp | `g-dialog-footer` lo khoá nút, toast, lỗi `server` | Hộp tự làm `saveFromHeader` + `resetForNext` theo mẫu `one-time-boarding-permit/edit` | E3: fullscreen không footer. Việc lõi C3 / C5 chưa có; hành vi đặt lỗi `server` lên ô phải làm lại bằng tay (rủi ro lệch với footer) | E3, C3, C5 |

## 4. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
```yaml
- name: ServiceForm
  type: form-dialog
  ui: { goal: "Thêm hoặc sửa một dịch vụ / phương thức thanh toán của khách sạn đang mở.", emphasis: [code, name, price, isNET] }
  mode: dual
  dialog: { size: fullscreen }          # EDIT FULL MODAL: không footer, nút ở g-dialog-header (D-1)
  dto: ServiceDTO
  command: ServiceCommand
  uses: [GetById, Create, Edit, Delete, CountReferences]
  nodes:
    - kind: form
      title: "Thông tin chính"
      nodes:
        - [ { field: code, control: text }, { field: name, control: text } ]
        - [ { field: unitId, control: select, key: units }, { field: status, control: toggle } ]   # unitId: chỉ Nature 0
        - { field: isDiscountTrans, control: toggle }                                              # chỉ Nature 0
        - [ { field: validFrom, control: date }, { field: validTo, control: date } ]              # chỉ khi isDiscountTrans
    - kind: form
      title: "Giá, thuế, phí"                                                                       # chỉ Nature 0; readonlyWhenEdit cả nhóm
      nodes:
        - [ { field: price, control: number, readonlyWhenEdit: true }, { field: isNET, control: choice, readonlyWhenEdit: true } ]
        - [ { field: taxRate, control: select, readonlyWhenEdit: true }, { field: serviceCharge, control: number, readonlyWhenEdit: true } ]
    - kind: form
      title: "Cách ghi giao dịch"                                                                   # chỉ Nature 0
      nodes:
        - { field: billType, control: choice, key: serviceBillTypes }
        - { field: warehouseId, control: select }                                                 # chỉ khi billType = 1
        - { field: isAllowEditPrice, control: toggle }
    - kind: form
      title: "Tiền mặt và mã tham chiếu"                                                            # chỉ Nature 1
      nodes:
        - { field: isCash, control: radio }
        - { field: requirePaymentRef, control: toggle }
extraScreens:   # STUB như GuestClass
  - ServiceDeleteConfirm (confirm, sm, danger)      # M3
  - ServiceDeactivateConfirm (confirm, md, warn)    # M6
  - ServiceTaxRateConfirm (confirm, md, warn)       # M7
  - ServiceNonCashConfirm (confirm, md, warn)       # M8
  - ServicePricingForm (form-dialog, md) + ServicePricingConfirm (confirm, md)  # M4/M5 — 4 ô, không phức tạp ⇒ giữ md + footer
```
Analyst cần báo `GAPS` ở các điểm sau:
- Nhóm hiện / ẩn theo `Nature` của loại cha, ô hiện theo giá trị ô khác (`isDiscountTrans`, `billType`, `isCash`, `PaymentKind`), khoá theo ô khác (GAP-1).
- `taxRate` lấy dataSource tĩnh 0/5/8/10 thay vì `key` (C14 đòi `key` cho select).
- `warehouseId` lấy danh sách theo khách sạn (Q-3).
- `CountReferences` là tên gợi ý theo GuestClass. Endpoint thật chốt ở `api.yaml`.

## 5. CẦN CONTROL MỚI
| Tên đề xuất | Dùng cho | Vì sao control có sẵn chưa đủ | Phương án vòng bằng control có sẵn | Tái dùng ở module nào |
|---|---|---|---|---|
| `ct-money` (hoặc input `[grouping]` cho `ct-numberbox`) | Ô Giá niêm yết (VND, số nguyên, tới 13 chữ số) | `ct-numberbox` dựng `<input matInput type="number">` (`ct-numberbox.component.html`), không phân tách nghìn và không chặn số lẻ khi gõ | `ct-field type="number"` + `suffixText 'đ'` + ghi chú nổi hiện số đã định dạng bằng pipe `money` («= 30.000 đ») + validator số nguyên | Product (giá bán), TicketPrice* (giá phòng), Folio, PartnerReceipt, ShiftCashMovement: mọi ô tiền của PMS |
| `g-dialog-header` có menu ⋮ + lưu ở đầu hộp (việc lõi C1, C3) | Nút đầu hộp chế độ Sửa | Đã nêu ở form-dialog «Việc LÕI còn thiếu» | Tự dựng `g-button [matMenuTriggerFor]` + `mat-menu` và `saveFromHeader` theo `one-time-boarding-permit/edit` | Mọi hộp EDIT FULL MODAL |

## 6. Điểm cần dev quyết
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-A | Giữ bản duyệt UI-02-10-5: «Đổi giá, thuế, phí» chỉ ở dòng danh sách; hộp Sửa chỉ ghi câu chỉ đường | Thêm nút ở tiêu đề phần «Giá, thuế, phí» của hộp Sửa, mở M4 chồng và gọi đúng hàm của danh sách (AI khuyến nghị; đỡ một vòng đóng/mở hộp; phải nạp lại khối giá sau khi M4 lưu) |
| UI-10-B | `IsNET` là nhóm 2 nút «Giá đã gồm thuế, phí / Thuế, phí cộng thêm»; `BillType` là nhóm 2 nút | Giữ công tắc và ô chọn như bản duyệt (ít rủi ro kỹ thuật vì chưa có mẫu sống `choice` bool; nghĩa của `IsNET` kém rõ hơn) |
| UI-10-C | Biến thể Thanh toán cũng toàn màn hình (đúng luật cứng mới) | Sửa luật cho phép màn ≤ 6 ô mà chỉ «phức tạp» vì ô phụ thuộc được giữ `dialog-md` + footer (hộp gọn; nhưng một component phải có hai kiểu khung) |
| UI-10-D | Danh sách Thuế suất ghi « · chưa có trong mức của khách sạn» cạnh mức không có, vẫn hỏi M7 khi Lưu | Chỉ hỏi M7 khi Lưu như bản duyệt (không cần FE nạp mức Tax) |
| UI-10-E | Câu diễn giải giá dưới ô thuế–phí chỉ ghép chữ, không tính tiền | Bỏ câu diễn giải (form gọn hơn, mất phần phòng lỗi `IsNET`), hoặc thêm API xem trước của MOD-08 để hiện bảng tách thuế (đúng chuẩn ngành nhưng thêm phụ thuộc vào MOD-08, chưa có) |

## 7. Tự kiểm
- **Luật đã đối chiếu:**
  - `ux-global`: §0, §1, §2 (xác nhận), §3 (câu chữ, tooltip lý do khoá), §4 (form, dialog theo cỡ, «Không trang mới»), U1, U7, U9, U10, U14, U15, U16, U17, U18, U19, U23.
  - `form-dialog`: Khung chuẩn, C30, E1–E10, «Lỗi MÁY CHỦ theo trường», Cấm.
  - `detail-dialog`: D1, D2, Footer theo cỡ.
  - `list`: L4, L7, L8.
  - `fe-layout-lint`: UL10, UL11, UL12, UL14, UL19.
  - catalog: `ctFieldTypes`, `ctFieldInputs`, `controlOptions`, `crossFieldValidators.dateOrder`, `enumToSelect_REQUIRED`, `formRules`.
- **Số đo:**
  - Doanh thu: 14 ô nhập, 3 nhóm có tiêu đề, mỗi nhóm ≤ 7 ô (7 / 4 / 3).
  - Thanh toán: 5 ô, 2 nhóm.
  - 0 tab, 2 control mới đề xuất.
  - Cặp ngày cùng hàng: có. `choice` đều có `hideLabel`: có.
  - Mọi cột nhập của DDL đều có chỗ: `Code`, `Name`, `UnitId`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `BillType`, `IsAllowEditPrice`, `IsDiscountTrans`, `IsCash`, `RequirePaymentRef`, `WarehouseId`, `ValidFrom`, `ValidTo`, `Status`.
  - `HotelId` và `ServiceTypeId` lấy từ ngữ cảnh, không có ô nhập. Bốn cột kiểm toán do máy điền.
- **Đối chiếu DDL:** DDL KHÔNG có cột «tồn kho tối thiểu» (bao thư nêu cột này). Cờ dùng kho cũng nằm ở `Product.UseWarehouse` (R-02-10-19) ⇒ form KHÔNG có ô tồn kho.
- **Placeholder sót:** grep mẫu placeholder của khuôn (dollar-ngoặc nhọn, hai ngoặc nhọn, ngoặc vuông kép) trên tệp này = 0 dòng. Câu diễn giải giá viết bằng `{giá}` / `{thuế}` / `{phí}`, chỉ dấu ngoặc đơn, không phải placeholder của khuôn.
