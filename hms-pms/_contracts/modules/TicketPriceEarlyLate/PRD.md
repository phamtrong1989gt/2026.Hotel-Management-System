---
module: TicketPriceEarlyLate
moduleName: Main
status: reviewed
version: 1
sources: [F-04-03, prep-prompt.md (dev chốt 2026-11-27), A-98, sql-table/TicketPriceEALCheckIn.sql, sql-table/TicketPriceEALCheckInItem.sql, sql-table/TicketPriceHourSetting.sql]
---

# PRD — TicketPriceEarlyLate (Phụ phí đến sớm và về muộn)

> Nguồn chuẩn của quy tắc và giao diện: `_architecture/features/F-04-03-phu-phi-den-som-va-ve-muon.md` (R-04-03-1…48, bảng «Ngoại lệ & mã lỗi», mục «Giao diện»). Màn một trang dev chốt 2026-12-14. Tài liệu này chỉ ghi cách module cài đặt; không chép lại quy tắc.

## 1. Mục đích
Quản lý khách sạn khai phụ phí khi khách nhận phòng sớm hoặc trả phòng muộn: tiêu đề theo (loại phòng, nhóm nguồn khách), mốc giờ lệch hai loại với bảy giá theo thứ; module khác tra phụ phí qua dịch vụ nội bộ (phần phụ phí của VW-08).

## 2. Schema attributes
- Dữ liệu vận hành (Operational), THEO KHÁCH SẠN (`HotelId` từ vai trò — A-10, A-83).
- Audit AUD4 ở tiêu đề (R-04-03-43); mốc không có cột kiểm toán (R-04-03-21).
- Khối lượng nhỏ: tối đa 25 mốc mỗi loại cho một bảng (R-04-03-27).
- Quyền: `TicketPriceEarlyLate/Index · Edit · Delete` (A-09).

