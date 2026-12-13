---
id: F-07-05
name: Hạn khai báo và thời hạn lưu
module: StayDeclaration
module_no: 7
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.6 §4, doc/modules/MOD-07_khai-bao-luu-tru/04_F05_han-khai-bao-va-thoi-han-luu.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F05.md, A-09, A-10, A-15, A-36, A-55, A-58, A-59, A-60, A-63, A-67, A-70, Q-62, Q-63, CF-04, CF-25, CF-47, DC-08, DC-14, GAP-31, CR-07, PC-2, PC-6, PC-10, D13, D89, D93, OQ-M07-001, OQ-M07-002, OQ-M07-007, A-100]
tables:
  - sql-table/StayDeclarationSetting.sql | doc-ghi
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: []
open: []
---

# F-07-05 — Hạn khai báo và thời hạn lưu

## Mục tiêu
Cho quản trị viên xem và chỉnh bảy tham số khai báo lưu trú của MỘT khách sạn: hạn khai báo (CF-04: giờ hạn trong ngày và giờ hạn sáng hôm sau của khách trong nước, số giờ hạn của khách nước ngoài), số giờ giữ file xuất (CF-04), số năm lưu hồ sơ (CF-25), ngưỡng tuổi không cần số giấy tờ (CF-47) và bộ chuyển đổi định dạng file; kèm ba số "khách theo loại" để kiểm cách nhận biết khách trong nước. Khách sạn chưa chỉnh thì dùng giá trị mặc định của hợp đồng.

Chức năng thuộc §4 của tệp luồng `16_NEW_BusinessFlow.md` ("Hạn khai báo và thời hạn lưu: xem, sửa (CF-04, CF-25, CF-47…)", tác nhân `QUAN_TRI`): là cấu hình khách sạn, **không phải key** và không đổi `StayDeclaration.Status` (A-36). Các tham số này do MOD-07 làm chủ; F-07-01 (hạn của hồ sơ), F-07-02 (giữ file, bộ chuyển đổi), F-07-04 (thẻ quá hạn) và F-07-06 (thời hạn lưu, tác vụ dọn K50) chỉ đọc.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12) và đang mở một khách sạn (A-10).
- Không cần có sẵn hàng cấu hình: khách sạn chưa có hàng thì màn hiện giá trị mặc định kèm nhãn "Đang dùng mặc định".
- Bảng `Hotel` có khách sạn đang mở; quốc tịch đọc từ `adm.Nationality` của lõi (do SSO đồng bộ, A-58) để tính ba số theo loại.

## Luồng chính
**Xem cấu hình** (M07-F05-VIEW)
1. Người dùng mở chức năng: hệ thống đọc hàng `StayDeclarationSetting` của khách sạn đang mở.
2. Có hàng: hiện giá trị hiện hành cạnh giá trị mặc định. Chưa có hàng: hiện giá trị mặc định kèm nhãn "Đang dùng mặc định" và dòng "Giá trị mặc định theo thông lệ, chờ pháp chế xác nhận".
3. Hệ thống tính ba số khách theo loại (khách Việt Nam, khách nước ngoài, chưa xác định loại) và đọc quốc tịch được coi là trong nước (quốc tịch nội tệ, A-15); hiện chỉ đọc.

