---
id: F-12-06
name: Duyệt phiếu kiểm kê
module: Inventory
module_no: 12
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.8 §3, doc/modules/MOD-12_kho-toi-thieu/04_F06_duyet-phieu-kiem-ke.md, doc/modules/MOD-12_kho-toi-thieu/01_quy-tac-chung.md, doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md, doc/modules/MOD-12_kho-toi-thieu/07_nghiem-thu_F06.md, A-09, A-10, A-16, A-18, A-59, A-60, A-67, Q-33, Q-66, Q-67, OQ-M12-007, OQ-M12-018, OQ-M12-019, OQ-M12-023, XF-18, TX-13, SM-10, CF-21, DC-08, DC-14, ND-4]
tables:
  - sql-table/StockCount.sql | doc-ghi
  - sql-table/StockCountLine.sql | doc-ghi
  - sql-table/StockMovement.sql | doc-ghi
  - sql-table/StockSetting.sql | doc-ghi
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EStockCountStatus, EStockCountLineResult, EStockMovementType, EProcessLogAction]
open: []
---

# F-12-06 — Duyệt phiếu kiểm kê

## Mục tiêu
Cho người thứ hai (khác người lập và khác người gửi) duyệt hoặc từ chối phiếu kiểm kê có dòng lệch vượt ngưỡng CF-21, và cho quản lý đặt ngưỡng CF-21 của khách sạn. Duyệt thì hệ thống ghi các dòng `Adjustment` của phiếu vào sổ kho; từ chối thì không ghi gì.

