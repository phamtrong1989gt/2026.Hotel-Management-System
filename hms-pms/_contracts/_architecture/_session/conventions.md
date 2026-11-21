# Quy ước đã chốt — kiến trúc nghiệp vụ PMS (gom từ decisions.md)

> Tệp GOM để agent và phiên mới đọc ~5 KB thay vì tìm trong `decisions.md` (~150 KB). **Mỗi dòng dẫn mã quyết định** (xem hàng đầy đủ: `arch-session-tool get A-nn`). Mâu thuẫn thì `decisions.md` thắng. Đổi quy ước = thêm hàng `A-nn` mới ở `decisions.md` RỒI sửa dòng ở đây. Máy kiểm: `arch-session-tool check` (mã dẫn phải có thật; dòng không dẫn mã bị cảnh báo).
> Nhãn: ✅ dev chốt · ◐ AI đề xuất, chờ dev xác nhận.

## 1. Nguồn và phạm vi
- Bộ SRS ở `hms-pms/doc/` **đọc tại chỗ, không chép** vào `_architecture/`; tệp `03_luong-xuyen-module.md` (~680 KB) chỉ đọc theo mục (A-03, A-07). ✅
- SRS là nguồn nghiệp vụ chính; OQ còn mở chỉ ghi lại, đi tiếp bằng mặc định của SRS, **không chặn** thiết kế (A-06). Điểm chờ thuế / pháp chế / nhà cung cấp hoá đơn / Hotel Link / lõi: gắn `[CẦN XÁC NHẬN: …]` và nhãn ◐ (A-12). ✅
- Phạm vi: 15 module giai đoạn 1 (MOD-01…MOD-15); MOD-16 hoãn (A-05). Thứ tự đợt theo SRS (A-14). ✅

## 2. Mã hoá và quyền
- Chức năng `F-<số MOD>-<số Fnn>` giữ nguyên số của SRS; mỗi chức năng một tệp; quy tắc `R-…` ghi `BR-Mxx-nnn` ở cột Nguồn, **không chép nguyên văn** (A-13). ✅
- Mã trạng thái: danh sách phẳng cho cả hệ thống, **có tiền tố đối tượng** (`RR.…`) (A-17). Key = tạo hồ sơ hoặc đổi trạng thái; thao tác hàng loạt là thao tác con, không là key riêng (A-18). ✅
- Quyền đăng ký theo `Controller/Action` ở SSO; luồng phẳng = cấp mọi quyền cho một vai trò quản trị. Mã hành động SRS (`Mxx-Fnn-ĐỘNG_TỪ`) chỉ là cột **truy vết**, không là tên quyền (A-09). ✅
- Tác nhân của PMS và cách đặt mã vai trò: A-16. ✅

## 3. Khách sạn, lõi và liên module
- `HotelId`: client gửi mỗi request, backend lọc và **từ chối** bản ghi khách sạn khác; mọi bảng theo khách sạn có `HotelId int NOT NULL`, trừ MOD-01 (A-10, A-60). ✅
- Khách sạn ↔ `Department` của lõi: `Hotel.Code` = mã đơn vị, **nối bằng mã** (không khoá ngoại sang lõi); đơn vị tạo ở lõi trước, K77 chọn và kiểm; PMS không ghi lõi; giai đoạn 1 không ép phân quyền theo khách sạn (A-56, A-57). ✅
- Quốc tịch và đơn vị do SSO đồng bộ; PMS **không** có bảng `Nationality`, F-01-01 chỉ xem (A-58). Khách trong nước = quốc tịch có `IsMainCurrency` (A-15, đã thay A-11). ✅
- Sự kiện bất đồng bộ (EV) dùng **outbox dùng chung ở lõi** (dev làm); PMS không tự dựng `EventOutbox` / `EventInbox`, hai bảng này **chờ** (A-55, A-61). ✅
- Liên module giữ luật B3, trừ điểm hợp đồng VW, CMD, GATE, EV: interface do module tầng thấp công bố, gọi qua DI (A-08). ✅

## 4. Bảng và DDL
- Schema `dbo`; `Id int IDENTITY`; `Status bit`; **không khoá ngoại vật lý** (A-60). ✅
- Bốn cột kiểm toán AUD4: `CreatedDate datetime2 NOT NULL`, `CreatedUser int NOT NULL`, `UpdatedDate datetime2 NULL`, `UpdatedUser int NULL`; **dữ liệu nạp ghi `CreatedUser = 0`** (= Hệ thống) (A-59). ✅
- Chỉ mục duy nhất theo SRS là chỉ mục thường, **không lọc theo `Status`**; tên ràng buộc `PK_` `UX_` `IX_` `DF_` `CK_`; thêm `CHECK` "không rỗng, đã bỏ khoảng trắng" cho `Code`, `Name` (A-60). ✅
- Kiểu và độ dài lấy từ bảng Trường dữ liệu của SRS; chỗ SRS không nêu thì ghi ◐ + `[CẦN XÁC NHẬN]`, không đoán (A-60). ✅
- Dữ liệu khởi tạo nằm cuối tệp bảng; nâng cấp về sau là script riêng ở GĐ 6 (A-60). ✅
- **Tệp bảng độc lập nhau:** mỗi tệp chỉ ghi vào CHÍNH bảng của nó, kể cả seed; dòng `SeedLedger` nằm ở `SeedLedger.sql` (A-64). ◐
- Collation đề xuất `Vietnamese_100_CI_AS` (khớp BR-M01-004, BR-M01-050); CSDL thật phải dùng collation không phân biệt hoa thường — dev xác nhận (A-60). ◐
- Bảng nền tảng `CommandRequest`, `BatchOperation`, `BatchOperationItem`, `ContractVersion`: tên cột chốt thật khi một module dùng (A-61, A-63). ✅

## 5. Nhật ký, ngày và hiển thị
- Nhật ký đổi giá trị từng trường ghi vào `adm.Log` của lõi, **một dòng mỗi trường** ("trường: cũ → mới"), `DepartmentId` = khách sạn; không thêm bảng `AuditLog`, không sửa lõi (A-67). ✅
- Ngày hệ thống là **dữ liệu** (`TimeSystem`), không là trạng thái (A-26). ✅
- Nhãn sơ đồ phòng (trống, đang ở, đã đặt…) là quy tắc hiển thị, **không có mã trạng thái** (A-45). ✅

## 6. Mặc định ◐ của AI đang áp, chờ dev (chưa phải quyết định)
- Bộ quy ước chung C1–C15 và M1–M5 của đợt soát chéo (mã lỗi `NO_SYSTEM_DATE`, `CA_CHUA_MO`, `CA_CHO_DUYET`…; DC-12 đếm qua danh sách tham chiếu logic; ai là `CreatedUser` của dữ liệu do ứng dụng tạo; bộ điểm chung giao diện báo cáo MOD-15…): xem hàng Q-73 mục (1) và A-77. ◐
- Cột dữ liệu cá nhân chỉ ghi "Tên trường: đã đổi" vào nhật ký, bí mật nhà cung cấp không vào nhật ký: Q-62, Q-71, Q-72. ◐
- Giao diện của 127 tệp là **đề xuất** chờ dev duyệt (đợt 1 đã duyệt ở A-67; đợt 2 đến 5: Q-60…Q-71). ◐
