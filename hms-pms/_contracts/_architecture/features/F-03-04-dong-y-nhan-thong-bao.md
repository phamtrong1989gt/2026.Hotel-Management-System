---
id: F-03-04
name: Đồng ý nhận thông báo
module: CustomerPartner
module_no: 3
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §4 §2.10, doc/modules/MOD-03_khach-hang-doi-tac/04_F04_dong-y-nhan-thong-bao.md, doc/modules/MOD-03_khach-hang-doi-tac/01_quy-tac-chung.md, A-09, A-10, A-18, A-46, A-56, A-59, A-60, A-67, A-68, Q-60, DC-08, VW-09, CMD-09, TX-25, GAP-12, EP-03, INV-19, INV-37, D75, D89, OQ-M03-024, OQ-M03-046]
tables:
  - sql-table/CustomerChannelConsent.sql | doc-ghi
  - sql-table/Customer.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [ENotificationChannel, EConsentSource]
open: []
---

# F-03-04 — Đồng ý nhận thông báo

## Mục tiêu
Xem và đổi việc khách đồng ý nhận thông báo qua từng kênh (Email, SMS), thay cho hai cờ nhận email và nhận SMS của hồ sơ khách cũ. MOD-14 đọc giá trị này trước khi gửi thông báo NHẮC và TIẾP THỊ qua email hoặc SMS; thông báo giao dịch (xác nhận đặt phòng, huỷ, hoá đơn) không kiểm. Khách mới mặc định CHƯA đồng ý; đồng ý được ghi bằng ba đường có nguồn ghi nhận làm bằng chứng: hộp thoại của chức năng này, ô tick ở form thêm khách (F-03-03) và ô tick ở hộp Check-in (MOD-06), hai đường sau qua lệnh CMD-09.