Chức năng là chức năng của hai key ở luồng 8 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.8 và §3), tác nhân Quản lý (`QUAN_LY`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K63** | Duyệt phiếu kiểm kê (người thứ hai) | `ApproveStockCount` | `KK.ChoDuyet` → `KK.DaGhi` | `StockCount/Approve` |
| **K64** | Từ chối phiếu kiểm kê (người thứ hai) | `RejectStockCount` | `KK.ChoDuyet` → `KK.TuChoi` | `StockCount/Reject` |

`KK.DaGhi` và `KK.TuChoi` là trạng thái cuối: đếm lại thì lập phiếu mới ở F-12-04. Đặt ngưỡng CF-21 (`M12-F06-SETTING_EDIT`) và xem danh sách phiếu để duyệt (`M12-F06-VIEW`) không đổi trạng thái phiếu nên không là key. Phiếu đi vào `KK.ChoDuyet` từ K61 (F-12-04).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đang mở thuộc tập khách sạn được gán, chọn rồi không đổi (A-10, D13); giai đoạn 1 luồng phẳng, vai trò quản trị có mọi quyền (A-09, D12).
- Duyệt và Từ chối: có phiếu `KK.ChoDuyet` (chỉ có khi CF-21 đã đặt lúc gửi, BR-M12-053); người dùng KHÁC người lập (`StockCount.CreatedUser`) và KHÁC người gửi (`SubmittedUser`) của phiếu đó.
- Duyệt: khách sạn đã có ngày hệ thống (MOD-11, VW-01) và phiếu có `CountDate` không nhỏ hơn ngày hệ thống (BR-M12-016, BR-M12-077). Từ chối phiếu qua ngày vẫn được.
- Đặt ngưỡng: người dùng có quyền đặt ngưỡng (mã `M12-F06-SETTING_EDIT` mặc định `deny`, core cấu hình, D12).
- Bảng đã có ở `sql-table/` (Q-66). Chức năng không phát sự kiện nào (không đụng `EventOutbox`).

## Luồng chính
**Xem danh sách phiếu để duyệt** (M12-F06-VIEW)
1. [dev duyệt 2026-12-14] (L1) Không còn danh sách duyệt riêng: người dùng mở danh sách phiếu kiểm kê (F-12-04 M1) rồi chọn chip "Chờ duyệt", hoặc theo liên kết `stock-count/approve` (chuyển hướng về danh sách lọc "Chờ duyệt"; có `?id=` thì mở đúng phiếu). Đầu danh sách hiện ngưỡng CF-21 hiện tại hoặc "Chưa dùng ngưỡng duyệt" khi chưa đặt.
2. [dev duyệt 2026-12-14] (L2, L9) Người dùng mở một phiếu không phải Nháp (nút "Duyệt" khi có quyền Duyệt hoặc Từ chối trên phiếu Chờ duyệt, còn lại "Xem"): màn xem hiện đầu phiếu, tóm tắt "số dòng · dòng lệch · dòng vượt ngưỡng" và từng dòng theo trạng thái phiếu (xem Giao diện); dòng có tồn hiện tại khác tồn lúc bắt đầu đếm có cảnh báo vàng.

**Duyệt — key K63 `ApproveStockCount` (`KK.ChoDuyet` → `KK.DaGhi`)** (M12-F06-APPROVE)
1. Khi mở phiếu, giao diện đọc ngày hệ thống làm `ExpectedDate`, đọc Trạng thái và `UpdatedDate` làm `ExpectedStatus`, `ExpectedUpdatedDate`, và tính tồn hiện tại của từng dòng cần ghi (LF-M12-02). Nút Duyệt và Từ chối khoá nếu người dùng là người lập hoặc người gửi; nút Duyệt khoá nếu `CountDate` nhỏ hơn ngày hệ thống hoặc khách sạn chưa có ngày hệ thống.
2. Người dùng bấm Duyệt: hộp mở, giao diện sinh MỘT `RequestId` cho ý định này, giữ khi bấm lại hoặc tải lại; nhập Ghi chú duyệt (bắt buộc, 1 đến 500 ký tự); nút Xác nhận duyệt chỉ khoá khi đang xử lý; ghi chú trống hoặc quá dài thì bấm hiện lỗi dưới ô và nhảy tới ô, không ghi.
3. Lệnh Duyệt mang `RequestId`, `ExpectedDate`, `ExpectedStatus`, `ExpectedUpdatedDate` và `ExpectedStock` của các dòng cần ghi đã hiện ở màn (bằng tồn hiện tại đã hiện; dòng chưa hiện ở trang chưa mở dùng `ExpectedStock` đã lưu).
4. Giao dịch của lệnh (TX-13): lấy khoá chia sẻ `TimeSystem` và đọc lại ngày hệ thống, rồi khoá `StockCount` độc quyền; so trạng thái và `UpdatedDate`; kiểm phiếu còn Chờ duyệt, người dùng khác người lập và khác người gửi, `CountDate` không nhỏ hơn ngày hệ thống. Commit giao dịch này.
5. Ghi từng sản phẩm (cùng cách với Ghi phiếu ở F-12-04), mỗi sản phẩm một giao dịch TX-13 theo `ProductId` tăng dần: khoá `Product`, tính tồn S, so với `ExpectedStock`; khác nhau thì dòng Tồn đã đổi, không ghi; lệch bằng 0 thì Khớp; lệch khác 0 thì ghi MỘT dòng `Adjustment` do người duyệt (`CreatedUser`); sản phẩm không còn theo dõi kho thì dòng Bỏ qua.
6. Sau dòng cuối hệ thống tính trạng thái phiếu: có ít nhất một dòng và mọi dòng Đã ghi, Khớp hoặc Bỏ qua thì phiếu sang `KK.DaGhi` và ghi `ResolvedUser`, `ResolvedDate`, `ResolveNote`; còn dòng Tồn đã đổi hoặc Chưa ghi thì phiếu giữ `KK.ChoDuyet`. Lõi ghi nhật ký (`ApproveStockCount`), hiện bảng kết quả từng dòng; còn dòng Tồn đã đổi thì người duyệt xem lại rồi bấm Duyệt tiếp trong cùng ngày.

**Từ chối — key K64 `RejectStockCount` (`KK.ChoDuyet` → `KK.TuChoi`)** (M12-F06-REJECT)
1. Người dùng bấm Từ chối: hộp mở, giao diện sinh MỘT `RequestId`; nhập Lý do từ chối (bắt buộc, 1 đến 500 ký tự); nút Xác nhận từ chối chỉ khoá khi đang xử lý; lý do trống hoặc quá dài thì bấm hiện lỗi dưới ô và nhảy tới ô, không ghi.
2. Lệnh mang `RequestId`, `ExpectedDate`, `ExpectedStatus` (Chờ duyệt), `ExpectedUpdatedDate`; giao dịch lấy khoá chia sẻ `TimeSystem`, khoá `StockCount` độc quyền, so trạng thái và `UpdatedDate`, kiểm người dùng khác người lập và người gửi.
3. Hợp lệ: phiếu sang `KK.TuChoi` trong cùng giao dịch, ghi `ResolvedUser`, `ResolvedDate`, `ResolveNote`; KHÔNG ghi `StockMovement`; dòng đã ghi trước đó (nếu có, do duyệt dở dang) giữ nguyên; lõi ghi nhật ký (`RejectStockCount`).

**Đặt ngưỡng CF-21** (M12-F06-SETTING_EDIT; không là key)
1. Người dùng bấm Đặt ngưỡng: hộp mở, giao diện sinh MỘT `RequestId`; bật công tắc Dùng ngưỡng và nhập Ngưỡng duyệt (số nguyên đồng), hoặc tắt công tắc để bỏ ngưỡng; bấm Lưu ngưỡng (chỉ khoá khi đang xử lý; giá trị sai thì bấm hiện lỗi dưới ô và nhảy tới ô, không ghi).
2. Máy chủ kiểm, ghi một dòng `StockSetting` của khách sạn (tạo dòng nếu chưa có) trong một giao dịch; lõi ghi nhật ký giá trị trước và sau; phiếu đã gửi không đổi.
3. Nếu giá trị lưu khác trống: hiện thông báo nhắc cần ít nhất người thứ hai có mã Duyệt (chỉ nhắc, không chặn).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-12-06-1 | Mọi thao tác chỉ xử lý khách sạn đang mở; `HotelId` của phiếu, của dòng, của sản phẩm, của kho và của lệnh phải bằng nhau; máy chủ từ chối khi sai (kể cả gọi thẳng API) và không ghi gì. | BR-M12-001, A-10 |
| R-12-06-2 | Chức năng thuộc hai key: K63 `ApproveStockCount` (`KK.ChoDuyet` → `KK.DaGhi`) và K64 `RejectStockCount` (`KK.ChoDuyet` → `KK.TuChoi`); mỗi key ghi nhật ký với đúng hành động đó. Xem danh sách phiếu và đặt ngưỡng CF-21 không là key (không đổi trạng thái phiếu). | 16_NEW_BusinessFlow §3, A-18 |
| R-12-06-3 | Chỉ phiếu `KK.ChoDuyet` được Duyệt hoặc Từ chối. Phiếu đã đổi trạng thái hoặc đã được sửa từ lúc người dùng mở thì `ERR-STATE`. Đã ghi và Từ chối là trạng thái cuối, KHÔNG chuyển lại. | BR-M12-059, BR-M12-073, SM-10 |
| R-12-06-4 | Người duyệt hoặc từ chối PHẢI khác người lập (`CreatedUser`) và khác người gửi (`SubmittedUser`) (người thứ hai). Trùng người lập thì chặn "Người duyệt phải khác người lập phiếu."; trùng người gửi (và khác người lập) thì chặn "Người duyệt phải khác người gửi phiếu."; vừa là người lập vừa là người gửi thì dùng câu của người lập. Nút Duyệt và Từ chối khoá trên phiếu của chính người dùng; máy chủ kiểm lại, kể cả khi gọi thẳng API. Luật này do máy chủ kiểm, KHÔNG đặt ở DB. | BR-M12-059, StockCount.sql |
| R-12-06-5 | Phiếu `KK.ChoDuyet` chỉ sinh khi CF-21 đã đặt lúc gửi (BR-M12-053); CF-21 bị bỏ trống sau đó KHÔNG làm mất phiếu đang chờ. | BR-M12-059, BR-M12-062 |
| R-12-06-6 | Khách sạn chưa có người thứ hai (chỉ một người có mã Duyệt, hoặc người đó là người lập hoặc người gửi): MOD-12 KHÔNG thêm đường rút phiếu; nút Duyệt và Từ chối khoá và hiện "Phiếu này chờ người khác duyệt (khác người lập và người gửi). Khách sạn chưa có người thứ hai có mã Duyệt thì nhờ quản trị cấp mã Duyệt cho người thứ hai." [dev duyệt 2026-12-14]; phiếu kẹt vẫn bị NA-27 báo mỗi lần Đóng ngày (F-12-05, mức Cảnh báo, không chặn) tới khi người thứ hai Duyệt hoặc Từ chối. Khách sạn một người dùng để CF-21 trống để không phiếu nào sang Chờ duyệt. | BR-M12-078, BR-M12-059, OQ-M12-018, ND-4 |
| R-12-06-7 | Duyệt kèm Ghi chú duyệt BẮT BUỘC, 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối (`StockCount.ResolveNote`); thiếu thì khoá nút Xác nhận duyệt và hiện "Vui lòng nhập ghi chú."; quá 500 ký tự thì khoá nút và hiện "Ghi chú tối đa 500 ký tự." | BR-M12-060 |
| R-12-06-8 | Duyệt chỉ áp cho phiếu `KK.ChoDuyet` có `CountDate` không nhỏ hơn ngày hệ thống (VW-01, đọc trong giao dịch của lệnh sau khi kiểm `ExpectedDate`) và khi khách sạn đã có ngày hệ thống. Phiếu có `CountDate` nhỏ hơn: nút Duyệt khoá và lệnh Duyệt gọi thẳng bị từ chối "Phiếu kiểm kê lập ngày [CountDate] đã quá ngày; Từ chối phiếu rồi lập phiếu mới.", không ghi gì, kể cả khi phiếu đã Duyệt dở dang. MOD-12 không đặt thêm trạng thái nào cho phiếu qua ngày. | BR-M12-077, BR-M12-016, SM-10, OQ-M12-012 (đã đóng) |
| R-12-06-9 | Phiếu qua ngày: Từ chối vẫn được; dòng `Adjustment` đã ghi trong lần Duyệt dở dang giữ nguyên vì sổ chỉ ghi thêm; dòng hướng dẫn cho mọi người xem phiếu đổi thành "Phiếu đã quá ngày [CountDate]: không duyệt được; người thứ hai Từ chối rồi lập phiếu mới."; người lập lập phiếu mới để đếm lại phần còn lại. | BR-M12-077, BR-M12-078, BR-M12-002 |
| R-12-06-10 | Màn duyệt hiện cho từng dòng cần ghi: tồn lúc bắt đầu đếm (`ExpectedStock`), tồn hiện tại (tồn của kho của phiếu tính tại ngày hệ thống lúc mở phiếu, có thể âm), số đếm, Lệch hiện tại (số đếm trừ tồn hiện tại), Giá trị lệch hiện tại (giá trị tuyệt đối của Lệch hiện tại nhân `UnitPrice`, làm tròn nửa lên về đồng) — tính ra, không lưu; dòng có hai tồn khác nhau có cảnh báo vàng. Người duyệt duyệt cả phiếu, KHÔNG duyệt từng dòng, và không sửa số đếm, không thêm hay bỏ dòng, không xoá (phiếu không phải Nháp). | BR-M12-060, BR-M12-050 |
| R-12-06-11 | Lệnh Duyệt mang `ExpectedStock` chỉ của các dòng cần ghi đã hiện ở màn (giá trị là tồn hiện tại đã hiện); dòng chưa hiện (ở trang chưa mở) không có trong lệnh và dùng `StockCountLine.ExpectedStock` đã lưu; nếu tồn lúc ghi của dòng đó khác giá trị đã lưu thì dòng thành Tồn đã đổi và không được ghi (an toàn). Duyệt KHÔNG đổi `StockCountLine.ExpectedStock` và KHÔNG đổi `UnitPrice`. Dòng đã Đã ghi hoặc Khớp bị bỏ qua dù lệnh mang `ExpectedStock` cũ. | BR-M12-060, BR-M12-074, BR-M12-081 |
| R-12-06-12 | Duyệt chạy ghi từng sản phẩm theo LF-M12-09: MỖI sản phẩm một giao dịch TX-13, theo `ProductId` tăng dần, trong giao dịch lấy khoá chia sẻ `TimeSystem`, khoá `StockCount` độc quyền, khoá `Product` độc quyền (đúng thứ tự khoá), đọc lại Kết quả dòng dưới hai khoá và bỏ qua dòng đã Đã ghi, Khớp hoặc Bỏ qua do lệnh khác ghi. Dòng có lệch khác 0 sinh đúng MỘT dòng `Adjustment`: `Type` 2, `Quantity` là Lệch có dấu (số đếm trừ tồn lúc ghi), `WarehouseId` là kho của phiếu (kể cả kho đã Ngừng sử dụng), `Date` là ngày hệ thống lúc Duyệt (không phải `CountDate`), `ReferenceTransactionItemId` trống, `Note` theo "Phiếu kiểm kê [số phiếu]. [ghi chú dòng nếu có, nếu không thì lý do kiểm kê]", `CreatedUser` là NGƯỜI DUYỆT. Dòng lệch bằng 0 là Khớp, không ghi. | BR-M12-035, BR-M12-054, BR-M12-032, BR-M12-011 |
| R-12-06-13 | Dòng có tồn đổi giữa lúc người duyệt xem và lúc ghi KHÔNG được ghi (Kết quả Tồn đã đổi, `StockAtPosting` là tồn lúc ghi, `ResultMessage` thông điệp `ERR-STATE`); người duyệt xem lại rồi bấm Duyệt tiếp trong cùng ngày; sang ngày sau chỉ còn Từ chối (R-12-06-8). Dòng có giá trị tuyệt đối của Lệch lớn hơn 9,999,999.999 giữ Chưa ghi với "Lệch vượt giới hạn một dòng kho." và không chặn các dòng khác; người dùng đưa Lệch về trong giới hạn bằng Nhập kho (F-12-03) rồi Duyệt tiếp, hoặc Từ chối. | BR-M12-060, BR-M12-054, BR-M12-076 |
| R-12-06-14 | Dòng của sản phẩm bị MOD-02 tắt theo dõi kho sau lúc gửi duyệt KHÔNG được ghi và KHÔNG chặn phiếu: dòng nhận Kết quả Bỏ qua, `ResultMessage` "Sản phẩm không còn theo dõi kho; dòng này được bỏ qua.", không ghi `StockMovement`, tính như Khớp khi xét trạng thái phiếu và KHÔNG xử lý lại dù MOD-02 bật lại cờ. | BR-M12-060, BR-M12-054, BR-M12-055, OQ-M12-026 (đã đóng) |
| R-12-06-15 | Kết cục của K63: mọi dòng Đã ghi, Khớp hoặc Bỏ qua (phiếu có ít nhất một dòng) thì phiếu sang `KK.DaGhi` và ghi `ResolvedUser`, `ResolvedDate`, `ResolveNote`; còn dòng Tồn đã đổi hoặc Chưa ghi thì phiếu giữ `KK.ChoDuyet` (kết cục thứ hai, không có hàng riêng ở §3; xem Còn mở). Phiếu không còn dòng cần ghi (mạng đứt trước bước tính trạng thái) thì Duyệt chỉ tính trạng thái phiếu, không ghi `StockMovement`. | BR-M12-060, BR-M12-055 |
| R-12-06-16 | Hai người Duyệt cùng lúc: mỗi sản phẩm vẫn chỉ có tối đa MỘT dòng `Adjustment` (dòng đã ghi bị bỏ qua), và lệnh đến sau nhận `ERR-STATE`. Hai lệnh khác `RequestId` trên cùng phiếu không ghi đè nhau. | BR-M12-060, BR-M12-073 |
| R-12-06-17 | Từ chối kèm Lý do từ chối BẮT BUỘC, 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối; thiếu thì khoá nút Xác nhận từ chối và hiện "Vui lòng nhập lý do từ chối."; quá 500 ký tự thì "Ghi chú tối đa 500 ký tự." và khoá nút. `StockCount.ResolveNote` dùng chung cho Ghi chú duyệt và Lý do từ chối. | BR-M12-061, StockCount.sql |
| R-12-06-18 | Từ chối đưa phiếu sang `KK.TuChoi`, ghi `ResolvedUser`, `ResolvedDate`, `ResolveNote`; KHÔNG ghi `StockMovement` nào; dòng đã ghi trước đó (nếu có) giữ nguyên vì sổ chỉ ghi thêm. Từ chối là trạng thái cuối: người lập lập phiếu mới nếu cần đếm lại. | BR-M12-061, BR-M12-002, OQ-M12-012 (đã đóng) |
| R-12-06-19 | Từ chối chạy dạng so sánh-rồi-ghi: lệnh mang `ExpectedStatus` Chờ duyệt và `ExpectedUpdatedDate`. Duyệt dở dang đã đổi `UpdatedDate` thì lệnh Từ chối nhận `ERR-STATE` và người dùng tải lại phiếu để thấy các dòng đã ghi rồi mới Từ chối; Từ chối đã commit thì lệnh Duyệt chạy sau nhận `ERR-STATE` và bước tính trạng thái KHÔNG chuyển phiếu về Đã ghi. | BR-M12-061, BR-M12-073 |
| R-12-06-20 | Mọi lệnh đổi phiếu mang `ExpectedStatus` và `ExpectedUpdatedDate`; dưới khoá `StockCount` mà lệch thì `ERR-STATE` "Phiếu kiểm kê [số phiếu] đã đổi từ lúc bạn mở (trạng thái hiện tại: [trạng thái]); tải lại phiếu rồi làm lại." và không ghi gì. Mỗi lần ghi vào phiếu hoặc một dòng đặt `UpdatedDate`, `UpdatedUser` của phiếu và `UpdatedDate` mới PHẢI lớn hơn giá trị cũ; lệnh nhiều giao dịch (Duyệt) so cả hai ở giao dịch đầu phiếu, giao dịch từng sản phẩm chỉ so Trạng thái. | BR-M12-073, SM-10 |
| R-12-06-21 | Lệnh Duyệt và Từ chối mang `ExpectedDate`: thiếu hoặc sai kiểu thì `ERR-INPUT` "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; khác ngày hệ thống hiện tại thì `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; chờ khoá `TimeSystem` quá CF-31 giây cộng 5 giây (`Hotel.GateRunTimeoutSeconds`, trống tính 60) thì `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút". Cả ba không ghi gì và KHÔNG lưu theo `RequestId`; Duyệt nhiều giao dịch dừng lệnh, dòng chưa chạy giữ nguyên Kết quả. | BR-M12-011, BR-M12-012 |
| R-12-06-22 | `RequestId` của Duyệt, Từ chối và đặt ngưỡng sinh MỘT lần khi mở hộp tương ứng, giữ khi bấm lại hoặc tải lại; chỉ sinh mới sau kết quả Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedDate`, `ExpectedStatus` hay lấy khoá; chỉ lưu Thành công và `ERR-STATE` ở `CommandRequest` (Duyệt: kết quả lưu là bảng kết quả từng dòng); gửi lại cùng cặp trả kết quả cũ, không ghi lần hai. Duyệt bị mất kết nối giữa chừng được chạy tiếp từ đầu, dòng đã xong bị bỏ qua. | BR-M12-012, DC-08 |
| R-12-06-23 | Duyệt và Từ chối là hành động nhạy cảm: lý do bắt buộc (ghi chú duyệt, lý do từ chối); nhật ký ghi trước và sau (trạng thái phiếu trước và sau và, với mỗi dòng đã ghi, tồn trước, số đếm, lệch, tồn sau, mã dòng `StockMovement`), không xoá, không che. Mã hành động `M12-F06-APPROVE`, `M12-F06-REJECT`, `M12-F06-SETTING_EDIT` khai `default: deny` ở core. | BR-M12-056, D32, D12 |
| R-12-06-24 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch với dữ liệu nghiệp vụ, MỘT dòng mỗi trường đổi (`Status`, `ResolvedUser`, `ResolveNote`, `CountApprovalThreshold`…): `Action` = "trường: cũ → mới", `ObjectType` / `ObjectId` là chức năng / số phiếu (hoặc khách sạn với ngưỡng), `DepartmentId` là khách sạn; hành động quy trình `ApproveStockCount`, `RejectStockCount` theo R-12-06-2. Không có bảng `AuditLog`. Đổi ngưỡng ghi giá trị trước và sau. | A-67, BR-M12-009, BR-M12-062 |
| R-12-06-25 | Chức năng không đọc và không ghi cột cá nhân nào của `Customer` (`FullName`, `IdentificationCard`, `Birthday`, `Phone`, `Email`, `Address`, `Note`) hay bản chép của chúng; nhật ký chỉ ghi mã người dùng của lõi và nội dung nghiệp vụ kho (ghi chú duyệt, lý do từ chối, số liệu tồn). Người dùng không nhập thông tin khách vào ghi chú. | Q-62, A-67 [AI đề xuất] |
| R-12-06-26 | CF-21 (ngưỡng giá trị lệch kiểm kê cần duyệt) là cấu hình theo khách sạn, lưu ở `StockSetting.CountApprovalThreshold`, MỘT dòng mỗi khách sạn (chỉ mục duy nhất `UX_StockSetting_HotelId`), đặt bằng `M12-F06-SETTING_EDIT`. Chưa có dòng hoặc cột trống là không có ngưỡng, không phiếu nào cần duyệt (CR-07); MOD-12 KHÔNG đặt giá trị mặc định. Công tắc Dùng ngưỡng tắt thì lưu cột trống. | BR-M12-062, CR-07 |
| R-12-06-27 | `CountApprovalThreshold` khi có là số nguyên đồng từ 0 trở lên, tối đa 13 chữ số (DC-11); bằng 0 nghĩa là mọi dòng có Lệch khác 0 làm phiếu cần duyệt, kể cả sản phẩm `Product.Price` 0; khi lớn hơn 0 thì sản phẩm `Price` 0 không bao giờ vượt. Âm hoặc có phần thập phân thì khoá Lưu ngưỡng và hiện "Ngưỡng duyệt phải là số nguyên từ 0 trở lên."; quá 13 chữ số thì khoá và hiện "Ngưỡng duyệt tối đa 13 chữ số."; ràng buộc `CK_StockSetting_Threshold` là lưới an toàn ở CSDL. | BR-M12-062, BR-M12-053, StockSetting.sql |
| R-12-06-28 | Việc cần duyệt dựa vào ngưỡng tại lúc gửi, lưu ở `StockCount.ThresholdAtSubmit`: đổi CF-21 sau lúc gửi KHÔNG làm đổi, huỷ hay duyệt tự động phiếu đang chờ. CF-21 so từng dòng của phiếu, không có ngưỡng tổng giá trị lệch cả phiếu. | BR-M12-062, CR-09, OQ-M12-019 |
| R-12-06-29 | Sau khi lưu thành công một ngưỡng khác trống (đặt mới hoặc đổi giá trị), hệ thống hiện thông báo "Cần có ít nhất người thứ hai, khác người lập và người gửi phiếu, được cấp mã Duyệt; chưa có thì phiếu vượt ngưỡng sẽ kẹt ở Chờ duyệt và bị nhắc mỗi lần Đóng ngày." [dev duyệt 2026-12-14] Thông báo chỉ nhắc: không chặn lưu, không hỏi xác nhận, không đổi giá trị mặc định (CF-21 trống) và không đọc danh sách người dùng của core. | BR-M12-062 |
| R-12-06-30 | Đặt ngưỡng là một lệnh ghi một dòng `StockSetting` trong một giao dịch, mang `RequestId`; chưa có dòng thì tạo (`CreatedDate`, `CreatedUser`), có rồi thì điền `UpdatedDate`, `UpdatedUser` của người đổi; phiếu đã gửi không đổi. | BR-M12-062, BR-M12-012 |
| R-12-06-31 | [dev duyệt 2026-12-14] (L1) Không còn danh sách duyệt riêng: phiếu chờ duyệt xem ở danh sách phiếu kiểm kê chung (F-12-04 M1, chip "Chờ duyệt", thứ tự `CreatedDate` giảm dần, R-12-04-44); ngưỡng CF-21 và nút `Đặt ngưỡng` ở đầu danh sách chung; đường dẫn `stock-count/approve` giữ làm chuyển hướng (liên kết NA-27 và màn tồn kho): không có `?id=` thì về danh sách lọc "Chờ duyệt", có `?id=` thì không lọc trạng thái, mở đúng hộp theo trạng thái thật của phiếu. (Trước 2026-12-14: danh sách riêng mặc định Chờ duyệt, `SubmittedDate` tăng dần.) | BR-M12-063, DC-14, OQ-M12-007 |
| R-12-06-32 | Phiếu qua ngày không có người duyệt được còn hiện ở danh sách Chờ duyệt (và bị NA-27 báo ở Đóng ngày) cho tới khi người thứ hai Từ chối; MOD-12 không tự đóng phiếu treo (SM-10 chỉ có hai đường ra từ Chờ duyệt: Duyệt, Từ chối). Việc cho phiếu qua ngày Lấy lại tồn hay chặn gửi duyệt qua ngày là điểm mở. | BR-M12-077, BR-M12-067, OQ-M12-023 |
| R-12-06-33 | Phiếu ở màn duyệt chỉ để xem trước khi quyết: KHÔNG có Lưu nháp, Thêm dòng, Bỏ dòng, Lấy lại tồn, Xoá ở chức năng này (chỉ ở F-12-04 trên phiếu Nháp). Người lập muốn rút phiếu Chờ duyệt không có đường nào (R-12-06-6). | BR-M12-050, BR-M12-078 |
| R-12-06-34 | `ResolvedDate`, `SubmittedDate` ghi theo giờ Việt Nam UTC+7 (không có cột múi giờ); so sánh theo ngày dùng ngày hệ thống, không dùng ngày đồng hồ. `StockCount` có bốn cột kiểm toán (`CreatedUser` 0 là Hệ thống, A-59); `StockSetting` có `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser`. | BR-M12-007, BR-M12-008, A-59 |
| R-12-06-35 | Duyệt ghi `Adjustment` đưa tồn của kho về số đếm (không âm) nên không làm tồn nhỏ hơn 0 và không phát EV-13; chức năng không chặn vì tồn âm của kho khác. | BR-M12-013, BR-M12-014 |
| R-12-06-36 | [dev duyệt 2026-12-14] (L4) Màn xem lọc dòng ở máy chủ, phân trang đúng, theo `Key`, "Có lệch" (`HasDifference`) và "Vượt ngưỡng" (`OverThreshold`). "Có lệch" là lệch ĐANG HIỆN ở cột của màn xem khác 0: phiếu Đã ghi là Lệch đã ghi; Từ chối là số đếm trừ `ExpectedStock`; Chờ duyệt là số đếm trừ tồn hiện tại (chỉ dòng cần ghi). "Vượt ngưỡng" là đúng cờ vượt ngưỡng mà dòng đang trả (ngưỡng lúc gửi). Số dòng lệch và số dòng vượt ngưỡng ở câu tóm tắt và ở chip tính bằng đúng điều kiện của bộ lọc. Phiếu Nháp không trả hai số này, và hai bộ lọc không bao giờ khớp dòng đang ẩn tồn (đếm mù, DEV CHỐT 1 / A-132). Đếm / Duyệt ở màn vẫn gửi tồn của mọi dòng đã hiện kể cả khi đang lọc (R-12-06-11). | BR-M12-060, R-12-04-44 |

## Ngoại lệ & mã lỗi
Mã `ERR-*` theo hợp đồng liên module; tên mã còn lại là gợi ý [AI đề xuất], chốt ở GĐ 6. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Người dùng là người lập phiếu | APPROVER_IS_CREATOR | "Người duyệt phải khác người lập phiếu."; không ghi; nút Duyệt, Từ chối khoá |
| Người dùng là người gửi phiếu (và khác người lập) | APPROVER_IS_SUBMITTER | "Người duyệt phải khác người gửi phiếu."; không ghi |
| Khách sạn chưa có người thứ hai | (hướng dẫn) | Nút khoá kèm dòng "Phiếu này chờ người khác duyệt (khác người lập và người gửi). Khách sạn chưa có người thứ hai có mã Duyệt thì nhờ quản trị cấp mã Duyệt cho người thứ hai." |
| Ghi chú duyệt thiếu | REQUIRED | "Vui lòng nhập ghi chú."; khoá Xác nhận duyệt |
| Lý do từ chối thiếu | REQUIRED | "Vui lòng nhập lý do từ chối."; khoá Xác nhận từ chối |
| Ghi chú hoặc lý do quá 500 ký tự | LENGTH | "Ghi chú tối đa 500 ký tự."; khoá nút xác nhận |
| Duyệt phiếu có `CountDate` nhỏ hơn ngày hệ thống | APPROVE_AFTER_DAY | "Phiếu kiểm kê lập ngày [CountDate] đã quá ngày; Từ chối phiếu rồi lập phiếu mới."; không ghi gì; nút Duyệt khoá |
| Phiếu đã đổi trạng thái hoặc `UpdatedDate` đã đổi từ lúc mở | ERR-STATE | "Phiếu kiểm kê [số phiếu] đã đổi từ lúc bạn mở (trạng thái hiện tại: [trạng thái]); tải lại phiếu rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Phiếu không còn Chờ duyệt (đã Đã ghi hoặc Từ chối) | ERR-STATE | Như trên; Đã ghi và Từ chối không chuyển lại |
| Tồn lúc ghi khác `ExpectedStock` của dòng | ERR-STATE (kết quả dòng) | Dòng Tồn đã đổi, không ghi; phiếu giữ Chờ duyệt; người duyệt xem lại rồi Duyệt tiếp |
| Lệch vượt 9,999,999.999 | QUANTITY_LIMIT | "Lệch vượt giới hạn một dòng kho."; dòng giữ Chưa ghi; phiếu giữ Chờ duyệt |
| Sản phẩm không còn theo dõi kho lúc ghi | (kết quả dòng) | Dòng Bỏ qua: "Sản phẩm không còn theo dõi kho; dòng này được bỏ qua." |
| Ngưỡng âm hoặc có phần thập phân | THRESHOLD_INVALID | "Ngưỡng duyệt phải là số nguyên từ 0 trở lên."; khoá Lưu ngưỡng |
| Ngưỡng quá 13 chữ số | THRESHOLD_LENGTH | "Ngưỡng duyệt tối đa 13 chữ số."; khoá Lưu ngưỡng |
| Ngày hệ thống đổi giữa lúc mở phiếu và lúc ghi | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; không lưu theo `RequestId` |
| `ExpectedDate` thiếu hoặc không hợp lệ | ERR-INPUT | "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; không ghi, không lưu |
| Chờ khoá `TimeSystem` quá CF-31 giây cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp; không lưu theo `RequestId` |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá Duyệt; xem danh sách vẫn được |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai |
| Phiếu thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi |
| Phiếu không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Quản lý thấy phiếu của khách sạn đang mở; không thấy phiếu của khách sạn khác (A-10, D13); giai đoạn 1 luồng phẳng, vai trò quản trị có mọi quyền (A-09, D12). Người duyệt PHẢI là người thứ hai về dữ liệu (khác `CreatedUser`, `SubmittedUser` của phiếu), dù cùng có quyền (R-12-06-4).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K63 `StockCount/Approve`, K64 `StockCount/Reject`. Xem danh sách phiếu để duyệt là thao tác chỉ xem, không là key (tên `StockCountReview/Index` [AI đề xuất], khác quyền xem của F-12-04 vì mã SRS `M12-F06-VIEW` tách khỏi `M12-F04-VIEW`). Đặt ngưỡng CF-21: tên `StockSetting/Edit` [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): `M12-F06-VIEW`, `-APPROVE`, `-REJECT`, `-SETTING_EDIT`; tên quyền do core cấu hình sau, mã `default: deny` (D12).
- SRS gán chức năng cho Quản lý; tệp luồng gán K63, K64 cho `QUAN_LY` (Q-33), K60 đến K62 cho `QUAN_LY_KHO`.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StockCount` | SELECT | `Id`, `HotelId`, `WarehouseId`, `Status`, `CountDate`, `Reason`, `CreatedUser`, `SubmittedUser`, `SubmittedDate`, `ThresholdAtSubmit`, `ResolvedUser`, `ResolvedDate`, `ResolveNote`, `UpdatedDate` (lọc `HotelId`, `Status`); giữ khoá độc quyền hàng phiếu khi ghi |
| `StockCount` | UPDATE | `Status` (sang 2 hoặc 3), `ResolvedUser`, `ResolvedDate`, `ResolveNote`, `UpdatedDate`, `UpdatedUser` — K63, K64 |
| `StockCountLine` | SELECT | `StockCountId`, `ProductId`, `ExpectedStock`, `CountedQuantity`, `UnitPrice`, `Result`, `StockAtPosting`, `Difference`, `StockMovementId`, `ResultMessage` (lọc `StockCountId`) |
| `StockCountLine` | UPDATE | `Result`, `StockAtPosting`, `Difference`, `StockMovementId`, `ResultMessage`, `UpdatedDate`, `UpdatedUser` — kết quả ghi từng dòng khi Duyệt; KHÔNG đổi `ExpectedStock`, `UnitPrice`, `CountedQuantity` |
| `StockMovement` | SELECT | `Type`, `Quantity`, `Date`, `WarehouseId`, `ProductId`, `HotelId` — tính tồn hiện tại (LF-M12-02) |
| `StockMovement` | INSERT | `HotelId`, `ProductId`, `WarehouseId` (kho của phiếu), `Type` (2), `Quantity` (lệch có dấu), `Date` (ngày hệ thống), `Note`, `CreatedDate`, `CreatedUser` (người duyệt) — mỗi dòng có lệch khác 0 khi Duyệt; K64 không INSERT |
| `StockSetting` | SELECT | `HotelId`, `CountApprovalThreshold`, `UpdatedDate`, `UpdatedUser` — hiện ngưỡng hiện tại |
| `StockSetting` | INSERT / UPDATE | `HotelId`, `CountApprovalThreshold`, `CreatedDate`, `CreatedUser` (tạo dòng); `CountApprovalThreshold`, `UpdatedDate`, `UpdatedUser` (đổi ngưỡng) — `M12-F06-SETTING_EDIT` |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — tên kho của phiếu |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId`, `UseWarehouse` — hiện dòng, kiểm cờ lúc ghi (giữ khoá độc quyền hàng sản phẩm) |
| `Unit` | SELECT | `Name` — đơn vị tính theo `Product.UnitId` |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống (VW-01), giữ khoá chia sẻ trong giao dịch ghi |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem` |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi; bảng của lõi nên không khai ở front matter, A-67) | INSERT | nhật ký thao tác (Duyệt, Từ chối, đổi ngưỡng) và nhật ký đổi giá trị từng trường, cùng giao dịch với dữ liệu nghiệp vụ |

