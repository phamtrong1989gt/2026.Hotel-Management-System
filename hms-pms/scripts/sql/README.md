# scripts/sql — script SQL của phần mềm PMS (D-CORE-173)

Script SQL của phần mềm nằm Ở ĐÂY (repo phần mềm), không ở lõi hay thư mục dự án. Tên `YYYY-MM-DD_việc-làm.sql`; mỗi script idempotent, chỉ THÊM, KHÔNG khoá ngoại vật lý, ghi sổ `adm.SchemaVersion`.
Công cụ dựng khung KHÔNG chạy SQL và KHÔNG nối CSDL nào — script do dev đọc, chạy thử rồi chạy thật.

## Đã sinh sẵn: bảng lõi schema `adm` của CSDL nghiệp vụ

| Tệp | Nội dung |
|---|---|
| `2026-11-20_adm-tables-for-app-db.sql` | Tạo các bảng lõi `adm.*` trong CSDL nghiệp vụ của PMS — chế độ **Linked** (bảng đồng bộ từ SSO + bảng lưu local + hai bảng của module SsoClient; số bảng và danh sách ghi ở đầu tệp) |

Script được SINH từ mô hình EF của lõi nền tảng **7.0.0** (đừng sửa tay):
- Lõi nâng bản (MINOR có thêm bảng / cột `adm`) ⇒ sinh lại: `node scripts/gen-adm-script.mjs --app PMS --out <tệp mới>` (chạy ở thư mục DỰ ÁN), rồi so với script cũ và chạy phần chênh.
- Chạy: mở tệp, SỬA `@ConfirmDb` = đúng tên CSDL nghiệp vụ, `@DryRun = 1` chạy thử (làm hết rồi ROLLBACK, in những gì sẽ tạo), duyệt xong đặt `@DryRun = 0` để chạy thật. Dòng lệnh mẫu có ngay ở đầu tệp.
- An toàn: chỉ chạy trên CSDL **nghiệp vụ** của phần mềm (tự từ chối nếu thấy `adm.IdpSession` / `adm.App` — dấu hiệu CSDL SSO). Bảng đã có thì giữ nguyên.

## Đăng ký chức năng ở SSO (`sso-NNN`; chạy trên CSDL SSO, KHÔNG chạy trên CSDL nghiệp vụ)

Mỗi script: sửa `@ConfirmDb` = đúng tên CSDL SSO, chạy thử `@DryRun = 1` rồi mới `0`; chỉ đăng ký nhóm menu + controller + hành động, KHÔNG cấp quyền cho vai trò.

