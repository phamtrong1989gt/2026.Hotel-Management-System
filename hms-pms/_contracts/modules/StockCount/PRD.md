---
bmad_artifact: PRD
module: StockCount
modulePrefix: App
moduleName: Main
version: 1
status: reviewed
source: prep-prompt.md (dev chốt 2026-12-01, A-132) · F-12-04 · F-12-06 · sql-table/StockCount.sql · sql-table/StockCountLine.sql · sql-table/StockSetting.sql
---

# PRD — StockCount (Kiểm kê kho: phiếu kiểm kê và duyệt phiếu)

## 0. Executive Summary
Module #39 (MOD-12 phần 2) cho Quản lý kho lập phiếu kiểm kê của MỘT kho, nhập số đếm từng sản phẩm (đếm mù), ghi phiếu (K60 `CreateStockCount`, K61 `PostStockCount`, K62 `DeleteStockCount` — F-12-04) và cho người thứ hai duyệt / từ chối phiếu có dòng lệch vượt ngưỡng CF-21 (K63 `ApproveStockCount`, K64 `RejectStockCount` — F-12-06), kèm đặt ngưỡng CF-21 (`StockSetting.CountApprovalThreshold`). Ghi kho đi qua đường ghi sổ dùng chung của #38 Stock (dòng `StockMovement` loại Điều chỉnh). Nguồn quy tắc: `_architecture/features/F-12-04-*.md`, `F-12-06-*.md` (mã `R-12-04-…`, `R-12-06-…`, không chép lại).