**Sửa và lưu** (M07-F05-EDIT)
1. Người dùng đổi một hoặc nhiều ô trong bảy tham số; giao diện sinh MỘT `RequestId` cho ý định này (khi mở form) và giữ nó khi bấm lại hoặc tải lại. Cặp giờ sai thứ tự thì khoá nút Lưu (ghi chú hiện sẵn); ô trống hoặc ngoài miền thì bấm Lưu hiện lỗi dưới ô và nhảy tới ô sai đầu tiên, không gửi.
2. Bấm Lưu: máy chủ tra `RequestId` ở `CommandRequest` (đã Thành công thì trả kết quả cũ, không ghi lần hai), kiểm quyền, kiểm miền giá trị từng tham số và cặp giờ ở máy chủ.
3. Hợp lệ: trong MỘT giao dịch, tạo hàng `StayDeclarationSetting` nếu khách sạn chưa có (điền `CreatedDate`, `CreatedUser`) hoặc cập nhật hàng hiện có (điền `UpdatedDate`, `UpdatedUser`); ghi nhật ký lõi một dòng cho mỗi tham số đổi; lưu kết quả ở `CommandRequest`.
4. Nạp lại màn xem. Hạn của hồ sơ chưa khai báo tính theo giá trị mới ở lần truy vấn kế tiếp; không có đồng bộ nào khác.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-07-05-1 | Chức năng là cấu hình khách sạn ở §4 của tệp luồng, không phải key quy trình: Xem và Lưu không đổi `Status` hay `ContentVersion` của hồ sơ khai báo, không ghi `StayDeclarationHistory`, không phát sự kiện. | 16_NEW_BusinessFlow §4, A-36, Q-29 |
| R-07-05-2 | Mọi thao tác chỉ xử lý khách sạn đang mở; `HotelId` của lệnh khác khách sạn đang mở thì máy chủ từ chối, kể cả khi gọi thẳng API. `HotelId` của hàng cấu hình không đổi sau khi tạo. SRS bắt chọn khách sạn khi vào chức năng rồi khoá (D13); theo A-10 client gửi khách sạn đang mở, cùng cách đã áp ở các chức năng đợt 2. | BR-M07-001, A-10, D13, INV-05 |
| R-07-05-3 | Mỗi khách sạn có tối đa MỘT hàng `StayDeclarationSetting` (chỉ mục duy nhất theo `HotelId`). Chưa có hàng thì dùng mặc định: 23:00, 08:00, 12 giờ, 4 giờ, 10 năm, ngưỡng tuổi 12, bộ chuyển đổi mặc định, và màn hiện nhãn "Đang dùng mặc định". Hàng được tạo khi Lưu lần đầu (kể cả khi không đổi ô nào); Lưu lần hai không tạo hàng thứ hai. Không có thao tác xoá hàng. Thiếu cấu hình không làm hỏng dữ liệu đã ghi. | BR-M07-046, AC-M07-049, CF-04, CF-25, CR-07, StayDeclarationSetting.sql |
| R-07-05-4 | `DomesticCutoffTime` (giờ hạn trong ngày của khách trong nước) và `DomesticNextDayDeadlineTime` (giờ hạn sáng hôm sau) là giờ và phút trong ngày từ 00:00 đến 23:59, bắt buộc; giây bằng 0 (cột `time(0)`, CHECK giây bằng 0). | BR-M07-047, StayDeclarationSetting.sql, Q-63 |
| R-07-05-5 | `ForeignDeadlineHours` (số giờ hạn của khách nước ngoài, tính từ giờ Check-in thực) là số nguyên từ 1 đến 72, bắt buộc. | BR-M07-047, CF-04, GAP-31, StayDeclarationSetting.sql |
| R-07-05-6 | `ExportFileRetentionHours` (số giờ giữ file xuất) là số nguyên từ 1 đến 24, bắt buộc; mặc định 4 giờ theo CF-04 và D89; không cho lớn hơn 24 vì CF-04 chỉ cho giữ tối đa 24 giờ. | BR-M07-047, CF-04, D89 |
| R-07-05-7 | `RecordRetentionYears` (CF-25, số năm lưu hồ sơ khai báo) là số nguyên từ 1 đến 30, bắt buộc; mặc định 10. | BR-M07-047, CF-25, PC-6, PC-10 |
| R-07-05-8 | `NoIdAgeThreshold` (CF-47, ngưỡng tuổi không cần số giấy tờ) là số nguyên từ 0 đến 18, bắt buộc, mặc định 12 (đổi từ 14 ở hợp đồng 0.4.46); ngoài khoảng hoặc để trống thì nút Lưu khoá và máy chủ từ chối; 0 nghĩa là không miễn số giấy tờ cho khách nào theo tuổi. Giá trị 12 chờ pháp chế. | BR-M07-091, CF-47, D93, PC-2, OQ-M07-007 [CẦN XÁC NHẬN] |
| R-07-05-9 | `DomesticNextDayDeadlineTime` PHẢI sớm hơn `DomesticCutoffTime`: hai giá trị bằng nhau hoặc giờ hôm sau muộn hơn thì khoá nút Lưu và máy chủ từ chối với "Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày", không ghi. CHECK `CK_StayDeclarationSetting_NextDayBeforeCutoff` là lưới an toàn ở CSDL. | BR-M07-092, CF-04, D89, AC-M07-121 |
| R-07-05-10 | `FormatCode` chọn trong các bộ chuyển đổi định dạng đã cài; giai đoạn 1 chỉ có bộ chuyển đổi mặc định chạy thử nên danh sách có một giá trị và trống (NULL) nghĩa là bộ mặc định. Mã ngoài danh sách bị máy chủ từ chối; mã không rỗng và đã cắt khoảng trắng đầu cuối. Khi cổng có mẫu thì thêm bộ chuyển đổi mới, không sửa mã hay dữ liệu tay. | BR-M07-093, BR-M07-028, AC-M07-122, OQ-M07-001 [CẦN XÁC NHẬN] |
| R-07-05-11 | Giá trị mặc định của hạn khai báo, giữ file, thời hạn lưu và ngưỡng tuổi chỉ là mặc định theo thông lệ, chờ pháp chế xác nhận; màn hiện dòng ghi chú nói rõ điều này. Mặc định lặp lại ở `DEFAULT` của cột để hàng tạo thiếu giá trị vẫn đúng. | BR-M07-047, OQ-M07-002 [CẦN XÁC NHẬN], PC-6, PC-10, StayDeclarationSetting.sql |
| R-07-05-12 | Khách trong nước KHÔNG cấu hình ở đây: màn không có ô nhập mã quốc tịch; khách trong nước là khách có quốc tịch nội tệ `Nationality.IsMainCurrency` (A-15, thay `IsDomestic` của SRS). PMS không ghi cờ này (quốc tịch do SSO đồng bộ, A-58). | BR-M07-047, BR-M07-015, A-15, A-58, AC-M07-050 |
| R-07-05-13 | Đổi ba tham số hạn (`DomesticCutoffTime`, `DomesticNextDayDeadlineTime`, `ForeignDeadlineHours`) có hiệu lực ngay cho mọi hồ sơ chưa khai báo vì hạn tính khi truy vấn từ `DeadlineBasisAt`, không lưu; cấu hình của khách sạn này không đổi hạn của khách sạn khác. | BR-M07-048, BR-M07-041, AC-M07-051, AC-M07-081 |
| R-07-05-14 | Đổi `ExportFileRetentionHours` chỉ áp cho lô xuất tạo sau đó; lô đã xuất giữ `FileExpiresAt` đã tính. Đổi `FormatCode` chỉ áp cho lô tạo sau, lô cũ giữ `FormatCode` đã dùng. | BR-M07-048, BR-M07-093, AC-M07-051, AC-M07-122 |
| R-07-05-15 | Đổi `RecordRetentionYears` có hiệu lực ngay cho thẻ Hết thời hạn lưu và kiểm "còn bản ghi trong thời hạn lưu" của GATE-11 (F-07-06) và cho tác vụ dọn K50 (F-07-06); không đổi hồ sơ đã dọn. Đổi `NoIdAgeThreshold` chỉ có hiệu lực với hồ sơ làm mới sau đó (F-07-01), không đổi hồ sơ đã đánh giá. | BR-M07-048, BR-M07-091, BR-M07-094 |
| R-07-05-16 | Ba số khách theo loại tính khi mở màn, không lưu: số khách (mã khách khác nhau, `CustomerId` khác trống) có hồ sơ còn hiệu lực (`IsObsolete` false, `IsPersonalDataCleared` false) mà `GuestKind` là 0 (Việt Nam), 1 (nước ngoài) hoặc trống (chưa xác định vì không tra được quốc tịch); mỗi khách đếm một lần. `GuestKind` tính từ `StayDeclaration.NationalityId` tra quốc tịch của lõi (kể cả bản ghi Ngừng sử dụng): `IsMainCurrency` true là 0, false là 1. Mục đích: người quản trị thấy khách trong nước bị coi là nước ngoài thì hạn là 12 giờ thay vì 23:00 hoặc 08:00. | BR-M07-069, BR-M07-015, A-15, VW-10 |
| R-07-05-17 | Khối quốc tịch trong nước chỉ đọc: theo A-15 luôn có đúng MỘT quốc tịch nội tệ nên màn hiện mã và tên của quốc tịch đó thay cho danh sách quốc tịch `IsDomestic` nhiều mục của SRS; việc sửa (nếu có) làm ở danh mục quốc tịch của hệ thống, không ở PMS. | BR-M07-069, A-15, A-58 [AI đề xuất] |
| R-07-05-18 | Mỗi lần Lưu điền `UpdatedDate`, `UpdatedUser` (hoặc `CreatedDate`, `CreatedUser` khi tạo hàng; dữ liệu nạp ghi `CreatedUser` = 0) và ghi nhật ký vào `adm.Log` của lõi cùng giao dịch, MỘT dòng cho MỖI tham số đổi: `Action` = "tên tham số: cũ → mới", `ObjectType` / `ObjectId` = chức năng / hàng cấu hình, `DepartmentId` = khách sạn. Bảy tham số không phải dữ liệu cá nhân nên giữ nguyên "cũ → mới" (không áp ngoại lệ Q-62 điểm 1). | BR-M07-049, A-59, A-67, AC-M07-052 |
| R-07-05-19 | Lần Lưu đầu tiên (chưa có hàng) lấy giá trị mặc định làm "cũ" khi ghi nhật ký; nếu không tham số nào khác mặc định thì ghi MỘT dòng "Tạo cấu hình khai báo lưu trú (giữ mặc định)". | AC-M07-049, A-67 [AI đề xuất] |
| R-07-05-20 | Lệnh Lưu mang `RequestId` (DC-08): giao diện sinh MỘT lần cho mỗi ý định (mở form), giữ khi bấm lại, gửi lại hoặc tải lại, sinh mới sau kết quả Thành công hoặc khi bắt đầu thao tác khác; máy chủ lưu (`HotelId`, `RequestId`, kết quả) ở `CommandRequest` và tra TRƯỚC khi ghi; gửi lại cùng cặp thì trả kết quả cũ, không ghi hàng hay nhật ký lần hai. | BR-M07-009, DC-08, CommandRequest.sql |
| R-07-05-21 | Việc ghi hàng cấu hình, nhật ký và kết quả `RequestId` là MỘT giao dịch: lỗi bất kỳ bước nào (kể cả ghi nhật ký) thì không đổi gì. | BR-M07-049, A-67, Q-08 (CO-7) |
| R-07-05-22 | Quyền xem tách quyền sửa: người chỉ có quyền xem thấy mọi giá trị nhưng ô khoá và không có nút Lưu; máy chủ từ chối lệnh Lưu thiếu quyền sửa. | M07-F05-VIEW, M07-F05-EDIT, A-09 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Ô trống hoặc ngoài miền (giờ ngoài 00:00–23:59, số giờ hạn ngoài 1–72, giờ giữ file ngoài 1–24, số năm ngoài 1–30, ngưỡng tuổi ngoài 0–18) | REQUIRED / OUT_OF_RANGE | Câu nêu khoảng hợp lệ dưới ô, bấm Lưu nhảy tới ô sai; gọi thẳng API thì máy chủ từ chối, không ghi [AI đề xuất câu chữ] |
| Giờ hạn sáng hôm sau không sớm hơn giờ hạn trong ngày | NEXT_DAY_NOT_BEFORE_CUTOFF | "Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày"; khoá Lưu; máy chủ từ chối cùng thông điệp |
| `FormatCode` không có trong các bộ chuyển đổi đã cài | FORMAT_CODE_INVALID | Máy chủ từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| `HotelId` của lệnh khác khách sạn đang mở, hoặc khách sạn không còn | HOTEL_MISMATCH / NOT_FOUND | Từ chối ở máy chủ, không ghi; "Dữ liệu không tồn tại" khi khách sạn không còn |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi hàng hay nhật ký lần hai |
| Thiếu quyền sửa | FORBIDDEN | Từ chối, không ghi; màn chỉ xem |
| Ghi nhật ký lõi lỗi | LOG_FAILED | Hoàn tác cả giao dịch, hàng cấu hình giữ nguyên; giữ giá trị đã nhập để Lưu lại [AI đề xuất câu chữ] |
| Đọc quốc tịch hoặc đếm ba số lỗi | READ_FAILED | Khối "Số khách theo loại" hiện lỗi và nút "Thử lại"; phần cấu hình vẫn xem và sửa được [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa cấu hình của khách sạn đang mở; không thấy hay sửa khách sạn khác (A-10). Giai đoạn 1 luồng phẳng: mọi người dùng có mọi quyền (D12).
- Quyền theo `Controller/Action` ở SSO (A-09), tên chốt theo A-100: xem `DeclarationSetting/Index`, sửa `DeclarationSetting/Edit`; tệp luồng không có key nên không có tên quyền ở §3. Mã truy vết SRS (không dùng làm tên quyền): M07-F05-VIEW, M07-F05-EDIT.
- Module khác chỉ đọc cấu hình này qua MOD-07; không module nào ghi `StayDeclarationSetting`.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclarationSetting` | SELECT | `Id`, `HotelId`, `DomesticCutoffTime`, `DomesticNextDayDeadlineTime`, `ForeignDeadlineHours`, `ExportFileRetentionHours`, `RecordRetentionYears`, `NoIdAgeThreshold`, `FormatCode`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`) |
| `StayDeclarationSetting` | INSERT | `HotelId`, bảy tham số (`FormatCode` NULL khi chọn bộ mặc định), `CreatedDate`, `CreatedUser` — chỉ khi Lưu lần đầu của khách sạn |
| `StayDeclarationSetting` | UPDATE | bảy tham số, `UpdatedDate`, `UpdatedUser` — KHÔNG đổi `HotelId`, `CreatedDate`, `CreatedUser`; không DELETE |
| `StayDeclaration` | SELECT | `CustomerId`, `NationalityId`, `IsObsolete`, `IsPersonalDataCleared` (lọc `HotelId`) — đếm ba số theo loại; không ghi |
| `Hotel` | SELECT | `Id`, `Code`, `Name` — kiểm khách sạn của lệnh tồn tại và hiện tên [AI đề xuất] |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công (DC-08) |
| `adm.Nationality` (lõi) | SELECT | `Id`, `Code`, `Name`, `IsMainCurrency` — tra quốc tịch của khách và hiện quốc tịch trong nước (A-15, A-58); không có tệp ở `sql-table/` nên không khai ở `tables:` |
| `adm.Log` (lõi) | INSERT | mỗi tham số đổi một dòng "tên tham số: cũ → mới", cùng giao dịch (A-67) |