Chức năng này **chỉ chỉnh cờ dữ liệu của hồ sơ khách**, không đổi trạng thái hồ sơ nên không thuộc key nào (tệp luồng `16_NEW_BusinessFlow.md` §4, luồng 10; A-18); nó bị khoá khi hồ sơ đã ẩn danh hoá hoặc đã gộp (KH.AnDanh, KH.DaGop, chỉ đọc).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Lễ tân (SRS ghi "Lễ tân, Nhân viên chăm sóc khách hàng", gộp vào Lễ tân, A-46; quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách đã tồn tại trong khách sạn đang mở (A-10) và chưa ẩn danh hoá, chưa bị gộp. Hộp mở từ danh sách khách hoặc hộp sửa khách của F-03-03 nên dùng khách sạn của màn đó.
- F-03-03 đang xem khách sạn khác khách sạn đang mở (chỉ đọc) thì chức năng này khoá (BR-M03-138).
- CMD-09 do MOD-06 và F-03-03 gọi, không có màn hình riêng; phía MOD-06 gọi ở F-06-05 (R-06-05-24) và F-06-09 (R-06-09-15, R-06-09-16).

## Luồng chính
**Xem và đổi đồng ý ở hộp thoại** (M03-F04-VIEW, M03-F04-EDIT)
1. Người dùng bấm "Đồng ý nhận thông báo" trên dòng khách (danh sách khách) hoặc trong hộp sửa khách: hộp thoại nạp lại các dòng đồng ý mới nhất; mỗi kênh đang định nghĩa (Email, SMS) một hàng với công tắc Đồng ý, kèm người đổi gần nhất và thời điểm đổi gần nhất; kênh chưa có dòng hiện công tắc tắt.
2. Người dùng bật hoặc tắt công tắc của một hoặc nhiều kênh rồi bấm Lưu; nút Lưu khoá khi chưa đổi công tắc nào hoặc đang xử lý.
3. Máy chủ mở một giao dịch, khoá độc quyền hàng `Customer` của khách và đọc lại khách: khách đã ẩn danh hoá hoặc đã gộp thì từ chối "Khách đã ẩn danh hoá, không đổi được đồng ý nhận thông báo", không ghi.
4. Hợp lệ: với mỗi kênh đổi, sửa dòng (hoặc thêm dòng nếu chưa có). Bật (false → true) thì ghi `ConsentSource` = `HOP_THOAI`; tắt (true → false) thì `ConsentSource` về trống. Điền `UpdatedDate`, `UpdatedUser` (dòng mới: `CreatedDate`, `CreatedUser`); lõi ghi nhật ký cùng giao dịch.
5. Đóng hộp thoại; danh sách khách nạp lại hai cột đồng ý Email và SMS.
6. Khách đã ẩn danh hoá hoặc đã gộp: hộp không có kênh nào, công tắc và nút Lưu khoá.

**Ghi đồng ý bật bằng lệnh CMD-09** (không có màn hình riêng; gọi từ F-03-03 và MOD-06)
1. Bên gọi gửi lệnh có `HotelId`, `CustomerId`, MỘT kênh (`Email` hoặc `Sms`), `IsAllowed` = true, `ConsentSource` (`FORM_KHACH` hoặc `CHECK_IN`) và `RequestId` do giao diện sinh một lần cho mỗi ý định.
2. Máy chủ tra `RequestId` (đã Thành công hoặc `ERR-STATE` thì trả kết quả cũ, không ghi lần hai), mở giao dịch TX-25, khoá độc quyền hàng `Customer`, đọc lại khách: khách khác `HotelId` thì từ chối; khách đã ẩn danh hoá hoặc đã gộp thì `ERR-STATE`.
3. Kênh chưa có dòng thì thêm dòng `IsAllowed` true kèm `ConsentSource`; kênh `IsAllowed` false thì đổi sang true, điền `ConsentSource`, `UpdatedDate`, `UpdatedUser`; kênh đã true thì giữ nguyên giá trị và chỉ điền `ConsentSource` khi còn trống.
4. Ô tick "Email, SMS" gọi hai lệnh độc lập, kênh Email rồi kênh SMS, mỗi lệnh một TX-25 và một `RequestId` riêng; lỗi một lệnh không hoàn tác lệnh kia và không hoàn tác việc thêm khách hay Check-in của bên gọi.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-03-04-1 | Mỗi khách có tối đa MỘT dòng `CustomerChannelConsent` cho mỗi kênh: khoá chính (`CustomerId`, `Channel`), duy nhất thêm (`HotelId`, `CustomerId`, `Channel`). Mỗi dòng mang `HotelId` bằng `HotelId` của khách và không đổi sau khi tạo; dòng có `HotelId` khác `HotelId` của khách bị từ chối và không ghi (INV-37). | BR-M03-072, BR-M03-136, INV-37, Q-60 (5) |
| R-03-04-2 | `Channel` có giá trị Email (0) và SMS (1); hộp liệt kê mọi kênh đang định nghĩa, không cần sửa lược đồ. Thêm kênh mới là thêm giá trị ở cuối, không đổi số giá trị cũ; vì DB đặt CHECK miền kênh (0, 1) nên thêm kênh = script migration nới CHECK. Kênh Internal (2) chỉ MOD-14 dùng, MOD-03 chỉ lưu Email và SMS. | BR-M03-073, EP-03, CR-02, Q-60 (3), Q-60 (4) |
| R-03-04-3 | Khi tạo khách mới (F-03-03 hoặc CMD-04), hệ thống ghi một dòng cho mỗi kênh đang định nghĩa với `IsAllowed` false (chưa đồng ý) và `HotelId` của khách, trong cùng giao dịch với việc ghi khách (việc ghi do chức năng tạo khách làm; chức năng này chỉ đọc và đổi dòng đó). | BR-M03-074 |
| R-03-04-4 | Kênh chưa có dòng của khách (ví dụ kênh thêm sau khi khách đã tạo) được coi là KHÔNG đồng ý: VW-09 trả `IsAllowed` false cho kênh đó và hộp hiện công tắc tắt. | BR-M03-075, CR-07 |
| R-03-04-5 | Mặc định chưa đồng ý; đồng ý chỉ được ghi bằng ba đường: bật công tắc ở hộp thoại (`ConsentSource` `HOP_THOAI`), ô tick ở form thêm khách (`FORM_KHACH`) và ô tick ở hộp Check-in của MOD-06 (`CHECK_IN`), hai đường sau qua CMD-09; ô tick mặc định không tick. | BR-M03-074, BR-M03-165, GAP-12, OQ-M03-024 [CẦN XÁC NHẬN] |
| R-03-04-6 | `IsAllowed` áp cho thông báo NHẮC và TIẾP THỊ gửi qua email hoặc SMS: chào mừng khi Check-in (EV-03), nhắc trước ngày Check-in và trước giờ Check-out (EV-17), chúc mừng sinh nhật. Thông báo giao dịch (xác nhận đặt phòng EV-01, huỷ hoặc NoShow EV-09, hoá đơn EV-12, đơn được sửa EV-20 gửi người đặt) và nhắc hạn giữ phòng (kênh Internal, vận hành nội bộ) KHÔNG kiểm `IsAllowed`. Việc kiểm lúc gửi do MOD-14 làm; MOD-03 chỉ lưu và công bố giá trị. | BR-M03-076, GAP-12, XF-17 bước 1, OQ-M03-024 [CẦN XÁC NHẬN] |
| R-03-04-7 | Đổi `IsAllowed` có hiệu lực ngay cho thông báo gửi sau thời điểm lưu; VW-09 (kèm `HotelId`, chỉ trả dòng của khách sạn đó) công bố `HotelId`, `CustomerId`, `Channel`, `IsAllowed`, `ConsentSource` của giá trị mới nhất (nhóm (c)); MOD-14 nhận cả ba cột của dòng đồng ý, MOD-15 không nhận `ConsentSource`. | BR-M03-077, BR-M03-071, BR-M03-114 |
| R-03-04-8 | Chỉ khách chưa ẩn danh hoá và chưa bị gộp mới đổi được đồng ý. Ẩn danh hoá (F-03-05) xoá mọi dòng đồng ý của khách và KHÔNG tạo lại; gộp khách (F-03-07) xoá dòng của hồ sơ bị gộp và hồ sơ giữ lấy giá trị chặt nhất. Hộp của khách đã ẩn danh hoá hoặc đã gộp không có kênh nào. | BR-M03-078, BR-M03-130, XF-24 bước 3 |
| R-03-04-9 | Bật công tắc ở hộp (false → true) ghi `ConsentSource` = `HOP_THOAI` và GHI ĐÈ nguồn cũ (lần bật mới là bằng chứng mới); tắt (true → false) thì `ConsentSource` về trống; dòng mặc định chưa đồng ý có `ConsentSource` trống. DB đặt CHECK: có nguồn thì `IsAllowed` phải true. | BR-M03-168, D89, Q-60 (3) |
| R-03-04-10 | `ConsentSource` là bằng chứng đồng ý: chỉ nhận `HOP_THOAI`, `FORM_KHACH`, `CHECK_IN` (nvarchar tối đa 30, trống được ở dòng cũ); giá trị thêm sau chỉ thêm ở cuối (CR-02). Đường nhận yêu cầu từ chối từ liên kết trong tin là việc của MOD-14 giai đoạn sau; sức chứng minh của nguồn đồng ý chờ pháp chế. | BR-M03-168, OQ-M03-046 [CẦN XÁC NHẬN], PC-5 |
| R-03-04-11 | Một lần Lưu ở hộp có thể đổi nhiều kênh; mỗi kênh đổi sửa dòng, hoặc thêm dòng nếu chưa có; kênh không đổi không ghi gì. Nút Lưu khoá khi chưa đổi công tắc nào. | M03-F04-EDIT, luồng riêng bước 4 |
| R-03-04-12 | Mỗi dòng có `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập; dòng do tạo khách ghi lấy người tạo khách); `UpdatedDate`, `UpdatedUser` tự điền ở mỗi lần đổi `IsAllowed`; người dùng không nhập. | BR-M03-079, A-59 |
| R-03-04-13 | Mỗi lần đổi ghi nhật ký thao tác của lõi vào `adm.Log` cùng giao dịch: MỘT dòng mỗi trường đổi, gồm đồng ý và nguồn đồng ý (`Action` = "nhãn trên màn (kênh): cũ → mới", ví dụ "Đồng ý nhận thông báo (Email): không → có"), `ObjectType` / `ObjectId` = chức năng / bản ghi, `DepartmentId` = khách sạn; không có bảng `AuditLog`. Nội dung nhật ký không chứa email hay số điện thoại. | BR-M03-079, BR-M03-002, A-67, A-56 |
| R-03-04-14 | Lưu ở hộp chạy trong một giao dịch có khoá độc quyền hàng `Customer` và đọc lại khách trước khi ghi, để không đua với ẩn danh hoá hoặc gộp xen vào (cùng cách của TX-25). | AC-M03-174, TX-25, [AI đề xuất] (SRS chỉ đòi kiểm "khách chưa ẩn danh hoá" ở luồng hộp) |
| R-03-04-15 | Lệnh CMD-09 nhận `HotelId`, `CustomerId` (cùng `HotelId`, INV-37), MỘT kênh (`Email` hoặc `Sms`), `IsAllowed` chỉ nhận true (tắt đồng ý chỉ làm ở hộp của chức năng này), `ConsentSource` chỉ `FORM_KHACH` hoặc `CHECK_IN` (giá trị khác bị từ chối) và `RequestId` (DC-08). | BR-M03-167, CMD-09, DC-08 |
| R-03-04-16 | CMD-09 chạy trong TX-25: khoá `Customer` độc quyền (KHÔNG lấy khoá `TimeSystem` vì chỉ ghi hồ sơ khách, như TX-09); đọc lại khách dưới khoá: khách đã ẩn danh hoá (`IsAnonymized` true) hoặc đã gộp (`MergedIntoId` khác trống) thì `ERR-STATE` "Khách đã ẩn danh hoá hoặc đã gộp, không ghi được đồng ý nhận thông báo" và không ghi; khách khác `HotelId` của lệnh thì từ chối. | BR-M03-167, TX-25, INV-37 |
| R-03-04-17 | CMD-09 ghi: kênh chưa có dòng thì thêm dòng `IsAllowed` true; kênh `IsAllowed` false thì đổi sang true, điền `ConsentSource`, `UpdatedDate`, `UpdatedUser`; kênh đã true thì GIỮ NGUYÊN giá trị và `UpdatedDate`, chỉ điền `ConsentSource` khi còn trống (không ghi đè nguồn đã có). | BR-M03-167, BR-M03-168, AC-M03-172 |
| R-03-04-18 | CMD-09 là lệnh riêng: lỗi CMD-09 KHÔNG hoàn tác việc thêm khách hay Check-in của bên gọi; không gọi lệnh thì khách vẫn chưa đồng ý (GAP-12). | BR-M03-167, GAP-12 |
| R-03-04-19 | Một ô tick đồng ý "Email, SMS" là HAI lệnh CMD-09 độc lập: bên gọi gọi kênh Email rồi kênh SMS, mỗi lệnh một TX-25 và một `RequestId` riêng; lỗi lệnh sau không hoàn tác lệnh trước, lệnh kênh SMS vẫn được gọi khi lệnh kênh Email lỗi. Form thêm khách báo kênh chưa ghi được: "Đã thêm khách; chưa ghi được đồng ý nhận thông báo qua [Email, SMS hoặc Email và SMS], hãy bật ở hộp thoại Đồng ý nhận thông báo". | BR-M03-176, BR-M03-165 |
| R-03-04-20 | Gửi lại CMD-09 cùng `RequestId` trả kết quả cũ, không ghi lần hai; `CommandRequest` chỉ lưu kết quả Thành công và `ERR-STATE`, còn `ERR-BUSY` và từ chối khác không lưu. | DC-08, INV-19, [AI đề xuất] (SRS AC-M03-172 viết `ERR-DUP`, hợp đồng DC-08 nói "trả kết quả cũ") |
| R-03-04-21 | VW-09 công bố từng dòng `CustomerChannelConsent` (kênh, `IsAllowed`, `ConsentSource`) cùng `IsAnonymized` và `MergedIntoId` của khách để MOD-06 quyết định ẩn ô tick với khách đã đồng ý cả hai kênh, đã ẩn danh hoá hoặc đã gộp; MOD-03 chỉ cung cấp dữ liệu, không quyết định giao diện của MOD-06. | BR-M03-176 (4), BR-M03-071 |
| R-03-04-22 | Chức năng KHÔNG có danh sách, thêm hoặc xoá riêng (dòng đồng ý tự sinh khi tạo khách) và KHÔNG phát sự kiện. | SRS 04_F04 (Luồng), [AI đề xuất] (SRS không ghi sự kiện nào do chức năng này phát) |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Lưu ở hộp khi khách đã ẩn danh hoá hoặc đã gộp | CUSTOMER_ANONYMIZED | "Khách đã ẩn danh hoá, không đổi được đồng ý nhận thông báo" (khách đã gộp: câu tương ứng [AI đề xuất]), không ghi |
| CMD-09 với khách đã ẩn danh hoá hoặc đã gộp | ERR-STATE | "Khách đã ẩn danh hoá hoặc đã gộp, không ghi được đồng ý nhận thông báo", không ghi; lưu kết quả theo `RequestId` |
| `HotelId` của lệnh (hoặc của dòng ghi) khác `HotelId` của khách | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi |
| CMD-09 với `IsAllowed` false | CONSENT_ONLY_TRUE | Từ chối, không ghi (tắt đồng ý chỉ làm ở hộp) [AI đề xuất tên mã] |
| CMD-09 với `ConsentSource` ngoài `FORM_KHACH`, `CHECK_IN` | CONSENT_SOURCE_INVALID | Từ chối, không ghi [AI đề xuất tên mã] |
| Chờ khoá `Customer` quá hạn | ERR-BUSY | Giữ hộp, không ghi, không lưu theo `RequestId` (gửi lại được) [AI đề xuất cách hiện ở hộp] |
| Khách không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Lưu khi đang xem khách sạn khác khách sạn đang mở (chỉ đọc) | HOTEL_MISMATCH | Nút mở hộp khoá; gọi thẳng API thì máy chủ từ chối, không ghi |

## Phạm vi dữ liệu & quyền
- Lễ tân (gộp "Nhân viên chăm sóc khách hàng", A-46) thấy và đổi đồng ý của khách ở khách sạn đang mở; không thấy hoặc đổi của khách sạn khác (INV-37, D75). Giai đoạn 1 mọi người dùng có mọi quyền (D12).
- Quyền theo `Controller/Action` ở SSO (A-09), tên chốt ở GĐ 6 [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M03-F04-VIEW, -EDIT. CMD-09 không có mã hành động riêng (do MOD-06 và F-03-03 gọi).
- Module khác chỉ đọc đồng ý qua VW-09 kèm `HotelId`; MOD-14 đọc để quyết định gửi thông báo nhắc và tiếp thị.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `CustomerChannelConsent` | SELECT | `HotelId`, `CustomerId`, `Channel`, `IsAllowed`, `ConsentSource`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (theo `CustomerId` kèm `HotelId`) |
| `CustomerChannelConsent` | INSERT | `HotelId`, `CustomerId`, `Channel`, `IsAllowed`, `ConsentSource`, `CreatedDate`, `CreatedUser` — kênh chưa có dòng (ở hộp hoặc CMD-09); dòng mặc định lúc tạo khách do F-03-03 ghi |
| `CustomerChannelConsent` | UPDATE | `IsAllowed`, `ConsentSource`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`, `CustomerId`, `Channel`) |
| `Customer` | SELECT (khoá độc quyền) | `Id`, `HotelId`, `IsAnonymized`, `MergedIntoId` — đọc lại dưới khoá trước khi ghi; KHÔNG ghi cột nào |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode`, `ResultJson`, `CreatedDate` — lệnh CMD-09 (chống lặp, DC-08) |
| `adm.Log` (lõi) | INSERT | một dòng mỗi trường đổi (`IsAllowed`, `ConsentSource`), cùng giao dịch (A-67) |

Ẩn danh hoá (F-03-05) và gộp khách (F-03-07) xoá dòng đồng ý; hai chức năng đó khai bảng và cột của chúng ở tệp riêng. Chức năng KHÔNG phát sự kiện.

## Giao diện
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`); ô và nút lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F04_dong-y-nhan-thong-bao`). **SRS chỉ mô tả bằng chữ (hộp thoại hai kênh, công tắc, người đổi và thời điểm đổi), không có mockup**, nên bố cục là thiết kế mới của AI (D10). Chức năng không có danh sách, thêm, xoá riêng nên không có màn `list`; không có màn xem riêng (D11: hộp là cả thao tác xem và sửa, danh sách khách nằm ở F-03-03).

**Màn và luồng.** M1 Hộp Đồng ý nhận thông báo (`form-dialog`, `dialog-md`), mở bằng nút "Đồng ý nhận thông báo" trên dòng khách của danh sách khách hoặc trong hộp sửa khách của F-03-03 (hộp mở chồng, KHÔNG đóng hộp sửa khách). Lưu thành công → đóng M1, toast "Đã lưu đồng ý nhận thông báo". Không có hộp xác nhận. CMD-09 không có màn.

**M1 — Hộp Đồng ý nhận thông báo (`dialog-md`).** Một nhóm, 2 hàng công tắc (< 5 ô nên không chia nhóm tiêu đề). Đầu hộp: dòng chỉ đọc "Khách: [Họ tên]" (ct-info). Hàng "Email" và hàng "SMS": nhãn kênh + công tắc Đồng ý + dòng phụ mờ "Cập nhật bởi [tên người dùng] lúc [dd/MM/yyyy HH:mm]" (từ `UpdatedUser`, `UpdatedDate`; dòng chưa từng đổi hiện "Mặc định chưa đồng ý, tạo lúc [dd/MM/yyyy HH:mm]") và, khi đang bật, nhãn nguồn nhỏ "Nguồn: Hộp thoại / Form thêm khách / Hộp Check-in". Dưới hai hàng: `g-note` thông tin "Tắt chỉ chặn thông báo nhắc và tiếp thị (nhắc trước ngày Check-in, trước giờ Check-out, chúc mừng sinh nhật). Xác nhận đặt phòng, huỷ phòng và hoá đơn vẫn được gửi." Nút: `Lưu` (chính; khoá khi chưa đổi công tắc nào hoặc đang xử lý), `Đóng` (luôn hiện); KHÔNG có `Lưu và thêm mới` và `Xoá`. Khách đã ẩn danh hoá hoặc đã gộp: hộp chỉ hiện `g-note` cảnh báo "Khách đã ẩn danh hoá, không đổi được đồng ý nhận thông báo" (hoặc "đã gộp"), không có hàng kênh, chỉ nút `Đóng`. Khi F-03-03 đang chỉ đọc (xem khách sạn khác): nút mở hộp khoá nên M1 không mở được. Lỗi máy chủ (`ERR-BUSY`, khách đã đổi trạng thái trong lúc mở hộp): toast cảnh báo, GIỮ hộp, công tắc về giá trị mới nạp.

**Hình phác (M1).**
```
 Đồng ý nhận thông báo                       (md)
 Khách: Nguyễn Văn A
 Email        (●)  Cập nhật bởi Lễ tân 1 lúc 20/11/2026 09:15 · Nguồn: Hộp thoại
 SMS          ( )  Mặc định chưa đồng ý, tạo lúc 20/11/2026 09:10
 (i) Tắt chỉ chặn thông báo nhắc và tiếp thị. Xác nhận đặt phòng, huỷ phòng và hoá đơn vẫn gửi.
                                                         [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-03-04-1 | Hộp độc lập `form-dialog` `dialog-md` mở từ dòng khách và từ hộp sửa khách (đúng SRS: hai nơi mở); không nhúng thành tab của hộp sửa khách | Một tab "Đồng ý nhận thông báo" trong hộp sửa khách (F-03-03 dùng `multi-tab-dialog`): hợp khi F-03-03 đã nhiều tab, nhưng mất lối mở nhanh từ dòng khách |
| UI-03-04-2 | Mỗi kênh một hàng công tắc, bật / tắt rồi bấm `Lưu` (lưu cả hai kênh một lần, đúng SRS "đổi một hoặc nhiều kênh rồi Lưu") | Công tắc lưu ngay khi gạt (không nút Lưu): nhanh hơn, mỗi lần gạt một dòng nhật ký, khó huỷ khi gạt nhầm |
| UI-03-04-3 | Hiện "Cập nhật bởi [tên] lúc [giờ]" mỗi hàng; tên tra từ mã người dùng của lõi (`UpdatedUser`, hoặc `CreatedUser` khi chưa đổi lần nào; mã 0 hiện "Hệ thống") | Chỉ hiện giờ, không hiện tên: không phải tra người dùng của lõi (SRS đòi "người đổi gần nhất") |
| UI-03-04-4 | Hiện nhãn nguồn ghi nhận đồng ý (`ConsentSource`) bên cạnh công tắc đang bật bằng chữ tiếng Việt (SRS không đòi hiện ở hộp, chỉ công bố qua VW-09; [AI đề xuất]) | Không hiện nguồn ở hộp: hộp gọn hơn, nguồn chỉ có ở nhật ký và VW-09 |
| UI-03-04-5 | Bật hoặc tắt không có hộp xác nhận; chỉ dòng `g-note` ở cuối hộp nêu phạm vi của việc tắt. Tắt đồng ý là việc bảo vệ khách nên không cản | Hộp xác nhận ngắn khi BẬT ("Khách đã đồng ý nhận thông báo qua [kênh]?") vì bật tạo bằng chứng đồng ý (NĐ 13/2023, OQ-M03-046): thêm một bước cho lễ tân |
| UI-03-04-6 | Khách đã ẩn danh hoá hoặc đã gộp: mở được hộp nhưng chỉ có cảnh báo và nút Đóng (SRS: "hộp thoại không có kênh nào") | Khoá luôn nút mở hộp ở danh sách khách: sạch hơn nhưng người dùng không biết vì sao; SRS F-03-03 đã khoá nút này, hai chỗ cần khớp |
| UI-03-04-7 | Footer chỉ `Lưu` và `Đóng` (ẩn "Lưu và thêm mới", "Xoá" của `g-dialog-footer`); lưu xong đóng hộp và danh sách khách nạp lại hai cột đồng ý | Giữ hộp mở sau khi lưu: không hợp (mỗi khách một lần) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt các điểm UI-03-04-1…7.
- OQ-M03-024 (SRS, chờ pháp chế PC-5, GAP-12): khách mới mặc định chưa đồng ý; thông báo giao dịch được miễn kiểm đồng ý; mẫu thông báo nhắc và tiếp thị nên có liên kết hoặc hướng dẫn từ chối (việc của MOD-14); một ô tick cho hai kênh ở form thêm khách và hộp Check-in có đủ cụ thể theo mục đích không (pháp chế bảo tách thì tách thành hai ô, chỉ đổi giao diện vì CMD-09 đã nhận một kênh mỗi lệnh). Đang dùng mặc định theo D89.
- OQ-M03-046 (SRS, chờ pháp chế): đường nhận yêu cầu từ chối từ liên kết trong tin (MOD-14 giai đoạn sau) và sức chứng minh của `ConsentSource` khi bị hỏi (lễ tân ghi theo lời khách có đủ làm bằng chứng không); đang chỉ lưu nguồn đồng ý.
- SRS lệch nhỏ: AC-M03-172 viết lệnh CMD-09 gửi lại cùng `RequestId` trả `ERR-DUP`, còn hợp đồng DC-08 / INV-19 nói trả kết quả cũ (`ERR-DUP` ở hợp đồng chỉ nghĩa tiền phòng đã ghi); đang theo DC-08 (R-03-04-20) [AI đề xuất].
- Lưu ở hộp có lấy khoá độc quyền `Customer` hay không SRS không nói (chỉ CMD-09 có TX-25); đang cho hộp chạy cùng cách [AI đề xuất] (R-03-04-14) để không đua với ẩn danh hoá.
- CMD-09 có `ERR-BUSY` khi chờ khoá `Customer` quá hạn hay không SRS không nêu; đang theo cách chung của lệnh ghi (DC-08) [AI đề xuất].
- MOD-06 (Check-in, thêm khách) đã có tệp chức năng: người gọi CMD-09 từ MOD-06 và việc ẩn ô tick theo VW-09 nằm ở F-06-05 (R-06-05-24) và F-06-09 (R-06-09-15, R-06-09-16).