## DEV CHỐT (A-132, 2026-12-01 — chép nguyên ý từ prep-prompt.md)
1. Đếm mù: màn đếm không hiện tồn sổ cho tới khi ghi; lệch trong CF-21 ghi ngay, vượt ⇒ KK.ChoDuyet.
2. Duyệt / Từ chối cần người thứ hai ≠ người lập, ≠ người gửi (OQ-M12-018 giữ chặt, hiện dòng hướng dẫn).
3. CF-21 so từng dòng, không ngưỡng tổng (OQ-M12-019). Nháp qua ngày có dòng vượt ngưỡng ⇒ chặn gửi duyệt (OQ-M12-023); phiếu Chờ duyệt đã qua ngày chỉ còn Từ chối.
4. Ghi kho QUA DỊCH VỤ của #38 Stock (dòng StockMovement loại kiểm kê), không ghi thẳng bảng kho của #38; khoá Product theo Id tăng dần (A-125); dòng Tồn đã đổi giữa lúc đếm và lúc ghi ⇒ kết cục «ghi dở dang» (K61 / K63, giữ trạng thái, nhật ký PostStockCount / ApproveStockCount).
5. Xoá nháp = xoá thật (không thêm giá trị enum). Thao tác con (lưu nháp, thêm / bỏ dòng, lấy lại tồn) dùng quyền StockCount/Edit.
6. Đặt CF-21 dùng quyền StockSetting/Edit (đã có ở #38 nếu có, không thì thêm vào script).
7. Kiểm đóng ngày NA-27 (phiếu Chờ duyệt) đăng ký INightAuditCheck (dạng tập hợp, có trần, không N+1).
8. Nối lối «Kiểm kê» mà màn kho #38 đang chờ (chỉ THÊM đường dẫn / nút, giữ khoá tệp nếu sửa tệp của #38).
9. RequestId cho mọi lệnh ghi; H1; List trên query có binder dấu phẩy (A-131).
10. Quyền theo tệp luồng §3 (StockCount/Index · Detail · Create · Edit · Post · Approve … theo đặc tả); script 2026-12-01_sso-113_stock-count.sql, menu cạnh «Kho» của #38, KHÔNG cấp quyền, KHÔNG tạo nhóm gốc thừa (khớp nhóm đã có trong HMS.SSO).
11. Test hành vi + đột biến; hai lượt (spec,be rồi fe), một review.

## 1. Mục đích
- Lập phiếu của một kho, thêm sản phẩm, nhập số đếm, lưu nháp, lấy lại tồn, bỏ dòng, xoá phiếu nháp (F-12-04, R-12-04-3…19, 39).
- Ghi phiếu: so CF-21 từng dòng; vượt ⇒ cả phiếu Chờ duyệt; không vượt ⇒ ghi từng sản phẩm (mỗi sản phẩm một giao dịch TX-13, `ProductId` tăng dần), dòng Tồn đã đổi không ghi (R-12-04-20…34).
- Người thứ hai duyệt (ghi các dòng Điều chỉnh theo tồn hiện tại) hoặc từ chối (không ghi) phiếu Chờ duyệt; đặt ngưỡng CF-21 (F-12-06).

## 2. Schema attributes (vocabulary)
- audit: AUD4 (`CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser`) cho `StockCount`, `StockCountLine`, `StockSetting` (R-12-04-47, R-12-06-34).
- naturalKey: không (số phiếu = `Id`); duy nhất (`StockCountId`, `ProductId`) ở dòng (R-12-04-11).
- permission: `StockCount/Index` · `Detail` · `Create` · `Edit` · `Post` · `Delete` · `Approve` · `Reject` + `StockSetting/Edit` (DEV CHỐT 5, 6, 10). KHÔNG `Export` (SRS không xuất file, không in — UI-12-04-9, UI-12-06-8).
- volume: nhỏ – vừa (phiếu tới vài trăm dòng; 62 mặt hàng minibar là bình thường — R-12-04-12).
- crud: danh sách + phiếu nhiều dòng có vòng đời (SM-10) + lệnh nghiệp vụ; không Excel, không hàng loạt.
- Theo khách sạn (H1, A-83, A-84): `HotelId` suy từ vai trò; repository có phạm vi.

## 3. SQL (đọc từ tệp, không dán)
- OWNED: `sql-table/StockCount.sql`, `sql-table/StockCountLine.sql` (model + EF + repository ĐÃ CÓ — dùng nguyên; thêm khoá hàng phiếu).
- ĐỌC-GHI: `StockMovement` (INSERT Adjustment qua đường ghi sổ của #38), `StockSetting` (đặt CF-21; model + repository của #38), `CommandRequest` (#12).
- LOOKUP (chỉ đọc): Product, Warehouse, Unit, TimeSystem, Hotel.

## 4. Entity tree
```
StockCount (root, IAggregateRoot, IHotelScoped) — vòng đời SM-10: Draft → PendingApproval | Posted; PendingApproval → Posted | Rejected; Draft xoá thật
└── StockCountLine (con 1-N, IHotelScoped) — mỗi sản phẩm một dòng; Result: NotPosted · Posted · Matched · StockChanged · Skipped
(ghi qua #38) StockMovement (Adjustment) · (cấu hình) StockSetting.CountApprovalThreshold (CF-21)
```

## 5. Functions
### 5.1 Danh sách phiếu (M1) — F-12-04 M12-F04-VIEW
Input: chip Trạng thái (nhiều), Kho (nhiều), Số phiếu, khoảng Ngày đếm, trang, sắp. Hành vi: R-12-04-44. Kết quả: trang + chip đếm ([9.1](#91-từ-ngày-lớn-hơn-đến-ngày)).
### 5.2 Lập phiếu (M2) — K60
Input: Kho, Lý do, (tuỳ chọn) Sản phẩm từ màn tồn kho #38, `ExpectedDate`, `RequestId`. Hành vi: R-12-04-3, 5, 7, 8, 9, 38. Kết quả: phiếu Nháp (+ một dòng khi có sản phẩm) + nhật ký `CreateStockCount`.
### 5.3 Phiếu kiểm kê (M3) — thao tác con của K60
Thêm sản phẩm / thêm mọi sản phẩm theo dõi kho, Lưu nháp (số đếm + ghi chú theo trang), Bỏ dòng, Lấy lại tồn — quyền `Edit`, so sánh-rồi-ghi (R-12-04-10…19, 35, 36). Đếm mù (DEV CHỐT 1) ⇒ tồn sổ / lệch dự kiến / vượt ngưỡng KHÔNG trả về cho dòng chưa ghi của phiếu Nháp ([9.2](#92-đếm-mù)).
### 5.4 Ghi phiếu / Xác nhận tồn mới — K61
Hành vi: R-12-04-20…34, 37, 38, 40…42. Kết quả: phiếu Chờ duyệt (không ghi kho) hoặc ghi từng sản phẩm + tính trạng thái; kết cục «ghi dở dang» giữ Nháp ([9.3](#93-tồn-đã-đổi-giữa-lúc-đếm-và-lúc-ghi)).
### 5.5 Xoá phiếu nháp — K62
Hành vi: R-12-04-39. Xoá thật phiếu + dòng (DEV CHỐT 5).
### 5.6 Danh sách phiếu để duyệt (M4) + màn phiếu (M5) — F-12-06
Hành vi: R-12-06-10, 31, 32. Kèm tồn hiện tại của từng dòng cần ghi và ngưỡng CF-21 hiện tại.
### 5.7 Duyệt / Từ chối — K63 / K64
Hành vi: R-12-06-3…22. Người thứ hai (DEV CHỐT 2); phiếu qua ngày chỉ Từ chối ([9.4](#94-phiếu-qua-ngày)).
### 5.8 Đặt ngưỡng CF-21 (M6)
Hành vi: R-12-06-26…30; quyền `StockSetting/Edit` (DEV CHỐT 6).

## 6. Validation rules
Theo «Ngoại lệ & mã lỗi» của F-12-04 / F-12-06: `Reason` 1…400 sau cắt; `Note` dòng ≤ 400; `CountedQuantity` 0…9,999,999.999, ≤ 3 số lẻ; ghi chú duyệt / lý do từ chối 1…500; CF-21 số nguyên ≥ 0, ≤ 13 chữ số; `RequestId` ≤ 64.

## 7. Permission matrix
| Thao tác | Quyền |
|---|---|
| M1, M4, ô chọn sản phẩm, ngữ cảnh, đếm chip, đọc CF-21 | `StockCount/Index` |
| M3 / M5 (mở phiếu + lưới dòng) | `StockCount/Detail` |
| K60 Lập phiếu | `StockCount/Create` |
| Lưu nháp · Thêm dòng · Thêm mọi sản phẩm · Bỏ dòng · Lấy lại tồn | `StockCount/Edit` |
| K61 Ghi phiếu · Xác nhận tồn mới và ghi lại | `StockCount/Post` |
| K62 Xoá phiếu nháp | `StockCount/Delete` |
| K63 Duyệt | `StockCount/Approve` |
| K64 Từ chối | `StockCount/Reject` |
| Đặt ngưỡng CF-21 | `StockSetting/Edit` |

## 8. State machine
SM-10: `Draft (KK.Nhap)` —K61 vượt ngưỡng→ `PendingApproval (KK.ChoDuyet)`; `Draft` —K61 / Bỏ dòng, mọi dòng xong→ `Posted (KK.DaGhi)`; `PendingApproval` —K63 mọi dòng xong→ `Posted`; `PendingApproval` —K64→ `Rejected (KK.TuChoi)`; `Draft` —K62→ xoá thật (`KK.Bo`, không giá trị enum). `Posted`, `Rejected` là trạng thái cuối.

## 9. Edge cases
### 9.1 Từ ngày lớn hơn Đến ngày
- Trigger: bộ lọc M1 / M4. Detection: máy chủ so. Handling: «Từ ngày không được lớn hơn Đến ngày.», không đọc. Confidence: cao (F-12-04 Ngoại lệ RANGE_INVALID).
### 9.2 Đếm mù
- Trigger: mở phiếu Nháp. Detection: dòng cần ghi chưa từng ghi (`StockAtPosting` trống). Handling: máy chủ không trả `ExpectedStock` / lệch dự kiến / giá trị lệch / vượt ngưỡng; dòng Tồn đã đổi hiện tồn lúc bắt đầu đếm và tồn lúc ghi (cần cho M5 Xác nhận tồn mới). Confidence: trung bình — [AI-PROPOSED] cách hiện thực «đếm mù» (DEV CHỐT 1) khi đặc tả cũ hiện cột tồn.
### 9.3 Tồn đã đổi giữa lúc đếm và lúc ghi
- Trigger: dòng kho khác ghi vào (kho, sản phẩm). Detection: tồn S dưới khoá `Product` ≠ `ExpectedStock`. Handling: dòng Tồn đã đổi, không ghi; phiếu giữ trạng thái; nhật ký PostStockCount / ApproveStockCount. Confidence: cao (R-12-04-26, R-12-06-13).
### 9.4 Phiếu qua ngày
- Trigger: `CountDate` < ngày hệ thống. Handling: Ghi phiếu có dòng vượt ngưỡng ⇒ SUBMIT_AFTER_DAY; Duyệt ⇒ APPROVE_AFTER_DAY; Từ chối vẫn được. Confidence: cao (R-12-04-24, R-12-06-8).
### 9.5 Gửi lại cùng RequestId
- Trigger: bấm đúp / mất phản hồi. Detection: `CommandRequest` đã OK. Handling: trả kết quả cũ (ERR-DUP), không ghi lần hai. Confidence: cao (R-12-04-38, R-12-06-22).

## 10. Notes
- Kiểm đóng ngày NA-27 `KIEM_KE_TREO` ĐÃ có ở #38 (`StockPendingCountNightAuditCheck` + `StockIntegrityCollector.PendingCountsAsync`: một truy vấn tập hợp, trần 200 dòng do `NightAuditCheckResult.From`) — #39 dùng nguyên, không đăng ký lần hai.
- Lỗi khung: lưới con (`child-grid`) chưa có ô nhập số tại chỗ (UI-12-04-2) — GAP ở screens.yaml.

## 10b. Ghi chú cấp quyền (A-139 (5))
- Vai trò có `StockCount/Edit` (người đếm) KHÔNG nên kèm `Stock/Index`: màn tồn kho #38 hiện tồn sổ, làm mất tác dụng đếm mù. Duyệt / Từ chối cấp cho người THỨ HAI.
- Trần dòng của một phiếu = 1.000 (bằng trần một lệnh Xác nhận tồn mới / Duyệt — A-131).

## 11. CategoryData
Không có danh mục cache (entity theo khách sạn — A-84 mục 4). Enum `EStockCountStatus`, `EStockCountLineResult` (đã có ở Domain).

## 12. Screen inventory
| # | Màn | Loại | API |
|---|---|---|---|
| M1 | StockCountList — danh sách phiếu (chip Trạng thái) | list | SearchPaged, Count, GetFormContext |
| M2 | StockCountCreateForm — lập phiếu | form-dialog md | GetFormContext, Create |
| M3 | StockCountForm — phiếu kiểm kê (xem + sửa theo trạng thái) | master-detail-dialog 3xl | GetById, StockCountLine.SearchPaged, SearchProducts, SaveDraft, AddLine, AddAllLines, RemoveLine, RefreshStock, Post, ConfirmPost, Delete |
| M4 | StockCountReviewList — phiếu để duyệt (chip Trạng thái, mặc định Chờ duyệt) | list | SearchReview, CountReview, GetFormContext |
| M5 | StockCountReviewDetail — màn phiếu để duyệt (fullscreen, không footer) | detail-dialog fullscreen | GetById, StockCountLine.SearchPaged, Approve, Reject |
| M6 | StockCountThresholdForm — đặt ngưỡng CF-21 | form-dialog md | GetFormContext, SetThreshold |

---
Dev verify: đã chốt ở prep-prompt (A-132). Bước kế: `/analyst Module:StockCount`.