## 3. SQL DDL
Chép nguyên ở `_architecture/sql-table/`: `TicketPriceEALCheckIn.sql` (model + repository đã có), `TicketPriceEALCheckInItem.sql` (tạo mới), `TicketPriceHourSetting.sql` (tạo model + repository, chủ là #22). Bảng ngoài chỉ đọc: `RoomType`, `PartnerGroup`, `Hotel`.

## 4. Entity tree
- `TicketPriceEALCheckIn` (gốc) → `TicketPriceEALCheckInItem` (1-N, đọc và ghi cùng bảng cha).
- Tra cứu: `RoomType`, `PartnerGroup`, `Hotel.MinutesBlock`, `TicketPriceHourSetting.HourTierMode`.

## 5. Chức năng
| Chức năng | Quy tắc |
|---|---|
| Xem màn theo nhóm đối tác | R-04-03-25/30/32 |
| Tạo / sửa và lưu cả bảng, bật / tắt | R-04-03-1…21, 24, 27, 48 |
| Xoá bảng | R-04-03-22/23 |
| Tra phụ phí (dịch vụ nội bộ `IEarlyLatePriceLookup`) | R-04-03-32…39 |
| Sự kiện EV-22, nhật ký | R-04-03-40…43 |

## 6. Validation rules
- Name: cắt khoảng trắng đầu / cuối; "Bạn chưa nhập tên" / "Tên tối đa 200 ký tự" (R-04-03-5); duy nhất trong khách sạn: "Tên đã tồn tại" (R-04-03-6).
- RoomTypeId, PartnerGroupId: bắt buộc khi thêm; cùng khách sạn (R-04-03-2/7); đổi khi sửa bị từ chối (R-04-03-8) — câu "Không thể đổi loại phòng sau khi đã lưu" / "Không thể đổi nhóm nguồn khách sau khi đã lưu" [AI-PROPOSED].
- Hour: số nguyên 0..24 "Số giờ phải là số nguyên từ 0 đến 24" (R-04-03-15); trùng (tiêu đề, loại) "Mốc giờ đã tồn tại" (R-04-03-16).
- Giá: bảy ô bắt buộc riêng; nguyên đồng 0..9999999999999 "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999" (R-04-03-17/18).
- Type của mốc: 0 hoặc 1; không đổi sau khi lưu (R-04-03-14).

## 7. Permission matrix
| Action | Quyền |
|---|---|
| GetBoard | Index |
| SaveTable (bỏ mốc đang có đòi thêm Delete) | Edit |
| DeleteTable | Delete |

## 8. State machine
Không có vòng đời trạng thái. `IsActive` là cờ lưu cùng bảng: bật khi có ≥ 1 mốc (tự tắt bảng đang áp dụng khác của bộ ba); tắt không điều kiện (R-04-03-9…13).

## 9. Edge cases
- Bật cùng lúc hai bảng của một bộ ba: chỉ mục duy nhất lọc; bên thua nhận câu R-04-03-12, rollback toàn bộ.
- Không đổi giá trị nào: không ghi, không nhật ký, không EV-22 (R-04-03-40/41).
- Loại phòng / nhóm đã Ngừng sử dụng: giá đã lưu giữ nguyên và vẫn tra được (R-04-03-2). Máy chủ KHÔNG từ chối thêm bảng cho loại phòng / nhóm đã ngừng — giữ như vậy (dev chốt 2026-11-28); màn thì không mời tạo bảng mới cho chúng.
- DC-12: giai đoạn 1 không bảng nào tham chiếu ⇒ bộ đếm mặc định trả rỗng (R-04-03-23).
- KHOÁ LẠC QUAN: một mốc cho cả bảng (`UpdatedDate ?? CreatedDate`, R-04-03-48). Người khác vừa lưu / xoá ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại», không ghi; màn báo và nạp lại.
- CÔ LẬP / TRANH CHẤP: lưu và xoá chạy Serializable; bị deadlock 1205 thì máy chủ tự chạy lại cả giao dịch, tối đa 3 lượt (A-213); hết lượt ⇒ CONCURRENT_WRITE «thử lại» (đang bật bảng ⇒ câu R-04-03-12), không ghi. Lệnh bật bảng mà bảng đang áp dụng đã khác bản chụp trước lượt đầu ⇒ câu R-04-03-12.
- Lệnh TẠO mất phản hồi: màn đọc lại và nhận bảng vừa ghi (đúng các mốc đã gửi) để bấm Lưu lần nữa không sinh bản thứ hai.
- ĐỔI KHÁCH SẠN khi màn đang mở (lessons #25): bỏ dữ liệu + lựa chọn của khách sạn cũ, câu trả lời của lượt cũ bị bỏ qua.

## 10. Notes
- Tra phụ phí: đầu vào `HotelId, RoomTypeId, PartnerGroupId, EalType, Minutes, Date, RatePlanId`; số phút tính = `Minutes − Hotel.MinutesBlock` (≤ 0 ⇒ `INPUT_INVALID`); `ChargedHours` = làm tròn lên số phút / 60 (R-04-03-33); chọn mốc R-04-03-34/35/36; giá theo thứ của `Date` (R-04-03-37). Tham chiếu không thuộc khách sạn ⇒ `REF_INVALID`.
- EV-22 qua `IEventPublisher` (chưa có bên nhận — DEV CHỐT 4).
- Tạo bảng đọc lại loại phòng / nhóm TRONG giao dịch Serializable cùng INSERT, bế tắc ⇒ chạy lại (A-213), hết lượt mới CONCURRENT_WRITE (A-145 — `flow.md`).

## 11. CategoryData
Chỉ enum: `TicketPriceEALCheckInItemTypes`, `HourTierModes`. Không cache danh mục theo khách sạn (A-84).

## 12. Screen inventory
| Màn | Loại | Nội dung | API |
|---|---|---|---|
| M1 TicketPriceEarlyLateBoard | một trang hai cột | nhóm đối tác + loại phòng · lưới hai phần «Đến sớm» / «Về muộn» | GetBoard, SaveTable, DeleteTable |
| Hộp xác nhận | confirm | giá bất thường, bật thay bảng đang áp dụng, xoá bảng | như screens.yaml |

Thiết kế UI/UX đã chốt: `ui-design.md` (dev chốt 2026-12-14).