Chức năng không đọc và không ghi bảng của module khác ngoài những bảng trên. Việc tính hạn, giữ file, dọn hồ sơ dùng các tham số này nằm ở F-07-01, F-07-02, F-07-04 và F-07-06.

## Giao diện
[dev duyệt 2026-11-21] [sửa 2026-11-28 theo A-100: màn đứng riêng, mục menu riêng (UI-07-05-9), quyền `DeclarationSetting`] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`settings-page`, `list.md` L6 cho dải ô số, `confirm`/`g-note` trong `fe-ui-catalog.yaml`; `ux/kinds/settings-page.md`, `ux/kinds/form-dialog.md` mục "Nhóm ô"); nhãn ô, giới hạn và thông điệp lấy từ bảng Hành động, Trường dữ liệu và AC của SRS (`04_F05_han-khai-bao-va-thoi-han-luu`, `07_nghiem-thu_F05`). **SRS chỉ mô tả bằng chữ (bảng bảy tham số, ba số, nút Sửa / Lưu / Hủy), không có mockup**, nên bố cục là thiết kế mới của AI (D10). Điểm khung chưa kiểm: ô giờ `ct-time` (selector lẻ, không nằm trong `ct-field`; chuỗi `HH:mm`, trống là `''`) và hành vi nút Lưu bật khi form chưa đổi (khung `settings-page` mặc định khoá Lưu khi chưa đổi). Màn xem thông tin (D11): không áp dụng — màn đã là trang xem và sửa chung, không có bản ghi nhiều trường cần mở riêng.

