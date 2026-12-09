# prep-prompt — PartnerReceipt (dev chốt 2026-12-01, A-115)

> Ráp ở Bước 1 của `/gen-module 32` từ: prompt `_plan/prompts/32-PartnerReceipt.md`, chức năng `F-08-11` (đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/PartnerReceipt.sql`, `PartnerReceiptAllocation.sql`, `16_NEW_BusinessFlow.md` (K20, K21), decisions A-81, A-110, A-111, A-115.

```
Module: PartnerReceipt   (moduleName: Main; spec = thư mục = controller = PartnerReceipt; route api/main/PartnerReceipt; FE features/main/partner-receipt; entity gốc PartnerReceipt)
Các bảng liên quan:
- PartnerReceipt → (chính, OWNED; model + repository ĐÃ CÓ ⇒ dùng lại, chỉ thêm hàm)
- PartnerReceiptAllocation → (OWNED, CHƯA CÓ ⇒ TỰ TẠO model + EF + repository + DbSet + DI; IHotelScoped)
- CommandRequest → (external, đọc-ghi RequestId)
- Transaction (Receivable) → (lookup, external — đọc QUA dịch vụ của Folio #31, KHÔNG ghi)
- Partner, Reservation, Service, ServiceType, TimeSystem, Hotel → (lookup, external — chỉ đọc)

── MÀN HÌNH ── (F-08-11 Giao diện, [dev duyệt 2026-11-21]) M1 danh sách công nợ đối tác · M2 hộp công nợ của một đối tác (giao dịch công nợ, phiếu, tuổi nợ) · M3 hộp lập phiếu thu.

── RULE ── F-08-11: mọi hàng R-08-11-*, «Ngoại lệ & mã lỗi», «Tác động bảng»; K20 tạo phiếu, K21 đảo phiếu.

DEV CHỐT (A-115)
1. Phạm vi = F-08-11 trọn (M1–M3, K20, K21). Xong thì prompt 32 đổi `da-sinh`.
2. OQ-M08-031: CHẶN số tiền phiếu vượt công nợ còn lại (chưa nhận trả trước).
3. Phân bổ TỰ ĐỘNG vào giao dịch Receivable cũ nhất (theo đặc tả); đảo phiếu gỡ phân bổ bằng cách CHỈ GHI THÊM, không sửa / xoá dòng cũ.
4. Công nợ còn lại / tuổi nợ đọc QUA dịch vụ trong tiến trình của Folio (`IFolioBalanceView` hoặc interface hẹp mới ở Folio — điểm nối, ghi SHARED_FILES); KHÔNG đọc thẳng / ghi `Transaction` từ PartnerReceipt. Nối lại phần «phân bổ phiếu thu» Folio đợt 2 để chờ #32 (backlog của Folio) nếu đặc tả F-08-09 / F-08-11 đòi số dư công nợ trừ phần đã phân bổ.
5. Excel: theo mục Giao diện đã duyệt — SRS không cấm ⇒ CÓ Xuất Excel danh sách công nợ (quyền `Export`); KHÔNG Nhập Excel, không hàng loạt. Nếu UI-08-11-* cấm tường minh thì theo đặc tả, nêu ở DEVIATIONS.
6. Quyền: `PartnerReceipt/Index` · `Detail` · `Create` · `Reverse` (+ `Export` nếu mục 5); script `2026-12-01_sso-103_partner-receipt.sql`, menu «Nghiệp vụ ▸ Thu ngân ▸ Công nợ đối tác», route `partner-receipt`; KHÔNG cấp quyền.
7. Phiếu thu tiền mặt gắn ca của người thu (#26; đếm mù A-108) nếu đặc tả nói phiếu thu có tiền mặt — đọc F-08-11 / F-10-0x; nếu có thì phải để `TransactionCashReader` / tiền kỳ vọng của ca tính đúng (test hợp đồng ca).
8. Test hành vi + đột biến cho mọi nhánh tiền (lessons #29): trần công nợ, phân bổ cũ nhất trước, cộng dồn theo giao dịch, đảo phiếu, đảo hai lần, IDOR khách sạn khác / đối tác khác khách sạn, RequestId / ERR-DUP, số nguyên đồng.
9. Một lượt `pt-dev` (`spec,be,fe`), một review.
10. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: conventions.md (H1, RequireSameHotelAsync, không UpdateWhereAsync / ExecuteUpdate).
- Mẫu: Folio (đường đọc sổ cái, RequestId, khoá), Shift (ca, đếm mù); `module-outline.mjs Folio`.
