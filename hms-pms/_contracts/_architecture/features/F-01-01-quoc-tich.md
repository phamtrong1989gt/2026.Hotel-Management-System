---
id: F-01-01
name: Quốc tịch (chỉ xem)
module: SharedCatalog
module_no: 1
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4 §6, doc/modules/MOD-01_danh-muc-dung-chung/04_F01_quoc-tich.md, A-11, A-15, A-58, Q-50, A-65]
tables: []
enums: []
open: []
---

# F-01-01 — Quốc tịch (chỉ xem)

## Mục tiêu
Cho người dùng xem và tra cứu danh mục quốc tịch ngay trong PMS (mã, tên, đầu số điện thoại, mã tiền tệ, nội tệ) và là nguồn cho ô chọn quốc tịch ở module khác. **Không thêm, sửa, ngừng hay xoá ở PMS**: bảng `adm.Nationality` của lõi do SSO đồng bộ về (chế độ Linked) và bị SSO ghi đè (A-58).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, vai trò Quản trị viên (A-09, luồng phẳng D12).
- CSDL nghiệp vụ đã có bảng `adm.Nationality` (script `2026-11-20_adm-tables-for-app-db.sql`) và SSO đã đồng bộ danh mục quốc tịch về.
- Dev đã kiểm ở SSO rằng quốc tịch `VN` mang cờ nội tệ `IsMainCurrency` = 1 (việc của SSO, A-58 mục 4; quyết định "khách trong nước", A-15).

## Luồng chính
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) theo `Id` giảm dần, chỉ đọc từ `adm.Nationality`.
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.
3. Module khác (khách hàng ở MOD-03, khai báo lưu trú ở MOD-07…) đọc danh sách chọn quốc tịch qua khung nhìn dùng chung VW-10 (chỉ bản ghi `Status` true khi tạo mới).
4. Muốn thêm, sửa hoặc ngừng quốc tịch: làm ở SSO, PMS nhận lại sau lần đồng bộ kế tiếp (SSO → PMS, chu kỳ mặc định 5 phút).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-01-01-1 | PMS KHÔNG ghi bảng `adm.Nationality`: không có thao tác thêm, sửa, ngừng sử dụng hay xoá; mọi thay đổi làm ở SSO (SSO là chủ, bộ áp danh mục hệ thống ghi đè theo SCIM). | A-58, Q-50 |
| R-01-01-2 | PMS KHÔNG tạo bảng `Nationality` riêng, KHÔNG nạp dữ liệu khởi tạo quốc tịch, KHÔNG có dòng `Nationality` ở `SeedLedger`. | A-58 |
| R-01-01-3 | "Khách trong nước" = quốc tịch có cờ nội tệ `IsMainCurrency` = true, thay cho cột `IsDomestic` của SRS; PMS KHÔNG thêm cột `IsDomestic`. | A-11, A-15 |
| R-01-01-4 | Danh sách hiện: `Code`, `Name`, `PrefixPhone`, `Currency`, `Exchange`, nội tệ (`IsMainCurrency`), `Status`; `Exchange` giữ độ chính xác của lõi (số nguyên đồng) [CẦN XÁC NHẬN, A-58 mục 3]. | A-58, BR-M01-045 |
| R-01-01-5 | Bản ghi Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở module khác nhưng vẫn hiện đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M01-010 |
| R-01-01-6 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100; thứ tự mặc định `Id` giảm dần; danh sách chọn (VW-10) sắp theo `Name` tăng dần theo bảng so sánh tiếng Việt. | BR-M01-040, BR-M01-050 |
| R-01-01-7 | Bảng KHÔNG có `HotelId`; chức năng không yêu cầu chọn khách sạn. | BR-M01-015, A-10 |
| R-01-01-8 | Các quy tắc quản lý quốc tịch của SRS (tỷ giá bốn chữ số lẻ, cảnh báo đổi tỷ giá quá 20 phần trăm, chặn xoá khi giữ mã tiền tệ, 31 dòng khởi tạo) KHÔNG làm ở PMS. | A-58 mục 3, tệp luồng §6 |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa có quốc tịch nào (SSO chưa đồng bộ) | EMPTY_SYNC | Hiện "Chưa có quốc tịch — thêm ở SSO rồi đợi đồng bộ"; không có nút thêm |
| Gọi thẳng API thêm / sửa / xoá quốc tịch ở PMS | NOT_SUPPORTED | Từ chối, không ghi (không có endpoint ghi) |

