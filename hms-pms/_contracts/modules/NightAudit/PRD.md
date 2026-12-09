---
module: NightAudit
modulePrefix: App
dataContext: B
version: 2
bmad_artifact: PRD
format_version: 1
generated: 2026-11-26
updated: 2026-12-01
generator: /spec-prep (pt-dev, gen-module #24, đợt 1 + đợt 2 A-114 + đợt 3 A-135)
status: draft
---

# PRD — NightAudit (Đóng ngày) — ĐỢT 1: F-11-01 «Ngày hệ thống» · ĐỢT 2: F-11-02 · F-11-03 · F-11-04 (mục 13) · ĐỢT 3: F-11-05 · F-11-06 (mục 14)

> Đầu vào (nguồn chuẩn, KHÔNG chép lại — trích mã): `prep-prompt.md` (dev chốt 2026-11-26) · `_session/decisions.md` (4 DEV CHỐT) · `_architecture/features/F-11-01-ngay-he-thong.md` (R-11-01-1…25) · DDL `_architecture/sql-table/TimeSystem.sql` · prompt `_plan/prompts/24-NightAudit.md`.
> Mục 0–12 là ĐỢT 1 (F-11-01, giữ nguyên). **ĐỢT 2 (dev chốt 2026-12-01, A-114 — `prep-prompt-dot2.md`, `_session/decisions.md` #12–21): mục 13.** **ĐỢT 3 (dev chốt 2026-12-01, A-135 — `prep-prompt-dot3.md`, `_session/decisions.md` #29–38): mục 14.**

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

## 13. ĐỢT 2 — F-11-02 Đóng ngày · F-11-03 Mở lại ngày · F-11-04 Nhật ký đóng ngày (A-114)

> Nguồn quy tắc (KHÔNG chép, trích mã): `F-11-02` (R-11-02-1…56), `F-11-03` (R-11-03-1…32), `F-11-04` (R-11-04-1…27); kiểm đăng ký: `F-06-07` (NA-02/03/04), `F-08-09` (R-08-09-42/43/63/64), `F-10-07` (R-10-07-24/25). DDL `sql-table/NightAuditLog.sql`, `NightAuditAvailability.sql`, `CommandRequest.sql`.

### 13.1 Bảng
- `NightAuditLog` (MỚI ở mã): model `IAggregateRoot, IHotelScoped` + EF + `INightAuditLogRepository` (kế thừa `HotelScopedRepository`) + `DbSet` + DI. CHỈ GHI THÊM (R-11-02-52, R-11-04-2): dịch vụ không gọi sửa / xoá. AUD2 (`UserId`, `CreatedDate`; OQ-M11-006 — decisions #15).
- `NightAuditAvailability` (đã có): ghi các dòng của dòng Close trong TX-08 (R-11-02-41).
- `TimeSystem`: thêm khoá hàng `ITimeSystemRowLock` (khoá ĐỘC QUYỀN dòng của khách sạn + khoá CHIA SẺ `Room` của khách sạn; `SET LOCK_TIMEOUT` = CF-31; mẫu `ShiftRepository.Locks.cs`) và cập nhật `Date` qua bản ghi THEO DÕI (không `UpdateWhereAsync`, A-84). Đường ghi hẹp H1b KHÔNG đổi (A-95).
- `ENightAuditAction` thêm `SetDate = 2` (R-11-04-5; chỉ để đọc / lọc — F-11-05 hoãn).

### 13.2 Cơ chế kiểm GATE-05 / GATE-06 (decisions #13, #20, #21)
- `INightAuditCheck` (module chủ dữ liệu cài, đăng ký DI `AddScoped<INightAuditCheck, …>`): `Descriptor` (mã `NA-nn` hoặc mã kiểm GATE-06, module `MOD-xx`, cổng) + `RunAsync(NightAuditCheckContext)` chỉ đọc, trả `NightAuditCheckResult` (vướng ≤ 200 dòng chi tiết, đếm thật theo mức, niêm phong khi có).
- `NightAuditGateRunner`: chạy TUẦN TỰ (decisions #20) mỗi kiểm với hạn CF-12, cả lần CF-31; ngoại lệ ⇒ vướng Chặn `KIEM_TRA_LOI` (NA-09), quá hạn ⇒ `QUA_THOI_GIAN` (NA-10) (R-11-02-10, R-11-03-13); kiểm sẵn NA-01, NA-37, NA-33 (decisions #21) và NA-32 chạy sau cùng theo danh sách 31 cặp bắt buộc (R-11-02-19) — theo A-122 + A-123(2): cặp thiếu của module chủ ĐÃ đăng ký ≥ 1 kiểm ⇒ Chặn, của module chưa đăng ký kiểm nào ⇒ Cảnh báo (suy từ kiểm đã đăng ký, không hằng danh sách module); ở TX-08 dừng ở vướng Chặn đầu tiên (R-11-02-38). GATE-06: kiểm sẵn `DONG_CUOI_KHONG_PHAI_DONG_NGAY` (R-11-03-4), `QUA_THOI_HAN_MO_LAI` (R-11-03-6…8); không có NA-32.
- Ngữ cảnh (R-11-02-14, R-11-03-14): D, `LastCloseAt`, `DayStartAt`, `DayEndAt`, dòng mới nhất, dòng Close mới nhất chưa bị Mở lại (kèm niêm phong), `Mode` (Preview / Close), người thực hiện, `FromDate`, loại thao tác.
- Kiểm chạy dạng tập / Count–Sum trong CSDL (A-123(3)); bảng đếm theo người tối đa 20 (R-11-02-27). Kiểm CÀI đợt 2 (tệp MỚI trong module chủ): MOD-06 NA-02 `PHONG_DEN_HAN_TRA`, NA-03 `KHACH_CHUA_DEN`, NA-04 `GIU_PHONG_QUA_HAN`, GATE-06 `TRANG_THAI_NGAY_MOI` [AI-PROPOSED tên mã]; MOD-08 NA-06 `THIEU_TIEN_PHONG` (một truy vấn tập đêm D, định nghĩa như VW-06; không lối sửa ⇒ «Cần hỗ trợ kỹ thuật»), NA-07 `SO_DU_DON_KHAC_0`, NA-34 `NIEM_PHONG_LECH` + bốn số niêm phong, GATE-06 `GIAO_DICH_NGAY_MOI`; MOD-10 NA-08 `CA_CON_MO`.
- CHƯA cài (chỗ cắm + backlog; NA-32 Chặn / Cảnh báo theo A-122 / A-123(2) — decisions #26): MOD-06 NA-25, NA-26; MOD-07 NA-05, NA-31; MOD-08 NA-15…NA-24; MOD-10 NA-11…NA-14 + GATE-06 (cần `ShiftDayCut` của F-10-07); MOD-12 NA-21, NA-27…NA-29 + GATE-06; MOD-09 NA-30 + GATE-06; MOD-05 NA-35.

### 13.3 Endpoint (baseRoute `api/main/NightAudit`)
| Action | HTTP | Quyền | Luật |
|---|---|---|---|
| `PreviewClose` | GET | `CloseDay` (decisions #19) | R-11-02-6…9, 15, 17…20 |
| `CloseIssues` | GET | `CloseDay` | R-11-02-7, 8 (đọc bản lưu tạm; hết hạn ⇒ chạy lại, cờ `Restarted`) |
| `CloseDay` | POST | `CloseDay` | R-11-02-28…48 |
| `PreviewReopen` | GET | `ReopenDay` (decisions #19) | R-11-03-4…8, 11…14 |
| `ReopenIssues` | GET | `ReopenDay` | R-11-03-12 |
| `ReopenDay` | POST | `ReopenDay` | R-11-03-9, 20…31 |
| `SearchPaged` | GET | `Index` | R-11-04-4, 18…21 |
| `CountByAction` | GET | `Index` | chip Loại (F-11-04 M1) |
| `GetById/{id}` | GET | `Detail` | R-11-04-11…17 |

### 13.4 CloseDay — thứ tự (TX-08)
1. Hình dạng `RequestId` (thiếu ⇒ «Mã lệnh không hợp lệ») → tra `CommandRequest` (đã OK ⇒ `ERR-DUP` kết quả cũ; đã `ERR-STATE` ⇒ câu cũ) → kiểm đầu vào: `ExpectedDate` thiếu ⇒ `ERR-INPUT`; `Note` > 500 ⇒ `NOTE_TOO_LONG`; `CheckReasons` trùng mã / lý do > 500 ⇒ `CHECK_REASON_INVALID` (R-11-02-30, 31, 33). Không lưu theo `RequestId`.
2. Giao dịch: khoá độc quyền `TimeSystem` (CF-31; quá hạn ⇒ `ERR-BUSY`, EV-23 `HET_HAN_CHO_KHOA` sau rollback) → khoá chia sẻ `Room` → chưa có dòng ⇒ `NO_SYSTEM_DATE` → `Date` ≠ `ExpectedDate` ⇒ `ERR-DAY` (không lưu).
3. Chạy GATE-05 chế độ Close: vướng Chặn ⇒ dừng, ra ngoài giao dịch chạy lại xem trước không khoá, trả `GATE_BLOCKED` + danh sách (không lưu, không EV-23). Thiếu lý do mã kiểm mức R ⇒ `ERR-STATE` lưu theo `RequestId` (R-11-02-39). Lý do cho mã không vướng R bị bỏ qua.
4. Ghi: `TimeSystem.Date` + 1 ngày; MỘT dòng `NightAuditLog` (Action 0, `Date` = D, `UserId`, `CreatedDate` UTC+7, `Note`, `CheckCount`, `WarningCount`, `CheckSummary` theo R-11-02-43, `CheckDurationMs`, bốn số niêm phong của NA-34); `NightAuditAvailability` theo R-11-02-41 (dùng `RoomBlockRules` của MOD-02); nhật ký lõi (`CloseDay`, `TimeSystem.Date: D → D+1`, lý do từng mã kiểm — R-11-02-48); lưu OK theo `RequestId`; commit; SAU commit phát EV-10 `NightAuditClosedEvent` (A-123(1); bên nhận lỗi chỉ ghi log, không rollback).
5. Lỗi khác ⇒ rollback, EV-23 `NightAuditCloseFailedEvent` (`GHI_LOI` / `LOI_KHAC`) phát SAU rollback (chưa outbox — A-55; chống trùng theo (khách sạn, ngày, mã) CHƯA làm: GAP), câu «Đóng ngày không thành công, chưa đổi gì. Thử lại hoặc báo quản lý.» (R-11-02-46).

### 13.5 ReopenDay — thứ tự (TX-08)
1. `RequestId` → tra `CommandRequest` → đầu vào: `ExpectedDate` ⇒ `ERR-INPUT`; `ExpectedLogId` thiếu ⇒ `EXPECTED_LOG_INVALID`; `Note` trống ⇒ `REASON_REQUIRED`; > 500 ⇒ `NOTE_TOO_LONG` (R-11-03-23).
2. Khoá độc quyền `TimeSystem` (CF-31 ⇒ `ERR-BUSY`, KHÔNG EV-23) → `ERR-DAY` → dòng mới nhất khác `ExpectedLogId` ⇒ `ERR-STATE` (lưu) (R-11-03-21, 22).
3. GATE-06 dưới khoá (giờ đọc SAU khoá — R-11-03-7): có vướng ⇒ `GATE_BLOCKED`, không ghi.
4. Ghi: `TimeSystem.Date` − 1 ngày; dòng `NightAuditLog` Action 1 (`Date` = ngày được mở lại — OQ-M11-002; `Note` = lý do; tám cột kiểm / niêm phong trống); nhật ký lõi `ReopenDay`; lưu OK; commit; SAU commit phát EV-11 `NightAuditReopenedEvent` (A-123(1)). Dòng Close mới nhất lệch ngày hệ thống − 1 ⇒ ERR-STATE (R-11-04-22). Lỗi ⇒ rollback, KHÔNG EV-23 (R-11-03-28).

### 13.6 Nhật ký (F-11-04)
`SearchPaged`: lọc `FromDate` / `ToDate` (theo `Date`, một đầu được), `Action` (trống = Tất cả; 0 / 1 / 2; khác ⇒ `FILTER_INVALID` «Bộ lọc không hợp lệ.»), `FromDate` > `ToDate` ⇒ `RANGE_INVALID` «Từ ngày không được lớn hơn Đến ngày.»; sắp mặc định `Id` giảm dần (cột cho phép: `Id`, `Date`, `CreatedDate`, `Action`); trang 50 / tối đa 100 (`ListStandard`). Tên người thực hiện qua `IUserMappingService`. `HighWarningCount` tính từ phần `H` của `CheckSummary` (R-11-04-14). `GetById`: khách sạn khác ⇒ 403 (H1), không có ⇒ «Dữ liệu không tồn tại»; trả thêm các dòng tóm tắt kiểm đã tách (R-11-04-15). Không endpoint sửa / xoá (R-11-04-1).

### 13.7 Bản lưu tạm xem trước (decisions #14)
`IDistributedCache`, khoá `night-audit:{cổng}:{người dùng}:{khách sạn}:{PreviewRunId}`, hết hạn TRƯỢT 60 phút (R-11-02-7); không ghi nhật ký, không khoá. Đọc trang / lọc theo `Module`, `Level`; hết hạn ⇒ chạy lại xem trước và trả `Restarted = true` + `PreviewRunId` mới (PREVIEW_EXPIRED không báo lỗi).

### 13.8 Quyền (SSO — script `scripts/sql/2026-12-01_sso-102_night-audit-dot-2.sql`, chỉ đăng ký, KHÔNG cấp)
| Action | Quyền | Nguồn |
|---|---|---|
| `CloseDay` | `NightAudit/CloseDay` | tệp luồng §3 K23 |
| `ReopenDay` | `NightAudit/ReopenDay` | tệp luồng §3 K24 |
| `Detail` | `NightAudit/Detail` | F-11-04 R-11-04-27 (R67) |
| `Index` | đã có (sso-080) | R67 |

### 13.9 Edge cases
- Khách sạn chưa có `TimeSystem` ⇒ hai màn khoá nút, lệnh bị từ chối `NO_SYSTEM_DATE` (R-11-02-5, R-11-03-3).
- Kiểm của module chưa sinh ⇒ NA-32 chặn Đóng ngày tới khi đủ 31 cặp (R-11-02-19; decisions #13) — đúng thiết kế, KHÔNG có đường bỏ qua (R-11-02-16).
- CF-30 = 0 (mặc định) ⇒ Mở lại ngày luôn bị chặn với câu R-11-03-8 (decisions #15); trống ⇒ không giới hạn.
- Gửi lại cùng `RequestId` sau commit ⇒ `ERR-DUP`, ngày chỉ đổi một lần (R-11-02-33, R-11-03-22).
- Module khác đang giữ `ExpectedDate` cũ ⇒ `ERR-DAY` sau Đóng ngày (khoá chia sẻ `TimeSystem` của TX-01…TX-28, R-11-02-34).

### 13.10 Màn (FE — lượt riêng; HOÃN UI/UX, nợ ở `ui-debt.md`)
| Màn | Loại | uses |
|---|---|---|
| NightAuditCloseBoard (F-11-02 M1) | analytics-dashboard (trang) | PreviewClose, CloseIssues |
| NightAuditCloseConfirm (F-11-02 M2) | form-dialog `dialog-xl` | PreviewClose, CloseDay |
| NightAuditReopenBoard (F-11-03 M1) | analytics-dashboard (trang) | PreviewReopen, ReopenIssues |
| NightAuditReopenConfirm (F-11-03 M2) | confirm (`confirmWithNote`, `dialog-md`) | ReopenDay |
| NightAuditLogList (F-11-04 M1) | list | SearchPaged, CountByAction |
| NightAuditLogDetail (F-11-04 M2) | detail-dialog `dialog-xl` | GetById |

## 14. ĐỢT 3 — F-11-05 Sửa ngày hệ thống · F-11-06 Rà soát dữ liệu (A-135)

> Nguồn (KHÔNG chép, trích mã): `prep-prompt-dot3.md` (DEV CHỐT A-135) · `F-11-05` (R-11-05-1…30) · `F-11-06` (R-11-06-1…33) · `_session/decisions.md` #29–38. Thêm phần còn lại của A-134 (`BlockCount` chỉ đếm vướng Chặn).

### 14.1 Bảng
Không bảng mới. Sửa ngày ghi `TimeSystem.Date` + MỘT dòng `NightAuditLog` (Action 2 SetDate, `Date` = N, `PreviousDate` = D, `Note` = lý do) + `CommandRequest`; Rà soát CHỈ ĐỌC (bản tạm ở `IDistributedCache` của lõi, không bảng — OQ-M11-022 theo A-135).

### 14.2 Endpoint (baseRoute `api/main/NightAudit`)
| Action | HTTP | Quyền | Luật |
|---|---|---|---|
| `PreviewSetDate` | GET | `SetDate` (decisions #19) | R-11-05-4…11, 17 |
| `SetDateIssues` | GET | `SetDate` | R-11-05-11 |
| `SetDate` | POST | `SetDate` | R-11-05-18…27 (TX-18) |
| `ScanInfo` | GET | `ScanIndex` | R-11-06-5, 7, 8 |
| `Scan` | POST | `ScanRun` | R-11-06-2…29 |
| `ScanDay` | POST | `ScanRun` | R-11-06-26 |
| `ScanResult` / `ScanIssues` | GET | `ScanIndex` | R-11-06-17, 18, 24, 25, 29 |
| `ScanExport` | POST | `ScanExport` | R-11-06-30 (xlsx) |

### 14.3 SetDate — thứ tự (TX-18)
1. `RequestId` → tra `CommandRequest` TRƯỚC mọi so sánh (OK ⇒ `ERR-DUP`; `ERR-STATE` cũ ⇒ câu cũ) → đầu vào: `ExpectedDate` ⇒ `ERR-INPUT`; `NewDate` ⇒ `NEW_DATE_INVALID`; `ExpectedLogId` ≤ 0 ⇒ `EXPECTED_LOG_INVALID` (trống HỢP LỆ); `Note` ⇒ `REASON_REQUIRED` / `NOTE_TOO_LONG` (R-11-05-22). Không lưu theo `RequestId`.
2. Khoá ĐỘC QUYỀN `TimeSystem` (CF-31 ⇒ `ERR-BUSY`, không lưu) → `NO_SYSTEM_DATE` / `ERR-DAY` (không lưu) → dòng mới nhất ≠ `ExpectedLogId` ⇒ `ERR-STATE` (lưu) → ba điều kiện của N dưới khoá (giờ đọc sau khoá): `NEW_DATE_SAME` · `NEW_DATE_TOO_LATE` (N > C + 1) · `NEW_DATE_BEFORE_CLOSE` (N ≤ L, L = `Date` dòng Close mới nhất kể cả đã bị Mở lại).
3. GATE-06 (decisions #38, #39): CHỈ kiểm đã đăng ký (gồm MOD-07 `KHAI_BAO_CO_DU_LIEU` — `DeclarationSetDateCheck`, A-138 (1)); module của danh mục chưa đăng ký kiểm (MOD-09) ⇒ CẢNH BÁO `KIEM_SUA_NGAY_CHUA_DANG_KY` (A-138 (2)), `Operation = SetDate`, `BusinessDate = FromDate = min(N, D)`, `NewDate = N`; MOD-06 thêm `PHONG_DANG_O` khi N > D (decisions #36); vướng Chặn ⇒ `GATE_BLOCKED` + `SetDatePreview` (xem trước không khoá), `BlockCount` = số vướng Chặn.
4. Ghi: `Date` = N; dòng SetDate (tám cột kiểm / niêm phong trống); nhật ký lõi `SetSystemDate …` + `TimeSystem.Date: D → N`; lưu OK. KHÔNG `NightAuditAvailability`, KHÔNG EV-10 / 11 / 23 (R-11-05-24). Lỗi ⇒ rollback, `WRITE_FAILED`.

### 14.4 Rà soát
- Kiểm đầu vào (R-11-06-29): `SCAN_DATE_INVALID` → `SCAN_FROM_AFTER_TO` → `SCAN_TO_AFTER_SYSTEM_DATE` → `SCAN_RANGE_TOO_LONG` (min(CF-32, 31) — decisions #34); bộ lọc `SCAN_MODULE_INVALID` / `SCAN_CHECK_INVALID` / `SCAN_NO_CHECK`; `SCAN_ALREADY_RUNNING` (decisions #37); nhật ký lõi TRƯỚC khi chạy.
- Kế hoạch (decisions #32): mỗi cặp của danh mục NA có cột Rà soát khác «Không» (`NightAuditScanCatalog`): chưa có kiểm đăng ký / kiểm `SupportsScan = false` ⇒ dòng `UNSUPPORTED` (không chạy, không giả đạt); còn lại «Theo ngày» chạy cho từng ngày tăng dần (tuần tự — decisions #35), «Hiện tại» chạy MỘT lần với ngày hệ thống.
- Ngữ cảnh một ngày (R-11-06-14): `Mode = Scan`, `BusinessDate` = D, `LastCloseAt` = Close mới nhất chưa bị Mở lại, `DayStartAt` = Close chưa bị Mở lại của D − 1 (hoặc 00:00 của D), `DayEndAt` = Close của D (hoặc giờ chạy), `LatestOpenClose` = Close của D (NA-34).
- Kết quả: mỗi kiểm một dòng (kể cả đạt), ≤ 200 dòng chi tiết + tổng thật, đếm theo người (tổng thật); ngày có kiểm quá hạn ⇒ `Done = false` + `ScanDay`; bản tạm trượt 60 phút theo (người dùng, khách sạn, `ScanRunId`) — người khác / khách sạn khác ⇒ `SCAN_RUN_EXPIRED`; trần 20.000 dòng chi tiết ⇒ `SCAN_TOO_LARGE`.
- Chạy ĐỒNG BỘ trong request (decisions #31): huỷ ⇒ dừng, không lưu; quá tuổi tối đa ⇒ `INTERRUPTED` + dòng `NOT_SCANNED` cho kiểm Hiện tại; `ScanDay` chỉ cho ngày chưa xong (`SCAN_DAY_DONE`), đủ ngày ⇒ chạy kiểm Hiện tại rồi `DONE` (A-138 (3)). Từ chối mang mã (`Data.ResultCode`, `Field`).
- Xuất: Excel đúng phần hiển thị (decisions #33), nhật ký lõi TRƯỚC khi dựng tệp.

### 14.5 Quyền (SSO — `scripts/sql/2026-12-01_sso-115_night-audit-dot-3.sql`, chỉ đăng ký, KHÔNG cấp)
`NightAudit/SetDate` (K25) · `NightAudit/ScanIndex` · `NightAudit/ScanRun` · `NightAudit/ScanExport` (decisions #30). Nhóm menu `NV` ▸ `DONG` khớp nhóm có sẵn, không tạo nhóm gốc; không thêm mục menu (decisions #29).

### 14.6 Màn (FE)
| Màn | Loại | uses |
|---|---|---|
| NightAuditSetDateBoard (F-11-05 M1) | analytics-dashboard (trang `night-audit/set-date`) | PreviewSetDate, SetDateIssues |
| NightAuditSetDateConfirm (F-11-05 M2) | confirm `dialog-md` (hộp tự dựng — decisions #23) | SetDate |
| NightAuditScanBoard (F-11-06 M1) | analytics-dashboard (trang `night-audit/scan`) | ScanInfo, Scan, ScanDay, ScanResult, ScanIssues, ScanExport |
