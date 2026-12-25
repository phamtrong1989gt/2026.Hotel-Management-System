# prep-prompt — Folio (dev chốt 2026-11-30, A-110) — ĐỢT 1

> Ráp ở Bước 1 của `/gen-module 31` từ: prompt `_plan/prompts/31-Folio.md`, chức năng `F-08-01`, `F-08-02`, `F-08-03`, `F-08-04`, `F-08-10` (nguồn chuẩn của quy tắc, lỗi, giao diện, đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/*.sql`, `_architecture/16_NEW_BusinessFlow.md` (K13, K15, K16), decisions A-22…A-24, A-67, A-81, A-104, A-108, A-110.

```
Module: Folio   (moduleName: Main; spec = thư mục = controller = Folio; route api/main/Folio; FE features/main/folio; entity gốc Transaction; sở hữu Transaction · TransactionItem · FolioPageInfo · FolioSetting)
Các bảng liên quan:
- Transaction, TransactionItem → (chính, OWNED; model + repository ĐÃ CÓ do #26 tạo ⇒ DÙNG LẠI, chỉ thêm hàm; KHÔNG sửa cột / cấu hình EF)
- FolioPageInfo, FolioSetting → (chính, OWNED; model + repository CHƯA có ⇒ TỰ TẠO; THEO KHÁCH SẠN: IHotelScoped + HotelScopedRepository)
- CommandRequest → (external, đọc-ghi theo RequestId, đã có)
- Reservation, ReservationRoom, ReservationRoomPrice, Room, RoomType, Floor, Service, ServiceType, HotelServiceBinding, Product, ProductsService, Partner, Shift, TimeSystem, Warehouse, Hotel, PartnerReceipt, PartnerReceiptAllocation, TicketPrice* → (lookup, external — chỉ đọc, đã có)
- BatchOperation, BatchOperationItem, PartnerReceiptAllocation → KHÔNG tạo / không dùng ở đợt 1 (ghi hàng loạt theo số phòng = đợt 3)

── MÀN HÌNH ──   (mục Giao diện của F-08-01, 02, 03, 04, 10, [dev duyệt 2026-11-21]; CHỈ các màn sau)
M1 màn Folio của đơn (hộp toàn màn hình) · M2 chi tiết giao dịch · M3 thông tin khách của bill · M4 xoá thông tin khách của đơn · M5 thêm giao dịch dịch vụ (kể cả bán theo sản phẩm) · M6 điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) · M8 ghi đền bù · M9 giảm giá toàn đơn · M10 hộp thanh toán · M13 huỷ giao dịch · M25 cấu hình số trang Folio. KHÔNG dựng M7 (ghi theo số phòng), M11, M12 (thanh toán thay khách bỏ đi / các bill còn dư), M14 (huỷ và ghi lại), M15–M24; nút / lối vào của các chức năng đó KHÔNG hiện (hoặc khoá kèm chú thích «làm ở đợt sau»).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId).

── RULE ── theo F-08-01, 02, 03, 04, 10: mọi hàng R-08-01-*, R-08-02-*, R-08-03-*, R-08-04-*, R-08-10-*, bảng «Ngoại lệ & mã lỗi», «Tác động bảng»; phần thuộc thao tác hàng loạt theo số phòng, huỷ-và-ghi-lại, chuyển trang / Folio, tính tiền phòng, phiếu thanh toán, điều chỉnh sau đóng sổ chỉ ghi chú, không hiện thực. Giao dịch gắn ca (tiền mặt) theo F-08-03 / F-08-04 và ca của #26.

DEV CHỐT (A-110)
1. ĐỢT 1 = F-08-01, 02, 03, 04, 10 (quy trình thu tiền cơ bản). Đợt 2 = F-08-05, F-08-07, F-08-09 + M11, M12, M14; đợt 3 = F-08-06, F-08-08 + M7. F-08-11 thuộc #32. KHÔNG hiện thực đợt 2–3. Prompt 31 giữ `chua-sinh`.
2. Hộp huỷ (M13) chỉ HUỶ (ghi giao dịch đảo dấu, không xoá gốc); «Huỷ và ghi lại» (K18, M14) để đợt 2.
3. Bán sản phẩm bật kho: ghi giao dịch nhưng KHÔNG trừ kho (chưa có #38 Stock); ghi chú đã chốt, nối lại khi làm #38.
4. Sự kiện EV-05 (cho RoomPlan #29) và EV-26 (lô hàng loạt): KHÔNG phát (chưa có bên nhận / hộp sự kiện lõi); ghi backlog. Các kiểm GATE phụ thuộc module chưa sinh (hoá đơn #34, đóng ngày #24 đợt 2, Housekeeping) ghi chú và bỏ qua ở đợt 1, nêu ở báo cáo.
5. Thuế phí: dùng công thức ở R-08-02-15 (OQ-M08-001 chờ kế toán thuế); làm tròn đúng đặc tả.
6. Tiền mặt của ca (#26): `TransactionCashReader` (`BE/Modules/App.Modules.PMS/Application/TransactionCashReader.cs`) ĐÃ đọc `Transaction` theo `ShiftId` / `IsCash` / `HasRealCash` / dấu `Total`; Folio là bên GHI đầu tiên nên phải ghi ĐÚNG các cột đó (ca mở của người ghi, dấu thu âm / chi dương, dòng đảo dấu thuộc ca người huỷ — R-10-02-19) và có test chứng minh số ca khớp sau khi ghi / huỷ qua Folio. KHÔNG đổi hợp đồng `ShiftCashAggregateDTO`, giữ «đếm mù» A-108.
7. Không Xuất Excel (UI-08-01-10: SRS không đòi; `listStandard.exclude` export, import); không hàng loạt / nhập file.
8. Quyền đợt 1 (tên theo đặc tả, Create và Edit chung Edit theo R67): `Folio/Index` · `Detail` · `SavePageInfo` · `ClearPageInfo` · `PostService` · `AdjustPartial` (ĐÃ BỎ 2026-12-23, Folio #55 / #68) · `PostCompensation` · `PostDiscount` · `PostPayment` · `CancelTransaction` · `Edit` (lưu cấu hình số trang F-08-10). Hành động nhạy cảm (`CancelTransaction`, giảm giá, đền bù) khai `default: deny` nếu khung hỗ trợ. Nếu R74 / R67 buộc đổi tên: theo luật, ghi ở `DEVIATIONS`.
9. Idempotency: RequestId / CommandRequest theo đặc tả; áp lessons #22 (`features/shared/request-intent.util.ts`); mọi đường ghi tiền + đếm trước ghi dùng khoá / mức cô lập đúng đặc tả (lessons #26), kiểm số dư trong giao dịch; không để dữ liệu cá nhân vào dấu RequestId (A-109).
10. Màn phức tạp (M5, M10 …) ⇒ HOÃN UI/UX: ux/kinds + control có sẵn, không CSS riêng; ghi nợ (ui-debt.md). Bám luật bố cục mới của lõi 7.2 (UL22 `hideSaveNew` ở footer hộp; UL24 tiêu đề nhóm có icon).
11. Khối lượng lớn ⇒ giao hai lượt agent `pt-dev`: `spec,be` rồi `fe` (FE chỉ sau khi BE xanh); chờ lượt trước xong mới giao lượt sau.
12. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1; `RequireSameHotelAsync` cho khoá ngoại tới Reservation / Room / Service / Product / Partner; không `UpdateWhereAsync` / `ExecuteUpdate`; không cache danh mục theo khách sạn).
- Mẫu gần nhất: nghiệp vụ lớn + nhiều hộp — Reservation (#28) và Shift (#26) (cùng khung RequestId, khoá, đếm mù); StockTransfer (#40) cho khoá hàng; xem bằng module-outline, đừng đọc cả tệp.
