---
bmad_artifact: PRD
module: Stock
modulePrefix: App
moduleName: Main
version: 1
status: reviewed
source: prep-prompt.md (dev chốt 2026-12-01, A-118) · F-12-01 · F-12-02 · F-12-03 · F-12-05 · sql-table/StockMovement.sql · sql-table/StockSetting.sql
---

# PRD — Stock (Kho: tồn, sổ biến động, nhập kho, ghi kho tự động và đối soát)

## 0. Executive Summary
Module #38 (MOD-12 phần 1) cho Quản lý kho xem tồn tính ra từ sổ (`StockMovement`), xem sổ biến động, nhập kho theo phiếu (K57 `ReceiveStock`, huỷ phiếu K81 `CancelStockReceipt`; A-197), và để hệ thống tự ghi dòng kho khi Folio bán / trả / huỷ sản phẩm có theo dõi kho (K59), kèm màn đối soát dòng tự sinh và tab kiểm toàn vẹn kho (bốn kiểm của GATE-05 + một kiểm GATE-06). Sổ CHỈ GHI THÊM; tồn KHÔNG lưu. Nguồn quy tắc: `_architecture/features/F-12-01…03, 05` (mã `R-12-…`, không chép lại).

## 1. Mục đích
- Tra tồn hiện tại / tại một ngày theo sản phẩm, cộng các kho hoặc theo từng kho, kèm Tình trạng so ngưỡng (F-12-01).
- Tra sổ biến động và xem một dòng (F-12-02).
- Nhập một sản phẩm vào một kho mỗi lần lưu, có khoá `TimeSystem` (chia sẻ) rồi `Product` (độc quyền), chống gửi trùng bằng `RequestId` (F-12-03, TX-13, DC-08).
- Ghi dòng Xuất / Nhập tự sinh trong CÙNG giao dịch ghi tiền của Folio; đối soát và kiểm toàn vẹn (F-12-05).