## Phạm vi dữ liệu & quyền
- Quản trị viên xem mọi bản ghi; không lọc theo khách sạn.
- Quyền xem theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M01-F01-VIEW; M01-F01-ADD, -EDIT, -DELETE **không dùng** ở PMS.

## Tác động bảng
Bảng `adm.Nationality` là bảng lõi (chế độ Linked), KHÔNG nằm ở `sql-table/` nên không khai ở front matter `tables:` (cảnh báo "không khai bảng nào" của công cụ là có chủ đích).

| Bảng | Thao tác | Cột |
|---|---|---|
| `adm.Nationality` (lõi, đồng bộ từ SSO) | SELECT | `Id`, `Code`, `Name`, `PrefixPhone`, `Currency`, `Exchange`, `IsMainCurrency`, `Status`, `CreatedDate`, `UpdatedDate` |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`list` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`); cột lấy từ bảng Trường dữ liệu của SRS (`04_F01`) sau khi bỏ `IsDomestic` (A-15). **SRS không có mockup** nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** Một màn M1 Danh sách quốc tịch (`list`, chỉ đọc). Không có hộp thoại thêm / sửa, không có xoá. Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách quốc tịch.** Đầu trang: tiêu đề, nút `Lịch sử` (nhật ký của lõi), trợ giúp; **không có** nút Thêm mới. Một dải thông báo nhỏ dưới tiêu đề: "Quốc tịch do SSO quản lý — thêm, sửa ở SSO; PMS tự cập nhật sau mỗi lần đồng bộ." Hàng chip trạng thái *Tất cả · Sử dụng · Không sử dụng*. Lưới: STT · Mã · Tên · Đầu số điện thoại · Tiền tệ · Tỷ giá (VND) · Nội tệ (dấu ✓) · Trạng thái. Hàng tìm ở tiêu đề cột; sắp xếp mặc định `Id` giảm dần; phân trang 50 (tối đa 100). Rỗng: câu "Chưa có quốc tịch — thêm ở SSO rồi đợi đồng bộ", không có CTA thêm; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**Hình phác.**
```
 M1  Quốc tịch   [Lịch sử]  ⓘ Do SSO quản lý — thêm, sửa ở SSO
 Tất cả | Sử dụng | Ngừng sử dụng
 STT Mã  Tên         Đầu số  Tiền tệ  Tỷ giá   Nội tệ  Trạng thái
  1  VN  Việt Nam    +84     VND      1         ✓      Sử dụng
  2  US  Hoa Kỳ      +1                                  Sử dụng
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-01-01-1 | Chỉ xem, không có nút thêm / sửa; dải thông báo "do SSO quản lý" | Thêm liên kết "Mở SSO" nếu có địa chỉ SSO cấu hình sẵn: cần khoá cấu hình mới |
| UI-01-01-2 | Cột Tỷ giá hiện số nguyên đồng (độ chính xác của lõi) | Ẩn cột Tỷ giá, Tiền tệ nếu chưa dùng (MOD-16 giai đoạn 2 mới cần) |
| UI-01-01-3 | Tìm ở **tiêu đề cột** (Mã, Tên) thay "ô tìm nhanh" của SRS; không có Xuất / Nhập Excel (điểm chung C1, C3) | Như điểm chung ở `decisions.md` Q-56 |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- A-58 mục 3 `[CẦN XÁC NHẬN]`: độ chính xác `Exchange` (`decimal(15,0)`) chỉ ảnh hưởng đơn vị tiền nhỏ so với VND (KRW, JPY); chưa module giai đoạn 1 nào quy đổi (MOD-16 hoãn).
