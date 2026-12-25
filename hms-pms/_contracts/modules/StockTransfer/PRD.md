---
module: StockTransfer
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-28
generator: /spec-prep (pt-dev, gen-module #40)
status: reviewed
---

# PRD — StockTransfer (Chuyển kho) — MOD-12 · F-12-07 (Quản lý kho)

> Đầu vào: `prep-prompt.md` «DEV CHỐT 2026-11-28» (thắng prompt module `_plan/prompts/40-StockTransfer.md`; quyền Export của prompt KHÔNG áp) · `_architecture/features/F-12-07-chuyen-kho.md` (R-12-07-1…31, đã sửa theo A-100 — KHÔNG chép lại, trích mã) · DDL `sql-table/StockTransfer.sql` · `StockMovement.sql` · `TimeSystem.sql` · `Product.sql` · `Warehouse.sql` · `Unit.sql` · `Hotel.sql` · `CommandRequest.sql`.
> MỘT module / MỘT controller `StockTransfer` (route `api/main/StockTransfer`): Index · Detail · Create. Phiếu CHỈ GHI THÊM (R-12-07-20): KHÔNG sửa / xoá / huỷ, KHÔNG Xuất / Nhập Excel, KHÔNG chọn dòng / hàng loạt, KHÔNG nút Lịch sử (DEV CHỐT 1). Điều AI suy thêm gắn `[AI-PROPOSED]`.

## 0. Executive Summary
- **Mục đích:** chuyển hàng của MỘT sản phẩm giữa hai kho của cùng khách sạn; mỗi lần lưu ghi một phiếu `StockTransfer` + hai dòng sổ kho (`Export` kho nguồn rồi `Import` kho đích) cùng `TransferId` trong MỘT giao dịch (R-12-07-1, -3, -14); xem danh sách / xem một phiếu.
- **Độ phức tạp:** High — giao dịch TX-28 có khoá hàng (`TimeSystem` chia sẻ → `Product` độc quyền, R-12-07-17), tồn tính dưới khoá (R-12-07-10, -18), chống gửi trùng (R-12-07-19), sự kiện EV-13 trong giao dịch (R-12-07-22).
- **Rủi ro chính:** (1) khoá hàng là câu SQL Server riêng của module (lõi không có hàm khoá hàng dùng chung — GAP); chỉ kiểm được CÂU LỆNH trên máy không CSDL, hành vi khoá thật cần SQL Server; (2) CSDL dev chưa có dòng `TimeSystem` ⇒ nút Lưu khoá (đúng R-12-07-24); (3) các đường ghi sổ kho khác (bán, nhập, kiểm kê) sinh sau phải khoá cùng hàng `Product` thì tuần tự hoá mới đủ.

## 1. Mục đích
Màn RIÊNG route FE `stock-transfer` (mục menu «Chuyển kho», nhóm menu «Kho hàng» — DEV CHỐT 3): lưới phiếu chuyển kho của khách sạn đang làm việc + nút «Chuyển kho» (hộp M2) + hộp xem phiếu M3. `HotelId` suy từ vai trò (A-83), KHÔNG do client gửi.

## 2. Schema (tóm tắt — DDL là nguồn chuẩn)
- `StockTransfer(Id, HotelId, FromWarehouseId, ToWarehouseId, ProductId, Quantity decimal(10,3), Date, Note nvarchar(500) NULL, CreatedDate, CreatedUser)`; `CK_StockTransfer_Quantity / _Warehouses / _Date`.
- `StockMovement` (ghi INSERT hai dòng; đọc cộng tồn): `Type` `EStockMovementType` 0 Import · 1 Export · 2 Adjustment.
- Chỉ đọc: `Product`, `Warehouse`, `Unit`, `TimeSystem`, `Hotel.GateRunTimeoutSeconds`. Đọc-ghi: `CommandRequest`.
- Model + EF + repository của cả 8 bảng ĐÃ CÓ ở mã (entity-reuse) — chỉ thêm hàm repository / DTO.

## 5. Functions / Endpoints (8 action)
| Action (route) | Quyền | Luật |
|---|---|---|
| `SearchPaged` GET | Index | R-12-07-25, -26, -27 |
| `GetById/{id}` GET | Detail | xem phiếu + đơn vị tính (R-12-07-31, luồng «Xem một phiếu») |
| `GetMovements/{id}` GET | Detail | hai dòng sổ kho của phiếu cho M3 (tách khỏi GetById theo R88) [AI-PROPOSED] |
| `SearchProducts` GET | Index | ô chọn sản phẩm của HỘP, tìm phía máy chủ: chỉ `UseWarehouse` + `Status` true, tối đa 20 mục (R-12-07-4) [AI-PROPOSED trần 20] |
| `GetFilterOptions` GET | Index | danh sách NẠP SẴN của ô lọc M1: mọi sản phẩm của khách sạn (kể cả đã ngừng / thôi theo dõi kho, chữ = tên kèm tình trạng, R-12-07-25) [AI-PROPOSED nhãn] và những người đã tạo phiếu |
| `GetFormContext` GET | Index | ngày hệ thống (VW-01) + danh sách kho (R-12-07-5, -6, -24, -30) [AI-PROPOSED: gộp một lượt gọi] |
| `GetStock` GET | Index | tồn kho nguồn / đích tại ngày hệ thống + đơn vị tính (R-12-07-23, LF-M12-02) [AI-PROPOSED tên] |
| `CreateStockTransfer` POST | Create | K58 `TransferStock` (R-12-07-1…19, -22, -29) |

Quyền `Create` là quyền RIÊNG của luồng (K58, R-12-07-31): tên action chuẩn `Create` bị bảng R67 ép về `Edit` ⇒ đặt tên action `CreateStockTransfer` + `permission: Create` (cùng khuôn `CreateRoomBlock`, `CreateShiftDefinition`).

## 6. Validation / 9. Edge cases
- **Thứ tự của lệnh ghi:** hình dạng `RequestId` → tra `RequestId` (đã `OK` ⇒ trả kết quả cũ ERR-DUP; đã `ERR-STATE` ⇒ đúng câu cũ) → `ERR-INPUT` (thiếu / sai `ExpectedDate`, thiếu `ExpectedStock`) → giao dịch TX-28 (`ReadCommitted` [AI-PROPOSED: khoá do gợi ý khoá giữ, không dựa mức cô lập]): khoá chia sẻ hàng `TimeSystem` + đọc lại ngày (`NO_SYSTEM_DATE` / `ERR-DAY`) → khoá độc quyền hàng `Product` → sản phẩm → kho nguồn → kho đích → hai kho khác nhau → số lượng → ghi chú → tồn S ≠ `ExpectedStock` ⇒ `ERR-STATE` → S < số lượng ⇒ chặn → ghi (R-12-07-9, -17, -18; luồng chính bước 5–10).
- `ERR-BUSY` khi chờ khoá quá `(Hotel.GateRunTimeoutSeconds ?? 60) + 5` giây (R-12-07-17); áp cùng thời hạn cho cả hai khoá [AI-PROPOSED: nguồn chỉ nêu khoá `TimeSystem`; MOD-12 không tự đặt thời hạn riêng].
- Chỉ `OK` và `ERR-STATE` lưu ở `CommandRequest` (R-12-07-19); `ERR-STATE` ghi ở giao dịch riêng, `ReasonCode` = `STOCK_CHANGED` [AI-PROPOSED].
- Câu lỗi giữ NGUYÊN VĂN theo «Ngoại lệ & mã lỗi» của F-12-07. Số trong câu định dạng kiểu Việt Nam «9.999.999,999» (dev duyệt 2026-12-13, decisions #25; thay DEVIATION D2 cũ).
- Sản phẩm của khách sạn khác ⇒ 403 (H1); sản phẩm không tồn tại ⇒ «Dữ liệu không tồn tại» dưới ô Sản phẩm [AI-PROPOSED]. Kho của khách sạn khác ⇒ đúng câu theo ô của R-12-07-5 / -6.
- Danh sách: Từ ngày > Đến ngày ⇒ «Từ ngày không được lớn hơn Đến ngày.», không đọc (R-12-07-25); Id lọc ≤ 0 ⇒ «Bộ lọc không hợp lệ.»; ngày sai định dạng do khung từ chối trước dịch vụ (DEVIATION D3).

- **RequestId ở giao diện (R-12-07-19):** mã sinh MỘT lần khi mở hộp. Trong một hộp đang mở, chừng nào mã đã gửi còn ĐANG CHỜ (có lần gửi chưa rõ kết quả) thì GIỮ NGUYÊN mã dù người dùng đổi nội dung; mã mới chỉ sau `OK` / `ERR-DUP` / `ERR-STATE`. Lần chờ = mã + MỌI «dấu» nội dung đã gửi dưới mã đó (sản phẩm, kho nguồn, kho đích, số lượng, ghi chú — KHÔNG gồm `ExpectedDate` / `ExpectedStock`) + số lần gửi chưa bị từ chối rõ, theo người dùng + khách sạn, giữ trong phiên trang và `sessionStorage` có namespace (sống qua đóng mở lại hộp và tải lại trang). Chọn mã khi gửi: mã hộp còn đang chờ → lần chờ trong kho có một dấu trùng → mã của hộp. Bị từ chối RÕ (lỗi theo ô, `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT`, `NO_SYSTEM_DATE` — chắc chắn không ghi) mà mã chưa từng có lần gửi mất kết quả ⇒ bỏ khỏi danh sách chờ (hộp VẪN giữ mã của mình cho lần gửi sau) [AI-PROPOSED]; lỗi chung không mã / không ô, lỗi 500, mất mạng, hết phiên giữa chừng KHÔNG tính là từ chối rõ. Đọc lại ngày / tồn không làm mới hay bỏ lần chờ. Nợ đã biết: decisions #22.
- **`ERR-DUP` ở giao diện [AI-PROPOSED]:** không hiện câu «Đã chuyển …» của lần đang gửi; nêu phiếu đã ghi (số phiếu + nội dung thật từ phản hồi). Chỉ báo «đã được ghi ở lần gửi trước» rồi đóng hộp khi CHÍNH hộp này đã gửi mã đó trước đó VÀ ngày phiếu bằng ngày hệ thống hộp đang giữ lúc gửi VÀ nội dung trùng. Mã lấy từ lần chờ trong kho, hoặc phiếu mang ngày khác (nội dung trùng) ⇒ GIỮ hộp, cảnh báo (không dùng màu thành công) nêu số phiếu, ngày giờ tạo phiếu, nội dung và «Lần bấm này không ghi thêm. Nếu đây là một lần chuyển mới, bấm «Chuyển kho» lần nữa.»; nội dung khác / phản hồi không kèm phiếu ⇒ giữ hộp, nói rõ nội dung đang nhập CHƯA ghi. Mọi trường hợp giữ hộp đều đọc lại tồn; mã đã khép nên lần gửi sau mang mã mới. Không phản hồi nào đóng hộp mà không báo.

## 7. Permission matrix
`StockTransfer/Index · Detail · Create` (DEV CHỐT 2). Script `scripts/sql/2026-11-28_sso-088_stock-transfer.sql` (dev tự chạy; KHÔNG cấp quyền cho vai trò). Nhóm menu gốc MỚI `KHOH` «Kho hàng».

## 10. Notes
- Nhật ký `adm.Log`: MỘT dòng thao tác `TransferStock` mỗi phiếu, cùng giao dịch (R-12-07-29).
- EV-13: `StockNegativeEvent` phát qua `IEventPublisher` sau MỖI dòng ghi có tồn < 0, trước commit; chưa có bên nhận (A-100, DEV CHỐT 4).
- Giao diện cơ bản theo `ux/kinds` (UI/UX hộp M2 HOÃN — DEV CHỐT 5, `ui-debt.md`).
- Không làm: phiếu nhiều dòng (OQ-M12-029: vẫn MỘT sản phẩm mỗi phiếu); outbox (A-55).
- «Lưu và thêm mới» của lõi BẬT ở hộp Chuyển kho (dev chốt review UX 2026-12-24, D5a; thay UI-12-07-4 cũ): sau khi chuyển xong hộp ở lại, GIỮ Kho nguồn · Kho đích vừa dùng, XOÁ Sản phẩm (kể cả sản phẩm điền sẵn từ Tồn kho) · Số lượng · Ghi chú, ngày ghi sổ = ngày hệ thống, đọc lại tồn; phiếu kế tiếp mang `RequestId` mới (mã cũ đã khép sau Thành công, R-12-07-19). Nhãn nút phụ do lõi cố định «Lưu và thêm mới» (không đổi được thành «Chuyển và chuyển tiếp» — ghi GAP/framework).

## 11. CategoryData
Không enum mới, không sqlCache (mọi bảng theo khách sạn — A-84 mục 4). `EStockMovementType` đã có; FE hiện «Xuất kho» / «Nhập kho» bằng i18n (dev duyệt 2026-12-13).
