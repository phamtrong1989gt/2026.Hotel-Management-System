---
module: NotificationSetting
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-29
generator: /spec-prep (pt-dev, gen-module #44)
status: reviewed
---

# PRD — NotificationSetting (Tham số gửi thông báo của khách sạn) — MOD-14 · F-14-03

> Đầu vào: `prep-prompt.md` «DEV CHỐT 1–5» (A-101) · `_architecture/features/F-14-03-cau-hinh-nha-cung-cap.md` (R-14-03-* — KHÔNG chép lại, trích mã) · `conventions.md` §3 (H1, A-83, A-84) · DDL `sql-table/NotificationHotelSetting.sql` + `NotificationRule.sql` + `NotificationLog.sql` + `Hotel.sql`.
> MỘT controller `NotificationSetting` (route `api/main/NotificationSetting`): Index · Edit. KHÔNG danh sách, KHÔNG Xoá, KHÔNG hàng loạt, KHÔNG Xuất / Nhập Excel, KHÔNG nhà cung cấp (DEV CHỐT 1, 3, 5). Điều AI suy thêm gắn `[AI-PROPOSED]`.

## 0. Executive Summary
- **Mục đích:** quản trị viên xem và sửa chín tham số gửi thông báo của MỘT khách sạn trên một trang.
- **Độ phức tạp:** Medium — một hàng mỗi khách sạn (chưa có ⇒ mặc định), kiểm khoảng từng ô, một kiểm chéo chặn, hai cảnh báo phải xác nhận (máy chủ đòi cờ), nhật ký một dòng mỗi trường đổi.
- **Rủi ro chính:** (1) F-14-03 không đòi khoá lạc quan / `RequestId` nên hai người sửa cùng MỘT ô thì lần sau thắng (xem §9); (2) `NotificationRule`, `NotificationLog` thuộc module khác — CHỈ ĐỌC.

## 1. Mục đích
Trang cấu hình đứng riêng (route FE `notification-setting`, mục menu ở nhóm «Thông báo»): một thẻ chín ô, một nút `Lưu tham số`. `HotelId` suy từ vai trò (A-83), KHÔNG do client gửi. Nhà cung cấp gửi tin dùng của lõi (R-14-03-36; A-101).

## 2. Schema (DDL ở `_architecture/sql-table/`)
`NotificationHotelSetting(Id, HotelId, GroupThreshold, RetryCount, RetryIntervalMinutes, RetryWindowHours, BatchWaitRetryCount, BatchWaitMinutes, ProviderTimeoutSeconds, ScanIntervalMinutes, AddressRetentionDays, SendChannelOrderNotices bit, CreatedDate, CreatedUser, UpdatedDate NULL, UpdatedUser NULL)` — duy nhất `UX_NotificationHotelSetting_HotelId`; CHECK khoảng và CHECK chéo thử lại ở CSDL (lưới an toàn). Model + repository TẠO MỚI ở #44.
`ProviderTimeoutSeconds`: cột giữ nguyên, KHÔNG trả ở API, KHÔNG có trong lệnh, dòng mới nhận DEFAULT của cột, khi sửa KHÔNG ghi (R-14-03-35; DEV CHỐT 2).
Chỉ đọc: `NotificationRule` (model + repository do #42 tạo, dùng lại), `NotificationLog` (đã có), `Hotel`.

## 5. Functions / Endpoints (2 action)
| Action (route) | Quyền | Luật |
|---|---|---|
| GetSetting (`GET GetSetting`) | Index | R-14-03-1, 21, 35: hàng của khách sạn đang mở hoặc giá trị mặc định (`IsDefault`); kèm giá trị mặc định; không ghi gì |
| Edit (`PUT Edit`) | Edit | R-14-03-1, 21…32, 34, 35 |

## 6. Validation
| Tham số (nhãn ô) | Khoảng | Mặc định |
|---|---|---|
| GroupThreshold (Ngưỡng gộp đơn đoàn) | 2…500 | 5 |
| RetryCount (Số lần thử lại) | 0…10 | 3 |
| RetryIntervalMinutes (Giãn cách thử lại (phút)) | 1…1440 | 15 |
| RetryWindowHours (Tuổi tối đa của chuỗi thử lại (giờ)) | 1…168 | 24 |
| BatchWaitRetryCount (Số lần giao lại khi chờ gộp lô) | 1…20 | 5 |
| BatchWaitMinutes (Giãn cách chờ gộp lô (phút)) | 1…60 | 2 |
| ScanIntervalMinutes (Chu kỳ quét (phút)) | 5…60 | 15 |
| AddressRetentionDays (Hạn lưu địa chỉ nhận (ngày)) | 90…3650 | 3650 |
| SendChannelOrderNotices (Gửi cả thông báo giao dịch cho đơn kênh bán) | bật / tắt, bắt buộc có giá trị | Tắt |

Câu lỗi (R-14-03-22, 23): «Giá trị [tên ô] phải từ [nhỏ nhất] đến [lớn nhất]» · «Giá trị [tên ô] không được để trống» · «Giá trị [tên ô] phải là số nguyên». Kiểm chéo chặn (R-14-03-24): `RetryCount × (RetryIntervalMinutes + ScanIntervalMinutes) ≤ RetryWindowHours × 60`.
Để câu «phải là số nguyên» tới được người gọi API trực tiếp, tám ô số của lệnh nhận dạng CHỮ (JSON số hoặc chữ đều đọc được) rồi máy chủ tự đổi sang số nguyên [AI-PROPOSED].

## 7. Permission matrix
`NotificationSetting/Index` (xem) · `NotificationSetting/Edit` (Lưu tham số) — R-14-03-34. Người chỉ có Index: các ô chỉ đọc, không nút Lưu [AI-PROPOSED theo mục Giao diện]. Script SSO không cấp quyền cho vai trò.

## 9. Edge cases
- **Một hàng mỗi khách sạn (R-14-03-21):** Lưu đầu tạo hàng, lần sau cập nhật. Hai lệnh Lưu đầu đồng thời ⇒ chỉ mục duy nhất giữ một hàng, bên thua nhận «Tham số vừa được người khác lưu, vui lòng tải lại rồi lưu lại.» [AI-PROPOSED].
- **Đồng thời (F-14-03 không đòi cơ chế):** không `RequestId`, không khoá lạc quan. Giao diện đọc lại trước khi gửi, ô người dùng chưa chạm lấy giá trị mới của máy chủ. Hai người sửa CÙNG một ô thì lần Lưu sau thắng [NEEDS CONFIRMATION: có cần chặn bản cũ không].
- **Xác nhận cảnh báo (R-14-03-25, 26):** máy chủ tính lại ở MỖI lần Lưu; còn cảnh báo chưa có cờ ⇒ trả TẤT CẢ cảnh báo đang áp (`CONFIRM_REQUIRED`), KHÔNG ghi. Hai cờ riêng `ConfirmScanInterval`, `ConfirmAddressRetention` [AI-PROPOSED].
- **Chu kỳ quét (R-14-03-25):** cảnh báo khi `ScanIntervalMinutes × 2 > LeadOffset` nhỏ nhất của quy tắc ĐANG BẬT loại `CHECKOUT_REMINDER` / `HOLD_UNTIL` của khách sạn; áp ở mọi lần Lưu còn vi phạm, kể cả không đổi ô chu kỳ quét [AI-PROPOSED cách đọc «khi lưu»]. «[TriggerCode]» hiện bằng TÊN loại («Nhắc trước giờ Check-out») [AI-PROPOSED].
- **Hạ hạn lưu (R-14-03-26):** so với giá trị đang áp (đã lưu, chưa có hàng là 3650); đếm dòng `IsAddressMasked` false, `RecipientAddress` không trống, `CreatedDate` trước «bây giờ trừ N ngày» [AI-PROPOSED mốc giờ]; hỏi cả khi N dòng bằng 0. Người khác nâng hạn xen giữa làm lệnh trở thành hạ hạn mà chưa xác nhận ⇒ cũng không ghi.
- **Nhật ký (R-14-03-32):** một dòng mỗi trường đổi «nhãn: cũ → mới», công tắc ghi «Bật» / «Tắt»; lần Lưu đầu so với mặc định. Lần Lưu đầu không khác mặc định ⇒ một dòng «Tạo tham số gửi thông báo (giữ mặc định)» [AI-PROPOSED]. Đã có hàng mà không đổi gì ⇒ không ghi hàng, không dòng nhật ký [AI-PROPOSED].
- **Hiệu lực (R-14-03-29):** chỉ áp cho xử lý sau lúc lưu; module này không sửa `NotificationLog`, không che địa chỉ (F-14-04).
- **H1:** đơn vị chưa gắn khách sạn ⇒ từ chối; khách sạn không còn ⇒ «Dữ liệu không tồn tại».
- **Khách sạn đổi giữa chừng** (làm mới tài khoản): trang tải lại, đang sửa dở thì hỏi; Lưu dừng khi bản đọc lại có `HotelId` khác bản đang hiện. Rời trang giữa lúc Lưu ⇒ không gửi tiếp, đóng hộp xác nhận [AI-PROPOSED].

## 10. Notes
- Nơi dùng tham số (gộp, thử lại, quét, che địa chỉ) thuộc F-14-02 / 04 / 05 — ngoài phạm vi.
- Mức mặc định và tối thiểu của hạn lưu địa chỉ chờ pháp chế (R-14-03-27).

## 11. CategoryData
Không enum, không cache danh mục (A-84 mục 4).

## 12. Screen inventory
| # | Màn | Loại | API |
|---|---|---|---|
| M1 | `NotificationSettingPage` | settings-page (một thẻ, chín ô bốn nhóm, một nút `Lưu tham số`) | GetSetting · Edit |
| M5 | Xác nhận cảnh báo | hộp xác nhận lõi (`confirm`), gộp mọi cảnh báo | Edit (gửi lại kèm cờ) |

UI/UX phức tạp HOÃN (DEV CHỐT 4) — sổ nợ `ui-debt.md`.

## 📋 Dev verify checklist
- [ ] Hai người sửa cùng một ô: lần sau thắng (§9).
- [ ] Cảnh báo chu kỳ quét ở mọi lần Lưu còn vi phạm (§9).
- [ ] Câu chữ `[AI-PROPOSED]` (§9).