**Màn và luồng.** M1 Trang "Hạn khai báo và thời hạn lưu" (`settings-page`, trang, không phải hộp thoại) gồm hai thẻ: thẻ "Hạn khai báo và thời hạn lưu" (một `form`, bảy ô, ba nhóm, MỘT nút Lưu) và thẻ "Số khách theo loại" (chỉ đọc). Không có hộp xác nhận (cấu hình không phá huỷ, có hiệu lực ngay); không có màn thêm hay xoá vì mỗi khách sạn chỉ một hàng.

**M1 — Trang cấu hình.** Màn đứng riêng, một mục menu riêng, `g-header` tiêu đề "Hạn khai báo và thời hạn lưu" (A-100, UI-07-05-9; không chung hàng tab với "Khai báo lưu trú" — đợt gộp màn 2026-12-13 đã bỏ hàng tab đó, Declaration decisions #22). Dải hành động đầu trang: nút `Tải lại` (icon), `Lịch sử` (nhật ký thao tác của lõi lọc theo chức năng), trợ giúp. Dưới dải: dải `g-note` thông tin "Giá trị mặc định theo thông lệ, chờ pháp chế xác nhận"; khi khách sạn chưa có hàng thì pill xám "Đang dùng mặc định" nằm ở đầu thẻ 1, cạnh tên khách sạn (UI/UX đợt 5, không lơ lửng ngoài thẻ).

*Thẻ 1 — Hạn khai báo và thời hạn lưu* (`form`, ba nhóm có tiêu đề, `.g-form-row` 3 cột; mỗi ô ghi chú dưới ô nói giá trị mặc định):
| Nhóm | Ô (nhãn) | Bắt buộc | Loại ô và giới hạn | Ghi chú dưới ô |
|---|---|---|---|---|
| Hạn khai báo | Giờ hạn khách Việt Nam trong ngày | có | `ct-time` HH:mm, mặc định 23:00 | "Khách trong nước đến trước giờ này phải khai báo trước giờ này cùng ngày" |
| Hạn khai báo | Giờ hạn sáng hôm sau | có | `ct-time` HH:mm, mặc định 08:00; phải sớm hơn ô trên | "Khách đến sau giờ hạn trong ngày phải khai báo trước giờ này hôm sau" |
| Hạn khai báo | Số giờ hạn khách nước ngoài | có | số nguyên 1–72, hậu tố "giờ", mặc định 12 | "Tính từ giờ Check-in thực của phòng" |
| Giữ file và hồ sơ | Số giờ giữ file xuất | có | số nguyên 1–24, hậu tố "giờ", mặc định 4 | "Chỉ áp cho lô xuất tạo sau khi lưu" |
| Giữ file và hồ sơ | Số năm lưu hồ sơ | có | số nguyên 1–30, hậu tố "năm", mặc định 10 | "Hết hạn thì cột dữ liệu cá nhân của hồ sơ Đã khai báo được làm trống" |
| Giấy tờ và định dạng | Ngưỡng tuổi không cần số giấy tờ | có | số nguyên 0–18, hậu tố "tuổi", mặc định 12 | "0 là không miễn khách nào; chỉ áp cho hồ sơ làm mới sau khi lưu" |
| Giấy tờ và định dạng | Bộ chuyển đổi định dạng | không | ô chọn; giai đoạn 1 chỉ một mục "Mặc định (chạy thử)" | "Lô xuất tạo sau khi lưu dùng bộ này" |

Cuối thẻ (`g-form-actions`, bên phải): nút `Đặt lại` (phụ; đưa mọi ô về giá trị đã lưu, hiện khi form đã sửa) và nút `Lưu` (chính; tooltip "Có hiệu lực ngay, không cần tải lại"; khoá khi đang xử lý, thiếu quyền hoặc cặp giờ sai thứ tự (có ghi chú hiện sẵn) — ô còn lỗi thì bấm Lưu hiện đủ lỗi dưới ô và nhảy tới ô sai đầu tiên, không khoá theo lỗi ô [UI/UX đợt 5, dev duyệt 2026-12-09 «ok duyệt, làm đi»]; khi khách sạn chưa có hàng thì bật ngay cả khi chưa đổi ô nào để tạo hàng, AC-M07-049; khi đã có hàng thì khoá lúc chưa đổi). Lỗi ô hiện tooltip đỏ và câu nói cách sửa dưới ô, riêng lỗi cặp giờ hiện dưới ô "Giờ hạn sáng hôm sau": "Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày". Lưu thành công: toast "Đã lưu cấu hình khai báo lưu trú", form về trạng thái chưa đổi. Lưu lỗi: giữ giá trị đã nhập, thông báo theo bảng Ngoại lệ. Rời trang khi còn sửa dở: hỏi bỏ thay đổi. Người chỉ có quyền xem: ô khoá, ẩn `Đặt lại` và `Lưu`.

*Thẻ 2 — Số khách theo loại* (chỉ đọc): hàng ba ô số (`g-stat-tile`): "Khách Việt Nam", "Khách nước ngoài", "Chưa xác định loại"; luôn vẽ đủ ba ô với "0" rồi điền khi tải xong, tải lại giữ số cũ, lỗi giữ ô và hiện "Thử lại" (`list.md` L6). Dưới hàng: dòng "Quốc tịch được coi là khách trong nước: Việt Nam (VN) — quốc tịch nội tệ" và ghi chú "Sửa ở danh mục quốc tịch của hệ thống; ô nhập mã quốc tịch không có ở đây". Phụ đề thẻ: "Khách còn hồ sơ khai báo hiệu lực, mỗi khách đếm một lần".

Nạp: `g-skeleton`; lỗi nạp: `g-error-state` + "Thử lại".

**Hình phác (M1).**
```
 Hạn khai báo và thời hạn lưu
                                                           [Tải lại] [Lịch sử] [?]
 (i) Giá trị mặc định theo thông lệ, chờ pháp chế xác nhận.   [Đang dùng mặc định]
 +-- Hạn khai báo và thời hạn lưu ------------------------------------------------+
 | Hạn khai báo                                                                   |
 |  Giờ hạn khách Việt Nam trong ngày* [ 23:00 ]  Giờ hạn sáng hôm sau* [ 08:00 ] |
 |  Số giờ hạn khách nước ngoài*       [ 12 ] giờ                                 |
 | Giữ file và hồ sơ                                                              |
 |  Số giờ giữ file xuất* [ 4 ] giờ      Số năm lưu hồ sơ* [ 10 ] năm             |
 | Giấy tờ và định dạng                                                           |
 |  Ngưỡng tuổi không cần số giấy tờ* [ 12 ] tuổi   Bộ chuyển đổi [Mặc định v]    |
 |                                                         [Đặt lại] [Lưu]        |
 +--------------------------------------------------------------------------------+
 +-- Số khách theo loại ---------------------------------------------------------+
 |  [ Khách Việt Nam 120 ]  [ Khách nước ngoài 34 ]  [ Chưa xác định loại 0 ]      |
 |  Quốc tịch được coi là trong nước: Việt Nam (VN) — quốc tịch nội tệ            |
 +--------------------------------------------------------------------------------+
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-05-1 | Trang `settings-page` luôn ở chế độ sửa được, nút `Đặt lại` thay cho "Hủy" của SRS, không có nút `Sửa` riêng (đạt "đổi một giá trị rồi Lưu ≤ 2 thao tác" của khung) | Đúng chữ SRS: trang xem có bảng ba cột (Tên tham số, Giá trị hiện hành, Giá trị mặc định) và nút `Sửa` mở hộp `form-dialog` `dialog-lg` có `Hủy` và `Lưu`: khớp SRS nhưng khung cấm `form-dialog` cho cài đặt nhiều nhóm, thêm một bước |
| UI-07-05-2 | MỘT nút `Lưu` cho cả bảy tham số (SRS: một lệnh, một `RequestId`, một lần ghi nhật ký; hai giờ hạn kiểm chéo nhau) | Lưu theo nhóm như khung `settings-page` (ba thẻ, ba nút, ba lệnh): mỗi nhóm lưu riêng nhưng máy chủ phải nhận lệnh cập nhật từng phần và có ba `RequestId`; lệch chữ SRS |
| UI-07-05-3 | Giá trị mặc định hiện ở ghi chú dưới từng ô, thay cột "Giá trị mặc định" của bảng SRS | Giữ bảng ba cột chỉ đọc cạnh form: đúng SRS, tốn chỗ và lặp giá trị |
| UI-07-05-4 | Ô giờ dùng `ct-time` (chuỗi `HH:mm`, không có giây; chưa kiểm bước phút và cách báo lỗi) | Ô số giờ và ô số phút riêng: dễ kiểm nhưng khó dùng hơn; hoặc ô chọn giờ theo bước 30 phút: sai khi cần 23:15 |
| UI-07-05-5 | Ô "Bộ chuyển đổi định dạng" hiện ô chọn một mục "Mặc định (chạy thử)" (đúng SRS) | Ẩn ô tới khi có bộ chuyển đổi thứ hai (OQ-M07-001): gọn hơn nhưng người quản trị không thấy tham số nào quyết định file xuất |
| UI-07-05-6 | Có nút `Lịch sử` (nhật ký lõi của chức năng) ở đầu trang: giá trị trước và sau của từng tham số (BR-M07-049) cần chỗ xem | Bỏ nút: khớp SRS (không nêu), nhưng người quản trị chỉ xem được nhật ký ở màn nhật ký chung của lõi |
| UI-07-05-7 | Ba số theo loại là ba ô `g-stat-tile` luôn vẽ đủ "0" rồi điền; quốc tịch trong nước là MỘT dòng chữ (A-15: chỉ một quốc tịch nội tệ) | Bảng quốc tịch nhiều dòng như SRS (`IsDomestic` nhiều mục): không còn nghĩa vì chỉ có một dòng |
| UI-07-05-8 | Khi chưa có hàng, nút `Lưu` bật ngay cả chưa đổi ô nào để tạo hàng (AC-M07-049); nhãn "Đang dùng mặc định" mất sau lần Lưu đầu | Tạo hàng ngầm khi mở màn: trái BR-M07-046 (hàng tạo khi Lưu lần đầu) |
| UI-07-05-9 | Màn đứng riêng: mục menu riêng, `g-header` tiêu đề; gộp tab khi sinh các màn khai báo anh em (A-100) | Đứng chung hàng tab đầu trang của module "Khai báo lưu trú" ngay đợt này (UI-07-01-1): cần các màn anh em chưa sinh |

## Còn mở
- [sinh mã 2026-11-28] Lệnh không mang `HotelId` (khách sạn suy từ vai trò, A-83) nên dòng `HOTEL_MISMATCH` ở bảng Ngoại lệ không phát sinh; phạm vi khách sạn do repository bảo đảm.
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt các điểm UI-07-05-1…9.
- OQ-M07-002 (SRS, chờ pháp chế; PC-6, PC-10, GAP-31): hạn khai báo (23:00, 08:00, 12 giờ), giữ file tối đa 24 giờ và thời hạn lưu 10 năm có đúng Luật Cư trú 2020 và Luật Xuất nhập cảnh 2014 không; có phải khai báo lại khi đổi phòng hoặc Check-out sớm không. Đang dùng mặc định của hợp đồng (R-07-05-3, R-07-05-11).
- OQ-M07-007 (SRS, chờ pháp chế; PC-2): ngưỡng tuổi 12 (đổi từ 14 theo D93) và việc dùng ngày sinh để miễn số giấy tờ của khách tick "Không có giấy tờ". Đang dùng 12 (R-07-05-8).
- OQ-M07-001 (SRS, PC-1): còn thiếu lược đồ hoặc file mẫu của cổng nên bộ chuyển đổi duy nhất là bộ mặc định chạy thử; `FormatCode` chỉ có một giá trị (R-07-05-10).
- Lệch SRS khi đọc theo A-15: SRS (BR-M07-047, BR-M07-069) nhận biết khách trong nước bằng `Nationality.IsDomestic` đặt tay được cho nhiều quốc tịch và dùng ba số theo loại để phát hiện cờ đặt sai; theo A-15 luôn có đúng một quốc tịch nội tệ (`IsMainCurrency`) nên "cờ đặt sai" không còn, ba số vẫn hữu ích để thấy khách có quốc tịch không tra được (R-07-05-16, R-07-05-17). Đã ghi ở §6 của tệp luồng (A-15); dev xác nhận khi duyệt.
- Cách ghi nhật ký lần Lưu đầu (R-07-05-19) là [AI đề xuất]; tên quyền đã chốt theo A-100 (`DeclarationSetting/Index`, `DeclarationSetting/Edit`); GĐ 6 chốt mã lỗi.
- Các điểm AI tự đặt ở `StayDeclarationSetting.sql` (kiểu `time(0)` kèm CHECK giây bằng 0, CHECK khoảng của năm cột số, CHECK thứ tự hai giờ, sáu `DEFAULT`) đã gom ở A-81; tệp này theo đúng chúng.
