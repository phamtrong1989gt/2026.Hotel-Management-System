---
id: PLAN-MOD-09
type: plan
module: MOD-09
title: Kế hoạch code MOD-09 Hoá đơn điện tử
version: 0.1
status: draft
srs_version: 0.23
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-09 Hoá đơn điện tử

Giả định công nghệ (người dùng đồng ý, ghi để người đọc không hiểu thành yêu cầu của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho một công ty nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký `AuditLog` do core của người dùng cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Mọi tên điểm vào API ở mục 3 là đề xuất. Phạm vi đợt: theo D87 (hợp đồng và `00_index.md` của module mục "Thứ tự triển khai"), đợt 1 chỉ làm khung dữ liệu của 11 bảng cùng thêm, sửa, xoá hoá đơn nháp, cấu hình và ánh xạ thuế, danh sách và chi tiết; ký, phát hành, điều chỉnh, thay thế, huỷ, xem trước nháp và xem file hoá đơn thuộc đợt nâng cấp sau (đặt cờ "Đợt sau" ở cột Ghi chú rủi ro của mục 6).

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 3 (Vệ tinh), đợt xây dựng 5 theo `00_danh-sach-module.md`; làm sau MOD-06, MOD-08, MOD-03 và MOD-11 |
| Phụ thuộc xuống | MOD-01 (VW-10 đơn vị tính), MOD-02 (VW-07 phòng, dịch vụ, khách sạn), MOD-03 (VW-09, VW-18), MOD-06 (VW-03, VW-04, VW-21), MOD-08 (VW-05, VW-22), MOD-11 (VW-01) |
| Module phụ thuộc vào module này | MOD-15 đọc VW-12; MOD-14 nhận EV-12 (không khai phụ thuộc, CR-06); MOD-06, MOD-08, MOD-03, MOD-11 chạy kiểm của MOD-09 trong GATE-05, GATE-06, GATE-07, GATE-09, GATE-11, GATE-12 |
| Số liệu | 6 chức năng (M09-F01 đến M09-F06), 155 BR, 256 AC, 70 OQ trong đó 47 mở; 35 mã hành động ở `04_phu-luc-ma-hanh-dong.md`; 11 bảng do MOD-09 làm chủ |
| Mức rủi ro | Cao. Lý do: phụ thuộc ba nhà cung cấp hoá đơn ngoài chưa có tài liệu API đầy đủ (OQ-M09-001, OQ-M09-041 đến OQ-M09-043), công thức thuế và pháp lý chờ kế toán thuế (GAP-17, GAP-25), khoá bill duy nhất theo INV-13 và 256 AC; đợt 1 giảm xuống vừa vì chưa gọi mạng |
| Đợt 1 (D87) | Dữ liệu 11 bảng; M09-F01 trừ xem trước nháp; M09-F04 trừ kiểm tra kết nối; M09-F05; M09-F06 trừ xem file; chủ GATE-10; đăng ký GATE-05 (NA-30 luôn trả một dòng Đạt), GATE-06, GATE-07, GATE-09, GATE-11, GATE-12; nhận EV-11, EV-24, EV-30; công bố VW-12 (BR-M09-145, `00_index.md` mục "Phạm vi đợt 1") |
| Đợt sau | M09-F02 và M09-F03 trọn vẹn; `M09-F01-PREVIEW_DRAFT`; `M09-F04-TEST_CONNECTION`; `M09-F06-VIEW_FILE`; phát EV-12; NA-30 phần (a), (b), (c) thật; bộ chuyển đổi gọi mạng cho `MINVOICE`, `FAST`, `VIETTEL`. Cấu trúc dữ liệu không đổi khi nâng cấp (CR-01) |
| Không làm | Không tự sinh số hoá đơn, không gửi email hoá đơn (MOD-14), không dựng hay lưu file hoá đơn của riêng phần mềm (BR-M09-131, BR-M09-132), không ghi giao dịch, bill, đơn, khách (`00_index.md` mục "Không làm") |

## 2. Mô hình dữ liệu cần cài

Mọi bảng có `HotelId` bắt buộc và bất biến (INV-05, INV-16, BR-M09-001); mọi truy vấn lọc theo `HotelId`; số tiền `decimal(15,2)` đồng nguyên (DC-11). Đợt 1 tạo đủ 11 bảng và chỉ mục; cột vòng đời của ký, phát hành, huỷ tạo sẵn và để trống (CR-01, D87).

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `EInvoice` | `Id`, `HotelId`, `InvoiceType` (0 GTGT, 1 BanHang), `HasTaxAuthorityCode`, `InvoiceDate`, `Status` (0 đến 5 theo SM-02), nhóm người mua `BuyerName` (bắt buộc, tối đa 200), `BuyerTaxCode` (tối đa 20), `BuyerAddress` (tối đa 500), `BuyerIdCard` (tối đa 20, nguyên văn), `BuyerIdType`, `BuyerBudgetUnitCode`, `BuyerEmail`, `BuyerSourceType` (0 tay, 1 đối tác, 2 khách), `BuyerSourceId` (không khoá ngoại sống), `BuyerPersonalDataCleared`, `NeedsRecheck`, `PaymentMethod` (0 tiền mặt, 1 chuyển khoản), `LinesMerged`, ba cột tổng, `AmountInWords` (tối đa 500, ghi cứng); cột vòng đời `LegalInvoiceDate`, `SignedAt`, `SignedBy`, `IssuedAt`, `IssuedBy`, `CancelledAt`, `CancelledBy`, `CancelReason`, `IssueRequestId`, `IssueAttemptCount`, `IssueStartedAt`, `IssueUnknownResult`, `ProviderConfigId`, `ProviderCode`, `TemplateNo`, `SeriesSymbol`, `InvoiceNumber`, `ProviderInvoiceId`, `ProviderEnvironment`, `SellerName`, `SellerTaxCode`, `SellerAddress`, `RelatedInvoiceId`, `RelationType`, `RelationReason`, `RelationAgreementRef`, `RelationAgreementDate`; audit AUD4 | Duy nhất (`HotelId`, `TemplateNo`, `SeriesSymbol`, `InvoiceNumber`) khi `InvoiceNumber` có giá trị; duy nhất (`HotelId`, `IssueRequestId`) khi có giá trị; tối đa một hoá đơn quan hệ đang mở (Draft hoặc Signed) cho mỗi `RelatedInvoiceId`; chỉ mục (`HotelId`, `Status`, `CreatedDate`) cho danh sách; chỉ mục (`HotelId`, `LegalInvoiceDate`) cho VW-12 | `05_du-lieu.md`; `04_F01` bảng Trường dữ liệu; BR-M09-004, BR-M09-029, BR-M09-115, BR-M09-117, BR-M09-129 | Từ Signed trở đi chỉ ghi cột vòng đời (BR-M09-004): cài ở lớp lệnh, không chỉ ở giao diện. `TemplateNo`, `SeriesSymbol`, `ProviderCode` trống ở Draft. Xoá cứng chỉ khi Draft (BR-M09-033). Cột công bố qua VW-12 liệt kê ở `05_du-lieu.md`; các cột còn lại nội bộ |
| `EInvoiceItem` | `Id`, `HotelId`, `EInvoiceId`, `LineNo`, `Description` (tối đa 500), `ItemCode` (tối đa 50), `Unit` (tối đa 50), `Quantity` decimal(10,3), `UnitPrice`, `AmountBeforeTax`, `TaxRateType` (0 đến 5), `TaxAmount`, `TransactionId` (trống ở dòng gộp), `TransactionItemId` (luôn trống), `IsDiscountLine`; audit AUD2 | Duy nhất (`EInvoiceId`, `LineNo`); chỉ mục (`EInvoiceId`) | `04_F01` bảng Trường dữ liệu; BR-M09-007, BR-M09-021, BR-M09-098, BR-M09-108, BR-M09-128 | `AmountBeforeTax` bằng `Total` chia (1 cộng `TaxRate` trên 100), làm tròn nửa lên theo giá trị tuyệt đối rồi giữ dấu; `TaxAmount` bằng `Total` trừ `AmountBeforeTax`. `Description`, `ItemCode`, `Unit` sửa được ở nháp; từ Signed bất biến |
| `EInvoiceItemSource` | `Id`, `HotelId`, `EInvoiceId`, `EInvoiceItemId`, `TransactionId`, `Quantity`, `AmountBeforeTax`, `TaxAmount`; audit AUD2 | Duy nhất (`EInvoiceItemId`, `TransactionId`) | `05_du-lieu.md`; BR-M09-098 | Chỉ có dòng cho dòng hoá đơn gộp; xoá cùng nháp; là nguồn của kiểm NA-30 phần (a) |
| `EInvoiceReservation` | `Id`, `HotelId`, `EInvoiceId`, `ReservationId`, `FolioReservationRoomId` (trống là sổ quỹ chung), `Page` (1 đến 99), `IsLocked`, `LockedAt` | Duy nhất (`EInvoiceId`, `ReservationId`, `FolioReservationRoomId`, `Page`); duy nhất có điều kiện (`ReservationId`, `FolioReservationRoomId`, `Page`) khi `IsLocked` true, trong đó khoá trống tính là một giá trị (INV-13) | `05_du-lieu.md`; BR-M09-005; INV-13 | Chốt cuối của INV-13: cài chỉ mục duy nhất lọc theo `IsLocked` trên cột tính thay `FolioReservationRoomId` trống bằng một giá trị cố định (cách cài tuỳ cơ sở dữ liệu); vi phạm trả `ERR-DUP` ở lệnh ký (đợt sau). Công bố qua VW-12 |
| `EInvoiceTaxSummary` | `Id`, `HotelId`, `EInvoiceId`, `TaxRateType`, `TotalAmountBeforeTax`, `TotalTaxAmount` | Duy nhất (`EInvoiceId`, `TaxRateType`) | `04_F01` bảng Trường dữ liệu; BR-M09-024 | Bảng dẫn xuất 1-1, ghi cứng trong cùng giao dịch mỗi lần nháp đổi dòng, không tính lúc đọc; không audit |
| `EInvoiceProviderLog` | `Id`, `HotelId`, `EInvoiceId`, `Action` (có 7 `PreviewDraft`, 8 `ViewIssued`), `RequestId`, `AttemptNo`, payload gửi và nhận, kết quả chuẩn hoá ba loại; audit AUD2 | Chỉ mục (`HotelId`, `EInvoiceId`, `CreatedDate`) | `05_du-lieu.md`; BR-M09-004, BR-M09-134; OQ-M09-020 | Chỉ ghi thêm, không bao giờ sửa hay xoá; đợt 1 chưa có dòng nào do ứng dụng sinh, AC dựng sẵn bằng cách ghi thẳng cơ sở dữ liệu kiểm thử (bảng AC đợt 1 ở `00_index.md`) |
| `EInvoiceProviderConfig` | `Id`, `HotelId`, `ProviderCode` (tối đa 50), `TemplateNo` (20), `SeriesSymbol` (20), `ApiEndpoint` (tối đa 500, bắt đầu `https://`), `ApiUsername` (200), `ApiSecret` (1000, nguyên văn), `IsActive`, `EffectiveFrom`, `EffectiveTo`, `EnvironmentLabel` (0 Thử, 1 Thật, bắt buộc, không mặc định); audit AUD4 | Khoảng hiệu lực của dòng `IsActive` không giao nhau trong một khách sạn (BR-M09-070): kiểm ở lớp lệnh trong giao dịch có khoá; chỉ mục (`HotelId`, `IsActive`) | `04_F04` bảng Trường dữ liệu; BR-M09-069, BR-M09-070, BR-M09-072 | Không xoá, đóng bằng `EffectiveTo`. Dòng đã có hoá đơn dùng thì khoá `ProviderCode`, `TemplateNo`, `SeriesSymbol`, `AccountTaxCode` (BR-M09-072). D90: lưu và hiện nguyên văn, không mã hoá |
| `EInvoiceProviderConfigValue` | `Id`, `HotelId`, `ProviderConfigId`, `KeyName` (50), `Value` (2000, nguyên văn); audit AUD4 | Duy nhất (`ProviderConfigId`, `KeyName`) | `04_F04`; BR-M09-116 | Danh sách khoá hợp lệ do bảng khả năng của bộ chuyển đổi khai (`06_tich-hop.md` mục 14 của bảng); để trống khi sửa là xoá khoá, riêng khoá bắt buộc thì không lưu |
| `EInvoiceProviderRef` | `Id`, `HotelId`, `EInvoiceId`, `RefKey`, `RefValue`; audit AUD2 | Duy nhất (`EInvoiceId`, `RefKey`) | `05_du-lieu.md`; BR-M09-115, BR-M09-123 | Do bộ chuyển đổi ghi, chỉ ghi thêm; đợt 1 tạo bảng, chưa có logic ghi |
| `EInvoiceTaxRateMap` | `Id`, `HotelId`, `TaxRate` decimal(5,3) từ 0 đến 100, `TaxRateType` (0 đến 5); audit AUD4 | Duy nhất (`HotelId`, `TaxRate`) | `04_F05`; BR-M09-078, BR-M09-079 | `TaxRate` không đổi khi sửa. Cặp hợp lệ: `Percent0` chỉ với 0, `Percent5` chỉ với 5, `Percent8` chỉ với 8, `Percent10` chỉ với 10, `KCT_KhongChiuThue` và `KKKNT_KhongKeKhai` chỉ với 0 (BR-M09-079). Xoá cứng sau xác nhận |
| `EInvoiceSetting` | `Id`, `HotelId`, `MaxLinesPerInvoice` (1 đến 500), `MaxOrdersPerInvoice` (1 đến 100), `LateInvoiceWarnDays` (1 đến 365, trống là không cảnh báo), `MaxIssueAttempts` (1 đến 10), `RetentionYears` (1 đến 50), `SendBuyerIdToProvider`; audit AUD4 | Duy nhất (`HotelId`) | `04_F04`; BR-M09-075; CF-09, CF-14, CF-23 | Chưa có dòng thì dùng mặc định 100, 20, 3, 5, 10, false (AC-M09-086); dòng chỉ tạo khi lưu thiết lập lần đầu. Tên cột là tên của hợp đồng mục 2.3 |

### 2.1 Dữ liệu khởi tạo (seed) và danh mục khai báo trong mã

| Hạng mục | Nội dung | Khi nào nạp | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| Sổ đăng ký bộ chuyển đổi và bảng khả năng | Ba bản khai `MINVOICE`, `FAST`, `VIETTEL` với 20 khả năng của DC-21 và danh sách khoá riêng | Khai báo trong mã, không nằm ở cơ sở dữ liệu; có sẵn từ đợt 1 | `06_tich-hop.md` bảng ba nhà cung cấp; BR-M09-111, BR-M09-116, BR-M09-074 | Giao diện và kiểm trước ký chỉ đọc bảng này, không so tên nhà cung cấp (DC-21); khả năng chưa xác nhận khai là không có |
| Ánh xạ mức thuế | Không có seed ngầm; nút `M09-F05-SEED_DEFAULT` chỉ thêm 5 sang `Percent5`, 8 sang `Percent8`, 10 sang `Percent10` cho mức chưa có; mức 0 do kế toán tự thêm | Do người dùng bấm, không chạy khi khởi tạo | BR-M09-080 | Thiếu ánh xạ thì chặn lưu và ký chứ không đoán (BR-M09-023) |
| Thiết lập hoá đơn | Hàng `EInvoiceSetting` mặc định 100, 20, 3, 5, 10, false | Tạo khi lưu thiết lập lần đầu; thiếu dòng thì đọc mặc định (CR-07) | BR-M09-075; AC-M09-086 | Không tạo khi khởi tạo khách sạn |
| Cấu hình nhà cung cấp | Không có seed; thiếu thì chỉ chặn ký và phát hành, vẫn lập được nháp (CF-02, CR-07) | - | BR-M09-014, BR-M09-076 | XF-01 bước 9 yêu cầu quản trị viên cấu hình trước lần lập đầu |

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Tiền tố đề xuất `/api/hotels/{hotelId}/e-invoices`; mọi lệnh mang `RequestId` (DC-08), kiểm `HotelId` của lệnh với `HotelId` của bản ghi (DC-02). Lệnh hoá đơn chạy trong TX-15: khoá chia sẻ `TimeSystem`, khoá độc quyền `Reservation` theo mã tăng dần, khoá chia sẻ `Transaction` theo mã tăng dần, khoá độc quyền `EInvoice`, khoá chia sẻ `Customer` khi người mua là khách (BR-M09-148). Mã lỗi chung của module: `ERR-STATE`, `ERR-DUP`, `ERR-BUSY`; vướng của kiểm trước (mã chữ như `MUC_THUE_CHUA_ANH_XA`) trả trong thân phản hồi, không thuộc `ERR-xx`.

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET `/e-invoice-bills` | `M09-F01-VIEW` | `reservationRefs` (tối đa 50), `completedFrom`, `completedTo`, `showIneligible`, trang | - | Chỉ đọc | Bill từ VW-22 kèm lý do bị loại theo BR-M09-018, BR-M09-100 |
| GET `/e-invoice-bills/uninvoiced` | `M09-F01-VIEW_UNINVOICED` | `completedFrom`, `completedTo`, `partnerId`, `reservationRef`, trang | - | Chỉ đọc | BR-M09-095; ngày hoàn tất đọc VW-03 |
| GET `/e-invoices?status=0` | `M09-F01-VIEW` | Bộ lọc người mua, `BookingReference`, khoảng ngày lập, `needsRecheck`, trang 20 dòng | - | Chỉ đọc | Danh sách nháp BR-M09-039 |
| POST `/e-invoices` | `M09-F01-ADD` | `selectedBills` (ít nhất 1, chọn tất cả tối đa 1000), `mergeLines`, nhóm người mua, `invoiceType`, `paymentMethod`, `RequestId` | `ERR-STATE`, `ERR-DUP`, `ERR-BUSY`; vướng Chặn `KHAC_KHACH_SAN`, `MUC_THUE_CHUA_ANH_XA` | TX-15 (nháp có người mua là khách chỉ cần khoá chia sẻ `Customer`) | Tạo một hoặc nhiều nháp khi vượt trần dòng hoặc đơn (BR-M09-099); chạy GATE-10 |
| PUT `/e-invoices/{id}` | `M09-F01-EDIT` | `ExpectedStatus`, người mua, `invoiceType`, `paymentMethod`, `mergeLines`, mô tả, mã hàng, đơn vị tính từng dòng, thêm hoặc bỏ bill | `ERR-STATE`, `ERR-BUSY` | TX-15 | Chỉ Draft (BR-M09-032); đổi tuỳ chọn gộp thì dựng lại dòng |
| DELETE `/e-invoices/{id}` | `M09-F01-DELETE` | `ExpectedStatus`, `RequestId` | `ERR-STATE` | TX-15 | Xoá cứng nháp cùng dòng con (BR-M09-033) |
| POST `/e-invoices/{id}/validate` | `M09-F01-VALIDATE` | `RequestId` | `ERR-STATE`, `ERR-BUSY` | Đọc dưới khoá chia sẻ; chỉ xoá cờ `NeedsRecheck` khi đạt | Chạy mọi kiểm của lúc ký trừ cấu hình nhà cung cấp chỉ cảnh báo (BR-M09-035) |
| GET `/e-invoice-buyers/customers/{customerId}/id-document` | `M09-F01-LOAD_ID_CARD` | `customerId`, kèm `HotelId` | `ERR-STATE` khi khách đã ẩn danh hoá | Chỉ đọc (VW-18) | Điền `BuyerIdCard` và `BuyerIdType` (BR-M09-129); mã `default: deny` (CR-13) |
| POST `/e-invoices/{id}/preview` | `M09-F01-PREVIEW_DRAFT` | `id` | `ERR-STATE`; kết quả chuẩn hoá ba loại | Không ghi cơ sở dữ liệu nghiệp vụ; chỉ ghi `EInvoiceProviderLog` | Đợt sau; file do nhà cung cấp dựng, không lưu (BR-M09-135, BR-M09-136) |
| POST `/e-invoices/{id}/sign` | `M09-F02-SIGN` | `ExpectedStatus`, `RequestId`, xác nhận | `ERR-STATE`, `ERR-DUP`, `ERR-BUSY` | TX-15 | Đợt sau; BR-M09-040 đến BR-M09-044; ghi khoá bill `IsLocked` |
| POST `/e-invoices/{id}/sign-issue` | `M09-F02-SIGN_ISSUE` | như trên; chỉ bộ chuyển đổi `OneStep` | `ERR-STATE`, `ERR-DUP`, `ERR-BUSY` | TX-15 cho mỗi lần đổi trạng thái (D86) | Đợt sau |
| POST `/e-invoices/{id}/issue` và `/retry` | `M09-F02-ISSUE`, `M09-F02-RETRY` | `RequestId`, `IssueRequestId` sinh ở lần đầu | `ERR-STATE`, `ERR-BUSY` | Gọi nhà cung cấp nằm ngoài giao dịch (BR-M09-047); TX-15 khi ghi kết quả | Đợt sau; giữ Signed khi lỗi; `MaxIssueAttempts` |
| POST `/e-invoices/{id}/reconcile` | `M09-F02-RECONCILE` | `id` | `ERR-STATE` | TX-15 khi đổi trạng thái | Đợt sau; tra cứu theo `IssueRequestId` nếu bảng khả năng khai có |
| POST `/e-invoices/{id}/cancel-signed` | `M09-F02-CANCEL_SIGNED` | lý do | `ERR-STATE` | TX-15 | Đợt sau; huỷ trước phát hành, mở khoá bill |
| POST `/e-invoices/{id}/adjustments`, `/replacements`, `/cancel` | `M09-F03-ADJUST`, `M09-F03-REPLACE`, `M09-F03-CANCEL` | hoá đơn gốc, bill điều chỉnh, lý do bắt buộc, thoả thuận (`RelationAgreementRef`) | `ERR-STATE`, `ERR-DUP`, `ERR-BUSY` | TX-15 | Đợt sau; khả năng nhà cung cấp quyết định nút bật (OQ-M09-050) |
| PUT `/e-invoices/{id}/adjustment` | `M09-F03-EDIT_ADJUSTMENT` | dòng điều chỉnh từ bill điều chỉnh | `ERR-STATE` | TX-15 | Đợt sau; không có dòng nhập tay (KT-4) |
| GET và POST `/e-invoice-provider-configs`, PUT `/{id}` | `M09-F04-VIEW`, `M09-F04-ADD`, `M09-F04-EDIT` | trường cấu hình, khoá riêng, `EnvironmentLabel` | `ERR-STATE`, `ERR-DUP`; vướng chặn khoảng hiệu lực giao nhau | Giao dịch ngắn có khoá khoảng hiệu lực | Dòng đã dùng thì khoá bốn cột (BR-M09-072); AUD4 |
| GET `/e-invoice-providers` | `M09-F04-VIEW` | - | - | Chỉ đọc | Trả sổ đăng ký bộ chuyển đổi kèm bảng khả năng (BR-M09-074) |
| PUT `/e-invoice-settings` | `M09-F04-EDIT_SETTING` | các cột `EInvoiceSetting` | `ERR-INPUT` cho giá trị ngoài khoảng | Giao dịch ngắn | Trần mới chỉ áp cho lần lập hoặc sửa nháp sau |
| POST `/e-invoice-provider-configs/{id}/test-connection` | `M09-F04-TEST_CONNECTION` | `id` | kết quả ba loại | Không ghi dữ liệu nghiệp vụ | Đợt sau; bảng khả năng khai không có (FAST) thì khoá nút |
| GET, POST, PUT, DELETE `/e-invoice-tax-rate-maps` | `M09-F05-VIEW`, `ADD`, `EDIT`, `DELETE` | `taxRate`, `taxRateType` | `ERR-DUP` ("Mức thuế đã được ánh xạ"); vướng cặp không khớp | Giao dịch ngắn | Xoá và sửa không đổi hoá đơn đã ký (BR-M09-083) |
| POST `/e-invoice-tax-rate-maps/seed-default` | `M09-F05-SEED_DEFAULT` | `RequestId` | - | Giao dịch ngắn | Chỉ thêm 5, 8, 10 chưa có (BR-M09-080) |
| GET `/e-invoice-tax-rate-maps/unmapped` | `M09-F05-VIEW` | - | - | Chỉ đọc (VW-05) | Khung Mức thuế chưa ánh xạ (BR-M09-082) |
| GET `/e-invoices` và `/e-invoices/{id}` | `M09-F06-VIEW` | bộ lọc trạng thái, người mua, số hoá đơn, khoảng ngày, trang | - | Chỉ đọc | Chi tiết hiện số giấy tờ nguyên văn (D90) |
| GET `/e-invoices/{id}/provider-logs` và `/provider-logs/{logId}/payload` | `M09-F06-VIEW_LOG`, `M09-F06-VIEW_PAYLOAD` | lọc `Action`, khoảng ngày | - | Chỉ đọc | Payload cắt 20000 ký tự khi hiện, ghi nhật ký xem của core (AC-M09-100) |
| GET `/e-invoices/{id}/locks` | `M09-F06-VIEW_LOCKS` | `id` | - | Chỉ đọc | Danh sách bill đang bị khoá |
| GET `/e-invoices/{id}/file` | `M09-F06-VIEW_FILE` | `id`, `kind` (nháp hoặc đã phát hành) | kết quả ba loại | Ghi `EInvoiceProviderLog` tóm tắt | Đợt sau; tối đa 10 MB, không lưu file (BR-M09-133) |

## 4. Khung nhìn, sự kiện, cổng và kiểm Đóng ngày

### 4.1 Khung nhìn

| Mã | Chiều | Nội dung và cột chính | Bên liên quan | Ghi chú |
|---|---|---|---|---|
| VW-12 | Công bố | `Id`, `HotelId`, `InvoiceType`, `Status`, `InvoiceNumber`, `TemplateNo`, `SeriesSymbol`, `InvoiceDate`, `LegalInvoiceDate`, ba cột tổng, `RelatedInvoiceId`, `RelationType`; bill nằm trong hoá đơn còn hiệu lực; tổng theo `TaxRateType`; lọc khoảng `LegalInvoiceDate`, `Status` nhiều giá trị, danh sách tối đa 100 mã đơn; không có cột người mua (BR-M09-090, AC-M09-105, AC-M09-235) | MOD-15 đọc | Từ đợt 1 (nhưng chỉ có dữ liệu thật khi có hoá đơn Signed); `Percent0`, `KCT_KhongChiuThue`, `KKKNT_KhongKeKhai` do MOD-15 gộp thành nhóm 0 phần trăm |
| VW-22 | Đọc | Bill của đơn: số dư, tổng Revenue, số giao dịch hiệu lực, nhóm cột thông tin khách nhập tay của bill (`ReceiverName`, `ReceiverAddress`, `ReceiverTaxCode`, `ReceiverEmail`) | MOD-08 chủ | Nguồn chọn bill (BR-M09-020) và điền sẵn người mua (BR-M09-096) |
| VW-05 | Đọc | Giao dịch Revenue: `Total`, `TaxRate`, `Page`, Folio, `DateSystem`, `ServiceId`, `IsDiscountTrans`, tên dịch vụ và sản phẩm snapshot; giao dịch thanh toán (`PaymentKind`, `IsCash`) cho `PaymentMethod` | MOD-08 chủ | Hoá đơn chép tiền, không tính lại thuế (DC-04, BR-M09-007) |
| VW-03, VW-04, VW-21 | Đọc | Phòng-đơn (trạng thái, `StatusDateSystem`), đơn (`BookingReference`, nhóm nguồn khách, người đặt), khách theo phòng-đơn | MOD-06 chủ | Ngày hoàn tất đơn (BR-M09-100); `PartnerGroup.IsOta` cho người mua mặc định (BR-M09-156) |
| VW-09, VW-18 | Đọc | Đối tác (`Name`, `TaxCode`, `Address`, `Email`, `IsDefault`, `Status`), khách (`FullName`, `Address`, `Email`, `IsAnonymized`), nhóm nguồn khách (`IsOta`); số giấy tờ và loại giấy tờ qua VW-18 | MOD-03 chủ | Mỗi lời gọi nêu danh sách cột và kèm `HotelId`; khách tra theo lô 100 mã (BR-M09-026, BR-M09-154) |
| VW-01, VW-07, VW-10 | Đọc | Ngày hệ thống; số phòng, mã dịch vụ, thông tin pháp lý khách sạn; tên đơn vị tính | MOD-11, MOD-02, MOD-01 | `InvoiceDate` bằng ngày hệ thống; `SignedAt` và `LegalInvoiceDate` theo ngày đồng hồ UTC+7 (DC-01) |

### 4.2 Sự kiện

| Mã | Chiều | Payload chính | Đồng bộ | Ghi chú |
|---|---|---|---|---|
| EV-11 | Nhận | `HotelId`, ngày được mở lại, mã `NightAuditLog` | Không đồng bộ | Đợt 1; đặt `NeedsRecheck` cho nháp có bill của đơn hoàn tất đúng ngày đó (BR-M09-036); xử lý lặp lại được theo `EventId` (CR-12) |
| EV-24 | Nhận | `HotelId` của khách, mã khách, thời điểm | Không đồng bộ | Đợt 1; che nháp có khách làm người mua, giữ hoá đơn từ Signed (BR-M09-038, INV-22) |
| EV-30 | Nhận | `HotelId` của khách, mã khách giữ, mã khách bị gộp | Không đồng bộ | Đợt 1; đổi `BuyerSourceId` của nháp (BR-M09-101) |
| EV-12 | Phát | Mã hoá đơn, số hoá đơn, tên và email người mua, mã tra cứu `LookupCode`, `CustomerId` | Không đồng bộ, ghi `EventOutbox` cùng giao dịch Issued | Đợt sau; MOD-14 nhận và gửi email |

### 4.3 Cổng và kiểm Đóng ngày

| Mã | Chiều | Kiểm hoặc điều kiện | Mức | Ghi chú |
|---|---|---|---|---|
| GATE-10 | Chủ cổng | Bốn điều kiện theo bill (BR-M09-018); MOD-06, MOD-08, MOD-03 đăng ký kiểm; chạy lúc lập, lúc bấm Kiểm tra và lúc ký | Chặn | Đợt 1; MOD-06 hỏng thì "Không kiểm tra được điều kiện của MOD-06" và không ghi gì (AC-M09-109) |
| GATE-05 (NA-30) | Đăng ký | Phần (a) `HOA_DON_LECH_NGUON`, (b) `HOA_DON_KY_CHUA_PHAT_HANH`, (c) `HOA_DON_NHAP_TON`; luôn trả một dòng kết quả kể cả khi đạt | Cảnh báo | Đợt 1 luôn trả một dòng Đạt (BR-M09-145, AC-M09-226); phần thật thuộc đợt sau; hạn mỗi kiểm CF-12 |
| GATE-06 | Đăng ký | Chặn Mở lại ngày và Sửa ngày hệ thống khi có hoá đơn Signed hoặc Issued ký sau mốc kiểm; nháp không chặn | Chặn | Đợt 1 đăng ký và trả không vướng; thật khi có Signed |
| GATE-07 | Đăng ký | Chặn huỷ giao dịch, chuyển trang, chuyển Folio khi bill thuộc hoá đơn còn hiệu lực | Chặn | MOD-08 làm chủ; kiểm `EInvoiceReservation.IsLocked` |
| GATE-09 | Đăng ký | Chặn ghi mọi giao dịch vào bill thuộc hoá đơn còn hiệu lực | Chặn | MOD-08 làm chủ |
| GATE-11 | Đăng ký | Nháp cần người mua thì chặn ẩn danh hoá và gộp khách; truy vấn kèm `HotelId` của khách | Chặn | MOD-03 làm chủ; BR-M09-037 |
| GATE-12 | Đăng ký | Đơn có bill nằm trong hoá đơn còn hiệu lực thì chặn hoàn tác Check-in, Check-out, Huỷ, NoShow | Chặn | MOD-06 làm chủ |

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M09-F01 | Màn Lập hoá đơn nháp (chọn đơn và bill) | Ô chọn đơn theo `BookingReference`, tên khách, tên đối tác; bộ lọc ngày hoàn tất mặc định ngày hệ thống; công tắc Hiện bill không đủ điều kiện; bảng bill có ô tick và lý do bị loại; nút Chọn tất cả bill đủ điều kiện; nút Tạo hoá đơn nháp; thanh cảnh báo thiếu cấu hình nhà cung cấp | Nút Tạo khoá khi chưa tick bill, khi có vướng Chặn hoặc đang xử lý; bill xám theo mã vướng (`DA_TRONG_HOA_DON`, `BILL_KHONG_CO_DOANH_THU`) | Phân trang ở máy chủ (DC-14); tối đa 50 mã đơn mỗi lần tìm |
| M09-F01 | Hộp thoại tạo và sửa nháp | Ô chọn người mua (Đối tác, Khách, Nhập tay) kèm loại giấy tờ và mã đơn vị ngân sách; loại hoá đơn; hình thức thanh toán; ô tick Gộp dòng; bảng dòng với Mô tả, Mã hàng, Đơn vị tính sửa được; nút Bỏ bill, Thêm bill, Lấy số giấy tờ của khách, Kiểm tra, Xem trước hoá đơn, Lưu nháp | Lưu nháp khoá khi form chưa hợp lệ, kể cả người mua là đối tác thiếu mã số thuế hoặc địa chỉ (BR-M09-143); Xem trước chỉ hiện ở Draft và bật khi bảng khả năng khai có | Cảnh báo mềm mã số thuế không đủ 10 hoặc 13 chữ số (BR-M09-097); `RequestId` sinh khi mở hộp thoại (BR-M09-009) |
| M09-F01 | Danh sách nháp và thẻ Bill chưa lập hoá đơn | Bộ lọc người mua, `BookingReference`, khoảng ngày lập, Cần kiểm lại; cột theo BR-M09-039; nút Sửa, Xoá nháp (hộp xác nhận), Xem chi tiết; thẻ Bill chưa lập hoá đơn kèm nút Chuyển bill đã tick | Sửa và Xoá chỉ hiện khi Draft; Chuyển chỉ bật khi đã tick | Phân trang 20 dòng (chọn 10, 20, 50) |
| M09-F02 | Màn Ký và phát hành, hộp xác nhận ký | Danh sách hoá đơn Signed và Draft đủ điều kiện, nút Ký, Ký và phát hành, Phát hành, Thử lại, Đối soát, Huỷ Signed, hộp xác nhận luôn hiện (BR-M09-041), cảnh báo lập chậm | Đợt sau; nút theo bảng khả năng (`IssueMode`); khoá khi chưa có cấu hình hiệu lực | Thanh cảnh báo đỏ khi `EnvironmentLabel` là Thử |
| M09-F03 | Hộp thoại điều chỉnh, thay thế, huỷ | Chọn bill điều chỉnh, lý do bắt buộc, thoả thuận với người mua, danh sách dòng | Đợt sau; khoá khi nhà cung cấp khai không có khả năng | Hành động nhạy cảm, nhật ký trước và sau |
| M09-F04 | Màn Cấu hình nhà cung cấp và thiết lập | Danh sách cấu hình kèm Môi trường; form cấu hình với ô `ProviderCode` ba giá trị, khoá riêng hiện theo bộ chuyển đổi, nút Kiểm tra kết nối; khung Bộ chuyển đổi đã cài; form thiết lập sáu ô | Bốn ô bị khoá khi cấu hình đã có hoá đơn dùng; Kiểm tra kết nối đợt sau | Khoá hiện nguyên văn (D90); để trống khi sửa là xoá khoá, hỏi xác nhận khi xoá khoá của kết nối đã dùng (D91) |
| M09-F05 | Màn Ánh xạ mức thuế | Bảng sắp theo `TaxRate`, hộp thêm và sửa, nút Thêm ba mức phổ biến, khung Mức thuế chưa ánh xạ | Xoá cần xác nhận | Không phân trang |
| M09-F06 | Danh sách và chi tiết hoá đơn; thẻ Nhật ký nhà cung cấp; Bill đã khoá | Bộ lọc trạng thái, người mua, số hoá đơn, khoảng ngày, môi trường Thử; chi tiết có thẻ dòng, thuế, người mua, bill; bảng log với lọc `Action`; hộp xem payload; nút Xem hoá đơn | Không có nút in, tải, xuất (AC-M09-107); Xem hoá đơn đợt sau | Cột Môi trường và bộ lọc Thử (AC-M09-191) |

## 6. Danh sách story

Quy ước kích cỡ: S dưới một ngày; M một đến hai ngày; L ba đến năm ngày; XL phải tách. Phần "dải mã" ghi theo mã trong file chức năng tương ứng của module; AC nằm ở `07_nghiem-thu_Fnn.md` cùng chức năng.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M09-F01-01 | Tạo bảng `EInvoice`, `EInvoiceItem`, `EInvoiceItemSource`, `EInvoiceReservation`, `EInvoiceTaxSummary` và chỉ mục duy nhất có điều kiện | dữ liệu | MOD-02 (`Hotel`) | L | BR-M09-001 đến BR-M09-005; INV-13; AC-M09-005, AC-M09-140 | Đợt 1. Chỉ mục duy nhất với khoá trống phụ thuộc cơ sở dữ liệu |
| ST-M09-F01-02 | Hàm dựng dòng hoá đơn từ giao dịch Revenue (chia ngược chỉ theo thuế, dấu âm, làm tròn) | lệnh | ST-M09-F01-01; VW-05 | M | BR-M09-007, BR-M09-021, BR-M09-022; AC-M09-010, AC-M09-151, AC-M09-152, AC-M09-153 | Đợt 1. Tiền và làm tròn nửa lên theo giá trị tuyệt đối; ví dụ Total 1,155,000 thuế 10 cho 1,050,000 và 105,000 |
| ST-M09-F01-03 | Gộp dòng, bảng nguồn dòng và trần dòng, trần đơn tách nhiều nháp | lệnh | ST-M09-F01-02 | L | BR-M09-098, BR-M09-099, BR-M09-108; AC-M09-119, AC-M09-120, AC-M09-155, AC-M09-156 | Đợt 1. Dòng giảm giá toàn đơn không gộp; OQ-M09-022, OQ-M09-033, OQ-M09-034 mở |
| ST-M09-F01-04 | Ánh xạ mức thuế lúc lập, `EInvoiceTaxSummary` ghi cứng và số tiền bằng chữ | lệnh | ST-M09-F01-02, ST-M09-F05-01 | M | BR-M09-023, BR-M09-024, BR-M09-093; AC-M09-154 | Đợt 1. Mức thuế chưa ánh xạ chặn lưu; thuế 0 có ba loại đích (OQ-M09-003) |
| ST-M09-F01-05 | Khung nhìn chọn bill và bill chưa lập hoá đơn kèm lý do bị loại | khung nhìn | MOD-08 VW-22, MOD-06 VW-03 | L | BR-M09-018 đến BR-M09-020, BR-M09-095, BR-M09-100; AC-M09-112, AC-M09-113 | Đợt 1. Đọc nhiều khung nhìn, phân trang ở máy chủ (DC-14) |
| ST-M09-F01-06 | Cổng GATE-10: kiểm sẵn của MOD-09 và điểm đăng ký cho MOD-06, MOD-08, MOD-03 | lệnh | ST-M09-F01-05 | M | BR-M09-018, BR-M09-019; AC-M09-108, AC-M09-109 | Đợt 1. Phụ thuộc đăng ký kiểm của ba module khác |
| ST-M09-F01-07 | Lệnh lưu nháp (ADD): người mua, điền sẵn, PaymentMethod, TX-15, `RequestId` | lệnh | ST-M09-F01-02 đến ST-M09-F01-06 | L | BR-M09-025 đến BR-M09-031, BR-M09-096, BR-M09-110, BR-M09-143, BR-M09-146, BR-M09-147, BR-M09-156; AC-M09-044, AC-M09-224, AC-M09-230 | Đợt 1. Nhiều nhánh nguồn người mua; INV-37 cùng khách sạn |
| ST-M09-F01-08 | Lệnh sửa nháp (EDIT), thêm hoặc bỏ bill, cảnh báo bill nằm trong nhiều nháp | lệnh | ST-M09-F01-07 | M | BR-M09-032, BR-M09-034; AC-M09-024 | Đợt 1. Cắt vế "nháp vừa được người khác ký" theo bảng AC đợt 1 |
| ST-M09-F01-09 | Lệnh xoá nháp (DELETE) | lệnh | ST-M09-F01-07 | S | BR-M09-033; AC-M09-025 | Đợt 1 |
| ST-M09-F01-10 | Lệnh Kiểm tra (VALIDATE) và bộ danh sách vướng dùng chung với lúc ký | lệnh | ST-M09-F01-07 | M | BR-M09-035, BR-M09-040 phần offline, BR-M09-097; AC-M09-043, AC-M09-117 | Đợt 1. Bộ kiểm dùng lại ở M09-F02, tách thành thư viện nội bộ |
| ST-M09-F01-11 | Lấy số giấy tờ của khách (VW-18) và ánh xạ `BuyerIdType` | lệnh | ST-M09-F01-07 | S | BR-M09-129, BR-M09-010; OQ-M09-064 | Đợt 1. Mã hành động `default: deny` (CR-13) |
| ST-M09-F01-12 | Khung nhìn danh sách nháp | khung nhìn | ST-M09-F01-01 | M | BR-M09-039; AC-M09-097 | Đợt 1 |
| ST-M09-F01-13 | Bộ xử lý EV-11, EV-24, EV-30 và xử lý phong bì thiếu trường | sự kiện | ST-M09-F01-01, ST-M09-F01-07 | M | BR-M09-036, BR-M09-038, BR-M09-101, BR-M09-155; AC-M09-128, AC-M09-254 | Đợt 1. Xử lý lặp lại được; khoá chia sẻ `Customer` khi đồng thời |
| ST-M09-F01-14 | Đăng ký kiểm GATE-11 (ẩn danh hoá, gộp khách) | sự kiện | ST-M09-F01-01 | S | BR-M09-037, BR-M09-110; AC-M09-029, AC-M09-126, AC-M09-127 | Đợt 1. Phần "hoá đơn Issued" dựng sẵn bằng ghi thẳng |
| ST-M09-F01-15 | Giao diện: màn chọn đơn và bảng bill | giao diện | ST-M09-F01-05 | L | BR-M09-020, BR-M09-100 | Đợt 1 |
| ST-M09-F01-16 | Giao diện: hộp thoại tạo, sửa nháp và Kiểm tra | giao diện | ST-M09-F01-07, ST-M09-F01-10, ST-M09-F01-11 | L | BR-M09-025 đến BR-M09-029, BR-M09-143 | Đợt 1. Điền sẵn người mua nhiều nguồn, dễ lệch giao diện |
| ST-M09-F01-17 | Giao diện: danh sách nháp và thẻ Bill chưa lập hoá đơn | giao diện | ST-M09-F01-12, ST-M09-F01-05 | M | BR-M09-039, BR-M09-095 | Đợt 1 |
| ST-M09-F01-18 | Kiểm thử F01: tiền, gộp dòng, người mua, đồng thời (92 AC trừ nhóm xem trước) | kiểm thử | ST-M09-F01-01 đến ST-M09-F01-17 | L | `07_nghiem-thu_F01.md`, `07_nghiem-thu.md` AC-M09-032, AC-M09-108, AC-M09-109, AC-M09-249 | Đợt 1. Mỗi AC cần cắt vế ký theo bảng ở `00_index.md` |
| ST-M09-F01-19 | Xem trước nháp (PREVIEW_DRAFT): gọi bộ chuyển đổi, hiện PDF, không lưu | lệnh | ST-M09-F04-02, ST-M09-F02-03 | L | BR-M09-135, BR-M09-136; AC-M09-192 đến AC-M09-198 | Đợt sau. `MINVOICE` không có xem trước nháp (OQ-M09-061); mã `default: deny` |
| ST-M09-F02-01 | Kiểm điều kiện ký (người mua, ánh xạ thuế, GATE-10, cấu hình hiệu lực, trần dòng) | lệnh | ST-M09-F01-10 | L | BR-M09-040, BR-M09-041; AC-M09-043 | Đợt sau |
| ST-M09-F02-02 | Lệnh Ký trong TX-15: ghi `LegalInvoiceDate`, người bán, khoá bill `IsLocked`, chống hai nháp cùng bill | lệnh | ST-M09-F02-01 | L | BR-M09-042 đến BR-M09-044; INV-13; AC-M09-040, AC-M09-042, AC-M09-061 | Đợt sau. Đồng thời và thứ tự khoá; rủi ro cao |
| ST-M09-F02-03 | Lệnh Phát hành: `IssueRequestId`, gọi nhà cung cấp ngoài giao dịch, kết quả ba loại, giữ Signed khi lỗi | lệnh | ST-M09-F02-02, ST-M09-F04-02 | L | BR-M09-045 đến BR-M09-050, BR-M09-122 đến BR-M09-124; AC-M09-056 | Đợt sau. Hai người bấm cùng lúc chỉ một cuộc gọi |
| ST-M09-F02-04 | Ký và phát hành một thao tác cho bộ chuyển đổi `OneStep` | lệnh | ST-M09-F02-02, ST-M09-F02-03 | M | BR-M09-137, BR-M09-138; AC-M09-203 | Đợt sau. Mỗi lần đổi trạng thái một TX-15 (D86) |
| ST-M09-F02-05 | Thử lại, Đối soát và Huỷ hoá đơn Signed | lệnh | ST-M09-F02-03 | L | BR-M09-051 đến BR-M09-053, BR-M09-126; OQ-M09-018 | Đợt sau. Đối soát phụ thuộc khả năng tra cứu của nhà cung cấp |
| ST-M09-F02-06 | Phát EV-12 cùng giao dịch Issued | sự kiện | ST-M09-F02-03 | S | BR-M09-056, BR-M09-125 | Đợt sau. Nhà cung cấp tự gửi email thì không phát trùng nội dung |
| ST-M09-F02-07 | NA-30 phần (a), (b), (c) và GATE-06 thật | sự kiện | ST-M09-F02-02, ST-M09-F06-05 | M | BR-M09-055, BR-M09-106, BR-M09-107, BR-M09-145; AC-M09-141 đến AC-M09-150, AC-M09-240 | Đợt sau. Khoảng ký nửa mở (`DayStartAt`, `DayEndAt`] |
| ST-M09-F02-08 | Giao diện: màn Ký và phát hành, hộp xác nhận, cảnh báo lập chậm | giao diện | ST-M09-F02-02 đến ST-M09-F02-05 | L | BR-M09-041, BR-M09-057, BR-M09-102; AC-M09-129 | Đợt sau |
| ST-M09-F02-09 | Kiểm thử F02 (63 AC) | kiểm thử | ST-M09-F02-01 đến ST-M09-F02-08 | L | `07_nghiem-thu_F02.md` | Đợt sau; cần nhà cung cấp giả lập |
| ST-M09-F03-01 | Điều chỉnh: dựng hoá đơn điều chỉnh từ bill điều chỉnh của XF-22 | lệnh | ST-M09-F02-03 | L | BR-M09-058, BR-M09-061 đến BR-M09-063, BR-M09-094; AC trong `07_nghiem-thu_F03.md` | Đợt sau. Bill điều chỉnh do MOD-08 sinh |
| ST-M09-F03-02 | Sửa hoá đơn điều chỉnh (không có dòng nhập tay) | lệnh | ST-M09-F03-01 | M | BR-M09-062, BR-M09-094; AC trong `07_nghiem-thu_F03.md` | Đợt sau |
| ST-M09-F03-03 | Thay thế hoá đơn: chuyển khoá bill từ gốc, huỷ thay thế trả khoá | lệnh | ST-M09-F02-02 | L | BR-M09-064 đến BR-M09-067; INV-13 | Đợt sau. Khoá bill chuyển giữa hai hoá đơn |
| ST-M09-F03-04 | Huỷ hoá đơn đã phát hành (lý do, thoả thuận, mở khoá bill) | lệnh | ST-M09-F02-03 | M | BR-M09-059, BR-M09-060, BR-M09-103, BR-M09-127; OQ-M09-027, OQ-M09-050 | Đợt sau. Bảng khả năng ba nhà cung cấp hầu hết khai không có |
| ST-M09-F03-05 | Giao diện điều chỉnh, thay thế, huỷ | giao diện | ST-M09-F03-01 đến ST-M09-F03-04 | L | BR-M09-068, BR-M09-103 | Đợt sau |
| ST-M09-F03-06 | Kiểm thử F03 (22 AC) | kiểm thử | ST-M09-F03-01 đến ST-M09-F03-05 | M | `07_nghiem-thu_F03.md` | Đợt sau |
| ST-M09-F04-01 | Tạo bảng `EInvoiceProviderConfig`, `EInvoiceProviderConfigValue`, `EInvoiceSetting` | dữ liệu | MOD-02 (`Hotel`) | M | BR-M09-069, BR-M09-070, BR-M09-075, BR-M09-116 | Đợt 1 |
| ST-M09-F04-02 | Sổ đăng ký bộ chuyển đổi, bảng khả năng 20 mục và danh sách khoá của ba nhà cung cấp | lệnh | - | L | BR-M09-074, BR-M09-111, BR-M09-116, BR-M09-144; DC-21 | Đợt 1 chỉ khai báo, không gọi mạng; nhiều ô VC, TL chưa có bằng chứng (OQ-M09-037 đến OQ-M09-043) |
| ST-M09-F04-03 | Lệnh thêm, sửa cấu hình: khoảng hiệu lực, môi trường, khoá riêng, khoá bốn cột khi đã dùng | lệnh | ST-M09-F04-01, ST-M09-F04-02 | L | BR-M09-069 đến BR-M09-073, BR-M09-117, BR-M09-151; AC-M09-245 đến AC-M09-247 | Đợt 1. Kiểm khoảng hiệu lực không giao nhau; `ApiSecret` nguyên văn (D90) |
| ST-M09-F04-04 | Lệnh sửa thiết lập `EInvoiceSetting` | lệnh | ST-M09-F04-01 | S | BR-M09-075; AC-M09-086 | Đợt 1. Cận dưới `RetentionYears` chờ kế toán thuế (OQ-M09-065) |
| ST-M09-F04-05 | Giao diện cấu hình và thiết lập | giao diện | ST-M09-F04-03, ST-M09-F04-04 | M | BR-M09-076 | Đợt 1 |
| ST-M09-F04-06 | Kiểm tra kết nối (TEST_CONNECTION) qua bộ chuyển đổi | lệnh | ST-M09-F04-02 | M | AC-M09-163; BR-M09-013 | Đợt sau. `FAST` khai không có |
| ST-M09-F04-07 | Kiểm thử F04 (25 AC trừ AC-M09-163) | kiểm thử | ST-M09-F04-01 đến ST-M09-F04-05 | M | `07_nghiem-thu_F04.md` | Đợt 1. Cắt vế ký theo bảng AC đợt 1 |
| ST-M09-F05-01 | Tạo bảng `EInvoiceTaxRateMap` và ràng buộc cặp loại thuế | dữ liệu | MOD-02 (`Hotel`) | S | BR-M09-078, BR-M09-079 | Đợt 1 |
| ST-M09-F05-02 | Lệnh thêm, sửa, xoá ánh xạ và nút Thêm ba mức phổ biến | lệnh | ST-M09-F05-01 | S | BR-M09-080, BR-M09-081, BR-M09-083 | Đợt 1. Mức 0 không thêm tự động |
| ST-M09-F05-03 | Khung nhìn Mức thuế chưa ánh xạ (VW-05) | khung nhìn | ST-M09-F05-01 | S | BR-M09-082 | Đợt 1 |
| ST-M09-F05-04 | Giao diện ánh xạ mức thuế | giao diện | ST-M09-F05-02, ST-M09-F05-03 | S | BR-M09-078 đến BR-M09-083 | Đợt 1 |
| ST-M09-F05-05 | Kiểm thử F05 (10 AC trừ AC-M09-190) | kiểm thử | ST-M09-F05-01 đến ST-M09-F05-04 | S | `07_nghiem-thu_F05.md` | Đợt 1 |
| ST-M09-F06-01 | Khung nhìn danh sách và chi tiết hoá đơn mọi trạng thái | khung nhìn | ST-M09-F01-01 | M | BR-M09-084, BR-M09-085, BR-M09-091; AC-M09-097 | Đợt 1 |
| ST-M09-F06-02 | Công bố VW-12 (bill còn hiệu lực, tổng theo `TaxRateType`, lọc) | khung nhìn | ST-M09-F06-01 | M | BR-M09-090; AC-M09-105, AC-M09-235 | Đợt 1. MOD-15 phụ thuộc |
| ST-M09-F06-03 | Nhật ký nhà cung cấp: danh sách, payload, nhật ký xem | khung nhìn | ST-M09-F04-01 | M | BR-M09-086, BR-M09-087; AC-M09-099, AC-M09-100, AC-M09-107 | Đợt 1. OQ-M09-068: payload chứa khoá và token nguyên văn (D90) |
| ST-M09-F06-04 | Khung nhìn bill đã khoá (VIEW_LOCKS) | khung nhìn | ST-M09-F06-01 | S | BR-M09-088; AC-M09-101 | Đợt 1 |
| ST-M09-F06-05 | Bộ kiểm GATE-07, GATE-09, GATE-12 và NA-30 đợt 1 (một dòng Đạt) | sự kiện | ST-M09-F01-01 | M | BR-M09-089, BR-M09-104 đến BR-M09-107, BR-M09-145; AC-M09-070, AC-M09-102, AC-M09-131, AC-M09-132, AC-M09-143, AC-M09-226 | Đợt 1. Hạn trả lời CF-12; quá hạn bị chủ cổng ghi `QUA_THOI_GIAN` |
| ST-M09-F06-06 | Giao diện danh sách, chi tiết, nhật ký, bill khoá | giao diện | ST-M09-F06-01 đến ST-M09-F06-04 | L | BR-M09-084 đến BR-M09-088 | Đợt 1 |
| ST-M09-F06-07 | Xem hoá đơn đã phát hành (VIEW_FILE): tải file nhà cung cấp, không lưu | lệnh | ST-M09-F04-02, ST-M09-F02-03 | L | BR-M09-131 đến BR-M09-134, BR-M09-139 đến BR-M09-142; AC-M09-207 đến AC-M09-217 | Đợt sau. `FAST` cần `LookupCode`, `MINVOICE` chưa rõ mã `id` (OQ-M09-058, OQ-M09-059) |
| ST-M09-F06-08 | Kiểm thử F06 (38 AC trừ nhóm xem file và NA-30 thật) | kiểm thử | ST-M09-F06-01 đến ST-M09-F06-06 | M | `07_nghiem-thu_F06.md` | Đợt 1. Nhiều AC dựng sẵn dữ liệu bằng ghi thẳng |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống và ví dụ số | Dải AC | Ghi chú |
|---|---|---|---|
| Tiền và làm tròn chia ngược | Total 1,155,000 thuế 10 cho 1,050,000 và 105,000; Total 1,134,000 thuế 8 cho 1,050,000 và 84,000; Total 1,146 thuế 8 cho 1,061 và 85; Total 100,000 thuế 8 (DC-04 ví dụ e) cho 92,593 và 7,407; tổng dòng bằng Σ `Total` giao dịch nguồn, không làm tròn lại (INV-23) | AC-M09-010, AC-M09-151, AC-M09-152, AC-M09-153 | Công thức dùng chung với MOD-08 (DC-04) nhưng MOD-09 chỉ chia theo thuế (D63) |
| Gộp dòng và trần | Đơn đoàn 3 phòng 4 đêm 12 giao dịch 1,050,000 thuế 10 gộp thành dòng "N phòng nhân M đêm"; vượt 100 dòng hoặc 20 đơn thì tách nhiều nháp | AC-M09-119, AC-M09-120 | OQ-M09-022 chờ kế toán thuế |
| Giảm giá toàn đơn và dòng âm | Giao dịch Ăn sáng 1,155,000 cùng hai dòng giảm -115,500 và -100,000; dữ liệu giữ dấu âm, bộ chuyển đổi gửi dòng chiết khấu chuyên dụng; TotalAmount 939,500 | AC-M09-155, AC-M09-156 | OQ-M09-033, OQ-M09-034, OQ-M09-039 |
| Khoá bill và đồng thời | Hai nháp cùng bill, hai phiên ký đồng thời thì đúng một Signed và đúng một dòng `IsLocked` true; ký đồng thời với XF-22 ghi điều chỉnh; Mở lại ngày đồng thời với ký (CF-30 lớn hơn 0) | AC-M09-040, AC-M09-042, AC-M09-061 | Đợt sau; cần kiểm thử song song thật, không giả lập tuần tự |
| Phát hành hai lần | Hai kế toán bấm Phát hành hoặc Ký và phát hành cùng lúc chỉ một cuộc gọi nhà cung cấp; gửi lại lệnh của người thành công | AC-M09-056, AC-M09-203 | Đợt sau; `IssueRequestId` GUID 32 ký tự chữ hoa |
| Ẩn danh hoá và gộp khách đồng thời | Lưu nháp có người mua là khách K cùng lúc MOD-03 ẩn danh hoá K; EV-24 che nháp, giữ hoá đơn Issued | AC-M09-128, AC-M09-030, AC-M09-125 | Khoá chia sẻ `Customer` (TX-15) |
| Người mua là đối tác | Thiếu mã số thuế hoặc địa chỉ thì chặn lưu; điền sẵn từ nhóm OTA; mã số thuế không đủ 10 hoặc 13 chữ số chỉ cảnh báo | AC-M09-224, AC-M09-255, AC-M09-117 | D88, D93 |
| Cổng và NA-30 | Đợt 1 luôn một dòng Đạt, hạn mỗi kiểm 15 giây, xem trước Đóng ngày không ghi nhật ký nhà cung cấp | AC-M09-143, AC-M09-148, AC-M09-226 | Phần thật đợt sau |
| Cách ly khách sạn | Gọi thẳng API với bản ghi của khách sạn khác bị từ chối; người mua khác khách sạn bị từ chối | AC-M09-108, AC-M09-109 | INV-05, INV-37 |

## 8. Điểm mở chặn việc cài và giả định tạm

| Mã | Nội dung ảnh hưởng | Mặc định đề xuất để cài | Ảnh hưởng story |
|---|---|---|---|
| OQ-M09-001, OQ-M09-041, OQ-M09-042, OQ-M09-043 | Tài liệu API của `MINVOICE`, `FAST`, `VIETTEL` cho huỷ, điều chỉnh, thay thế, tra cứu, mã lỗi | Khai các khả năng chưa xác nhận là không có (DC-21); đợt 1 không gọi mạng | ST-M09-F02-03, ST-M09-F02-05, ST-M09-F03-03, ST-M09-F03-04, ST-M09-F04-02 |
| OQ-M09-003 | Đơn vị `TaxRate` và mức thuế 0 chỉ ánh xạ một trong ba loại | Phần trăm; cho phép một ánh xạ cho mức 0 do kế toán chọn | ST-M09-F01-04, ST-M09-F05-01 |
| OQ-M09-002 | Thời điểm được lập hoá đơn, `LegalInvoiceDate` và cọc | Chỉ lập khi đơn hoàn tất (D35); `LegalInvoiceDate` ghi ở bước ký | ST-M09-F01-06, ST-M09-F02-02 |
| OQ-M09-022 | Gộp dòng đơn đoàn có hợp lệ với cơ quan thuế | Tuỳ chọn tắt mặc định (BR-M09-098) | ST-M09-F01-03 |
| OQ-M09-033, OQ-M09-034, OQ-M09-039 | Quy cách dòng chiết khấu theo từng nhà cung cấp | Dòng âm trong dữ liệu; bộ chuyển đổi dịch theo bảng khả năng mục 6 | ST-M09-F01-03, ST-M09-F02-03 |
| OQ-M09-040, OQ-M09-047 | `FAST` chỉ một thuế suất mỗi hoá đơn | Bộ kiểm trước ký chặn khi nháp có nhiều thuế suất; không tự tách (OQ-M09-047 mở) | ST-M09-F02-01 |
| OQ-M09-045, OQ-M09-054 | Ngày giờ phát hành khi gửi trễ; giờ `IssuedAt` tới giây | Mã chuẩn `NGAY_PHAT_HANH` cho từ chối vì ngày giờ; ghi `IssuedAt` theo phản hồi hoặc tra cứu | ST-M09-F02-03 |
| OQ-M09-061 | `MINVOICE` không xem trước nháp | Nút xem trước khoá kèm lý do; chưa làm xem nháp hai bước | ST-M09-F01-19 |
| OQ-M09-063, OQ-M09-064 | `PaymentMethod` chỉ hai giá trị; `BuyerIdType` chỉ hai loại | Giữ như đặc tả, người dùng chọn tay | ST-M09-F01-07, ST-M09-F01-11 |
| OQ-M09-065, OQ-M09-011 | Cận dưới `RetentionYears`; các con số mặc định 100 và 20 | Nhận 1 đến 50 như đặc tả, cảnh báo dưới 5 năm là đề xuất của kế hoạch | ST-M09-F04-04 |
| OQ-M09-068 | Payload nhật ký chứa khoá, mật khẩu, token nguyên văn (D90) | Ghi nguyên văn theo quyết định người dùng; truy cập chỉ qua mã `M09-F06-VIEW_PAYLOAD` | ST-M09-F06-03 |
| OQ-M09-055, OQ-M09-056, OQ-M09-057 | Nội dung và thời hạn giữ file xem hoá đơn; kích thước tối đa | 10 MB cố định trong mã (BR-M09-133); không lưu file | ST-M09-F06-07 |

Điểm thấy trong SRS khi lập kế hoạch (ghi để chủ SRS xem, không tự sửa):

| Điểm | Mô tả | Gợi ý |
|---|---|---|
| Thứ tự đợt của chủ cổng GATE-10 | MOD-09 là chủ GATE-10 và làm ở đợt 5, trong khi MOD-06, MOD-08 và MOD-03 (đợt 1 đến 3) phải đăng ký kiểm vào cổng này | Nền tảng cần sổ đăng ký cổng có sẵn từ đầu để module làm trước khai báo kiểm, hoặc ghi bước nối ở đợt 5 (EP-12); quyết định ở mức kiến trúc BMAD |
| Cắt AC đợt 1 phức tạp | Bảng "AC đợt 1 cần cắt vế ký" ở `00_index.md` có 51 dòng, nhiều AC dựng sẵn dữ liệu bằng ghi thẳng cơ sở dữ liệu | Kỹ sư kiểm thử cần bộ công cụ dựng dữ liệu kiểm thử cho hoá đơn Signed, Issued; tính vào ST-M09-F01-18 |
| Cột `Action` của log | `EInvoiceProviderLog.Action` có giá trị 7 và 8 (xem trước, xem hoá đơn) nhưng `05_du-lieu.md` không liệt kê đủ bảng giá trị 1 đến 6 | Lấy bảng giá trị ở `04_F02`, `04_F06` và `06_tich-hop.md` khi cài |

Phần chưa đọc: nội dung chi tiết từng BR của `04_F02` đến `04_F06` (chỉ đọc 150 ký tự đầu mỗi BR để dựng story), `07_nghiem-thu_F02.md`, `07_nghiem-thu_F03.md` (thuộc đợt sau), `09_truy-vet.md`, `10_kiem-tra.md`, và các mục 8 của hợp đồng ngoài các mã được trỏ.

## 9. Thứ tự cài đề xuất trong module

| Bước | Nội dung | Story hoặc nhóm | Điều kiện đầu vào |
|---|---|---|---|
| 1 | Tạo schema 11 bảng và chỉ mục (khung dữ liệu trọn bộ của D87) | ST-M09-F01-01, ST-M09-F04-01, ST-M09-F05-01 | MOD-02 có bảng `Hotel`; MOD-08, MOD-06 công bố VW-05, VW-22, VW-03, VW-04 |
| 2 | Ánh xạ mức thuế và sổ đăng ký bộ chuyển đổi (khai báo) | ST-M09-F05-02 đến ST-M09-F05-04, ST-M09-F04-02, ST-M09-F04-03, ST-M09-F04-04, ST-M09-F04-05 | Bước 1 |
| 3 | Hàm dựng dòng, gộp dòng, tổng thuế, số tiền bằng chữ | ST-M09-F01-02, ST-M09-F01-03, ST-M09-F01-04 | Bước 2 |
| 4 | Khung nhìn chọn bill, cổng GATE-10 và bộ kiểm dùng chung | ST-M09-F01-05, ST-M09-F01-06, ST-M09-F01-10 | MOD-06, MOD-08, MOD-03 đăng ký kiểm GATE-10 |
| 5 | Lệnh lưu, sửa, xoá nháp; lấy số giấy tờ | ST-M09-F01-07, ST-M09-F01-08, ST-M09-F01-09, ST-M09-F01-11 | Bước 3 và 4 |
| 6 | Bộ xử lý sự kiện và đăng ký cổng chạy dữ liệu nháp | ST-M09-F01-13, ST-M09-F01-14, ST-M09-F06-05 | Bước 5 |
| 7 | Khung nhìn danh sách, VW-12, nhật ký, bill khoá | ST-M09-F01-12, ST-M09-F06-01 đến ST-M09-F06-04 | Bước 1 |
| 8 | Giao diện đợt 1 | ST-M09-F01-15 đến ST-M09-F01-17, ST-M09-F06-06 | Bước 5 và 7 |
| 9 | Kiểm thử đợt 1 và đóng đợt 1 | ST-M09-F01-18, ST-M09-F04-07, ST-M09-F05-05, ST-M09-F06-08 | Bước 1 đến 8 |
| 10 | Nâng cấp ký: kiểm điều kiện, Ký, Phát hành, Ký và phát hành, EV-12 | ST-M09-F02-01 đến ST-M09-F02-06 | Bộ chuyển đổi gọi mạng; nhà cung cấp giả lập |
| 11 | NA-30 và GATE-06 thật, giao diện ký, kiểm thử F02 | ST-M09-F02-07 đến ST-M09-F02-09 | Bước 10 |
| 12 | Điều chỉnh, thay thế, huỷ và kiểm tra kết nối | ST-M09-F03-01 đến ST-M09-F03-06, ST-M09-F04-06 | Bước 10; bảng khả năng đã xác nhận |
| 13 | Xem trước nháp và xem hoá đơn đã phát hành | ST-M09-F01-19, ST-M09-F06-07 | Bước 10 |
