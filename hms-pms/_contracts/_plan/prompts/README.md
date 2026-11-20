# Prompt dựng sẵn cho từng module (khuôn v2)

> Mỗi tệp = **một module** = một phiên chạy `/gen-module NN`. Module cùng cấp giao được cho các dev khác nhau vì chỉ chung lớp entity + repository. **AI không tự chạy** — dev review rồi gõ `/gen-module NN`.
> Nguồn sự thật, mỗi thứ MỘT chỗ: **bảng** → [`../../_architecture/sql-table/`](../../_architecture/sql-table/_index.md) · **enum** → [`enums.md`](../../_architecture/enums.md) · **chức năng + logic** → [`../../_architecture/features/`](../../_architecture/features/_index.md) · **chia module + thứ tự** → `_contracts/_plan/MODULES.md` (do `/plan-modules` tạo ở Giai đoạn 5). Prompt module **chỉ trỏ** vào các nơi đó.
> Khởi tạo 2026-11-20 bằng `/arch-init`. Kiểm khuôn: `node scripts/features/check-features.mjs --app <Mã>` (chạy ở thư mục DỰ ÁN — thư mục chứa `workspace.json`, không phải ở repo phần mềm; `<Mã>` = `code` trong `app.yaml` của repo này; thêm `--selftest` để chứng minh bộ kiểm bắt được lỗi).

| # | Module (= thư mục spec = controller) | Loại | Luồng | Tệp | Điều kiện trước | Trạng thái |
|---|---|---|---|---|---|---|

## Khuôn prompt module v2

**Front matter** (máy đọc được — `check-features.mjs` kiểm):
```
module:       tên module = tên thư mục spec = `module:` của screens.yaml = tên controller (MỘT tên)
module_no:    số thứ tự (khớp tiền tố tên tệp)
controller:   = module
route:        api/main/<controller>
loai:         danh-muc | xem | nghiep-vu | van-hanh
luong:        chot | cho-quyet          (chỉ sinh prompt cho luồng đã chốt)
trang_thai:   chua-sinh | da-sinh | tam-dong
phu_thuoc:    [số module phải xong trước]
features:     [F-NN-NN, …]              chức năng SẼ sinh (trạng thái chot | de-xuat | khung)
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