## 2. Schema attributes (vocabulary)
- audit: AUD2 (`CreatedDate`, `CreatedUser`; không cột sửa, không `Status`) cho `StockMovement`; AUD4 cho `StockSetting`.
- naturalKey: không có (sổ chỉ ghi thêm; duy nhất lọc `(Type, ReferenceTransactionItemId)` khi cột tham chiếu có giá trị).
- permission (A-200, decisions #34 — mỗi màn Kho là MỘT controller = MỘT mục menu trái phẳng): `Stock/Index` (Tồn kho) · `StockMovement/Index` · `Detail` (Sổ biến động + hộp xem một dòng) · `StockReconciliation/Index` · `Detail` (Đối soát kho + hộp chi tiết) · `StockIntegrity/Index` (Kiểm toàn vẹn kho) · `StockReceipt/Index` · `Detail` · `Create` · `Cancel` (phiếu nhập kho, A-197; thay `Stock/Receive` đã bỏ; không `Export`, không `Edit` / `Delete`). `Stock/Detail` cũ không còn action nào (hàng SSO mồ côi, giữ nguyên).
- volume: lớn (mỗi dòng bán sản phẩm sinh một dòng).
- crud: bốn controller `Stock` · `StockMovement` · `StockReconciliation` · `StockIntegrity` chỉ đọc (cùng một `IStockService`); ghi qua phiếu nhập kho (`StockReceipt/Create`, `StockReceipt/Cancel`; huỷ = ghi dòng Xuất đối ứng, không xoá); K59 không có API.
- Theo khách sạn (H1, A-83, A-84): `HotelId` suy từ vai trò; repository có phạm vi.

## 3. SQL (đọc từ tệp, không dán)
- OWNED: `sql-table/StockMovement.sql` (model + EF + repository ĐÃ CÓ — dùng nguyên, chỉ thêm hàm đọc; thêm cột `StockReceiptId`), `sql-table/StockReceipt.sql` (phiếu nhập kho, A-197), `sql-table/StockSetting.sql` (TỰ TẠO model + EF + repository).
- LOOKUP (external, chỉ đọc): Product, Warehouse, Unit, TimeSystem, Hotel, Transaction, TransactionItem, Service, StockCount, StockCountLine, NightAuditLog. ĐỌC-GHI: CommandRequest (#12).

## 4. Entity tree
```
StockMovement (root, IAggregateRoot, IHotelScoped) — chỉ ghi thêm
├── (đọc) Product · Warehouse · Unit · TimeSystem · Hotel
├── (đọc) Transaction · TransactionItem · Service — nguồn dòng tự sinh (VW-05 chưa có mã)
├── (đọc) StockCount · StockCountLine (chứng từ «Phiếu kiểm kê» của dòng sổ) · NightAuditLog — kiểm NA-27, NA-21 Scan
└── StockSetting (bảng riêng theo khách sạn, repo-only ở lượt này — F-12-06 #39 dùng)
```

## 5. Functions
### 5.1 Xem tồn (M1) — F-12-01
Input: Ngày tra (trống = ngày hệ thống; chưa có ngày ⇒ mọi dòng), Kho (nhiều, ≤ 100), Xem theo từng kho, Tình trạng, từ khoá (Mã / Tên), trang, sắp. Hành vi: R-12-01-3, 5, 11…18. Kết quả: trang dòng (sản phẩm hoặc kho × sản phẩm) + tổng; hàng chip đếm theo Tình trạng ([9.1](#91-khách-sạn-chưa-có-ngày-hệ-thống)).
### 5.2 Sổ biến động (M2, M3) — F-12-02
Input: Sản phẩm, Kho (nhiều), nhóm Nghiệp vụ, Người ghi, Từ / Đến ngày (Loại, Nguồn vẫn nhận ở địa chỉ). Hành vi: R-12-02-4…16, 25…28; xem một dòng nạp lại theo Id. Kết quả: trang dòng (Nghiệp vụ, Chứng từ, Ghi lúc, Người ghi) + chip đếm theo 4 nhóm Nghiệp vụ ([9.2](#92-từ-ngày-lớn-hơn-đến-ngày)).
### 5.3 Phiếu nhập kho (M9, M10, M11) — F-12-03, K57 + K81
Input lập phiếu: Kho (một phiếu một kho), Nhà cung cấp (gõ tay, tuỳ chọn), Ghi chú, các dòng (Sản phẩm + Số lượng; ≤ 200; cùng sản phẩm gõ hai lần thì cộng vào dòng đã có), `RequestId`, `ExpectedDate`. Input huỷ: Id phiếu, Lý do (bắt buộc), `RequestId`. Hành vi: R-12-03-1…30 (thứ tự kiểm ở api.yaml); «Lưu» ghi ngay vào kho (không nháp, không duyệt); sai thì «Huỷ phiếu» ghi dòng Xuất đối ứng «Huỷ nhập» vào ngày hệ thống, không xoá gì. Kết quả: một phiếu + MỘT dòng Import mỗi sản phẩm (hoặc MỘT dòng Xuất mỗi sản phẩm khi huỷ) + nhật ký `ReceiveStock` / `CancelStockReceipt` + `CommandRequest` OK; EV-13 khi tồn kho còn âm (chỉ cảnh báo) ([9.3](#93-gửi-lại-cùng-requestid), [9.4](#94-ngày-hệ-thống-đổi)).
### 5.4 Ghi kho tự động (không màn) — F-12-05, K59
Folio gọi bên nhận trong giao dịch ghi tiền sau khi lưu dòng sản phẩm. Hành vi: R-12-05-3…19. Lỗi ⇒ giao dịch ghi tiền không thành công ([9.5](#95-giao-dịch-folio-thất-bại-ở-bên-nhận)).
### 5.5 Đối soát dòng tự sinh (M5, M6) — F-12-05
Input: Sản phẩm, Kho, Loại (Import / Export), Từ / Đến ngày. Hành vi: R-12-05-21…24. Kết quả: trang dòng kèm giao dịch nguồn và Nguồn dòng.
### 5.6 Kiểm toàn vẹn kho (M7, M8) — F-12-05
Input: Kiểm (Tất cả / NA-21 / NA-27 / NA-28 / NA-29), Ngày (≤ ngày hệ thống). Hành vi: R-12-05-27…39. Kết quả: mọi vướng, phân trang; M8 xem từ dòng đã tải.

## 6. Validation rules
Theo R-12-03-3…8, 12 (Nhập kho), R-12-01 Ngoại lệ (FILTER_INVALID), R-12-02-12 / R-12-05-23 (RANGE_INVALID). `Quantity` decimal(10,3) > 0, ≤ 9.999.999,999, ≤ 3 số lẻ; `Note` ≤ 500.

## 7. Permission matrix
| Thao tác | Quyền |
|---|---|
| M1 Tồn kho, đếm chip Tình trạng, ngữ cảnh (ngày hệ thống + kho) của M1 | `Stock/Index` |
| M2 Sổ biến động, đếm chip Nghiệp vụ, ô lọc nạp sẵn, ngữ cảnh của M2 | `StockMovement/Index` |
| M3 (xem một dòng sổ) | `StockMovement/Detail` |
| M5 Đối soát kho, ô lọc nạp sẵn, ngữ cảnh của M5 | `StockReconciliation/Index` |
| M6 (chi tiết dòng tự sinh) | `StockReconciliation/Detail` |
| M7 Kiểm toàn vẹn kho, ngữ cảnh (ngày hệ thống) của M7; M8 không endpoint | `StockIntegrity/Index` |
| K57 Nhập kho (lập phiếu) | `StockReceipt/Create` |
| K81 Huỷ phiếu nhập | `StockReceipt/Cancel` |
| M9 danh sách phiếu nhập, ô chọn, ngữ cảnh form | `StockReceipt/Index` |
| M11 xem một phiếu | `StockReceipt/Detail` |
| K59 | không quyền (Hệ thống) |

## 8. State machine
Không có vòng đời: dòng sổ là trạng thái cuối `SK.DaGhi` (K57, K59).

## 9. Edge cases
### 9.1 Khách sạn chưa có ngày hệ thống
- Trigger: chưa có dòng `TimeSystem`. Detection: VW-01 trả rỗng. Handling: xem tồn / sổ / đối soát vẫn dùng (tồn tính mọi dòng); Nhập kho ⇒ NO_SYSTEM_DATE; màn Kiểm toàn vẹn kho không chạy kiểm. Confidence: cao (R-12-01-9, R-12-03-11, R-12-05-45).
### 9.2 Từ ngày lớn hơn Đến ngày
- Trigger: bộ lọc. Detection: máy chủ so. Handling: «Từ ngày không được lớn hơn Đến ngày.», không đọc. Confidence: cao (R-12-02-12).
### 9.3 Gửi lại cùng RequestId
- Trigger: bấm đúp / mất phản hồi. Detection: `CommandRequest` đã có OK. Handling: trả kết quả cũ (ERR-DUP), không ghi lần hai. Confidence: cao (R-12-03-15).
### 9.4 Ngày hệ thống đổi
- Trigger: Đóng ngày giữa lúc mở hộp và lưu. Detection: so `ExpectedDate` dưới khoá chia sẻ. Handling: ERR-DAY kèm ngày mới, không ghi. Confidence: cao (R-12-03-12).
### 9.5 Giao dịch Folio thất bại ở bên nhận
- Trigger: sản phẩm / kho khác khách sạn, ngày lệch, lỗi ghi. Detection: bên nhận ném lỗi có mã. Handling: Folio hoàn cả giao dịch ghi tiền. Confidence: trung bình — cơ chế đồng bộ qua interface hẹp [AI-PROPOSED] thay inbox của lõi (A-55 chờ).

## 10. Notes
- EV-13 dùng `StockNegativeEvent` có sẵn (#40), phát bằng `IEventPublisher` trong giao dịch.
- Chế độ `Scan` (XF-33) chưa làm — bộ chạy cổng MOD-11 chưa có chế độ này (GAP).
- `StockSetting` chỉ dựng model + repository ở lượt này (F-12-06 thuộc #39).

## 11. CategoryData
Không có danh mục cache (entity theo khách sạn — A-84 mục 4). Enum `EStockMovementType` (đã có), `EStockLevel` (tính ra, chỉ C#).

## 12. Screen inventory
| # | Màn | Loại | API |
|---|---|---|---|
| M1 | StockInventoryList — tồn kho (chip Tình trạng) · controller Stock · mục menu «Tồn kho» | list | SearchInventory, CountInventory, GetFormContext |
| M2 | StockMovementList — sổ biến động (chip 4 nhóm Nghiệp vụ) · controller StockMovement · mục menu «Sổ biến động» | list | SearchPaged, Count, GetFilterOptions, GetFormContext |
| M3 | StockMovementDetail — xem một dòng · controller StockMovement | detail-dialog lg | GetById |
| M5 | StockReconciliationList — dòng kho tự sinh · controller StockReconciliation · mục menu «Đối soát kho» | list | SearchPaged, GetFilterOptions, GetFormContext |
| M6 | StockReconciliationDetail — chi tiết dòng kho · controller StockReconciliation | detail-dialog xl | GetById |
| M7 | StockIntegrityList — kiểm toàn vẹn kho · controller StockIntegrity · mục menu «Kiểm toàn vẹn kho» | list | SearchPaged, GetFormContext |
| M8 | StockIntegrityDetail — chi tiết vướng | detail-dialog md | (dữ liệu dòng M7) |
| M9 | StockReceiptList — phiếu nhập kho (chip Đã nhập / Đã huỷ) | list | StockReceipt/SearchPaged, Count, GetFilterOptions |
| M10 | StockReceiptForm — Nhập kho (lập phiếu theo danh sách dòng) | form-dialog xl | StockReceipt/GetFormContext, Create |
| M11 | StockReceiptDetail — xem / huỷ phiếu | detail-dialog lg | StockReceipt/GetById, Cancel |

---
Dev verify: đã chốt ở prep-prompt (A-118). Bước kế: `/analyst Module:Stock`.