Chức năng không phát sự kiện nên không đụng `EventOutbox` / `EventInbox` (chờ outbox ở lõi, A-55). Không có bảng của đợt sau.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: (a) nhãn cột, ô, nút và thông điệp lấy từ bảng Trường dữ liệu, Hành động và quy tắc của SRS (`04_F06_duyet-phieu-kiem-ke`, `01_quy-tac-chung`); (b) loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `detail-dialog`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `detail-dialog.md`, `form-dialog.md`, `confirm.md`); (c) luồng và quy tắc lấy từ chính chức năng. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Chỗ khung FE chỉ khớp một phần: hộp xác nhận có ghi chú của lõi (`confirmWithNote`) viết cứng nhãn ô "Ghi chú (bắt buộc)" và nút phụ "Hủy" (nút phụ khớp SRS, nhãn ô không khớp "Ghi chú duyệt" và "Lý do từ chối"); cách thay thế ở UI-12-06-2. Mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** [dev duyệt 2026-12-14] (L1) Không còn M1 "Danh sách phiếu để duyệt" riêng: danh sách là F-12-04 M1. Từ danh sách đó: phiếu không phải Nháp → M2 Màn xem / duyệt phiếu (`detail-dialog`, `dialog-fullscreen`, chỉ đọc, hành động ở đầu hộp); `Đặt ngưỡng` → M5 Hộp đặt ngưỡng (`form-dialog`, `dialog-md`). Từ M2: **Duyệt** → M3 Hộp duyệt (`confirm` có ghi chú, `dialog-md`); **Từ chối** → M4 Hộp từ chối (`confirm` có ghi chú, `dialog-md`). Nút **Lịch sử** mở nhật ký thao tác của lõi. M2 là màn xem riêng (không gộp với màn đếm của F-12-04 vì ở đây chỉ đọc và cột theo trạng thái).

