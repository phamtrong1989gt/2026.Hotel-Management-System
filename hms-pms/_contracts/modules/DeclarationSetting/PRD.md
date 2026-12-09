---
module: DeclarationSetting
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-28
generator: /spec-prep (pt-dev, gen-module #36)
status: reviewed
---

# PRD — DeclarationSetting (Hạn khai báo và thời hạn lưu) — MOD-07 · F-07-05

> Đầu vào: `prep-prompt.md` «DEV CHỐT 1–4» (A-100) · `_architecture/features/F-07-05-han-khai-bao-va-thoi-han-luu.md` (R-07-05-1…22 — KHÔNG chép lại, trích mã) · `conventions.md` §3 (H1, A-83, A-84) · DDL `sql-table/StayDeclarationSetting.sql` + `StayDeclaration.sql` + `CommandRequest.sql` + `Hotel.sql`.
> MỘT controller `DeclarationSetting` (route `api/main/DeclarationSetting`): Index · Edit. KHÔNG danh sách, KHÔNG Xoá, KHÔNG hàng loạt, KHÔNG Xuất / Nhập Excel (DEV CHỐT 1). Điều AI suy thêm gắn `[AI-PROPOSED]`; điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION]`.

## 0. Executive Summary
- **Mục đích:** quản trị viên xem và chỉnh bảy tham số khai báo lưu trú của MỘT khách sạn và xem ba số «khách theo loại».
- **Độ phức tạp:** Medium — một hàng mỗi khách sạn (chưa có ⇒ mặc định), kiểm miền + cặp giờ, chống gửi trùng `RequestId` (DC-08), nhật ký một dòng mỗi tham số đổi cùng giao dịch, đếm khách theo loại.
- **Rủi ro chính:** (1) cách chọn loại của khách có NHIỀU hồ sơ khác quốc tịch chưa được nguồn chốt (xem §9); (2) `StayDeclaration` thuộc MOD-07 chưa sinh màn — ở đây CHỈ ĐỌC.

## 1. Mục đích
Màn trang cấu hình đứng riêng (route FE `declaration-setting`, mục menu riêng, nhóm menu gốc «Khai báo lưu trú»; DEV CHỐT 3): thẻ bảy tham số một nút Lưu và thẻ «Số khách theo loại» chỉ đọc. `HotelId` suy từ vai trò (A-83), KHÔNG do client gửi.

## 2. Schema (DDL ở `_architecture/sql-table/`)
`StayDeclarationSetting(Id, HotelId, DomesticCutoffTime time(0), DomesticNextDayDeadlineTime time(0), ForeignDeadlineHours int, ExportFileRetentionHours int, RecordRetentionYears int, NoIdAgeThreshold int, FormatCode nvarchar(50) NULL, CreatedDate, CreatedUser, UpdatedDate NULL, UpdatedUser NULL)` — duy nhất `UX_StayDeclarationSetting_HotelId`; CHECK miền theo R-07-05-4…10. Model + repository TẠO MỚI ở #36.
Chỉ đọc: `StayDeclaration` (thêm MỘT hàm đếm), `Hotel`, `adm.Nationality` (lõi, qua `INationalityRepository`). Đọc-ghi: `CommandRequest` (dùng nguyên `CommandRequestGuard`).

## 5. Functions / Endpoints (3 action)
| Action (route) | Quyền | Luật |
|---|---|---|
| GetSetting (`GET GetSetting`) | Index | R-07-05-2, 3, 11: hàng của khách sạn đang mở hoặc giá trị mặc định (`IsDefault`); kèm giá trị mặc định và danh sách bộ chuyển đổi |
| GetGuestKindCounts (`GET GetGuestKindCounts`) | Index | R-07-05-12, 16, 17: ba số khách theo loại + quốc tịch nội tệ; chỉ đọc |
| Edit (`PUT Edit`) | Edit | R-07-05-1…11, 13…15, 18…22 |

## 6. Validation
| Tham số | Miền | Mặc định | Luật |
|---|---|---|---|
| DomesticCutoffTime | `HH:mm` 00:00…23:59, bắt buộc | 23:00 | R-07-05-4 |
| DomesticNextDayDeadlineTime | `HH:mm`, bắt buộc, SỚM HƠN giờ hạn trong ngày | 08:00 | R-07-05-4, 9 |
| ForeignDeadlineHours | số nguyên 1…72 | 12 | R-07-05-5 |
| ExportFileRetentionHours | 1…24 | 4 | R-07-05-6 |
| RecordRetentionYears | 1…30 | 10 | R-07-05-7 |
| NoIdAgeThreshold | 0…18 | 12 | R-07-05-8 |
| FormatCode | trống = NULL = bộ mặc định chạy thử; mã khác ngoài danh sách đã cài ⇒ từ chối (giai đoạn 1 danh sách chỉ có bộ mặc định) | NULL | R-07-05-10 |

Câu lỗi dưới ô [AI-PROPOSED, trừ câu cặp giờ của F-07-05]: giờ «Giờ phải từ 00:00 đến 23:59.»; số: «Số giờ hạn khách nước ngoài phải từ 1 đến 72.», «Số giờ giữ file xuất phải từ 1 đến 24.», «Số năm lưu hồ sơ phải từ 1 đến 30.», «Ngưỡng tuổi phải từ 0 đến 18.»; cặp giờ «Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày»; bộ chuyển đổi «Bộ chuyển đổi định dạng không hợp lệ.».

## 7. Permission matrix
`DeclarationSetting/Index` (xem, cả hai lệnh đọc) · `DeclarationSetting/Edit` (Lưu). Người chỉ có Index: ô khoá, không nút Đặt lại / Lưu (R-07-05-22). Không cấp quyền cho vai trò trong script.

## 9. Edge cases
- **Một hàng mỗi khách sạn (R-07-05-3):** Lưu đầu tạo hàng (kể cả không đổi ô nào), lần hai cập nhật. Hai lệnh Lưu đầu đồng thời ⇒ chỉ mục duy nhất giữ một hàng; bên thua phát lại kết quả nếu cùng `RequestId`, không thì nhận «Cấu hình vừa được người khác lưu, vui lòng tải lại rồi lưu lại.» (KHÔNG lưu `RequestId`) [AI-PROPOSED].
- **Lưu không đổi tham số khi đã có hàng:** điền `UpdatedDate` / `UpdatedUser` (R-07-05-18 «mỗi lần Lưu»), KHÔNG dòng nhật ký nào (không tham số đổi); giao diện đã khoá Lưu lúc chưa đổi [AI-PROPOSED cách đọc].
- **Thứ tự kiểm của Lưu:** hình dạng `RequestId` → tra `RequestId` (R-07-05-20) → khách sạn còn ⇒ không còn «Dữ liệu không tồn tại» → miền giá trị → cặp giờ → mã bộ chuyển đổi → giao dịch (hàng + nhật ký + `CommandRequest` OK; R-07-05-21). Từ chối KHÔNG lưu theo `RequestId`; lệnh không có `ERR-STATE` (không khoá lạc quan trong F-07-05).
- **`HOTEL_MISMATCH` (R-07-05-2):** lệnh KHÔNG có `HotelId` (A-83) nên không thể gửi khách sạn khác; mọi đọc / ghi đi qua repository có phạm vi (H1).
- **Khách sạn đổi giữa chừng (A-145, khuôn NotificationSetting #44):** `GetSetting` / kết quả Lưu trả `HotelId` (chỉ đọc). Giao diện CHỈ phản ứng khi đơn vị của vai trò thật sự đổi: tải lại (đang sửa dở thì hỏi «Bỏ thay đổi?»; đang Lưu thì tải đúng một lần sau vòng Lưu). Lưu DỪNG, không gửi, khi bản đọc lại trước Lưu có `HotelId` khác bản đang hiện (không gộp, báo «Khách sạn đang làm việc đã đổi — chưa lưu gì…»), khi trang đã rời, hoặc khi hộp «Bỏ thay đổi?» (hộp của lõi) đang mở. Hai lệnh đồng thời: vỡ chỉ mục duy nhất / deadlock 1205 nhận bằng helper lõi (`IsUniqueViolation`, `SqlConcurrencyErrors.IsDeadlock`).
- **Nhật ký (R-07-05-18 / 19):** đối tượng = `DeclarationSetting`, mã = Id hàng, đơn vị = đơn vị của vai trò; «nhãn tham số: cũ → mới»; bộ chuyển đổi trống hiện «Mặc định (chạy thử)».
- **Đếm khách (R-07-05-16):** hồ sơ còn hiệu lực = `IsObsolete` false, `IsPersonalDataCleared` false, `CustomerId` khác trống; mỗi khách đếm MỘT lần. Khách có nhiều hồ sơ còn hiệu lực khác quốc tịch ⇒ lấy hồ sơ MỚI NHẤT (Id lớn nhất) [AI-PROPOSED] [NEEDS CONFIRMATION: khách có nhiều hồ sơ khác quốc tịch thuộc loại nào]. Quốc tịch trống hoặc không tra được ⇒ «Chưa xác định loại»; tra cả quốc tịch ngừng dùng.
- **Không có quốc tịch nội tệ:** thẻ hiện «Hệ thống chưa có quốc tịch nội tệ» [AI-PROPOSED].
- **Không đụng hồ sơ (R-07-05-1, 13…15):** Lưu chỉ ghi bảng cấu hình, nhật ký, `CommandRequest`; không đổi `StayDeclaration`, không sự kiện.

## 10. Notes
- Giá trị 23:00 / 08:00 / 12 / 4 / 10 / 12 chờ pháp chế (OQ-M07-002, OQ-M07-007) — màn hiện dòng ghi chú (R-07-05-11).
- Việc dùng tham số (tính hạn, giữ file, dọn hồ sơ) thuộc F-07-01 / 02 / 04 / 06 — ngoài phạm vi.

## 11. CategoryData
Không enum, không cache danh mục (A-84 mục 4).

## 12. Screen inventory
| # | Màn | Loại | API |
|---|---|---|---|
| M1 | `DeclarationSettingPage` | settings-page (hai thẻ: bảy ô một nút Lưu · ba ô số chỉ đọc) | GetSetting · Edit · GetGuestKindCounts |

UI/UX phức tạp HOÃN (DEV CHỐT 4) — sổ nợ `ui-debt.md`.

## 📋 Dev verify checklist
- [ ] Cách đếm khách có nhiều hồ sơ khác quốc tịch (§9).
- [ ] Câu chữ lỗi `[AI-PROPOSED]` (§6, §9).
