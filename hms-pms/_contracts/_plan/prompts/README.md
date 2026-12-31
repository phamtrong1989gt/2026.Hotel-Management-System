# Prompt dựng sẵn cho từng module (khuôn v2)

> Mỗi tệp = **một module** = một phiên chạy `/gen-module NN`. Module cùng cấp giao được cho các dev khác nhau vì chỉ chung lớp entity + repository. **AI không tự chạy** — dev review rồi gõ `/gen-module NN`.
> Nguồn sự thật, mỗi thứ MỘT chỗ: **bảng** → [`../../_architecture/sql-table/`](../../_architecture/sql-table/_index.md) · **enum** → [`enums.md`](../../_architecture/enums.md) · **chức năng + logic** → [`../../_architecture/features/`](../../_architecture/features/_index.md) · **chia module + thứ tự** → `_contracts/_plan/MODULES.md` (do `/plan-modules` tạo ở Giai đoạn 5). Prompt module **chỉ trỏ** vào các nơi đó.
> Khởi tạo 2026-11-20 bằng `/arch-init`. Kiểm khuôn: `node scripts/features/check-features.mjs --app <Mã>` (chạy ở thư mục DỰ ÁN — thư mục chứa `workspace.json`, không phải ở repo phần mềm; `<Mã>` = `code` trong `app.yaml` của repo này; thêm `--selftest` để chứng minh bộ kiểm bắt được lỗi).