**M1 — Danh sách phiếu để duyệt.** [dev duyệt 2026-12-14] Bỏ (L1): gộp vào danh sách phiếu kiểm kê (F-12-04 M1), gồm cả dải ngưỡng, nút `Đặt ngưỡng` và pill "Quá ngày".

**M2 — Màn xem / duyệt phiếu (`dialog-fullscreen`, không footer).** [dev duyệt 2026-12-14] (L3, L4, L9) Mở cho phiếu Chờ duyệt, Đã ghi (kể cả không qua duyệt: không có người gửi và ngưỡng lúc gửi) và Từ chối. Đầu hộp (`g-dialog-header`): "Phiếu kiểm kê [số phiếu] · [Kho]", pill trạng thái, thêm "Quá ngày" khi đang chờ và đã qua ngày; nút `Duyệt` (chính), `Từ chối`, `Lịch sử`. `Duyệt` / `Từ chối` chỉ hiện trên phiếu Chờ duyệt; khoá (kèm `title` nêu lý do) khi người dùng là người lập hoặc người gửi; `Duyệt` còn khoá khi `CountDate` nhỏ hơn ngày hệ thống hoặc khách sạn chưa có ngày hệ thống. Cột trái 264px (`ct-info` bảng, chỉ đọc): Ngày đếm · Lý do · Người lập · Người gửi · Thời điểm gửi · Ngưỡng lúc gửi · người / thời điểm / ghi chú duyệt hoặc từ chối (chỉ hiện khi có giá trị; không lặp Số phiếu, Kho, Trạng thái); dưới là `g-note` theo tình huống: khoá do là người lập hoặc người gửi → "Phiếu này chờ người khác duyệt (khác người lập và người gửi). Khách sạn chưa có người thứ hai có mã Duyệt thì nhờ quản trị cấp mã Duyệt cho người thứ hai."; không khoá mà đang chờ → câu hướng dẫn kiểm tra; phiếu qua ngày → "Phiếu đã quá ngày [CountDate]: không duyệt được; người thứ hai Từ chối rồi lập phiếu mới."; sau Duyệt dở dang → tông vàng "N dòng có tồn đã đổi: xem lại rồi bấm Duyệt tiếp". Cột phải: tóm tắt "N dòng · M dòng lệch · K dòng vượt ngưỡng"; hàng công cụ chip *Tất cả · Có lệch · Vượt ngưỡng* (chip cuối chỉ khi K > 0) và ô "Tìm trong phiếu"; khối dòng chỉ đọc phân trang máy chủ 50 dòng (tối đa 100). Cột theo trạng thái (đơn vị tính cùng dòng, không còn cột ẩn): STT · Sản phẩm (mã) · Đơn vị, rồi — Chờ duyệt: Tồn lúc bắt đầu đếm · Tồn hiện tại (biểu tượng cảnh báo và chữ khi khác) · Số đếm · Lệch hiện tại · Giá trị lệch hiện tại (đánh dấu vượt ngưỡng) · Ghi chú; Đã ghi: Tồn lúc ghi · Số đếm · Lệch đã ghi · Giá trị lệch (theo Lệch đã ghi — R-12-04-16) · Kết quả · Ghi chú; Từ chối: Tồn lúc bắt đầu đếm · Số đếm · Lệch dự kiến · Giá trị lệch · Ghi chú. Phiếu Đã ghi hoặc Từ chối: không có nút Duyệt, Từ chối. [dev duyệt 2026-12-14] (L9 bổ sung) Cột *Kết quả* (nhãn kết quả; có câu của máy chủ thì hiện chữ dưới nhãn, kèm `title`) hiện cả ở phiếu Chờ duyệt / Từ chối khi đã có ít nhất một dòng khác Chưa ghi hoặc có câu kết quả (Duyệt dở dang — bước 6); phiếu chưa xử lý dòng nào vẫn không có cột. [điều phối 2026-12-14, sau rà soát — CHỜ DEV XEM] Thêm chip *Tồn đã đổi* (lọc theo Kết quả) khi phiếu còn dòng tồn đã đổi.