| Tệp | Ghi chú chạy |
|---|---|
| `2026-11-29_sso-092_notification-setting.sql` | «Tham số gửi thông báo» (`NotificationSetting/Index` · `Edit`), nhóm menu «Thông báo» (tạo nếu chưa có; dùng chung với `sso-091`, thứ tự chạy tuỳ ý) |
| `2026-11-29_sso-093_notification-rule.sql` | «Quy tắc thông báo» (`NotificationRule/Index` · `Edit` · `Delete`), nhóm menu «Thông báo» (tạo nếu chưa có), module NotificationRule #43; không cấp quyền cho vai trò. Sửa `@ConfirmDb`, chạy thử `@DryRun = 1` trước |
| `2026-11-29_sso-094_shift.sql` | «Ca làm việc» (`Shift/Index` · `Detail` · `Open` · `Close` · `WithdrawClose` · `Approve` · `Reject` · `ForceClose` · `Edit`), vùng gốc «Nghiệp vụ» ▸ nhóm «Thu ngân» (tạo nếu chưa có; cùng cấu trúc `sso-096`), module Shift #26 đợt 1; không cấp quyền cho vai trò. Sửa `@ConfirmDb`, chạy thử `@DryRun = 1` trước |
| `2026-11-29_sso-095_reservation.sql` | «Đặt phòng» (`Reservation/Index` · `Detail` · `Export` · `Create` · `AssignRoom` · `CheckIn` · `ManageGuest`; MOD-06 #28 ĐỢT 1, A-104), vùng gốc «Nghiệp vụ» ▸ nhóm «Lễ tân»; không cấp quyền cho vai trò; đợt 2–4 thêm quyền bằng script riêng. CSDL SSO, `@ConfirmDb` + `@DryRun` |
| `2026-11-30_sso-098_folio.sql` | «Folio» (`Folio/Index` · `Detail` · `SavePageInfo` · `ClearPageInfo` · `PostService` · `AdjustPartial` · `PostCompensation` · `PostDiscount` · `PostPayment` · `CancelTransaction` · `Edit`; MOD-08 #31 ĐỢT 1, A-110), vùng gốc «Nghiệp vụ» ▸ nhóm «Thu ngân» (tạo nếu chưa có; cùng cấu trúc `sso-094` / `sso-096`), route FE `folio`; KHÔNG cấp quyền cho vai trò nào (hành động nhạy cảm `CancelTransaction` · `PostDiscount` · `PostCompensation` · `ClearPageInfo` cấp riêng); đợt 2–3 thêm hành động ở script riêng. CHƯA chạy — phiên điều phối chạy `@DryRun = 1` rồi `0`. |

## Bảng nghiệp vụ `dbo.*`

Do `/migrate` (hoặc `/gen-module`) sinh khi có module: một script mỗi việc, chung thư mục này.

| Tệp | Ghi chú chạy |
|---|---|
| `2026-11-27_mod01-danh-muc-theo-khach-san.sql` | CSDL nghiệp vụ · A-97: sáu danh mục MOD-01 thêm `HotelId`, gán / nhân bản theo khách sạn, trỏ lại 7 cột tham chiếu, đổi chỉ mục duy nhất. Ngoại lệ của «chỉ THÊM» (bỏ chỉ mục cũ, `ALTER COLUMN`). Sao lưu trước · dừng API · `@ConfirmDb` + `@DryRun = 1` trước · chạy lặp an toàn · tự ghi sổ |
| `2026-11-22_seed-danh-muc-khach-san.sql` | HẾT HIỆU LỰC sau script trên (không nạp `HotelId`); nếu cần dữ liệu của nó thì chạy TRƯỚC |
| `2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql` | CSDL nghiệp vụ · A-100: `ApiSecret` và `Value` của khoá nhà cung cấp hoá đơn đổi sang cột mã hoá `ApiSecretEnc`, `ValueEnc`. Ngoại lệ của «chỉ THÊM» (bỏ cột cũ, chỉ khi không còn giá trị). Sao lưu trước · `@ConfirmDb` + `@DryRun = 1` trước · chạy lặp an toàn · tự ghi sổ. Bản API chạy script này cần `Crypto__PartnerKeyEncryptionKey` trong `.env` |
| `2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql` | CSDL nghiệp vụ · A-101: `NotificationTemplate.HotelId` và `NotificationRule.HotelId` thành NOT NULL, tạo lại chỉ mục. Ngoại lệ của «chỉ THÊM» (`ALTER COLUMN`; dừng nếu còn dòng trống). Sao lưu trước khi chạy |
| `2026-11-29_seed-mau-thong-bao-theo-khach-san.sql` | CSDL nghiệp vụ · A-101, module NotificationTemplate #42: nạp 17 mẫu thông báo mặc định cho MỌI khách sạn đang có; chỉ THÊM theo (HotelId, Code), chạy lặp không trùng, không đè bản đã sửa; `CreatedUser` 0. Chạy SAU `2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql`; khách sạn tạo sau thì chạy lại. Sửa `@ConfirmDb`, chạy thử `@DryRun = 1` trước |
| `2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql` | CSDL nghiệp vụ · A-101, A-102, module NotificationRule #43: nạp 17 quy tắc thông báo mặc định (11 hoạt động, 6 không) cho MỌI khách sạn đang có; chỉ THÊM theo (HotelId, TriggerCode, Channel), trỏ mẫu cùng Code của chính khách sạn; khách sạn thiếu mẫu (hoặc mẫu đã ngừng cho quy tắc hoạt động) ⇒ dừng 52705, không đổi gì; `CreatedUser` 0. Chạy SAU `2026-11-29_seed-mau-thong-bao-theo-khach-san.sql`; khách sạn tạo sau thì chạy lại cả hai. Sửa `@ConfirmDb`, chạy thử `@DryRun = 1` trước |
| `2026-11-29_sso-091_notification-template.sql` | CSDL SSO · đăng ký chức năng «Mẫu thông báo» (`NotificationTemplate/Index · Edit · Delete`), vùng menu «Thông báo» (TBAO, thứ tự 8; dùng chung với các màn thông báo khác); không cấp quyền cho vai trò |
| `2026-11-29_sso-096_sap-xep-menu-pms.sql` | CSDL SSO · A-105: sắp xếp lại menu hms thành hai vùng «Nghiệp vụ» / «Thiết lập» và các nhóm gập mở (tái dùng nhóm cũ, chuyển controller, không đổi quyền). Chạy lặp an toàn; chạy SAU các script sso-087…095. Sao lưu trước khi chạy |
| `2026-11-29_sso-097_pms-chuc-nang-he-thong.sql` | CSDL SSO · A-105: đăng ký nhóm chức năng HỆ THỐNG cho hms (cấu hình, giám sát, nhật ký — 12 controller sao chép từ a06-nvkt) + hai vai trò HMS_SYSTEM / HMS_LOG gán cho đơn vị hệ thống. Không cấp cho QUAN_TRI. Sao lưu trước khi chạy |
| `2026-11-29_sso-097_pms-chuc-nang-he-thong.sql` | CSDL SSO · A-105: đăng ký nhóm chức năng HỆ THỐNG cho hms (cấu hình, giám sát, nhật ký — 12 controller sao chép từ a06-nvkt) + hai vai trò HMS_SYSTEM / HMS_LOG gán cho đơn vị hệ thống. Không cấp cho QUAN_TRI. Sao lưu trước khi chạy |
| `2026-11-29_seed-bo-chuan-khach-san.sql` | CSDL nghiệp vụ · A-106: nạp BỘ CHUẨN cho mọi khách sạn đang hoạt động (kho, thuế 0/5%, khu vực + tầng, 5 loại phòng, 10 loại dịch vụ + 23 dịch vụ, 6 gán dịch vụ cấu hình, 3 ca, 4 nhóm đối tác + đối tác mặc định «Khách lẻ»); `@NapPhongMau = 1` thêm 20 phòng mẫu (chỉ dev). Chạy lặp an toàn, in kiểm sẵn sàng F-02-14. Sao lưu trước khi chạy |
