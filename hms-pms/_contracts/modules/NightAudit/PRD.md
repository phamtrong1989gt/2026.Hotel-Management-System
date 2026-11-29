---
module: NightAudit
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-26
generator: /spec-prep (pt-dev, gen-module #24, đợt 1)
status: reviewed
---

# PRD — NightAudit (Đóng ngày) — ĐỢT 1: CHỈ F-11-01 «Ngày hệ thống»

> Đầu vào (nguồn chuẩn, KHÔNG chép lại — trích mã): `prep-prompt.md` (dev chốt 2026-11-26) · `_session/decisions.md` (4 DEV CHỐT) · `_architecture/features/F-11-01-ngay-he-thong.md` (R-11-01-1…25) · DDL `_architecture/sql-table/TimeSystem.sql` · prompt `_plan/prompts/24-NightAudit.md`.
> **HOÃN (đợt 2, KHÔNG sinh model / endpoint / màn / quyền):** F-11-02 Đóng ngày · F-11-03 Mở lại ngày · F-11-04 Nhật ký đóng ngày · F-11-05 Sửa ngày hệ thống · F-11-06 Rà soát dữ liệu (`NightAuditLog`, `NightAuditAvailability`, `CommandRequest`, `Room`, `RoomBlock`, `RoomType`, `Zone` không dùng) — DEV CHỐT 1.

## 0. Executive Summary
- **Mục đích:** mỗi khách sạn có đúng một dòng `TimeSystem` giữ ngày hệ thống; MOD-11 tạo dòng khi nhận EV-18 của K77 (đồng bộ, cùng giao dịch), công bố VW-01 `(HotelId, Date)` cho module khác và cho người dùng xem (F-11-01, R-11-01-1, 2, 18, 24).
- **Độ phức tạp:** Medium — module chỉ đọc 1 bảng 3 cột, nhưng sửa hạ tầng chung H3 (publisher gọi bên nhận) và mở rộng đường ghi hẹp H1b cho bảng `TimeSystem`.
- **Rủi ro chính:** (1) lỗi bên nhận phải làm rollback TOÀN BỘ K77 (R-11-01-4); (2) ghi `TimeSystem` mang `HotelId` khách sạn VỪA TẠO, khác ngữ cảnh người tạo (H1) — đi đúng đường ghi hẹp H1b, KHÔNG nới bộ lọc; (3) sự kiện khác (EV-21, EV-31) chưa có bên nhận phải giữ nguyên hành vi.

## 1. Schema (đã có, dùng nguyên)
`dbo.TimeSystem(Id int IDENTITY, HotelId int, Date datetime2)` — `PK_TimeSystem`; `CK_TimeSystem_Date` (giờ luôn 00:00:00, R-11-01-12); `UX_TimeSystem_HotelId` duy nhất, không lọc (R-11-01-2, INV-24). KHÔNG cột kiểm toán, KHÔNG `Status`, KHÔNG seed (R-11-01-23). Model `TimeSystem` (`IHotelScoped`), cấu hình EF, `ITimeSystemRepository` / `TimeSystemRepository` đã có từ module #15; lượt này CHỈ THÊM: khai `ICrossHotelWriteRepository<TimeSystem>` + bật đường ghi hẹp H1b (mục 10).

## 2. Schema attributes
audit: none (R-11-01-23) · naturalKey: `HotelId` (một dòng mỗi khách sạn) · permission: chỉ `NightAudit/Index` (DEV CHỐT 4) · volume: rất nhỏ (số dòng = số khách sạn) · crud: KHÔNG Create / Edit / Delete / Export / Import cho người dùng (R-11-01-13).

## 3. SQL DDL
`_architecture/sql-table/TimeSystem.sql` (không sửa). Script lượt này: chỉ đăng ký chức năng ở SSO `scripts/sql/2026-11-26_sso-080_night-audit.sql` (dev chạy). KHÔNG script nạp bù `TimeSystem` cho khách sạn tạo trước (DEV CHỐT 3).

## 4. Entity tree
- `TimeSystem` (root) · đọc ngoài: `Hotel` (Id, Code, Name — F-11-01 «Tác động bảng»).

## 5. Functions / Endpoints
| # | Chức năng | Kiểu | Luật |
|---|---|---|---|
| 5.1 | K22 — nhận EV-18 `HotelCreatedEvent`, tạo đúng một dòng `TimeSystem` | bên nhận sự kiện (không endpoint, không quyền, không nhật ký) | R-11-01-1…11, 22, 23, 25 |
| 5.2 | `GET api/main/NightAudit/CurrentDate` — xem ngày hệ thống | endpoint đọc, quyền `Index` (DEV CHỐT 4; tên action `CurrentDate` theo F-11-01 «Phạm vi dữ liệu & quyền» [AI-PROPOSED]) | R-11-01-14…17, 24 |
| 5.3 | VW-01 `(HotelId, Date)` — giao diện đọc trong Main `ITimeSystemView` | hợp đồng liên module (A-08) | R-11-01-17, 18, 19 |

### 5.1 K22 — thứ tự xử lý (F-11-01 «Luồng chính» bước 1–6)
1. K77 (`HotelService.CreateHotel`) phát `HotelCreatedEvent(HotelId, InitialBusinessDate)` TRONG giao dịch, sau khi ghi khách sạn + bản ghi con, trước nhật ký và commit (đã đúng từ #7 — không đổi chỗ phát).
2. `IEventPublisher` gọi MỌI `IEventHandler<HotelCreatedEvent>` đã đăng ký, tuần tự, trong cùng scope DI / DbContext / giao dịch; bên nhận ném ⇒ lỗi nổi ra ngoài giao dịch ⇒ rollback toàn bộ (DEV CHỐT 2, R-11-01-4). Không outbox, không `EventInbox` (A-55, R-11-01-11).
3. Chuẩn hoá ngày (R-11-01-9): `Utc` ⇒ +7 giờ; `Local` ⇒ đổi UTC rồi +7; không múi giờ ⇒ coi là UTC+7; lấy phần ngày, giờ 00:00:00.
4. Kiểm trên ngày sau khi cắt: thiếu (giá trị mặc định) ⇒ `START_DATE_REQUIRED` (R-11-01-5); > ngày đồng hồ UTC+7 + 1 ⇒ `START_DATE_TOO_LATE` (R-11-01-6); < 2000-01-01 ⇒ `START_DATE_TOO_EARLY` (R-11-01-7). Lùi quá khứ không bị từ chối (R-11-01-8).
5. Nạp `Hotel` theo `HotelId` (khách sạn đã ghi trong giao dịch) rồi ghi `TimeSystem` bằng đường ghi hẹp H1b `AddForNewHotelAsync` (mục 10) và lưu ngay.
6. Vi phạm `UX_TimeSystem_HotelId` ⇒ `TIMESYSTEM_EXISTS`, dòng cũ giữ nguyên (R-11-01-10, 11). KHÔNG đọc trước để kiểm trùng (chống lặp chỉ bằng chỉ mục).

### 5.2 CurrentDate
Đọc khách sạn của vai trò (H1; đơn vị chưa gán khách sạn ⇒ 400 «Đơn vị hiện tại chưa được gán khách sạn») → `Hotel.Code`, `Hotel.Name` → VW-01 → `ClockDate` = hôm nay UTC+7, `LagDays` = `ClockDate` − `Date` (tính ra, R-11-01-14, 15). Chưa có dòng ⇒ `Status = true`, `HasBusinessDate = false`, `BusinessDate` / `LagDays` trống, thông điệp «Khách sạn chưa có ngày hệ thống» (R-11-01-17, mã gợi ý `NO_SYSTEM_DATE`) [AI-PROPOSED: trả thành công có cờ để giao diện hiện trạng thái rỗng thay vì lỗi nạp]. Không ghi, không khoá, không sự kiện, không nhật ký (R-11-01-24).

### 5.3 VW-01
`ITimeSystemView.GetAsync(ct)` trả `TimeSystemViewDTO { HotelId, Date }` của khách sạn của vai trò, `null` khi chưa có dòng; đúng HAI giá trị, không `Id` (R-11-01-18). Khách sạn khác không đọc được (R-11-01-16). [AI-PROPOSED: chỉ đọc khách sạn đang làm việc — chưa module nào cần đọc chéo; thêm hàm khi có nhu cầu.] Module đã dùng thẳng `ITimeSystemRepository` (#12, #15) giữ nguyên ở lượt này — NGOẠI LỆ tạm của R-11-01-18 (dev chốt 2026-11-26, A-96; decisions #9), chuyển sang VW-01 bằng `/vibe` sau.

## 6. Validation rules (ngoại lệ & mã lỗi — F-11-01)
| Mã | Điều kiện | Thông điệp (hiện ở hộp thêm khách sạn) |
|---|---|---|
| `START_DATE_REQUIRED` | thiếu / không hợp lệ | Không tạo được khách sạn: thiếu ngày hệ thống bắt đầu hoặc ngày không hợp lệ |
| `START_DATE_TOO_LATE` | > hôm nay + 1 | Không tạo được khách sạn: ngày hệ thống bắt đầu {dd/MM/yyyy} lớn hơn ngày hiện tại cộng một ngày {dd/MM/yyyy}. |
| `START_DATE_TOO_EARLY` | < 2000-01-01 | Không tạo được khách sạn: ngày hệ thống bắt đầu {dd/MM/yyyy} trước 2000-01-01. |
| `TIMESYSTEM_EXISTS` | đã có dòng | Không tạo được khách sạn: khách sạn đã có ngày hệ thống |

`HotelService` (#7) đã kiểm ngày TRƯỚC khi mở giao dịch và trả câu của F-02-01; bốn kiểm trên là lớp kiểm ở bên nhận (R-11-01-6 «kiểm lại ở máy chủ»).

## 7. Permission matrix
| Action | Quyền | Ghi chú |
|---|---|---|
| CurrentDate | `NightAudit/Index` | R67 đọc → `Index`; DEV CHỐT 4: KHÔNG seed `Detail` (không cần), `Edit`, `Delete`, `Export`, `CloseDay`, `ReopenDay`, `SetDate` |

## 8. State machine
Không — ngày hệ thống là dữ liệu, một trạng thái `NG.Mo` (SM-03, A-26). `Date` chỉ đổi bằng ba lệnh của đợt sau (R-11-01-13); lượt này chỉ TẠO và ĐỌC.

## 9. Edge cases
- 9.1 Khách sạn tạo TRƯỚC lượt này không có dòng `TimeSystem` ⇒ màn hiện «Khách sạn chưa có ngày hệ thống»; không nạp bù (DEV CHỐT 3; R-11-01-17). Khoá phòng (#12) đã báo lỗi tương tự cho khách sạn này.
- 9.2 Khách sạn ĐẦU TIÊN (ngữ cảnh khách sạn của request rỗng) vẫn tạo được dòng (H1b không cần ngữ cảnh).
- 9.3 Quản trị đang ở khách sạn A tạo khách sạn B ⇒ dòng mang `HotelId` = B.
- 9.4 Bên nhận từ chối ⇒ không khách sạn, không mức thuế phí, không Kho chính, không `TimeSystem`, không nhật ký; cache resolver không bị xoá.
- 9.5 Sự kiện không có bên nhận (EV-21 `RoomBlockChangedEvent`, EV-31 `RoomChangedEvent`) ⇒ publisher chỉ ghi log, không lỗi, không ghi dữ liệu.
- 9.6 CSDL chưa có bảng `TimeSystem` ⇒ K77 lỗi và rollback (fail-closed).

## 10. Notes — hạ tầng sửa lượt này
- **H3 (DEV CHỐT 2):** `LoggingEventPublisher` thay bằng `InProcessEventPublisher` (log + gọi bên nhận đồng bộ); thêm `EventRejectedException` để bên nhận từ chối kèm câu hiện cho người dùng; `HotelService.CreateHotel` bắt ngoại lệ này NGOÀI giao dịch và trả đúng câu (R-11-01-5…10).
- **H1b mở rộng (A-86, mở rộng A-95 — dev chốt 2026-11-26; decisions #7):** đường ghi hẹp khách sạn mới thêm ĐÚNG MỘT đích `TimeSystem` và MỘT người gọi `Application/NightAuditHotelCreatedHandler.cs`; cập nhật ba danh sách của gate `HotelScopeArchitectureTests` và ràng THEO CẶP người gọi ↔ đích (`HotelService` → `TaxAndServiceCharge` / `Warehouse`; bên nhận → `TimeSystem`). Mọi điều kiện cũ giữ nguyên (chỉ INSERT, chỉ khách sạn vừa INSERT trong chính giao dịch).
- Đăng ký DI: `IEventHandler<HotelCreatedEvent>` → `NightAuditHotelCreatedHandler`; MOD-14 sau này thêm bên nhận riêng.

## 11. CategoryData
Không (entity theo khách sạn — cấm cache danh mục, H1).

## 12. Screen inventory
| Màn | Loại | uses |
|---|---|---|
| NightAuditCurrentDateDetail (M1 «Ngày hệ thống») | detail-dialog `dialog-md`, chỉ đọc, nút `Tải lại` ở đầu hộp, footer chỉ `Đóng` | CurrentDate |

Giao diện theo F-11-01 mục «Giao diện» (dev duyệt 2026-11-21, UI-11-01-1…5; A-81): bốn ô `ct-info inline` — Khách sạn «[Mã] · [Tên]» · Ngày hệ thống (dd/MM/yyyy, đậm) · Ngày đồng hồ (UTC+7) · Chênh lệch («Bằng ngày đồng hồ» / «Trễ n ngày» / «Vượt ngày đồng hồ n ngày»); `g-note` cảnh báo khi trễ ≥ 2 ngày hoặc vượt; chưa có dòng ⇒ `g-empty-state`; đang tải `g-skeleton`; lỗi `g-error-state` + «Thử lại». KHÔNG chip ở thanh đầu (DEV CHỐT 4), không nút Lịch sử / Đóng ngày (UI-11-01-5).

**Nơi mở (DEV CHỐT 4):** mục menu «Ngày hệ thống». Menu của khung chỉ điều hướng bằng đường dẫn ⇒ route `night-audit` dựng trang chứa MỘT thẻ + tự mở hộp M1; đóng hộp thì còn thẻ với nút «Xem ngày hệ thống» [AI-PROPOSED — phương án gần nhất trong khung].