**M3 / M4 (hộp có ghi chú).** M3 "Duyệt phiếu [số phiếu]" (`dialog-md`): hậu quả đứng đầu, tông thông tin: "Ghi các dòng điều chỉnh của phiếu vào sổ kho ngày [ngày hệ thống] theo tồn hiện tại; dòng đã ghi không sửa, không xoá được"; đối tượng (`ct-info`: Số phiếu, Kho, Ngày đếm, Số dòng cần ghi, Số dòng tồn đã đổi); ô *Ghi chú duyệt\** (nhiều dòng, ≤ 500, đếm ký tự); nút `Xác nhận duyệt` (chính; chỉ khoá khi đang xử lý; ghi chú trống hoặc quá 500 thì bấm hiện lỗi và nhảy tới ô) [dev duyệt 2026-12-09, UI/UX đợt 4: nút chính không khoá theo lỗi ô — bấm khi thiếu ô thì hiện mọi lỗi và nhảy tới ô lỗi đầu, không gọi máy chủ; chỉ khoá theo trạng thái] / `Hủy`. M4 "Từ chối phiếu [số phiếu]" (`dialog-md`): hậu quả đầu, tông cảnh báo: "Phiếu chuyển Từ chối, không ghi gì vào kho; muốn đếm lại thì lập phiếu mới"; đối tượng như M3; ô *Lý do từ chối\** (≤ 500); nút `Xác nhận từ chối` (chính, tông cảnh báo; chỉ khoá khi đang xử lý; lý do trống hoặc quá 500 thì bấm hiện lỗi và nhảy tới ô) / `Hủy`. Thành công: đóng hộp, M2 nạp lại, toast "Đã duyệt phiếu [số phiếu]" / "Đã từ chối phiếu [số phiếu]"; Duyệt còn dòng chưa ghi: giữ M2 và hiện `g-note` vàng (không chỉ toast). Lỗi `ERR-STATE`, `ERR-DAY`, `ERR-BUSY`: `g-note` tông lỗi ở đầu hộp, giữ ghi chú đã nhập, mở lại nút (không mất ghi chú).