| # | Module (= thư mục spec = controller) | Loại | Luồng | Tệp | Điều kiện trước | Trạng thái |
|---|---|---|---|---|---|---|
| 1 | GuestClass | 📚 | ✅ | [`01-GuestClass.md`](01-GuestClass.md) — **đã sinh 2026-11-21** | không · H2 | ✔ |
| 2 | MeasureUnit | 📚 | ✅ | [`02-MeasureUnit.md`](02-MeasureUnit.md) — **đã sinh 2026-11-21** | không · H2 | ✔ |
| 3 | BookingStatus | 📚 | ✅ | [`03-BookingStatus.md`](03-BookingStatus.md) — **đã sinh 2026-11-21** | không · H2 | ✔ |
| 4 | AdvancedNote | 📚 | ✅ | [`04-AdvancedNote.md`](04-AdvancedNote.md) — **đã sinh 2026-11-21** | không · H2 | ✔ 2026-11-22 (D-23) |
| 5 | ComplaintCategory | 📚 | ✅ | [`05-ComplaintCategory.md`](05-ComplaintCategory.md) — **đã sinh 2026-11-21** | không · H2 | ✔ |
| 6 | PaymentMethod | 📚 | ✅ | [`06-PaymentMethod.md`](06-PaymentMethod.md) — **đã sinh 2026-11-21** | không · H2 | ✔ |
| 7 | Hotel | 🗂 | ✅ | [`07-Hotel.md`](07-Hotel.md) — **đã sinh 2026-11-21** | không · H1 | ✔ phần 1 (D-20) |
| 8 | Zone | 📚 | ✅ | [`08-Zone.md`](08-Zone.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-22 (D-22) |
| 9 | Floor | 📚 | ✅ | [`09-Floor.md`](09-Floor.md) — **đã sinh 2026-11-21** | #8 · H1 | ✔ 2026-11-22 (D-23) |
| 10 | RoomType | 📚 | ✅ | [`10-RoomType.md`](10-RoomType.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-22 (D-22) |
| 11 | Room | 🗂 | ✅ | [`11-Room.md`](11-Room.md) — **đã sinh 2026-11-21** | #8, #9, #10, #4 · H1 | ✔ 2026-11-23 (D-25) |
| 12 | RoomBlock | 🔁 | ✅ | [`12-RoomBlock.md`](12-RoomBlock.md) — **đã sinh 2026-11-21** | #11 · H1 | ✔ 2026-11-23 (D-26) |
| 13 | ServiceType | 📚 | ✅ | [`13-ServiceType.md`](13-ServiceType.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-22 (D-22) |
| 14 | Warehouse | 📚 | ✅ | [`14-Warehouse.md`](14-Warehouse.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-22 (D-23) |
| 15 | Service | 🗂 | ✅ | [`15-Service.md`](15-Service.md) — **đã sinh 2026-11-21** | #13, #2, #14 · H1 | ✔ 2026-11-22 (D-24) |
| 16 | Product | 🗂 | ✅ | [`16-Product.md`](16-Product.md) — **đã sinh 2026-11-21** | #2, #15 · H1 | ✔ 2026-11-27 (D-35) |
| 17 | TaxAndServiceCharge | 📚 | ✅ | [`17-TaxAndServiceCharge.md`](17-TaxAndServiceCharge.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-23 (D-27) |
| 18 | PartnerGroup | 📚 | ✅ | [`18-PartnerGroup.md`](18-PartnerGroup.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-23 (D-28) |
| 19 | Partner | 🗂 | ✅ | [`19-Partner.md`](19-Partner.md) — **đã sinh 2026-11-21** | #18 · H1 | ✔ |
| 20 | Customer | 🗂 | ✅ | [`20-Customer.md`](20-Customer.md) — **đã sinh 2026-11-21** | #1 · H1 | ✔ (D-32, D-57) |
| 21 | TicketPriceForDay | 🗂 | ✅ | [`21-TicketPriceForDay.md`](21-TicketPriceForDay.md) — **đã sinh 2026-11-21** | #18, #10 · H1 | ✔ 2026-11-28 (D-36) |
| 22 | TicketPriceForHour | 🗂 | ✅ | [`22-TicketPriceForHour.md`](22-TicketPriceForHour.md) — **đã sinh 2026-11-21** | #18, #10 · H1 | ✔ 2026-11-28 (D-37) |
| 23 | TicketPriceEarlyLate | 🗂 | ✅ | [`23-TicketPriceEarlyLate.md`](23-TicketPriceEarlyLate.md) — **đã sinh 2026-11-21** | #18, #10 · H1 | ✔ 2026-11-28 (D-38) |
| 24 | NightAudit | 🔁 | ✅ | [`24-NightAudit.md`](24-NightAudit.md) — **đã sinh 2026-11-21** | #10 · H1 | ✔ (D-31, D-54, D-65) |
| 25 | ShiftDefinition | 📚 | ✅ | [`25-ShiftDefinition.md`](25-ShiftDefinition.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-23 (D-29) |
| 26 | Shift | 🔁 | ✅ | [`26-Shift.md`](26-Shift.md) — **đã sinh 2026-11-21** | #25, #24 · H1 | ✔ (D-46, D-60) |
| 27 | ShiftCashMovement | 🔁 | ✅ | [`27-ShiftCashMovement.md`](27-ShiftCashMovement.md) — **đã sinh 2026-11-21** | #26 · H1 | ✔ (D-51) |
| 28 | Reservation | 🔁 | ✅ | [`28-Reservation.md`](28-Reservation.md) — **đã sinh 2026-11-21** | #19, #18, #6, #3, #20, #10, #11 · H1 | ✔ (D-47, D-52, D-63, D-69) |
| 29 | RoomPlan | 📊 | ✅ | [`29-RoomPlan.md`](29-RoomPlan.md) — **đã sinh 2026-11-21** | không | ✔ (D-62) |
| 30 | Housekeeping | 🔁 | ✅ | [`30-Housekeeping.md`](30-Housekeeping.md) — **đã sinh 2026-11-21** | không | ✔ (D-55) |
| 31 | Folio | 🔁 | ✅ | [`31-Folio.md`](31-Folio.md) — **đã sinh 2026-11-21** | #28, #11, #15, #26, #16, #14 · H1 | ✔ (D-49, D-50, D-68) |
| 32 | PartnerReceipt | 🔁 | ✅ | [`32-PartnerReceipt.md`](32-PartnerReceipt.md) — **đã sinh 2026-11-21** | #19, #15, #31 · H1 | ✔ (D-58) |
| 33 | EInvoiceProvider | 📚 | ✅ | [`33-EInvoiceProvider.md`](33-EInvoiceProvider.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-28 (D-42) |
| 34 | EInvoice | 🔁 | ✅ | [`34-EInvoice.md`](34-EInvoice.md) — **đã sinh 2026-11-21** | #31, #28 · H1 | ✔ 2026-12-03 (D-70) |
| 35 | EInvoiceLog | ⚙ | ✅ | [`35-EInvoiceLog.md`](35-EInvoiceLog.md) — **đã sinh 2026-11-21** | #34 · H1 | ✔ 2026-12-03 (D-71) |
| 36 | DeclarationSetting | 📚 | ✅ | [`36-DeclarationSetting.md`](36-DeclarationSetting.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-28 (D-40) |
| 37 | Declaration | 🔁 | ✅ | [`37-Declaration.md`](37-Declaration.md) — **đã sinh 2026-11-21** | #28, #20, #11 · H1 | ✔ (D-59) |
| 38 | Stock | 🔁 | ✅ | [`38-Stock.md`](38-Stock.md) — **đã sinh 2026-11-21** | #16, #14, #31 · H1 | ✔ (D-53) |
| 39 | StockCount | 🔁 | ✅ | [`39-StockCount.md`](39-StockCount.md) — **đã sinh 2026-11-21** | #14, #16, #38 · H1 | ✔ (D-66) |
| 40 | StockTransfer | 🔁 | ✅ | [`40-StockTransfer.md`](40-StockTransfer.md) — **đã sinh 2026-11-21** | #14, #16 · H1 | ✔ 2026-11-28 (D-41) |
| 41 | Complaint | 🔁 | ✅ | [`41-Complaint.md`](41-Complaint.md) — **đã sinh 2026-11-21** | #28, #11, #5, #31 · H1 | ✔ (D-61) |
| 42 | NotificationTemplate | 📚 | ✅ | [`42-NotificationTemplate.md`](42-NotificationTemplate.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-29 (D-43) |
| 43 | NotificationRule | 📚 | ✅ | [`43-NotificationRule.md`](43-NotificationRule.md) — **đã sinh 2026-11-21** | không · H1 | 🔄 một phần (đợt 1, D-45) |
| 44 | NotificationSetting | 📚 | ✅ | [`44-NotificationSetting.md`](44-NotificationSetting.md) — **đã sinh 2026-11-21** | không · H1 | ✔ 2026-11-29 (D-44) |
| 45 | NotificationLog | ⚙ | ✅ | [`45-NotificationLog.md`](45-NotificationLog.md) — **đã sinh 2026-11-21** | #28, #34, #20 · H1 | ✔ 2026-12-03 (D-72) |
| 46 | RevenueReport | 📊 | ✅ | [`46-RevenueReport.md`](46-RevenueReport.md) — **đã sinh 2026-11-21** | không | ✔ (D-56) |
| 47 | OperationsReport | 📊 | ✅ | [`47-OperationsReport.md`](47-OperationsReport.md) — **đã sinh 2026-11-21** | không | ✔ (D-64) |
| 48 | GuestReport | 📊 | ✅ | [`48-GuestReport.md`](48-GuestReport.md) — **đã sinh 2026-11-21** | không | ✔ (D-67) |
| 49 | ChannelConfig | 🗂 | ✅ | [`49-ChannelConfig.md`](49-ChannelConfig.md) | #7, #10, #3, #19, #6 · H1 | ✔ 2026-12-30 (D-79) |
| 50 | ChannelOrder | 🔁 | ✅ | [`50-ChannelOrder.md`](50-ChannelOrder.md) | #49, #28 · H1 | ✔ 2026-12-30 (D-79) |
| 51 | ChannelSync | 🔁 | ✅ | [`51-ChannelSync.md`](51-ChannelSync.md) | #49, #50 · H1 | ✔ 2026-12-30 (D-79) |

> **Tình trạng 2026-11-21:** kế hoạch chốt ở [`../MODULES.md`](../MODULES.md) (48 module). Khuôn v2 đã sửa (khoá `plan_no` — QP-1 xong): **48/48 prompt đã sinh** — 10 prompt đợt đầu cho module ✅ luồng + 38 prompt sinh sau khi dev chốt theo mặc định toàn bộ (A-81, D-15). Việc kế: SINH MÃ từng module bằng `/gen-module NN` (thứ tự theo lớp / phụ thuộc, `MODULES.md` mục 4); cột «Trạng thái» ⬜ = chưa sinh mã.


## Khuôn prompt module v2

**Front matter** (máy đọc được — `check-features.mjs` kiểm):
```
module:       tên module = tên thư mục spec = `module:` của screens.yaml = tên controller (MỘT tên)
module_no:    nhóm chức năng `F-NN` mà các chức năng của prompt thuộc về (khớp tiền tố tên tệp khi KHÔNG có plan_no)
plan_no:      (tuỳ chọn) số module KẾ HOẠCH = tiền tố tên tệp = mục `9.N` của MODULES.md — dùng khi một module_no chia thành NHIỀU module sinh mã (R34 / S2); có plan_no thì nhiều prompt được chung module_no
controller:   = module
route:        api/main/<controller>
loai:         danh-muc | xem | nghiep-vu | van-hanh
luong:        chot | cho-quyet          (chỉ sinh prompt cho luồng đã chốt)
trang_thai:   chua-sinh | da-sinh | tam-dong
phu_thuoc:    [số module phải xong trước — plan_no khi có plan_no; module chưa có prompt ⇒ cảnh báo]
features:     [F-NN-NN, …]              chức năng SẼ sinh (trạng thái chot | de-xuat | khung); mỗi chức năng chỉ ở MỘT prompt
features_ngoai: [F-NN-NN, …]            chức năng của module KHÔNG sinh (cho-quyet | hoan)
tables:       - sql-table/<Bảng>.sql | chu-dinh-nghia | doc-ghi | chi-doc
```
- `chu-dinh-nghia` = module giữ entity + cấu hình EF + repository (đếm vào giới hạn entity của spec); `doc-ghi` / `chi-doc` = dùng entity có sẵn (**có thì dùng nguyên, chưa thì tạo**).
- **Bảng của module = hợp bảng các chức năng đang sinh.** Ngoại lệ duy nhất: bảng `chu-dinh-nghia` mà chưa chức năng nào dùng (module giữ entity cho module khác).

**Thân tệp — mười mục, đúng thứ tự:** `Mục tiêu` · `Điều kiện trước` · `SQL` (danh sách đường dẫn, **bằng đúng** các bảng ở front matter) · `Hint` (vào `/sql-interview`) · `Chức năng` (bảng mã – tên – trạng thái, **bằng đúng** features + features_ngoai) · `Màn hình` (**danh mục màn hình** — bảng *# · màn · loại · khung FE · chức năng · đề xuất UI/UX*, dòng M1, M2…: danh sách, chi tiết nếu có, tạo, sửa, màn nâng cao; số màn tuỳ độ phức tạp của module — luật D9) Mục này còn mang MỘT dòng quyết định về màn xem khi `loai` ≠ `danh-muc`: `Màn xem: có` (kèm dòng màn chi tiết) hoặc `Màn xem: không có — lý do` — luật D11. · `Quyền cần seed` · `Cần kiểm` · `Chạy tay sau khi sinh` · `Còn mở`.

## Chuỗi lệnh chung
1. `/gen-module NN` — đọc tệp module: `Hint` + các bảng ở `SQL` → `/sql-interview` (điểm duyệt duy nhất của dev) → `/spec-prep` → `/scaffold` → `/fe-developer` → `/review` + `/fe-review` → cập nhật `MODULES.md`.
2. Sau mỗi module: dev chạy seed quyền SQL trên CORE; `/plan-modules --cap-nhat` cập nhật `MODULES.md`.
3. **Không được làm:** sửa lõi · chạy song song **cùng một** module · tự chạy SQL trên CSDL thật.

Mặc định chung: `moduleName: Main` · route `api/main/[controller]` · không FK vật lý (nếu dự án chốt vậy) · Export + Import mặc định trừ khi chức năng ghi khác.

> **Lưu ý:** `/gen-module` hiện hành trong `_bmad` có thể chưa đọc được khuôn v2 và đường dẫn bảng — xem hàng đợi `_bmad/_pending/` (các mục `nguon-sql-table-va-kiem-tao-entity-repo`, `tang-chuc-nang-va-khuon-prompt-module-v2`) và xử lý bằng `/pending` trước khi `/gen-module`.