**M5 — Hộp đặt ngưỡng (`dialog-md`).** Ô: công tắc *Dùng ngưỡng duyệt*; ô số *Ngưỡng duyệt (đồng)* (số nguyên ≥ 0, ≤ 13 chữ số; khoá và trống khi công tắc tắt; ghi chú dưới ô: "0 nghĩa là mọi dòng lệch đều cần người thứ hai duyệt; để trống (tắt công tắc) là không phiếu nào cần duyệt; so từng dòng, không so tổng phiếu"). Lỗi hiện dưới ô. Nút `Lưu ngưỡng` (chính; chỉ khoá khi đang xử lý; giá trị sai thì bấm hiện lỗi dưới ô và nhảy tới ô), `Đóng`. Lưu thành công với ngưỡng khác trống: đóng hộp, cập nhật dải ngưỡng ở M1, hiện thông báo nhắc người thứ hai (R-12-06-29) dạng toast thông tin kéo dài hơn thông thường, không chặn.

**Hình phác (M2).** [dev duyệt 2026-12-14]
```
 M2 (fullscreen) Phiếu kiểm kê 117 · Quầy bar  [Chờ duyệt] [Quá ngày]             [Duyệt] [Từ chối] [Lịch sử]
 Ngày đếm 20/11/2026      | 62 dòng · 14 dòng lệch · 1 dòng vượt ngưỡng
 Lý do: Kiểm quầy bar     | [Tất cả] [Có lệch 14] [Vượt ngưỡng 1] | Tìm trong phiếu [______]
 Người lập: ql_kho1       | STT Sản phẩm   Đơn vị Tồn bđ Tồn hiện tại Số đếm Lệch  Giá trị lệch Ghi chú
 Người gửi: ql_kho1       |  1  Bia (BT1)  Lon    8      ! 6          5     -1     30.000        hao hụt
 Ngưỡng lúc gửi: 500.000 |  2  Nước (NS1) Chai   10       10         10     0      0
 i Phiếu chờ người khác duyệt (khác người lập và người gửi) ...
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-12-06-1 | M2 là hộp `detail-dialog` `dialog-fullscreen` (bản ghi lớn: phiếu cùng dòng, thay route `:id`), không footer, `Duyệt` / `Từ chối` / `Lịch sử` ở đầu hộp; đóng bằng dấu × | Hộp `dialog-3xl` có footer chỉ nút `Đóng`, hành động vẫn ở đầu hộp: nhìn gọn hơn khi phiếu ít dòng, chật hơn khi có nhiều cột |
| UI-12-06-2 | M3 và M4 dùng hộp có ghi chú của lõi (`confirmWithNote`: ghi chú ≤ 500 ký tự khớp SRS, nút phụ "Hủy" khớp SRS, `facts` nêu đối tượng) ; nhãn ô "Ghi chú (bắt buộc)" viết cứng của lõi không khớp "Ghi chú duyệt" / "Lý do từ chối" của SRS, thông điệp "Vui lòng nhập ghi chú." / "Vui lòng nhập lý do từ chối." đặt ở dòng hậu quả (chưa kiểm hộp lõi nhận câu này) | Hộp tự dựng (`confirm.md` thứ tự hậu quả, đối tượng, ô nhập, footer lõi): đúng nhãn và thông điệp SRS, nhưng thêm mã giao diện phải duy trì |
| UI-12-06-3 | `Từ chối` là nút thường (không phải nguy hiểm đỏ): từ chối không phá dữ liệu, chỉ chặn ghi; nút xác nhận ở M4 tông cảnh báo | `Từ chối` đỏ nguy hiểm, nút `Xác nhận từ chối` có ô tick "Tôi hiểu": dễ nhầm với xoá, trong khi phiếu vẫn nằm trong lịch sử |
| UI-12-06-4 | Đặt ngưỡng là hộp `form-dialog` `dialog-md` mở từ nút `Đặt ngưỡng` ở M1, kèm dải ngưỡng hiện tại; chữ SRS ghi "công tắc, ô, nút trên màn M12-F06" | Khối cấu hình ngay trên M1 (công tắc, ô, nút Lưu ngưỡng): đúng chữ SRS nhưng khung chưa có khối cấu hình trong `list` (loại gần nhất `settings-page` là trang riêng, chưa kiểm) |
| UI-12-06-5 | Thông báo nhắc người thứ hai hiện sau khi lưu, dạng toast thông tin (không chặn, không hỏi), đúng BR-M12-062 | Hiện `g-note` trong hộp M5 NGAY khi người dùng bật ngưỡng, trước khi lưu: người dùng thấy sớm hơn nhưng lệch chữ "sau khi lưu thành công" của SRS |
| UI-12-06-6 | Chip mặc định "Chờ duyệt" và sắp `SubmittedDate` tăng dần (đúng BR-M12-063, còn OQ-M12-007) [dev duyệt 2026-12-14] không còn danh sách riêng (L1): `stock-count/approve` chuyển hướng về danh sách chung lọc "Chờ duyệt", thứ tự `CreatedDate` giảm dần | Mặc định "Tất cả" và sắp `SubmittedDate` giảm dần |
| UI-12-06-7 | Dòng hướng dẫn khi nút khoá đặt thành `g-note` ở cột trái của M2 (hộp toàn màn hình không dùng dải ngang đầu thân), kèm `title` trên hai nút; SRS ghi "dưới hai nút" | Đặt ngay dưới hai nút ở đầu hộp: đúng chữ SRS nhưng chật chỗ ở `g-dialog-header` |
| UI-12-06-8 | M1 và M2 không có Xuất Excel (SRS không xuất file; điểm chung C3); list chuẩn của khung (R83) đòi `Xuất Excel` cho list có `SearchPaged` nên cần ghi loại trừ có lý do (`listStandard.exclude`) | Thêm `Xuất Excel` danh sách phiếu: thêm endpoint `Export`, ngoài SRS |
| UI-12-06-9 | Cột ẩn mặc định trên M1 và M2 để giữ ≤ 8 cột; "Vượt ngưỡng" và "Ngưỡng lúc gửi" ẩn mặc định vì phiếu Chờ duyệt đều đã vượt [dev duyệt 2026-12-14] M2 hiện cột theo trạng thái, không còn cột ẩn (L9) | Hiện cột "Ngưỡng lúc gửi" mặc định ở M1: thêm cột thứ chín, vượt luật "≤ 8 cột hiện mặc định" |
| UI-12-06-10 | Pill "Quá ngày" cạnh Ngày đếm khi `CountDate` nhỏ hơn ngày hệ thống (phiếu chỉ còn Từ chối được), dùng chữ và màu cam | Không pill, chỉ khoá nút Duyệt trong M2 và nói ở dòng hướng dẫn: người duyệt phải mở từng phiếu mới biết |

## Còn mở
- Giao diện: toàn bộ mục Giao diện dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); các phần ghi [dev duyệt 2026-12-14] theo bản mẫu «chốt UI» (modules/StockCount/ui-design.md, L1–L9).
- OQ-M12-007 (mở): thứ tự mặc định (Chờ duyệt, `SubmittedDate` tăng dần, 50 dòng mỗi trang) do người viết SRS đề xuất; đang dùng mặc định đó (R-12-06-31, UI-12-06-6).
- OQ-M12-018 (mở, nối với ND-4 ở mục 14 hợp đồng 0.4.41): khách sạn chỉ có một người có mã Duyệt, hoặc người đó cũng là người lập hoặc người gửi: phiếu Chờ duyệt không thoát được bằng Duyệt hay Từ chối và NA-27 báo mỗi lần Đóng ngày. Đang giữ chặt: Duyệt và Từ chối đều cần người thứ hai, hiện dòng hướng dẫn (R-12-06-6); cho người lập hoặc người gửi tự Từ chối sẽ đổi SM-10 và nhóm người có mã Duyệt ở core, sửa BR-M12-059 và BR-M12-078 cùng lúc.
- OQ-M12-019 (mở): CF-21 so từng dòng, không có ngưỡng tổng giá trị lệch của cả phiếu; phiếu 62 dòng mỗi dòng dưới ngưỡng, hoặc mọi phiếu khi chưa đặt CF-21, được một người ghi mà không cần người thứ hai; đang giữ theo hợp đồng 0.4.41 (R-12-06-28).
- OQ-M12-023 (mở): phiếu Nháp lập hôm trước rồi qua ngày mới gửi duyệt thì phiếu vừa sang Chờ duyệt đã không duyệt được; đang chặn gửi duyệt qua ngày khi có dòng vượt ngưỡng (F-12-04, R-12-04-24) và chỉ còn Từ chối cho phiếu đã qua ngày (R-12-06-8, R-12-06-32).
- Tệp luồng §3 chưa nêu: K63 có kết cục `KK.ChoDuyet` → `KK.ChoDuyet` (Duyệt dở dang khi còn dòng Tồn đã đổi, lệch vượt giới hạn một dòng kho hoặc dòng lỗi; R-12-06-15); K63 chỉ ghi `KK.ChoDuyet` → `KK.DaGhi`. Đang coi là phần của K63 và ghi nhật ký `ApproveStockCount` [AI đề xuất]; dev quyết có sửa tệp luồng không (luật E4).
- Đặt ngưỡng CF-21 (`M12-F06-SETTING_EDIT`) là thao tác thuộc chức năng này theo SRS nhưng KHÔNG có key và không có hàng ở §3 hay §4 của tệp luồng: đang coi là thao tác con không đổi trạng thái phiếu (A-18), quyền `StockSetting/Edit` và nhật ký thao tác của lõi [AI đề xuất]; chưa có mã `EProcessLogAction` cho nó.
- `StockCount.ResolveNote` dùng chung cho Ghi chú duyệt và Lý do từ chối (cùng cột, SRS F06 và `sql-table/StockCount.sql`); không có cột tách. Đang theo SRS.
