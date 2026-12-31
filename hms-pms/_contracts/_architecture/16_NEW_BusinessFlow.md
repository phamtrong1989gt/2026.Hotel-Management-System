# 16 — Lưu đồ quy trình nghiệp vụ và danh sách key — Property Management System

> Dựng ngày 2026-11-20 bởi `/arch-init` từ khuôn. **ĐÃ ĐIỀN ĐỦ 13 LUỒNG (GĐ 2, quyết định A-16…A-54): 80 key quy trình đang dùng (đánh số tới K81; K18 đã bỏ 2026-12-11, Folio #68); §3 ∪ §4 = 127 chức năng của 15 module giai đoạn 1 (A-13).** Từng luồng đã được dev duyệt qua tệp nháp [`_session/gd2-nhap-luong.md`](_session/gd2-nhap-luong.md) (nay không còn nội dung nháp). `node scripts/features/check-flow-keys.mjs --app PMS` (chạy ở thư mục DỰ ÁN, không phải ở repo phần mềm — xem [README](README.md)) nay **kiểm thật**: lưu đồ ↔ bảng key ↔ `features/` ↔ mã. **Tới GĐ 4 (viết tệp chức năng) nó báo "F-xx không có tệp trong features/" cho từng chức năng — lỗi chờ được, không phải hỏng; chỉ lỗi khác loại đó mới là lỗi thật.**
> Luật: [`_session/rules.md` mục E](_session/rules.md). Công cụ đọc cấu hình ở khối `"flow"` của [`sql-table/_config.json`](sql-table/_config.json) (tác nhân, mã trạng thái, enum nhật ký, thư mục mã) — đã điền cùng lúc với tệp này (tác nhân, mã trạng thái, `noRecordRow`; còn `logEnum` và `permissionSource` để GĐ 3 và GĐ 4).
> Tên tệp mặc định `16_NEW_BusinessFlow.md`; đổi số / tên thì sửa `flow.file` trong `_config.json`.
>
> Tệp này là **nguồn duy nhất của LUỒNG và của DANH SÁCH KEY**: tên key, tác nhân, từ → sang, chức năng, quyền. Số key đếm từ [§3](#3-bảng-key); tài liệu thiết kế khác (yêu cầu, đặc tả API) chỉ **trỏ** về đây, không chép lại bảng key. Căn cứ nghiệp vụ: SRS `hms-pms/doc/03_luong-xuyen-module.md` (A-07: tệp này thắng khi lệch).

**Key là gì.** Một *key* = một bước trong lưu đồ do một tác nhân (hoặc hệ thống) thực hiện trên hồ sơ — một **thao tác quy trình** (A-18: tạo hồ sơ hoặc đổi trạng thái, kể cả "giữ" khi là bước quy trình có sự kiện). Mỗi key có: mã `K01…` · tên thao tác · tác nhân · từ → sang trạng thái · hành động ghi nhật ký · chức năng `F-NN-NN` · quyền `Controller/Action` · tình trạng (`chot` = có chức năng, nằm trong luồng · `hoan` = chức năng hoãn, chưa dựng · `he-thong` = hệ thống tự làm, không có quyền). Thao tác CHỈ XEM (danh sách, chi tiết, xuất) **không** là key.

## 1. Tác nhân

Theo [A-16](_session/decisions.md): 7 tác nhân người + Hệ thống. Giai đoạn 1 luồng phẳng, mọi người dùng có mọi quyền (D12) — bảng này chưa hạn chế ai làm gì.

| Tác nhân | Mã ở cột "Tác nhân" của §3 | Giữ hồ sơ ở trạng thái | Việc của họ |
|---|---|---|---|
| **Lễ tân** | LE_TAN | RR.Booked, RR.Checkin, NG.Mo (ca đêm); KB.ChuaDu, KB.SanSang, KB.DaXuat, KB.Loi, KB.DaKhaiBao (hồ sơ khai báo, luồng 6); KN.Mo, KN.DangXuLy, KN.DaXong (khiếu nại, luồng 7); KH.BinhThuong (hồ sơ khách, luồng 10) | Tạo đơn, xếp phòng, Check-in, đổi phòng, Check-out, huỷ, NoShow, hoàn tác; khách trong phòng; xuất file khai báo, xác nhận đã khai báo, báo lỗi, thử lại, khai báo lại; ghi khiếu nại, nhận xử lý, đóng và mở lại khiếu nại, ghi đền bù bằng tiền từ khiếu nại; tạo, sao chép, xoá hồ sơ khách; gửi lại thông báo bằng tay (Failed hoặc Bounced, hoặc tới địa chỉ khác); đóng ngày (ca đêm, A-25) |
| **Thu ngân** | THU_NGAN | GD.DaGhi (giao dịch của Folio, luồng 2); CA.Mo, KT.HieuLuc, KT.DaXacNhan (ca và khoản của chính mình, luồng 3) | Ghi dịch vụ, tính tiền phòng, thanh toán, đặt cọc, hoàn tiền, huỷ và chuyển giao dịch; mở, đóng, rút yêu cầu đóng ca; ghi khoản nộp két, chi tiền mặt, huỷ khoản |
| **Kế toán** | KE_TOAN | PT.DaGhi (phiếu thu công nợ, luồng 2); HD.Draft, HD.Signed, HD.Issued, HD.Adjusted (hoá đơn, luồng 5) | Lập, ký, phát hành, điều chỉnh, thay thế, huỷ hoá đơn điện tử; điều chỉnh sổ sau Check-out hoặc đóng ngày; thu và đảo phiếu thu công nợ đối tác |
| **Quản lý (GM)** | QUAN_LY | NG.Mo; CA.ChoDuyet, KT.ChoXacNhan, KK.ChoDuyet (người thứ hai); KP.HieuLuc (khoá phòng, luồng 12) | Duyệt hoặc từ chối chênh lệch ca, xác nhận hoặc từ chối khoản chi vượt hạn mức, duyệt hoặc từ chối phiếu kiểm kê, đóng ca cưỡng bức, mở lại ngày, sửa ngày hệ thống; chạy rà soát dữ liệu; khoá phòng, gia hạn khoá, đóng khoá |
| **Quản trị viên** | QUAN_TRI | KS.SuDung (khách sạn, luồng 12); KH.BinhThuong (khi ẩn danh hoá hoặc gộp, luồng 10) | Tạo khách sạn; cấu hình danh mục, bảng giá, phòng, dịch vụ; ẩn danh hoá, gộp khách (cả "Người phụ trách dữ liệu" của SRS, A-46) |
| **Buồng phòng** | BUONG_PHONG | BP.Dirty, BP.Cleaning, BP.Clean, BP.Inspected, BP.DoNotDisturb (trạng thái buồng phòng của phòng, luồng 9) | Cập nhật trạng thái buồng phòng và ghi chú của một hoặc nhiều phòng (Lễ tân và Quản lý cũng cập nhật được, SRS) |
| **Quản lý kho** | QUAN_LY_KHO | KK.Nhap (phiếu kiểm kê nháp, luồng 8); dòng sổ kho `SK.DaGhi` chỉ ghi thêm nên không ai "giữ" | Lập và huỷ phiếu nhập kho, chuyển kho; lập, ghi, xoá phiếu kiểm kê; cấu hình sản phẩm và danh mục kho (F-02-11, F-02-16) |
| *Hệ thống* | Hệ thống | — | Khởi tạo ngày hệ thống khi tạo khách sạn (K22); ghi mốc đóng ngày vào ca đang mở (K36); lập và làm mới hồ sơ khai báo theo dữ liệu khách (K43, K44); xoá dữ liệu cá nhân của hồ sơ khi hết thời hạn lưu (K50); che mô tả khiếu nại của khách đã ẩn danh hoá (K56); ghi kho tự động theo giao dịch của Folio (K59); đặt phòng về Dirty khi Check-out, đổi phòng, đóng ngày (K66) và trả trạng thái khi hoàn tác Check-out (K67); gửi thông báo tự động theo sự kiện hoặc lịch và tự thử lại (K73); ghi nhận thư trả lại (K75); che địa chỉ nhận và thông điệp lỗi trong nhật ký gửi khi khách ẩn danh hoá hoặc hết hạn lưu (K76) |

Ghi chú: Owner chỉ xem báo cáo (luồng 13), không có key. Nguồn: `00_danh-sach-module.md` mục 2 và mục 8 — tác nhân là đề xuất của người lập SRS, dev xác nhận ở A-16.

## 2. Lưu đồ quy trình — mỗi nhóm chức năng một lưu đồ

Một sơ đồ cho cả hệ thống thì quá rối, nên tách **theo nhóm chức năng**, mỗi nhóm một lưu đồ (điểm bắt đầu → bước → rẽ nhánh → kết thúc). Cột `Luồng` ở [§3](#3-bảng-key) cho biết key nằm ở lưu đồ nào; một key có thể nằm ở nhiều luồng. Danh sách 13 luồng và thứ tự nháp: [A-21](_session/decisions.md).

**Cách đọc:** hình chữ nhật = một bước (key `K01` + trạng thái hồ sơ từ → sang) · hình thoi = nơi một tác nhân quyết định · hình thuốc = bắt đầu / kết thúc. **Màu theo tác nhân** (Mermaid không có làn bơi; tên tác nhân ở dòng đầu mỗi ô). Mỗi mục con `### 2.n Luồng k — …` PHẢI có ít nhất một khối `mermaid` (máy kiểm đọc mã key `K..` trong khối).

| Luồng | Nhóm chức năng | Bắt đầu khi | Kết thúc khi | Key |
|---|---|---|---|---|
| **1** | Đặt phòng và lưu trú (MOD-06, MOD-05 F04) | Khách đặt phòng (form hoặc kéo thả sơ đồ phòng) | Phòng-đơn ở Checkout, Cancel hoặc NoShow (hoàn tác cùng ngày thì quay lại) | K01–K12 |
| 2 | Ghi tiền: dịch vụ, thanh toán, sổ cái, điều chỉnh (MOD-08) | Khách dùng dịch vụ, ở phòng, thanh toán; hoặc đối tác trả công nợ | Giao dịch hiệu lực và bill về 0, hoặc giao dịch đã huỷ; phiếu thu công nợ đã ghi hoặc đã đảo | K13–K21 |
| 3 | Ca làm việc (MOD-10) | Nhân viên vào ca và mở ca | Ca ở trạng thái Đã đóng (bất biến); khoản nộp két / chi đã xác nhận, từ chối hoặc huỷ | K26–K36 |
| 4 | Đóng ngày và ngày hệ thống (MOD-11) | Khách sạn được tạo (ngày hệ thống ra đời) | Không kết thúc: vòng lặp mỗi ngày kinh doanh (đóng ngày → ngày kế tiếp) | K22–K25 |
| 5 | Hoá đơn điện tử (MOD-09) | Kế toán chọn bill của đơn hoàn tất để lập hoá đơn | Hoá đơn ở Đã phát hành (khoá bill), hoặc Đã huỷ / Đã thay thế (mở khoá bill), hoặc bản nháp đã bỏ | K37–K42 |
| 6 | Khai báo lưu trú (MOD-07) | Khách nhận phòng (Check-in) làm phát sinh hồ sơ khai báo | Hồ sơ Đã khai báo, giữ tới hết thời hạn lưu rồi dữ liệu cá nhân bị xoá | K43–K50 |
| 7 | Khiếu nại và đền bù (MOD-13) | Khách phàn nàn, nhân viên ghi khiếu nại | Khiếu nại ở Đã xong (mở lại được) | K51–K56 |
| 8 | Kho: nhập, chuyển, kiểm kê (MOD-12) | Hàng về kho, cần điều hàng giữa kho, hoặc kiểm kê; hoặc có giao dịch bán sản phẩm ở Folio | Dòng sổ kho đã ghi (chỉ ghi thêm); phiếu nhập kho Đã nhập hoặc Đã huỷ; phiếu kiểm kê Đã ghi, Từ chối hoặc đã xoá | K57–K64, K81 |
| 9 | Buồng phòng (MOD-05) | Phòng có trạng thái buồng phòng (mọi phòng đang sử dụng) | Không kết thúc: vòng lặp theo vòng đời phòng (bẩn → dọn → sạch → kiểm tra) | K65–K67 |
| 10 | Hồ sơ khách: tạo, sao chép, ẩn danh hoá, gộp (MOD-03) | Cần hồ sơ cho một khách ở khách sạn (tạo mới hoặc sao chép) | Hồ sơ Đã xoá, Đã ẩn danh hoá hoặc Đã gộp (đều là trạng thái cuối, hai trạng thái sau chỉ đọc) | K68–K72 |
| 11 | Thông báo tự động (MOD-14) | Có sự kiện nghiệp vụ, đến mốc lịch, hoặc có cảnh báo vận hành | Dòng nhật ký gửi đã ghi với kết quả Sent, Skipped, Failed hoặc Bounced (chỉ ghi thêm) | K73–K76 |
| 12 | Khởi tạo khách sạn và cấu hình (MOD-01…04) | Công ty mở một khách sạn mới; hoặc có phòng hỏng hoặc cần bảo trì | Khách sạn ở Sử dụng và đã cấu hình xong (kiểm tra sẵn sàng); khoá phòng đã đóng | K77–K80 |
| 13 | Xem dữ liệu (không có key quy trình) | — | — | — |

### 2.1 Luồng 1 — Đặt phòng và lưu trú

Chức năng: [F-06-02](features/F-06-02-tao-don.md) · [F-05-04](features/F-05-04-tao-don-keo-tha-cho-khach-vang-lai.md) · [F-06-03](features/F-06-03-xep-phong-va-gan-phong.md) · [F-06-04](features/F-06-04-sua-don.md) · [F-06-05](features/F-06-05-check-in.md) · [F-06-06](features/F-06-06-doi-phong.md) · [F-06-07](features/F-06-07-check-out.md) · [F-06-08](features/F-06-08-huy-va-noshow.md) · [F-06-10](features/F-06-10-hoan-tac-check-in.md) · [F-06-12](features/F-06-12-xep-phong-tu-dong.md) · [F-06-14](features/F-06-14-hoan-tac-check-out.md) · [F-06-15](features/F-06-15-hoan-tac-huy-hoac-noshow.md)

```mermaid
flowchart TB
    classDef lt fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>khách cần phòng"]):::batdau
    K01["<b>LỄ TÂN</b><br/>K01 Tạo đơn theo loại phòng<br/>— → Booked"]:::lt
    K02["<b>LỄ TÂN</b><br/>K02 Tạo đơn kéo thả từ sơ đồ phòng<br/>— → Booked"]:::lt
    K03["<b>LỄ TÂN</b><br/>K03 Thêm phòng vào đơn<br/>— → Booked"]:::lt
    K04["<b>LỄ TÂN</b><br/>K04 Xếp phòng<br/>Booked → giữ"]:::lt
    Q1{"<b>LỄ TÂN</b><br/>Phòng-đơn đang Booked:<br/>khách làm gì?"}:::lt
    K05["<b>LỄ TÂN</b><br/>K05 Check-in<br/>Booked → Checkin"]:::lt
    Q2{"<b>LỄ TÂN</b><br/>Phòng-đơn đang Checkin:<br/>làm gì tiếp?"}:::lt
    K06["<b>LỄ TÂN</b><br/>K06 Đổi phòng<br/>Checkin → giữ"]:::lt
    K07["<b>LỄ TÂN</b><br/>K07 Check-out<br/>Checkin → Checkout"]:::lt
    K08["<b>LỄ TÂN</b><br/>K08 Huỷ phòng-đơn<br/>Booked → Cancel"]:::lt
    K09["<b>LỄ TÂN</b><br/>K09 Đánh dấu không đến<br/>Booked → NoShow"]:::lt
    K10["<b>LỄ TÂN</b><br/>K10 Hoàn tác Check-in<br/>Checkin → Booked"]:::lt
    K11["<b>LỄ TÂN</b><br/>K11 Hoàn tác Check-out<br/>Checkout → Checkin"]:::lt
    K12["<b>LỄ TÂN</b><br/>K12 Hoàn tác Huỷ hoặc NoShow<br/>Cancel, NoShow → Booked"]:::lt
    G1["<b>ĐIỀU KIỆN — Luồng 2</b><br/>Mọi bill của Folio phải bằng 0<br/>GATE-03, GATE-04"]:::ht
    E1(["KẾT THÚC<br/>Checkout"]):::xong
    E2(["KẾT THÚC<br/>Cancel"]):::xong
    E3(["KẾT THÚC<br/>NoShow"]):::xong

    S0 -- "đặt trước" --> K01
    S0 -- "vãng lai, kéo thả" --> K02
    K01 --> K04
    K02 --> K04
    K04 --> Q1
    Q1 -- "thêm phòng vào đơn" --> K03
    K03 --> K04
    Q1 -- "đến nhận phòng" --> K05
    Q1 -- "huỷ" --> K08
    Q1 -- "không đến" --> K09
    K05 --> Q2
    Q2 -- "đổi phòng" --> K06
    K06 --> Q2
    Q2 -- "trả phòng" --> K07
    Q2 -- "Check-in nhầm" --> K10
    K10 --> Q1
    K07 --> E1
    K08 --> E2
    K09 --> E3
    E1 -. "hoàn tác cùng ngày" .-> K11
    K11 --> Q2
    E2 -. "hoàn tác cùng ngày" .-> K12
    E3 -. "hoàn tác cùng ngày" .-> K12
    K12 --> Q1
    G1 -.-> K07
    G1 -.-> K08
    G1 -.-> K09
```

### 2.2 Luồng 2 — Ghi tiền: dịch vụ, thanh toán, sổ cái, điều chỉnh

Chức năng: [F-08-02](features/F-08-02-ghi-dich-vu-va-ban-hang-san-pham.md) · [F-08-03](features/F-08-03-thanh-toan-dat-coc-hoan-tien-va-ghi-cong.md) · [F-08-04](features/F-08-04-huy-giao-dich.md) · [F-08-05](features/F-08-05-chuyen-trang-va-chuyen-folio.md) · [F-08-06](features/F-08-06-tinh-tien-phong-hang-loat.md) · [F-08-08](features/F-08-08-dieu-chinh-sau-check-out-hoac-sau-dong.md) · [F-08-11](features/F-08-11-thu-cong-no-doi-tac.md)

```mermaid
flowchart TB
    classDef tn fill:#fff3e0,stroke:#ef6c00,color:#bf360c
    classDef kt fill:#f3e5f5,stroke:#6a1b9a,color:#4a148c
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>khách dùng dịch vụ,<br/>ở phòng hoặc thanh toán"]):::batdau
    K13["<b>THU NGÂN</b><br/>K13 Ghi dịch vụ hoặc bán sản phẩm<br/>— → Đã ghi"]:::tn
    K14["<b>THU NGÂN</b><br/>K14 Tính tiền phòng<br/>— → Đã ghi"]:::tn
    K15["<b>THU NGÂN</b><br/>K15 Ghi thanh toán, đặt cọc,<br/>hoàn tiền hoặc công nợ<br/>— → Đã ghi"]:::tn
    Q1{"<b>THU NGÂN</b><br/>Giao dịch đã ghi:<br/>có sai sót không?"}:::tn
    K16["<b>THU NGÂN</b><br/>K16 Huỷ giao dịch<br/>Đã ghi → Đã huỷ<br/>(K18 Huỷ và ghi lại: đã bỏ 11/12/2026)"]:::tn
    K17["<b>THU NGÂN</b><br/>K17 Chuyển trang hoặc Folio<br/>Đã ghi → giữ"]:::tn
    K19["<b>KẾ TOÁN</b><br/>K19 Điều chỉnh sau Check-out<br/>hoặc sau đóng ngày<br/>— → Đã ghi"]:::kt
    G1["<b>ĐIỀU KIỆN GHI</b><br/>ngày giao dịch = ngày hệ thống (Luồng 4)<br/>tiền mặt cần ca đang mở (Luồng 3)<br/>bill chưa nằm trong hoá đơn còn hiệu lực (Luồng 5)"]:::ht
    G2["<b>KẾT QUẢ</b><br/>mọi bill của Folio về 0 thì<br/>Check-out, Huỷ, NoShow được (Luồng 1)"]:::ht
    E1(["KẾT THÚC<br/>giao dịch hiệu lực"]):::xong
    E2(["KẾT THÚC<br/>giao dịch đã huỷ"]):::xong
    S1(["BẮT ĐẦU<br/>đối tác trả công nợ"]):::batdau
    K20["<b>KẾ TOÁN</b><br/>K20 Thu công nợ đối tác<br/>— → Phiếu đã ghi"]:::kt
    Q2{"<b>KẾ TOÁN</b><br/>Phiếu thu ghi sai?"}:::kt
    K21["<b>KẾ TOÁN</b><br/>K21 Đảo phiếu thu<br/>Phiếu đã ghi → Phiếu đã đảo"]:::kt
    E3(["KẾT THÚC<br/>công nợ đã thu"]):::xong
    E4(["KẾT THÚC<br/>phiếu đã đảo"]):::xong

    S0 -- "dịch vụ, sản phẩm" --> K13
    S0 -- "phòng" --> K14
    S0 -- "tiền" --> K15
    K13 --> Q1
    K14 --> Q1
    K15 --> Q1
    Q1 -- "đúng" --> E1
    Q1 -- "sai, huỷ rồi ghi giao dịch mới" --> K16
    Q1 -- "nhầm bill hoặc Folio" --> K17
    Q1 -- "sai sót sau Check-out<br/>hoặc đóng ngày" --> K19
    K16 --> E2
    K17 --> Q1
    K19 --> Q1
    G1 -.-> K13
    G1 -.-> K14
    G1 -.-> K15
    E1 -.-> G2
    S1 --> K20
    K20 --> Q2
    Q2 -- "đúng" --> E3
    Q2 -- "sai" --> K21
    K21 --> E4
```

### 2.3 Luồng 3 — Ca làm việc

Chức năng: [F-10-01](features/F-10-01-mo-ca.md) · [F-10-02](features/F-10-02-dong-ca.md) · [F-10-03](features/F-10-03-duyet-chenh-lech-ca.md) · [F-10-04](features/F-10-04-dong-ca-cuong-buc.md) · [F-10-07](features/F-10-07-kiem-tra-ca-cho-cong-chan-moc-dong-ngay.md) · [F-10-08](features/F-10-08-nop-ket-va-chi-tien-mat-trong-ca.md)

```mermaid
flowchart TB
    classDef tn fill:#fff3e0,stroke:#ef6c00,color:#bf360c
    classDef ql fill:#e0f2f1,stroke:#00796b,color:#004d40
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>nhân viên vào ca"]):::batdau
    K26["<b>THU NGÂN</b><br/>K26 Mở ca<br/>— → Đang mở"]:::tn
    Q1{"<b>CA ĐANG MỞ</b><br/>Việc gì phát sinh?"}:::tn
    K32["<b>THU NGÂN</b><br/>K32 Ghi khoản nộp két<br/>hoặc chi tiền mặt<br/>— → Hiệu lực hoặc Chờ xác nhận"]:::tn
    Q3{"<b>THU NGÂN</b><br/>Khoản vừa ghi<br/>có vấn đề không?"}:::tn
    K33["<b>THU NGÂN</b><br/>K33 Huỷ khoản<br/>→ Đã huỷ"]:::tn
    Q4{"<b>QUẢN LÝ</b><br/>Khoản chi vượt hạn mức:<br/>xác nhận hay từ chối?"}:::ql
    K34["<b>QUẢN LÝ</b><br/>K34 Xác nhận khoản chi<br/>Chờ xác nhận → Đã xác nhận"]:::ql
    K35["<b>QUẢN LÝ</b><br/>K35 Từ chối khoản chi<br/>Chờ xác nhận → Bị từ chối"]:::ql
    K27["<b>THU NGÂN</b><br/>K27 Đóng ca<br/>Đang mở → Đã đóng<br/>hoặc Chờ duyệt đóng"]:::tn
    D1{"<b>HỆ THỐNG</b><br/>Chênh lệch tiền đếm<br/>vượt ngưỡng CF-05?"}:::ht
    W{"<b>CA CHỜ DUYỆT ĐÓNG</b><br/>Người thứ hai quyết định,<br/>chủ ca có thể rút"}:::ql
    K29["<b>QUẢN LÝ</b><br/>K29 Duyệt chênh lệch ca<br/>Chờ duyệt đóng → Đã đóng"]:::ql
    K30["<b>QUẢN LÝ</b><br/>K30 Từ chối duyệt<br/>Chờ duyệt đóng → Đang mở"]:::ql
    K28["<b>THU NGÂN</b><br/>K28 Rút yêu cầu đóng ca<br/>Chờ duyệt đóng → Đang mở"]:::tn
    K31["<b>QUẢN LÝ</b><br/>K31 Đóng ca cưỡng bức<br/>Đang mở → Đã đóng"]:::ql
    K36["<b>HỆ THỐNG</b><br/>K36 Ghi mốc đóng ngày vào ca đang mở<br/>Đang mở → giữ"]:::ht
    G1["<b>LIÊN QUAN LUỒNG 2</b><br/>giao dịch tiền mặt phải gắn ca đang mở,<br/>ca chờ duyệt đóng không nhận giao dịch tiền mặt"]:::ht
    G2["<b>LIÊN QUAN LUỒNG 4</b><br/>đóng ngày bị chặn khi còn ca đang mở của người khác<br/>hoặc ca mở quá lâu"]:::ht
    G3["<b>ĐIỀU KIỆN ĐÓNG CA</b><br/>không còn khoản chi chờ xác nhận,<br/>chênh lệch khác 0 phải có lý do"]:::ht
    G4["<b>SỰ KIỆN TỪ LUỒNG 4</b><br/>vừa đóng ngày xong"]:::ht
    E1(["KẾT THÚC<br/>Ca đã đóng — bất biến"]):::xong

    S0 --> K26
    K26 --> Q1
    Q1 -- "nộp két hoặc chi tiền mặt" --> K32
    K32 --> Q3
    Q3 -- "ghi nhầm" --> K33
    K33 --> Q1
    Q3 -- "chi vượt hạn mức" --> Q4
    Q3 -- "đúng" --> Q1
    Q4 -- "xác nhận" --> K34
    Q4 -- "từ chối" --> K35
    K34 --> Q1
    K35 --> Q1
    Q1 -- "cuối ca" --> K27
    K27 --> D1
    D1 -- "không vượt" --> E1
    D1 -- "vượt" --> W
    W -- "duyệt" --> K29
    W -- "từ chối" --> K30
    W -- "chủ ca rút" --> K28
    K29 --> E1
    K30 --> Q1
    K28 --> Q1
    Q1 -- "ca quên đóng, quản lý đóng thay" --> K31
    K31 --> E1
    G4 --> K36
    K36 --> Q1
    G1 -.-> Q1
    G2 -.-> Q1
    G3 -.-> K27
```

### 2.4 Luồng 4 — Đóng ngày và ngày hệ thống

Chức năng: [F-11-01](features/F-11-01-ngay-he-thong.md) · [F-11-02](features/F-11-02-dong-ngay.md) · [F-11-03](features/F-11-03-mo-lai-ngay.md) · [F-11-05](features/F-11-05-sua-ngay-he-thong.md)

```mermaid
flowchart TB
    classDef lt fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    classDef ql fill:#e0f2f1,stroke:#00796b,color:#004d40
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px

    S0(["BẮT ĐẦU<br/>tạo khách sạn mới"]):::batdau
    K22["<b>HỆ THỐNG</b><br/>K22 Khởi tạo ngày hệ thống<br/>nhận sự kiện tạo khách sạn<br/>— → Ngày đang mở"]:::ht
    Q1{"<b>NGÀY D ĐANG MỞ</b><br/>Cần làm gì với ngày?"}:::ql
    K23["<b>LỄ TÂN, CA ĐÊM</b><br/>K23 Đóng ngày<br/>Ngày D mở → ngày D+1 mở"]:::lt
    K24["<b>QUẢN LÝ</b><br/>K24 Mở lại ngày<br/>Ngày D+1 mở → ngày D mở"]:::ql
    K25["<b>QUẢN LÝ</b><br/>K25 Sửa ngày hệ thống<br/>Ngày D mở → ngày N mở"]:::ql
    G1["<b>CỔNG ĐÓNG NGÀY — GATE-05</b><br/>mỗi module kiểm phần của mình:<br/>phòng sắp trả, tiền phòng, ca, kho, khai báo<br/>còn vướng mức Chặn thì không đóng được"]:::ht
    G2["<b>SAU KHI ĐÓNG</b><br/>giao dịch ngày vừa đóng không huỷ được,<br/>chỉ điều chỉnh bằng bước Điều chỉnh sau đóng ngày — Luồng 2"]:::ht
    G3["<b>ĐIỀU KIỆN — GATE-06</b><br/>mở lại: lý do, trong CF-30 giờ, nhật ký mới nhất là Đóng ngày<br/>sửa ngày: chưa có dữ liệu mang ngày bị ảnh hưởng"]:::ht
    R["<b>QUẢN LÝ, KẾ TOÁN</b><br/>Rà soát dữ liệu<br/>chỉ đọc, không phải key"]:::ht

    S0 --> K22
    K22 --> Q1
    Q1 -- "hết ngày kinh doanh" --> K23
    K23 --> Q1
    Q1 -- "đóng nhầm hoặc có sai sót" --> K24
    K24 --> Q1
    Q1 -- "ngày sai, chưa có dữ liệu" --> K25
    K25 --> Q1
    G1 -.-> K23
    K23 -.-> G2
    G3 -.-> K24
    G3 -.-> K25
    R -.-> Q1
```

### 2.5 Luồng 5 — Hoá đơn điện tử

Chức năng: [F-09-01](features/F-09-01-lap-hoa-don-nhap.md) · [F-09-02](features/F-09-02-ky-va-phat-hanh.md) · [F-09-03](features/F-09-03-dieu-chinh-thay-the-va-huy-hoa-don-da.md)

```mermaid
flowchart TB
    classDef kt fill:#f3e5f5,stroke:#6a1b9a,color:#4a148c
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>đơn hoàn tất, cần xuất hoá đơn"]):::batdau
    G0["<b>ĐIỀU KIỆN LẬP — Luồng 1, 2</b><br/>chọn bill của đơn hoàn tất, cùng khách sạn,<br/>bill chưa nằm trong hoá đơn còn hiệu lực"]:::ht
    K37["<b>KẾ TOÁN</b><br/>K37 Lập hoá đơn nháp<br/>thường, điều chỉnh hoặc thay thế<br/>— → Nháp"]:::kt
    Q1{"<b>KẾ TOÁN</b><br/>Hoá đơn nháp:<br/>ký hay bỏ?"}:::kt
    K38["<b>KẾ TOÁN</b><br/>K38 Xoá bản nháp<br/>Nháp → Đã bỏ"]:::kt
    K39["<b>KẾ TOÁN</b><br/>K39 Ký hoá đơn<br/>Nháp → Đã ký — khoá bill"]:::kt
    Q2{"<b>KẾ TOÁN</b><br/>Hoá đơn đã ký:<br/>phát hành hay huỷ?"}:::kt
    K40["<b>KẾ TOÁN</b><br/>K40 Phát hành hoá đơn qua nhà cung cấp<br/>Đã ký → Đã phát hành<br/>hoá đơn gốc → Đã điều chỉnh hoặc Đã thay thế"]:::kt
    K41["<b>KẾ TOÁN</b><br/>K41 Huỷ hoá đơn đã ký<br/>Đã ký → Đã huỷ — mở khoá bill"]:::kt
    Q3{"<b>KẾ TOÁN</b><br/>Hoá đơn đã phát hành:<br/>có sai sót không?"}:::kt
    K42["<b>KẾ TOÁN</b><br/>K42 Huỷ hoá đơn đã phát hành<br/>Đã phát hành → Đã huỷ — mở khoá bill"]:::kt
    G1["<b>KHI KÝ</b><br/>kiểm lại khoá duy nhất theo bill trong cùng giao dịch,<br/>kiểm nội dung với khả năng của nhà cung cấp,<br/>ngày lập hoá đơn là ngày lúc ký"]:::ht
    G2["<b>KHI PHÁT HÀNH LỖI HOẶC QUÁ HẠN CHỜ</b><br/>giữ Đã ký, thử lại có giới hạn,<br/>đối soát với nhà cung cấp trước khi phát hành lại"]:::ht
    G3["<b>SAU KHI PHÁT HÀNH</b><br/>gửi hoá đơn tới email người mua — Luồng 11<br/>bill đã khoá: không huỷ, không chuyển, không ghi thêm — Luồng 2"]:::ht
    E1(["KẾT THÚC<br/>bản nháp đã bỏ"]):::xong
    E2(["KẾT THÚC<br/>hoá đơn đã huỷ, bill mở khoá"]):::xong
    E3(["KẾT THÚC<br/>hoá đơn đã phát hành, bill khoá"]):::xong

    S0 --> G0
    G0 --> K37
    K37 --> Q1
    Q1 -- "bỏ" --> K38
    K38 --> E1
    Q1 -- "ký" --> K39
    K39 --> Q2
    Q2 -- "phát hành" --> K40
    Q2 -- "huỷ" --> K41
    K41 --> E2
    K40 --> Q3
    Q3 -- "đúng" --> E3
    Q3 -- "sai, lập hoá đơn điều chỉnh hoặc thay thế" --> K37
    Q3 -- "sai, huỷ hoá đơn" --> K42
    K42 --> E2
    G1 -.-> K39
    G2 -.-> K40
    E3 -.-> G3
```

### 2.6 Luồng 6 — Khai báo lưu trú

Chức năng: [F-07-01](features/F-07-01-danh-sach-khach-can-khai-bao.md) · [F-07-02](features/F-07-02-xuat-file-khai-bao.md) · [F-07-03](features/F-07-03-xac-nhan-da-khai-bao-xu-ly-loi-va-khai.md) · [F-07-06](features/F-07-06-du-lieu-ca-nhan-khi-an-danh-hoa-va-gop.md)

```mermaid
flowchart TB
    classDef lt fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>khách nhận phòng — Check-in ở Luồng 1"]):::batdau
    K43["<b>HỆ THỐNG</b><br/>K43 Lập hồ sơ khai báo<br/>khi khách vào phòng<br/>— → Chưa đủ"]:::ht
    K44["<b>HỆ THỐNG</b><br/>K44 Làm mới hồ sơ theo dữ liệu khách<br/>Chưa đủ ↔ Sẵn sàng, Lỗi hoặc Đã xuất<br/>hoặc Đã khai báo → quay lại"]:::ht
    Q1{"<b>HỒ SƠ</b><br/>Đủ khách và giấy tờ<br/>theo định dạng cổng?"}:::ht
    K45["<b>LỄ TÂN</b><br/>K45 Xuất file khai báo, kể cả xuất lại<br/>Sẵn sàng → Đã xuất"]:::lt
    Q2{"<b>LỄ TÂN</b><br/>Sau khi xuất:<br/>kết quả khai báo?"}:::lt
    K46["<b>LỄ TÂN</b><br/>K46 Xác nhận đã khai báo<br/>Đã xuất → Đã khai báo"]:::lt
    K47["<b>LỄ TÂN</b><br/>K47 Báo lỗi xuất hoặc gửi<br/>Đã xuất → Lỗi"]:::lt
    K48["<b>LỄ TÂN</b><br/>K48 Thử lại sau lỗi<br/>Lỗi → Sẵn sàng"]:::lt
    K49["<b>LỄ TÂN</b><br/>K49 Khai báo lại, có lý do<br/>Đã khai báo → Sẵn sàng"]:::lt
    K50["<b>HỆ THỐNG</b><br/>K50 Xoá dữ liệu cá nhân của hồ sơ<br/>khi hết thời hạn lưu CF-25<br/>Đã khai báo → giữ"]:::ht
    G1["<b>HẠN KHAI BÁO — CF-04</b><br/>khác nhau theo loại khách: trong nước hay nước ngoài<br/>khách trong nước là quốc tịch nội tệ<br/>mốc tính từ giờ Check-in thực của phòng-đơn"]:::ht
    G2["<b>LIÊN QUAN LUỒNG 4</b><br/>đóng ngày cảnh báo khi còn hồ sơ quá hạn<br/>hoặc phòng-đơn đã Check-in mà chưa có hồ sơ"]:::ht
    G3["<b>LIÊN QUAN LUỒNG 10</b><br/>khách yêu cầu ẩn danh hoá: hồ sơ Đã khai báo<br/>giữ nguyên tới hết thời hạn lưu, chỉ đánh dấu"]:::ht
    E1(["KẾT THÚC<br/>Đã khai báo — giữ tới hết CF-25"]):::xong
    E2(["KẾT THÚC<br/>dữ liệu cá nhân đã xoá"]):::xong

    S0 --> K43
    K43 --> Q1
    Q1 -- "thiếu khách hoặc giấy tờ,<br/>bổ sung ở Luồng 1" --> K44
    K44 --> Q1
    Q1 -- "đủ" --> K45
    K45 --> Q2
    Q2 -- "nộp thành công" --> K46
    Q2 -- "xuất hoặc gửi lỗi" --> K47
    K47 --> K48
    K48 --> Q1
    K46 --> E1
    E1 -. "khách đổi thông tin có trong file" .-> K44
    E1 -. "cần khai báo lại" .-> K49
    K49 --> Q1
    E1 -. "hết thời hạn lưu" .-> K50
    K50 --> E2
    G1 -.-> Q1
    G2 -.-> Q1
    G3 -.-> E1
```

### 2.7 Luồng 7 — Khiếu nại và đền bù

Chức năng: [F-13-01](features/F-13-01-ghi-khieu-nai.md) · [F-13-02](features/F-13-02-den-bu-bang-tien.md) · [F-13-03](features/F-13-03-theo-doi-xu-ly.md)

```mermaid
flowchart TB
    classDef lt fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>khách phàn nàn"]):::batdau
    K51["<b>LỄ TÂN</b><br/>K51 Ghi khiếu nại<br/>— → Mở"]:::lt
    Q1{"<b>LỄ TÂN</b><br/>Khiếu nại đang Mở:<br/>xử lý thế nào?"}:::lt
    K52["<b>LỄ TÂN</b><br/>K52 Nhận xử lý, chỉ định người phụ trách<br/>Mở → Đang xử lý"]:::lt
    Q2{"<b>LỄ TÂN</b><br/>Khiếu nại đang xử lý:<br/>làm gì tiếp?"}:::lt
    K55["<b>LỄ TÂN</b><br/>K55 Ghi đền bù bằng tiền từ khiếu nại<br/>Mở hoặc Đang xử lý → giữ"]:::lt
    K53["<b>LỄ TÂN</b><br/>K53 Đóng khiếu nại, ghi kết quả<br/>Mở hoặc Đang xử lý → Đã xong"]:::lt
    K54["<b>LỄ TÂN</b><br/>K54 Mở lại khiếu nại, có lý do<br/>Đã xong → Mở"]:::lt
    K56["<b>HỆ THỐNG</b><br/>K56 Che mô tả khiếu nại của khách đã ẩn danh hoá<br/>mọi trạng thái → giữ"]:::ht
    G1["<b>LIÊN QUAN LUỒNG 2</b><br/>đền bù tiền ghi vào Folio bằng dịch vụ đền bù,<br/>chỉ khi đơn còn phòng-đơn Giữ chỗ hoặc Đang ở,<br/>tối đa tới số khách còn nợ của bill chịu ghi, lý do bắt buộc"]:::ht
    G2["<b>KHI CF-29 TẮT — mặc định</b><br/>đền bù ghi thẳng ở Folio không cần khiếu nại,<br/>gắn vào khiếu nại sau là thao tác liên kết"]:::ht
    G3["<b>SỰ KIỆN TỪ LUỒNG 10</b><br/>khách bị ẩn danh hoá"]:::ht
    E1(["KẾT THÚC<br/>khiếu nại Đã xong"]):::xong

    S0 --> K51
    K51 --> Q1
    Q1 -- "nhận xử lý" --> K52
    Q1 -- "đền bù tiền ngay" --> K55
    Q1 -- "không cần xử lý" --> K53
    K52 --> Q2
    Q2 -- "đền bù tiền" --> K55
    K55 --> Q2
    Q2 -- "xử lý xong" --> K53
    K53 --> E1
    E1 -. "khách phản hồi lại" .-> K54
    K54 --> Q1
    G1 -.-> K55
    G2 -.-> K55
    G3 --> K56
    K56 -.-> Q1
```

### 2.8 Luồng 8 — Kho: nhập, chuyển, kiểm kê

Chức năng: [F-12-03](features/F-12-03-nhap-kho.md) · [F-12-04](features/F-12-04-dieu-chinh-kiem-ke-phieu-kiem-ke.md) · [F-12-05](features/F-12-05-ghi-kho-tu-dong-va-doi-soat-giao-dich.md) · [F-12-06](features/F-12-06-duyet-phieu-kiem-ke.md) · [F-12-07](features/F-12-07-chuyen-kho.md)

```mermaid
flowchart TB
    classDef qk fill:#fff8e1,stroke:#f9a825,color:#e65100
    classDef ql fill:#e0f2f1,stroke:#00796b,color:#004d40
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>hàng về kho hoặc cần điều hàng giữa các kho"]):::batdau
    K57["<b>QUẢN LÝ KHO</b><br/>K57 Lập phiếu nhập kho (nhiều dòng)<br/>— → Phiếu nhập đã nhập"]:::qk
    K81["<b>QUẢN LÝ KHO</b><br/>K81 Huỷ phiếu nhập kho<br/>Đã nhập → Đã huỷ"]:::qk
    K58["<b>QUẢN LÝ KHO</b><br/>K58 Chuyển kho giữa hai kho<br/>— → Dòng sổ kho đã ghi"]:::qk
    G0["<b>SỰ KIỆN TỪ LUỒNG 2</b><br/>giao dịch bán sản phẩm,<br/>huỷ hoặc thay thế giao dịch"]:::ht
    K59["<b>HỆ THỐNG</b><br/>K59 Ghi kho tự động theo giao dịch<br/>— → Dòng sổ kho đã ghi"]:::ht
    G1["<b>ĐIỀU KIỆN GHI KHO</b><br/>sản phẩm có bật kho, ngày = ngày hệ thống,<br/>chuyển kho: hai kho khác nhau, tồn kho nguồn đủ"]:::ht
    G2["<b>TỒN ÂM</b><br/>bán không bị chặn khi thiếu tồn,<br/>tồn âm thì cảnh báo quản lý — Luồng 11"]:::ht
    E1(["KẾT THÚC<br/>dòng sổ kho đã ghi — chỉ ghi thêm"]):::xong
    S1(["BẮT ĐẦU<br/>kiểm kê hàng của một kho"]):::batdau
    K60["<b>QUẢN LÝ KHO</b><br/>K60 Lập phiếu kiểm kê, nhập số đếm<br/>— → Nháp"]:::qk
    Q1{"<b>QUẢN LÝ KHO</b><br/>Phiếu nháp:<br/>ghi hay bỏ?"}:::qk
    K62["<b>QUẢN LÝ KHO</b><br/>K62 Xoá phiếu nháp<br/>Nháp → Đã xoá"]:::qk
    K61["<b>QUẢN LÝ KHO</b><br/>K61 Ghi phiếu kiểm kê<br/>Nháp → Đã ghi hoặc Chờ duyệt"]:::qk
    D1{"<b>HỆ THỐNG</b><br/>Có dòng lệch vượt<br/>ngưỡng giá trị CF-21?"}:::ht
    W{"<b>PHIẾU CHỜ DUYỆT</b><br/>người thứ hai, khác người lập<br/>và người gửi, quyết định"}:::ql
    K63["<b>QUẢN LÝ</b><br/>K63 Duyệt phiếu kiểm kê<br/>Chờ duyệt → Đã ghi"]:::ql
    K64["<b>QUẢN LÝ</b><br/>K64 Từ chối phiếu kiểm kê<br/>Chờ duyệt → Từ chối"]:::ql
    E2(["KẾT THÚC<br/>phiếu đã xoá"]):::xong
    E3(["KẾT THÚC<br/>phiếu Đã ghi, tồn đã điều chỉnh"]):::xong
    E4(["KẾT THÚC<br/>phiếu Từ chối, không ghi kho"]):::xong

    S0 --> K57
    S0 --> K58
    G0 --> K59
    K57 --> E1
    K57 --> K81
    K81 --> E1
    K58 --> E1
    K59 --> E1
    G1 -.-> K57
    G1 -.-> K58
    G2 -.-> K59
    S1 --> K60
    K60 --> Q1
    Q1 -- "bỏ" --> K62
    K62 --> E2
    Q1 -- "ghi" --> K61
    K61 --> D1
    D1 -- "không" --> E3
    D1 -- "có" --> W
    W -- "duyệt" --> K63
    W -- "từ chối" --> K64
    K63 --> E3
    K64 --> E4
```

### 2.9 Luồng 9 — Buồng phòng

Chức năng: [F-05-03](features/F-05-03-cap-nhat-trang-thai-buong-phong.md)

```mermaid
flowchart TB
    classDef bp fill:#e8eaf6,stroke:#3949ab,color:#1a237e
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px

    S0(["BẮT ĐẦU<br/>phòng có trạng thái buồng phòng"]):::batdau
    Q1{"<b>TRẠNG THÁI BUỒNG PHÒNG</b><br/>Dirty, Cleaning, Clean,<br/>Inspected hoặc DoNotDisturb"}:::bp
    K65["<b>BUỒNG PHÒNG</b><br/>K65 Cập nhật trạng thái buồng phòng<br/>năm trạng thái, chuyển tự do"]:::bp
    K66["<b>HỆ THỐNG</b><br/>K66 Đặt phòng về Dirty<br/>khi Check-out, đổi phòng, đóng ngày"]:::ht
    K67["<b>HỆ THỐNG</b><br/>K67 Trả trạng thái buồng phòng<br/>về giá trị trước Check-out"]:::ht
    G1["<b>SỰ KIỆN TỪ LUỒNG 1</b><br/>Check-out, đổi phòng (phòng cũ)"]:::ht
    G2["<b>SỰ KIỆN TỪ LUỒNG 4</b><br/>đóng ngày khi CF-27 bật:<br/>trừ phòng DoNotDisturb và phòng có cập nhật<br/>sau thời điểm đóng ngày"]:::ht
    G3["<b>SỰ KIỆN TỪ LUỒNG 1</b><br/>hoàn tác Check-out,<br/>chỉ khi chưa ai cập nhật sau Check-out"]:::ht
    G4["<b>HIỂN THỊ SƠ ĐỒ PHÒNG — không phải trạng thái lưu</b><br/>khoá phòng lấn lên trên,<br/>rồi trạng thái phòng-đơn, rồi buồng phòng"]:::ht
    G5["<b>LIÊN QUAN LUỒNG 1</b><br/>Check-in cảnh báo mềm<br/>khi phòng chưa Clean hoặc Inspected"]:::ht

    S0 --> Q1
    Q1 -- "nhân viên cập nhật,<br/>một hoặc nhiều phòng" --> K65
    K65 --> Q1
    G1 --> K66
    G2 --> K66
    K66 --> Q1
    G3 --> K67
    K67 --> Q1
    G4 -.-> Q1
    Q1 -.-> G5
```

### 2.10 Luồng 10 — Hồ sơ khách

Chức năng: [F-03-03](features/F-03-03-khach-hang.md) · [F-03-05](features/F-03-05-an-danh-hoa-khach.md) · [F-03-07](features/F-03-07-gop-khach.md) · [F-03-08](features/F-03-08-sao-chep-ho-so-khach-tu-khach-san-khac.md)

```mermaid
flowchart TB
    classDef lt fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    classDef qt fill:#fce4ec,stroke:#ad1457,color:#880e4f
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>khách cần có hồ sơ ở khách sạn"]):::batdau
    K68["<b>LỄ TÂN</b><br/>K68 Tạo hồ sơ khách<br/>— → Bình thường"]:::lt
    K69["<b>LỄ TÂN</b><br/>K69 Sao chép hồ sơ khách<br/>từ khách sạn khác<br/>— → Bình thường"]:::lt
    Q1{"<b>HỒ SƠ KHÁCH BÌNH THƯỜNG</b><br/>Cần làm gì với hồ sơ?"}:::lt
    K70["<b>LỄ TÂN</b><br/>K70 Xoá hồ sơ chưa được tham chiếu<br/>Bình thường → Đã xoá"]:::lt
    K71["<b>QUẢN TRỊ VIÊN</b><br/>K71 Ẩn danh hoá khách<br/>Bình thường → Đã ẩn danh hoá"]:::qt
    K72["<b>QUẢN TRỊ VIÊN</b><br/>K72 Gộp khách<br/>Bình thường → Đã gộp"]:::qt
    G1["<b>CỔNG ĐIỀU KIỆN — GATE-11</b><br/>chặn: khách đang ở phòng-đơn Check-in,<br/>còn hồ sơ khai báo chưa gửi, hoá đơn nháp cần người mua<br/>chỉ cảnh báo: có phòng-đơn Booked hoặc khiếu nại chưa đóng"]:::ht
    G2["<b>HỆ QUẢ KHI ẨN DANH HOÁ — sự kiện cho các luồng khác</b><br/>che người đặt ở đơn — Luồng 1<br/>hồ sơ khai báo giữ tới hết thời hạn lưu — Luồng 6<br/>hoá đơn giữ chứng từ, che dòng nháp — Luồng 5<br/>che mô tả khiếu nại — Luồng 7<br/>nhật ký core giữ giá trị cũ: ngoại lệ pháp lý chờ pháp chế"]:::ht
    G3["<b>HẾT THỜI HẠN LƯU</b><br/>ẩn danh hoá theo lô,<br/>mỗi lô tối đa CF-10 khách"]:::ht
    G4["<b>SAO CHÉP</b><br/>hồ sơ mới độc lập, không liên kết,<br/>không sao đồng ý, đối tác, nhóm nguồn khách"]:::ht
    E1(["KẾT THÚC<br/>hồ sơ đã xoá"]):::xong
    E2(["KẾT THÚC<br/>Đã ẩn danh hoá — chỉ đọc"]):::xong
    E3(["KẾT THÚC<br/>Đã gộp, trỏ hồ sơ giữ — chỉ đọc"]):::xong

    S0 --> K68
    S0 -- "khách quen ở khách sạn khác" --> K69
    K68 --> Q1
    K69 --> Q1
    Q1 -- "tạo nhầm, chưa dùng" --> K70
    Q1 -- "chủ thể yêu cầu xoá dữ liệu<br/>hoặc hết thời hạn lưu" --> K71
    Q1 -- "hai hồ sơ trùng" --> K72
    K70 --> E1
    K71 --> E2
    K72 --> E3
    G1 -.-> K71
    G1 -.-> K72
    G3 -.-> K71
    G4 -.-> K69
    K71 -.-> G2
```

### 2.11 Luồng 11 — Thông báo tự động

Chức năng: [F-14-04](features/F-14-04-gui-thong-bao-va-nhat-ky-gui.md) · [F-14-05](features/F-14-05-tac-vu-theo-lich-va-nhac.md)

```mermaid
flowchart TB
    classDef lt fill:#e3f2fd,stroke:#1565c0,color:#0d47a1
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    G0(["SỰ KIỆN TỪ CÁC LUỒNG KHÁC<br/>đặt phòng, Check-in, huỷ hoặc NoShow,<br/>phát hành hoá đơn, đổi thông tin khách"]):::batdau
    GL(["LỊCH THEO NGÀY HỆ THỐNG<br/>nhắc trước ngày Check-in, nhắc trước giờ Check-out,<br/>sinh nhật, hạn giữ phòng"]):::batdau
    GA(["CẢNH BÁO VẬN HÀNH<br/>tồn kho âm, đóng ngày lỗi hoặc có cảnh báo,<br/>ca đóng có chênh lệch, đơn kênh không đủ phòng"]):::batdau
    K73["<b>HỆ THỐNG</b><br/>K73 Gửi thông báo tự động<br/>theo sự kiện hoặc lịch, kể cả tự thử lại<br/>— → Dòng nhật ký đã ghi"]:::ht
    Q1{"<b>HỆ THỐNG</b><br/>Kết quả của lần xử lý<br/>được ghi vào dòng nhật ký"}:::ht
    K74["<b>LỄ TÂN</b><br/>K74 Gửi lại bằng tay<br/>tới địa chỉ cũ hoặc địa chỉ khác<br/>— → Dòng nhật ký đã ghi"]:::lt
    K75["<b>HỆ THỐNG</b><br/>K75 Ghi nhận thư trả lại từ nhà cung cấp<br/>— → Dòng nhật ký đã ghi"]:::ht
    K76["<b>HỆ THỐNG</b><br/>K76 Che địa chỉ nhận và thông điệp lỗi<br/>khi khách ẩn danh hoá hoặc hết hạn lưu<br/>Đã ghi → giữ"]:::ht
    G1["<b>HAI NHÓM THÔNG BÁO</b><br/>giao dịch — đặt phòng, huỷ, hoá đơn — không kiểm đồng ý<br/>nhắc và tiếp thị kiểm đồng ý, mặc định chưa đồng ý — Luồng 10<br/>hạn giữ phòng và cảnh báo vận hành là nội bộ, không kiểm đồng ý"]:::ht
    G2["<b>NHẬT KÝ GỬI CHỈ GHI THÊM</b><br/>không bao giờ sửa hay xoá;<br/>thử lại, gửi lại, thư trả lại đều ghi dòng mới<br/>liên kết dòng nguồn"]:::ht
    G3["<b>SỰ KIỆN TỪ LUỒNG 10</b><br/>khách bị ẩn danh hoá"]:::ht
    E1(["KẾT THÚC<br/>Sent — đã gửi"]):::xong
    E2(["KẾT THÚC<br/>Skipped — bỏ qua, kèm lý do"]):::xong
    E3(["KẾT THÚC<br/>Failed — chờ gửi lại tay<br/>khi hết lần thử tự động"]):::xong
    E4(["KẾT THÚC<br/>Bounced — thư trả lại"]):::xong

    G0 --> K73
    GL --> K73
    GA --> K73
    K73 --> Q1
    Q1 -- "gửi được" --> E1
    Q1 -- "thiếu đồng ý, địa chỉ hoặc cấu hình" --> E2
    Q1 -- "lỗi gửi, còn lượt thử theo CF-22" --> K73
    Q1 -- "lỗi gửi, hết lượt thử" --> E3
    E1 -. "nhà cung cấp báo thư trả lại" .-> K75
    K75 --> E4
    E3 -. "lễ tân gửi lại" .-> K74
    E4 -. "lễ tân gửi lại" .-> K74
    K74 --> Q1
    G3 --> K76
    G1 -.-> K73
    G2 -.-> Q1
```

### 2.12 Luồng 12 — Khởi tạo khách sạn và cấu hình

Chức năng: [F-02-01](features/F-02-01-khach-san.md) · [F-02-06](features/F-02-06-khoa-phong.md)

```mermaid
flowchart TB
    classDef qt fill:#fce4ec,stroke:#ad1457,color:#880e4f
    classDef ql fill:#e0f2f1,stroke:#00796b,color:#004d40
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    classDef batdau fill:#ffffff,stroke:#1565c0,color:#0d47a1,stroke-width:2px
    classDef xong fill:#e8f5e9,stroke:#2e7d32,color:#1b5e20,stroke-width:2px

    S0(["BẮT ĐẦU<br/>công ty mở một khách sạn mới"]):::batdau
    G0["<b>CÓ SẴN TRƯỚC</b><br/>quốc tịch do SSO đồng bộ về, PMS KHÔNG nạp (A-58) —<br/>sáu danh mục MOD-01 theo khách sạn, tạo SAU khi có khách sạn (A-97)"]:::ht
    K77["<b>QUẢN TRỊ VIÊN</b><br/>K77 Tạo khách sạn<br/>— → Sử dụng"]:::qt
    G1["<b>CÙNG GIAO DỊCH TẠO KHÁCH SẠN</b><br/>tạo Kho chính, mức thuế và phí mặc định, giờ chuẩn nhận và trả phòng<br/>hệ thống tạo ngày hệ thống — Luồng 4<br/>(NGOÀI giao dịch: sau commit, không đồng bộ, lỗi không chặn tạo khách sạn) MOD-14 bổ sung bộ mẫu và quy tắc thông báo chung — Luồng 11"]:::ht
    CFG["<b>QUẢN TRỊ VIÊN — CẤU HÌNH, không phải key</b><br/>khu vực, tầng, loại phòng, phòng · loại dịch vụ, dịch vụ,<br/>gán dịch vụ cấu hình, thuế và phí, sản phẩm, kho<br/>nhóm nguồn khách, đối tác · bảng giá<br/>sao chép danh mục từ khách sạn khác · kiểm tra sẵn sàng"]:::ht
    Q1{"<b>QUẢN LÝ</b><br/>Có phòng hỏng<br/>hoặc cần bảo trì?"}:::ql
    K78["<b>QUẢN LÝ</b><br/>K78 Khoá phòng<br/>— → Khoá đang hiệu lực"]:::ql
    Q2{"<b>QUẢN LÝ</b><br/>Khoá đang hiệu lực:<br/>làm gì tiếp?"}:::ql
    K79["<b>QUẢN LÝ</b><br/>K79 Gia hạn khoá<br/>đóng khoá cũ, mở khoá mới cùng lý do"]:::ql
    K80["<b>QUẢN LÝ</b><br/>K80 Đóng khoá<br/>Đang hiệu lực → Đã đóng"]:::ql
    G2["<b>KHOÁ PHÒNG CHỈ THÊM VÀ ĐÓNG</b><br/>không sửa, không xoá, để giữ lịch sử<br/>hỏng tạm thời bắt buộc có ngày cuối dự kiến<br/>ngừng phục vụ dài hạn thì không có<br/>không đổi trạng thái buồng phòng — Luồng 9"]:::ht
    G3["<b>LIÊN QUAN LUỒNG 1</b><br/>phòng đang có khách: chặn khi khoá bắt đầu<br/>trước ngày trả; trùng đơn tương lai: cảnh báo,<br/>đơn bị trùng phải xếp lại phòng"]:::ht
    E1(["KẾT THÚC<br/>khoá đã đóng, phòng nhận khách lại"]):::xong

    S0 --> K77
    G0 -.-> K77
    K77 -.-> G1
    K77 --> CFG
    CFG --> Q1
    Q1 -- "có" --> K78
    K78 --> Q2
    Q2 -- "cần kéo dài" --> K79
    K79 --> Q2
    Q2 -- "đã sửa xong hoặc hết hạn" --> K80
    K80 --> E1
    G2 -.-> K78
    G3 -.-> K78
```

### 2.13 Luồng 13 — Xem dữ liệu (không có key quy trình)

Chỉ đọc: danh sách → chi tiết → xuất. Không đổi trạng thái hồ sơ nên không có key; các chức năng này nằm ở [§4](#4-chức-năng-không-đổi-trạng-thái-không-phải-key-quy-trình).

```mermaid
flowchart TB
    classDef ht fill:#eceff1,stroke:#607d8b,color:#37474f
    V0["<b>MỌI TÁC NHÂN</b><br/>Xem danh sách → chi tiết → xuất"]:::ht
```

### 2.14 Bảng trạng thái — người giữ hồ sơ và key đi ra

Nhìn từ **trạng thái** (để kiểm không sót mũi tên): hồ sơ đang ở trạng thái nào, ai giữ, thì key nào làm tiếp được. Đích của từng key ở cột `Từ → Sang` của [§3](#3-bảng-key). Máy kiểm tự suy bảng này từ §3 và báo lệch (khai `flow.states` + `flow.noRecordRow` ở `_config.json`). Mã trạng thái có tiền tố đối tượng (A-17): `RR.` = phòng-đơn; các đối tượng khác (hoá đơn, ca, khai báo…) thêm khi nháp luồng của chúng.

| Trạng thái | Người giữ hồ sơ | Key đi ra |
|---|---|---|
| Chưa có hồ sơ | — | K01, K02, K03, K13, K14, K15, K19, K20, K22, K26, K32, K37, K43, K51, K57, K58, K59, K60, K68, K69, K73, K74, K75, K77, K78 |
| RR.Booked | Lễ tân | K04, K05, K08, K09 |
| RR.Checkin | Lễ tân | K06, K07, K10 |
| RR.Checkout | Lễ tân | K11 |
| RR.Cancel | Lễ tân | K12 |
| RR.NoShow | Lễ tân | K12 |
| GD.DaGhi | Thu ngân | K16, K17 (K18 đã bỏ) |
| GD.DaHuy | — (trạng thái cuối) | — |
| PT.DaGhi | Kế toán | K21 |
| PT.DaDao | — (trạng thái cuối) | — |
| NG.Mo | Lễ tân (ca đêm), Quản lý | K23, K24, K25 |
| CA.Mo | Thu ngân (chủ ca) | K27, K31, K36 |
| CA.ChoDuyet | Quản lý (người thứ hai); chủ ca có thể rút | K28, K29, K30 |
| CA.Dong | — (trạng thái cuối, bất biến) | — |
| KT.HieuLuc | Thu ngân (chủ ca) | K33 |
| KT.ChoXacNhan | Quản lý (người thứ hai); chủ ca có thể huỷ | K33, K34, K35 |
| KT.DaXacNhan | Thu ngân (chủ ca) | K33 |
| KT.BiTuChoi | — (trạng thái cuối) | — |
| KT.DaHuy | — (trạng thái cuối) | — |
| HD.Draft | Kế toán | K38, K39 |
| HD.Signed | Kế toán | K40, K41 |
| HD.Issued | Kế toán | K40, K42 |
| HD.Adjusted | Kế toán | K40 |
| HD.Cancelled | — (trạng thái cuối) | — |
| HD.Replaced | — (trạng thái cuối) | — |
| HD.Bo | — (trạng thái cuối) | — |
| KB.ChuaDu | Lễ tân (bổ sung khách, giấy tờ) | K44 |
| KB.SanSang | Lễ tân | K44, K45 |
| KB.DaXuat | Lễ tân | K44, K45, K46, K47 |
| KB.Loi | Lễ tân | K44, K48 |
| KB.DaKhaiBao | Lễ tân | K44, K49, K50 |
| KN.Mo | Lễ tân (người phụ trách) | K52, K53, K55, K56 |
| KN.DangXuLy | Lễ tân (người phụ trách) | K53, K55, K56 |
| KN.DaXong | Lễ tân | K54, K56 |
| SK.DaGhi | — (sổ kho chỉ ghi thêm, trạng thái cuối) | — |
| PN.DaNhap | Quản lý kho | K81 |
| PN.DaHuy | — (trạng thái cuối) | — |
| KK.Nhap | Quản lý kho | K61, K62 |
| KK.ChoDuyet | Quản lý (người thứ hai) | K63, K64 |
| KK.DaGhi | — (trạng thái cuối) | — |
| KK.TuChoi | — (trạng thái cuối) | — |
| KK.Bo | — (trạng thái cuối) | — |
| BP.Dirty | Buồng phòng | K65, K66, K67 |
| BP.Cleaning | Buồng phòng | K65, K66 |
| BP.Clean | Buồng phòng | K65, K66 |
| BP.Inspected | Buồng phòng | K65, K66 |
| BP.DoNotDisturb | Buồng phòng, Lễ tân | K65, K66 |
| KH.BinhThuong | Lễ tân, Quản trị viên | K70, K71, K72 |
| KH.AnDanh | — (trạng thái cuối, chỉ đọc) | — |
| KH.DaGop | — (trạng thái cuối, chỉ đọc, trỏ hồ sơ giữ) | — |
| KH.Bo | — (trạng thái cuối) | — |
| TB.DaGhi | — (nhật ký chỉ ghi thêm, không bao giờ sửa hay xoá) | K76 |
| KS.SuDung | Quản trị viên | — |
| KP.HieuLuc | Quản lý | K79, K80 |
| KP.Dong | — (trạng thái cuối) | — |

### 2.15 Điểm cần nhớ

- **Đơn không có trạng thái riêng** (A-18). Trạng thái đơn tính từ các phòng-đơn theo 6 điều kiện có thứ tự (SM-01, INV-11): có phòng-đơn Checkin → đơn Checkin; có Booked và có Checkout → đơn Checkin; chỉ có Booked → Booked; hết Booked và Checkin, có Checkout → Checkout; toàn Cancel/NoShow có ít nhất một Cancel → Cancel; toàn NoShow → NoShow. Đơn chỉ sang trạng thái cuối khi thoả DC-16 (mọi bill bằng 0).
- **Đổi phòng (K06) không đổi `Status`** nên ghi "giữ"; không ghi `StatusDateSystem` / `PrevStatusDateSystem` (D89). Xếp phòng (K04) cũng "giữ" nhưng là điều kiện bắt buộc của K05 (bước 1 của XF-04: phải có `RoomId`).
- **Check-in (K05) bị chặn khi đơn đang tạm giữ** (`IsHold` true, GATE-02, D93). Cờ này bỏ bằng "Xác nhận đặt phòng" — thuộc Sửa đơn (F-06-04), **không phải key** (A-18). Check-in còn chặn khi thiếu giấy tờ khách (bước 5A, D88) — khách trong phòng là F-06-09, ở §4.
- **K07, K08, K09 đòi mọi bill = 0** (GATE-03 cho Check-out; GATE-04 cho Huỷ và NoShow; DC-16 cho phòng cuối của đơn) — phần ghi tiền thuộc **luồng 2**. K08 và K09 có thể kèm ghi phí huỷ (`CANCEL_FEE`, XF-11 bước 3) — là một giao dịch của luồng 2.
- **K09 (NoShow)** chỉ khi ngày hệ thống ≥ ngày nhận (XF-11 bước 2). **Huỷ hoặc NoShow từ 2 phòng-đơn trở lên, hoặc phòng-đơn đã từng hoàn tác Check-in, bắt buộc có lý do** (mục 12 của hợp đồng).
- **Hoàn tác (K10, K11, K12) chỉ cùng ngày hệ thống** (GATE-12), do Lễ tân làm (A-19), là hành động nhạy cảm (lý do bắt buộc, nhật ký trước và sau). Điều kiện riêng: K10 trong CF-48 phút kể từ lúc Check-in và Folio không còn giao dịch hiệu lực; K11 không có phòng-đơn khác giữ phòng và không có bill trong hoá đơn còn hiệu lực (không khôi phục ngày trả đã cắt khi rời sớm); K12 không còn `CANCEL_FEE` hiệu lực, phòng đã bị giữ thì `RoomId` đặt trống để xếp lại.
- **Check-out làm phòng thành Dirty** (EV-08, đồng bộ trong giao dịch) — thuộc luồng 9 (buồng phòng).
- **Thao tác hàng loạt (XF-26)** chạy lại K05, K07, K08, K09 theo từng dòng, mỗi dòng một giao dịch; không có key riêng (A-18, xem §4).
- **Sổ cái chỉ ghi thêm** (INV-01): không sửa, không xoá. "Sửa" là huỷ giao dịch cũ (K16) rồi tự ghi một giao dịch mới (K13…K15). Lệnh gộp «Huỷ và ghi lại» (K18) đã bỏ 2026-12-11, Folio #68; số K18 không dùng lại, `ReferentType` Replace chỉ còn để đọc dữ liệu cũ. "Huỷ" (K16) tạo một giao dịch **đảo dấu** toàn bộ và đưa cả cặp sang trang 100 (bill tự bằng 0). Vì vậy `GD.DaHuy` gồm cả giao dịch gốc lẫn giao dịch đảo; không có key đi ra từ trạng thái này (SM-06).
- **K16 chỉ trong ngày hệ thống**, giao dịch chưa từng huỷ, chưa ở trang 100, bill không nằm trong hoá đơn còn hiệu lực (SM-06, GATE-07). Sau ngày đó hoặc sau đóng ngày chỉ còn **K19** (Kế toán, lý do bắt buộc, hành động nhạy cảm): ghi giao dịch mới vào sổ quỹ chung, có `ReferentId` trỏ giao dịch gốc, **không** đảo kiểu huỷ (trang 100); dạng (c) ghi dòng đối ứng có `Total` bằng số đối của giao dịch gốc (BR-M08-094 c).
- **K13, K14, K15 cùng qua GATE-09:** ngày giao dịch = ngày hệ thống (luồng 4); dịch vụ tiền mặt cần ca đang mở (luồng 3); bill đích chưa nằm trong hoá đơn còn hiệu lực (luồng 5). Folio và bill đích được điền sẵn theo DC-17 (công tắc `AutoMoveToMain` của đơn).
- **K13 gồm cả "ghi đền bù"** (`M08-F02-ADD_COMPENSATION`, gọi từ khiếu nại ở luồng 7) và "giảm giá toàn đơn" (`ADD_DISCOUNT`, nhạy cảm). **Phí huỷ** (`CANCEL_FEE`) cũng là một lần K13/K15 ghi **trước** K08/K09 của luồng 1 (XF-11 bước 3).
- **K14** có 4 biến thể (ngày, giờ, phụ phí đến sớm, phụ phí về muộn), chống tính trùng, chạy theo lô (CF-10, CF-11). Thao tác hàng loạt của K13 (XF-26) là thao tác con, không là key (A-18).
- **K15** gom 4 loại `PaymentKind`: Payment, Deposit, Refund, Receivable. "Ghi thanh toán thay khách bỏ đi" (`PAY_ON_BEHALF`) là hành động nhạy cảm (mục 12).
- **Folio và bill không có trạng thái lưu riêng:** số dư bill = Σ `Total` các giao dịch hiệu lực (INV-02); "đóng sổ Folio" suy ra từ **đơn hoàn tất** (DC-16, GAP-16) — giống trạng thái đơn ở A-18. Hoàn tác Check-out (K11) làm Folio "mở sổ lại".
- **K20, K21 (phiếu thu công nợ đối tác):** không gắn đơn, không đổi bill của đơn, không gắn ca vì không dùng tiền mặt; dịch vụ tiền mặt bị chặn ở giai đoạn 1 (XF-30 bước 2). Phiếu ghi sai thì **đảo** (lý do bắt buộc), không sửa.
- **Tác nhân:** SRS ghi K19 "kế toán hoặc quản lý" và K20 "thu ngân hoặc kế toán"; ở đây gán Kế toán cho cả hai (Q-15). K13…K17 gán Thu ngân theo bảng tác nhân ở A-16 (SRS ghi "nhân viên" hoặc "lễ tân hoặc thu ngân").
- **Ngày hệ thống là dữ liệu, không phải trạng thái.** Mỗi khách sạn có đúng một dòng `TimeSystem` giữ ngày D; chỉ có MỘT trạng thái `NG.Mo`. Đóng ngày, Mở lại ngày và Sửa ngày đổi **giá trị** ngày nên ghi "giữ" (SM-03). Mọi giao dịch mang đúng ngày hệ thống lúc commit (VW-01, DC-01).
- **K22 là key hệ thống:** MOD-11 nhận EV-18 đồng bộ, cùng giao dịch với việc tạo khách sạn (luồng 12), và tạo đúng một dòng `TimeSystem` (INV-24). Hệ thống làm, không có quyền.
- **K23 Đóng ngày** lấy khoá độc quyền `TimeSystem` rồi chạy cổng GATE-05: mỗi module đăng ký kiểm phần của mình (mã NA-01…NA-37, mục 3.5 của hợp đồng). Còn vướng mức **Chặn** thì không đóng; vướng mức **Cảnh báo cần lý do** thì phải có lý do (10 đến 500 ký tự); một lần chạy trả đủ mọi vướng. Ngày sau khi đóng không vượt ngày đồng hồ UTC+7 cộng 1. Kết quả ghi `NightAuditLog` (Close) kèm niêm phong số liệu, rồi phát EV-10. Các kiểm đó nằm ở luồng khác (phòng sắp trả — luồng 1; tiền phòng — luồng 2; ca đang mở — luồng 3…) và **không phải key** của luồng 4.
- **Sau khi đóng ngày**, giao dịch của ngày vừa đóng **không huỷ được** (INV-12) — chỉ điều chỉnh bằng K19 (luồng 2).
- **K24 Mở lại ngày:** chỉ khi dòng `NightAuditLog` mới nhất là Close (cấm mở lại hai lần liên tiếp), lý do bắt buộc, trong `CF-30` giờ kể từ lúc đóng. **CF-30 mặc định là 0 nên Mở lại ngày mặc định không dùng được** (D93); khách sạn cần thì đặt số giờ lớn hơn 0. Quá hạn thì sửa sai bằng K19.
- **K25 Sửa ngày hệ thống:** chỉ khi chưa có dữ liệu nghiệp vụ mang ngày từ `FromDate` (GATE-06); ngày mới N không lớn hơn ngày đồng hồ cộng 1; N lớn hơn ngày của dòng Close mới nhất (muốn lùi thì dùng K24 từng ngày); không còn phòng-đơn Checkin khi N lớn hơn ngày hiện tại; lý do bắt buộc. Dùng chủ yếu khi khách sạn mới nhập sai ngày bắt đầu.
- **Rà soát dữ liệu (F-11-06, XF-33) và Nhật ký đóng ngày (F-11-04) chỉ đọc** nên ở §4. Rà soát chạy lại các kiểm NA theo từng ngày ở chế độ Scan, không ghi, không khoá `TimeSystem`.
- **Tác nhân:** SRS ghi Đóng ngày do "Nhân viên ca đêm", Mở lại ngày do Quản lý, Sửa ngày hệ thống do "Quản trị viên hoặc Quản lý". Gán Lễ tân (ca đêm) cho K23 và Quản lý cho K24, K25 (Q-18).
- **Ca là phiên làm việc của MỘT người với MỘT két tiền**, độc lập với ngày kinh doanh: một ca có thể kéo qua lúc đóng ngày, báo cáo bàn giao ca chia giao dịch theo ngày kinh doanh bằng mốc đóng ngày (K36, EV-10). Tối đa một ca chưa đóng cho mỗi (người dùng, khách sạn) (INV-18).
- **Ba trạng thái ca:** Đang mở (`Open`), Chờ duyệt đóng (`PendingClose`), Đã đóng (`Closed`). **Ca đã đóng bất biến** (INV-18): sai thì sửa bằng giao dịch mới ở ca đang mở, không mở lại ca.
- **K27 Đóng ca** gồm hai kết cục do **hệ thống** quyết theo ngưỡng CF-05 (không phải hai key): không vượt ngưỡng hoặc khách sạn không đặt ngưỡng thì Đã đóng ngay; vượt ngưỡng thì Chờ duyệt đóng. Chủ ca nhập tiền đếm thực tế (đếm mù); chênh lệch khác 0 cần lý do; không đóng được khi còn khoản chi Chờ xác nhận; đếm lại bị giới hạn bởi CF-20 (lần xem chênh lệch đầu ghi `FirstCountedCash`, `FirstCountedAt`, `RecountCount`).
- **Chờ duyệt đóng:** ca không nhận giao dịch tiền mặt. Duyệt (K29) phải do người **khác** chủ ca; từ chối (K30) hoặc chủ ca rút (K28) đưa ca về Đang mở để đếm lại.
- **K31 Đóng ca cưỡng bức** là hành động nhạy cảm: quản lý bắt buộc đếm tiền và nhập lý do; dùng cho ca quên đóng vì ca đang mở chặn đóng ngày (luồng 4) (từ decisions Shift #47: mọi ca còn mở của người khác đều chặn đóng ngày; CF-24 đã bỏ).
- **Khoản nộp két / chi tiền mặt (K32…K35)** chỉ phục vụ đối soát tiền mặt của ca, **không phải sổ chi phí**. Khoản chi vượt hạn mức CF-19 vẫn ghi được nhưng ở Chờ xác nhận và vẫn tính vào tiền kỳ vọng; người xác nhận khác người chi; bị từ chối thì không còn tính vào tiền kỳ vọng (BR-M10-081). Chưa đặt CF-19 thì mọi khoản chi ghi thẳng, không cần xác nhận. Huỷ khoản chỉ làm được ở ca đang mở của chính người ghi, và ca Chờ duyệt đóng khoá việc này.
- **Dữ liệu phụ, không là key (§4):** sửa tiền đầu ca (`M10-F01-EDIT_OPENING`, thuộc F-10-01), danh sách ca và báo cáo bàn giao (F-10-05), ngưỡng và tham số (F-10-06), danh mục ca (F-10-09).
- **Bốn key K32…K35 cùng chung chức năng F-10-08**, như K08, K09 cùng F-06-08.
- **Tác nhân:** SRS ghi mở ca, đóng ca, ghi và huỷ khoản là "Lễ tân; Thu ngân (chủ ca)"; duyệt, từ chối, đóng cưỡng bức, xác nhận khoản chi là Quản lý. Gán Thu ngân cho nhóm đầu theo bảng tác nhân (Q-21).
- **Hoá đơn lập theo bill của đơn hoàn tất** (DC-15, DC-16), không theo giao dịch lẻ, không lập sớm (D35, GAP-40). Một hoá đơn gồm bill của một hoặc nhiều đơn hoàn tất cùng khách sạn. Vượt CF-14 thì gộp dòng (nếu bật) hoặc tách thành nhiều bản nháp theo nhóm bill.
- **Hoá đơn "còn hiệu lực"** là Đã ký, Đã phát hành, Đã điều chỉnh: các hoá đơn này **khoá bill** của nó (INV-13). Đã huỷ và Đã thay thế mở khoá; bản nháp không khoá. Bill bị khoá thì luồng 2 không cho huỷ, chuyển hay ghi thêm vào bill đó.
- **Điều chỉnh và thay thế** là hoá đơn mới (có quan hệ với hoá đơn gốc), đi qua đúng vòng lập nháp → ký → phát hành (K37, K39, K40). Hoá đơn điều chỉnh chỉ có dòng lấy từ bill điều chỉnh của luồng 2 (K19), **không có dòng nhập tay** (KT-4). Hoá đơn thay thế nhận lại bill của hoá đơn gốc khi ký; khi hoá đơn thay thế sang Đã phát hành thì hoá đơn gốc sang Đã thay thế; huỷ hoá đơn thay thế khi còn Đã ký thì trả khoá về cho gốc (GAP-05). Điều chỉnh có thể làm nhiều lần trên gốc Đã phát hành hoặc Đã điều chỉnh; thay thế và huỷ chỉ khi gốc là Đã phát hành.
- **K40 gom ba kết cục** do loại hoá đơn đang phát hành: hoá đơn thường (Đã ký → Đã phát hành), hoá đơn điều chỉnh (gốc → Đã điều chỉnh), hoá đơn thay thế (gốc → Đã thay thế). Phát hành lỗi hoặc quá hạn chờ thì giữ Đã ký, thử lại có giới hạn và đối soát với nhà cung cấp trước khi phát hành lại; bị từ chối vì ngày giờ phát hành thì không tăng số lần thử và người dùng xử lý theo KT-2.
- **Thao tác con, không là key (A-18):** "Ký và phát hành" một bước (`SIGN_ISSUE`) là K39 rồi K40 chạy liền; "Thử lại" (`RETRY`) và "Đối soát" (`RECONCILE`) là thao tác con của K40; sửa bản nháp (`EDIT`, `VALIDATE`, `PREVIEW_DRAFT`) là thao tác con của K37.
- **Huỷ, điều chỉnh, thay thế hoá đơn đã phát hành làm qua phần mềm chỉ khi nhà cung cấp khai khả năng đó.** Không có thì xử lý ở cổng nhà cung cấp, phần mềm **ghi nhận tay** cho huỷ, còn điều chỉnh và thay thế bị khoá (OQ-M09-050, D86). Ba nhà cung cấp (M-Invoice, FAST, Viettel) chưa có tài liệu API ngoài mã của người dùng nên các điểm HD-1…HD-4 và KT-1…KT-14 là điểm chờ đã áp mặc định — gắn `[CẦN XÁC NHẬN]` ở tệp chức năng (A-12).
- **Ngày lập hoá đơn** là ngày đồng hồ UTC+7 lúc ký (GAP-25); việc ngày ký nội bộ hay ngày nhà cung cấp ký còn chờ kế toán thuế (KT-2).
- **Huỷ, thay thế, điều chỉnh là hành động nhạy cảm** (lý do bắt buộc, nhật ký trước và sau — mục 12). Gửi hoá đơn tới email người mua do luồng 11 làm khi nhận sự kiện phát hành (EV-12).
- **Đóng ngày (luồng 4)** kiểm lại phần hoá đơn qua cổng (MOD-09 đăng ký kiểm); không phải key của luồng này.
- **Tác nhân:** SRS ghi lập nháp, ký, phát hành là "Kế toán; Hệ thống", điều chỉnh, thay thế, huỷ là "Kế toán; Quản lý". Gán Kế toán cho K37…K42 (Q-24).
- **Hồ sơ khai báo luôn tính từ dữ liệu đang có**, các sự kiện (khách vào, rời, đổi phòng, Check-out, đổi ngày, hoàn tác, sửa giấy tờ, họ tên, quốc tịch, ngày sinh) chỉ để làm mới (XF-15 bước 1, 2). Vì vậy hệ thống có hai key: **K43 lập hồ sơ** lần đầu khi khách vào phòng, và **K44 làm mới** — gom MỌI chuyển trạng thái do dữ liệu khách đổi (Chưa đủ ↔ Sẵn sàng, Lỗi hoặc Đã xuất quay lại, Đã khai báo → Chưa đủ). Tách K43 khỏi K44 vì công cụ kiểm chỉ coi một key là "tạo hồ sơ" khi nó không có trạng thái nguồn. Mốc đến của mọi khách trong phòng là giờ Check-in thực của phòng-đơn, không phải giờ riêng của khách, để nhập muộn không dời được hạn.
- **Hạn khai báo khác nhau theo loại khách** (CF-04): khách trong nước và khách nước ngoài. **Khách trong nước = quốc tịch nội tệ `IsMainCurrency`** (A-15), thay `IsDomestic` của SRS (xem §6).
- **Hồ sơ Chưa đủ** khi thiếu khách hoặc thiếu số giấy tờ và loại giấy tờ. Ngoại lệ: khách tick "không có giấy tờ" và dưới ngưỡng tuổi CF-47 (mặc định 12) không bị tính thiếu (PC-2 — ngưỡng chờ pháp chế). Phòng-đơn Check-in chưa gán khách vẫn có hồ sơ Chưa đủ và vẫn tính quá hạn.
- **K45 Xuất file** đúng định dạng cổng dịch vụ công (PC-1: còn thiếu lược đồ hoặc file mẫu của cổng — OQ-M07-001); trên 500 hồ sơ thì xuất nhiều lô; file tạm tự xoá sau thời hạn CF-04. Xuất và xuất lại đều là hành động nhạy cảm (mục 12): xuất không cần lý do nhưng có nhật ký; **K49 Khai báo lại bắt buộc có lý do**.
- **Đã khai báo giữ nguyên tới hết CF-25** (mặc định 10 năm). Khách đổi thông tin có trong file của bộ chuyển đổi (họ tên, quốc tịch, số giấy tờ, loại giấy tờ, ngày đến) thì hồ sơ về Chưa đủ để khai báo lại phần thay đổi (K44). Hoàn tác Check-in (luồng 1) với hồ sơ chưa khai báo thì hồ sơ thôi dùng (`IsObsolete`); đã khai báo thì giữ nguyên và ghi chú "Cần huỷ khai báo" (PC-9, chờ pháp chế).
- **Ẩn danh hoá khách (luồng 10)** không xoá hồ sơ Đã khai báo còn trong thời hạn lưu: chỉ đánh dấu `ErasureRequestedAt` và ẩn khỏi ba màn thường; nhật ký vẫn giữ giá trị cũ — đây chính là điểm chờ pháp chế Q-05 (PC-4). Hết CF-25 thì **K50** xoá các cột dữ liệu cá nhân bằng tác vụ nền riêng.
- **Đóng ngày (luồng 4)** có hai kiểm mức Cảnh báo của MOD-07: còn hồ sơ quá hạn và phòng-đơn đã Check-in mà chưa có hồ sơ nào. Không phải key của luồng 6.
- **Chỉ đọc và cấu hình ở §4:** nhắc khai báo quá hạn (F-07-04), hạn khai báo và thời hạn lưu (F-07-05), danh sách khách giao công an (F-07-07). F-07-01 nằm ở K43, K44 vì là chức năng sở hữu việc lập và làm mới hồ sơ (kiểu F-11-01 ở K22).
- **Tác nhân:** SRS ghi xuất file, xác nhận, báo lỗi, thử lại, khai báo lại là Lễ tân; lập, làm mới và xoá dữ liệu cá nhân là Hệ thống (Q-27).
- **Khiếu nại chỉ để ghi nhớ**, không bắt buộc trừ khi CF-29 Bật (D43). Ba trạng thái: Mở (`Open`), Đang xử lý (`InProgress`, thêm ở cuối theo CR-02), Đã xong (`Resolved`). **SM-08 là "đề xuất"**: nguồn cũ chỉ có Mở và Đã xong; Đang xử lý, phân công người phụ trách và mở lại do hợp đồng thêm.
- **K52** gom hai thao tác con "phân công người phụ trách" và "bắt đầu xử lý". **K53** đóng khiếu nại phải có ghi chú kết quả; đền bù đã ghi ở Folio mà chưa gắn khiếu nại nào chỉ **nhắc**, không chặn (D43). **K54** mở lại phải có lý do; việc mở lại xoá `ResolvedNote`, `ResolvedDate` (nhật ký chỉ ghi lý do mở lại).
- **K55 Ghi đền bù bằng tiền từ khiếu nại** dùng dịch vụ gán `COMPENSATION` như một dịch vụ thường: người dùng nhập một ô Số tiền đền bù (dương), số lượng hệ thống gán −1, **lý do bắt buộc**. Chỉ khi đơn còn phòng-đơn nhóm Giữ chỗ hoặc Đang ở; chọn phòng liên quan và bill chịu ghi; số tiền không vượt số khách còn nợ của bill, phần vượt nhân viên tự đền ngoài hệ thống; **không hạn mức và không người duyệt** (D32 — điểm đền bù còn chờ người dùng xác nhận lại). Là hành động nhạy cảm (mục 12). Giao dịch đền bù tạo ra là một giao dịch của luồng 2 (trạng thái `GD.DaGhi`).
- **Hai đường ghi đền bù:** (1) từ khiếu nại (K55) — luôn dùng được và là đường duy nhất khi CF-29 Bật; (2) ghi thẳng ở Folio, không cần khiếu nại — chỉ khi CF-29 Tắt (mặc định), thuộc luồng 2. Khi CF-29 Bật, lệnh ghi đền bù thẳng ở Folio bị từ chối.
- **Gắn và gỡ liên kết không là key** (A-18, "liên kết không phải trạng thái"): gắn đền bù đã ghi ở Folio vào khiếu nại, gắn hoàn tiền sau Check-out, gỡ đền bù hoặc hoàn tiền gắn nhầm — chỉ nối `Complaint.TransactionId` / `RefundTransactionId` với giao dịch có sẵn, không ghi, huỷ hay chuyển giao dịch, không đổi số dư bill. Gỡ liên kết là hành động nhạy cảm (lý do bắt buộc, chỉ ghi nhật ký). Chúng nằm trong chức năng F-13-02 và F-13-03 (đã ở §3, ứng với K52…K55).
- **K56 (hệ thống):** khi khách bị ẩn danh hoá (luồng 10), MOD-13 ghi đè mô tả của khiếu nại của khách đó — **kể cả khiếu nại chưa đóng** — bằng giá trị "ĐÃ ẨN DANH"; chỉ xử lý khiếu nại của khách sạn trong sự kiện vì hồ sơ khách tách theo khách sạn (D75). Việc có che cả ghi chú xử lý `ResolvedNote` và cách che là điểm chờ pháp chế (Q-05, PC-4).
- **Cổng chặn:** GATE-11 (ẩn danh hoá) chỉ **cảnh báo** khi khách còn khiếu nại chưa đóng — là kiểm của MOD-13, không phải key.
- **Tác nhân:** SRS ghi cả F01, F02, F03 là "Lễ tân, Quản lý — hai vai trò cùng dùng mọi mã hành động, core cấu hình sau (D12)". Gán Lễ tân cho K51…K55 (Q-30).
- **Sổ kho chỉ ghi thêm** (INV-01): Nhập (`Import`), Xuất (`Export`, số lưu dương), Điều chỉnh (`Adjustment`, có dấu). Tồn = Σ Import + Σ Adjustment − Σ Export theo (kho, sản phẩm), **tính khi xem, không lưu** (INV-09); tồn của sản phẩm là tổng các kho (D93). Vì vậy dòng sổ kho chỉ có MỘT trạng thái `SK.DaGhi` và không có key đi ra, giống giao dịch ở luồng 2. Dòng kho chỉ có với sản phẩm bật kho (`Product.UseWarehouse`) và mang ngày hệ thống (INV-20, luồng 4).
- **K59 (hệ thống) gom ba nguồn ghi tự động** từ giao dịch của luồng 2: bán ghi Export ở kho của dòng bán (kho của dịch vụ, trống thì Kho chính); huỷ giao dịch hoặc dòng điều chỉnh số lượng âm ghi Import đối ứng (chỉ khi giao dịch gốc đã sinh Export, GAP-18); thay thế giao dịch ghi Import rồi Export. **Không chặn bán khi thiếu tồn** (GAP-09); tồn âm thì phát cảnh báo cho quản lý (luồng 11).
- **K57 Lập phiếu nhập kho và K81 Huỷ phiếu nhập kho (A-197):** một phiếu nhập vào MỘT kho, nhiều sản phẩm (mỗi sản phẩm một dòng, không trùng), ghi trong MỘT giao dịch: mỗi dòng là một dòng `Import` mang `StockReceiptId`. Lưu là vào kho ngay (không nháp, không duyệt). Nhập sai thì K81 huỷ cả phiếu: ghi cho từng dòng một dòng `Export` đối ứng (cùng `StockReceiptId`, ngày hệ thống lúc huỷ), không xoá, không sửa dòng cũ; lý do bắt buộc; tồn âm sau huỷ chỉ cảnh báo (EV-13). Không ghi giá, hoá đơn hay danh mục nhà cung cấp — chỉ tên nhà cung cấp gõ tay. `PN.DaHuy` là trạng thái cuối.
- **K58 Chuyển kho:** một phiếu một sản phẩm, ghi trong một giao dịch một Export ở kho nguồn và một Import ở kho đích cùng `TransferId`. Hai kho khác nhau và cùng khách sạn; kho đích đang Sử dụng; kho nguồn Sử dụng hoặc Ngừng sử dụng (để chuyển nốt tồn ra khỏi kho đã ngừng, OQ-M12-031); tồn kho nguồn không nhỏ hơn số chuyển (không cho tồn âm).
- **Phiếu kiểm kê** thuộc đúng một kho. Mỗi dòng là một sản phẩm và được ghi bằng một giao dịch riêng dưới khoá `Product`, lệnh mang `ExpectedStock`: tồn đổi giữa lúc xem và lúc ghi thì hiện lại để xác nhận. **K61 là một key có hai kết cục do hệ thống quyết theo CF-21** (như đóng ca ở luồng 3): không đặt CF-21 hoặc không dòng nào lệch vượt ngưỡng giá trị (số lượng lệch × đơn giá chép lúc ghi dòng) thì Đã ghi ngay và ghi các dòng Adjustment vào sổ kho; có dòng vượt thì Chờ duyệt và **không ghi dòng kho nào** tới khi duyệt. Gửi duyệt chỉ khi ngày kiểm kê không nhỏ hơn ngày hệ thống; phiếu qua ngày chỉ còn Từ chối rồi lập phiếu mới.
- **K63 Duyệt và K64 Từ chối:** người thứ hai, **khác người lập và người gửi**; ghi chú duyệt hoặc lý do từ chối bắt buộc. Đã ghi và Từ chối là trạng thái cuối; đếm lại thì lập phiếu mới.
- **K62 Xoá phiếu chỉ với phiếu Nháp** (`KK.Bo` là trạng thái cuối, như xoá bản nháp hoá đơn ở luồng 5). Kết quả riêng của từng dòng phiếu (Chưa ghi, Đã ghi, Khớp, Tồn đã đổi, Bỏ qua do sản phẩm không còn theo dõi kho) là chi tiết của dòng, **không** là trạng thái của phiếu nên không có mã.
- **Đóng ngày (luồng 4)** có kiểm của MOD-12; không phải key của luồng này. **Xem tồn, sổ biến động, đối soát** là chỉ đọc (F-12-01, F-12-02; F-12-05 đã ở K59).
- **Tác nhân:** SRS ghi tên người dùng ở module là "Nhân viên kho" (cộng Thu ngân ở nhập và chuyển kho, Quản lý ở lập phiếu), còn bảng tổng quan ghi "Quản lý kho". Gộp thành MỘT tác nhân `QUAN_LY_KHO` (A-16); duyệt và từ chối phiếu là Quản lý (Q-33).
- **Trạng thái buồng phòng là cột `Room.HousekeepingStatus`** do MOD-05 làm chủ duy nhất: Dirty, Cleaning, Clean, Inspected, DoNotDisturb (thêm ở cuối theo CR-02). **Chuyển tự do giữa năm trạng thái** (GAP-15) nên K65 là MỘT key cho mọi cặp, trạng thái nguồn là cả năm. Phòng ngừng sử dụng thì chặn; trạng thái đã đổi từ lúc mở màn hình thì `ERR-STATE`.
- **Hiển thị sơ đồ phòng không phải trạng thái lưu**: ghép từ ba nguồn theo thứ tự ưu tiên — khoá phòng hiệu lực (hỏng, ngừng phục vụ) lấn lên trên; rồi trạng thái phòng-đơn (đang ở, sắp trả, đã đặt); rồi buồng phòng. Các nhãn "trống, đang ở, đã đặt, sắp trả, hỏng" của sơ đồ là quy tắc hiển thị của MOD-05 (SM-04) nên **không có mã trạng thái** ở luồng này.
- **K66 (hệ thống) gom ba nguồn kích hoạt**: (1) Check-out — xử lý đồng bộ trong giao dịch Check-out, chỉ đặt Dirty khi chưa có cập nhật buồng phòng sau giờ rời thực, và ghi `HousekeepingUpdatedAt` bằng giờ rời thực; (2) Đổi phòng — phòng cũ về Dirty, đồng bộ trong giao dịch đổi phòng, lỗi ghi Dirty thì đổi phòng không thành công; (3) Đóng ngày — chỉ khi CF-27 bật, đặt phòng đang ở về Dirty (không đồng bộ), trừ phòng DoNotDisturb và phòng có cập nhật sau thời điểm đóng ngày.
- **K67 (hệ thống)**: hoàn tác Check-out (luồng 1) trả trạng thái về giá trị trước Check-out (`PrevHousekeepingStatus`), nhưng chỉ khi chưa ai cập nhật buồng phòng sau Check-out (so `HousekeepingUpdatedAt` với giờ rời thực).
- **Cập nhật nhiều phòng, đổi nhanh, chế độ gọn cho màn hình nhỏ** đều là thao tác con của K65 (A-18). Cập nhật nhiều phòng chạy bằng lô (SM-09, mỗi phòng một giao dịch riêng, có kết quả từng phòng, có "Tiếp tục" khi lô dừng do ngày hệ thống đổi).
- **Chỉ xem ở §4:** Lịch phòng (F-05-01) và Bảng phòng (F-05-02). **Tạo đơn kéo thả (F-05-04) là K02 của luồng 1**; **khoá phòng** (hỏng, ngừng phục vụ) làm ở MOD-02 (luồng 12), không phải ở luồng này.
- **Liên quan luồng 1:** Check-in cảnh báo mềm khi phòng chưa Clean hoặc Inspected; danh sách phòng đổi xếp theo Inspected, Clean rồi còn lại.
- **Tác nhân:** SRS ghi cập nhật tay là "Nhân viên buồng phòng, lễ tân, GM" dùng chung; gán Buồng phòng cho K65, Hệ thống cho K66, K67 (Q-36).
- **Hồ sơ khách tách theo khách sạn** (D75): cùng một người ở hai khách sạn là hai hồ sơ độc lập. Ẩn danh hoá và gộp chỉ trong một khách sạn; sao chép là tạo hồ sơ MỚI độc lập, không liên kết, không tự đồng bộ, không sao đồng ý nhận thông báo, đối tác hay nhóm nguồn khách (D77).
- **SRS không có máy trạng thái riêng cho khách.** Bốn trạng thái ở đây **suy từ hai cờ** `IsAnonymized` và `MergedIntoId` (Q-40): Bình thường (cả hai không), Đã ẩn danh hoá (`IsAnonymized` true, `MergedIntoId` trống), Đã gộp (`IsAnonymized` true và `MergedIntoId` trỏ hồ sơ giữ), và Đã xoá (K70). Hồ sơ Đã ẩn danh hoá và Đã gộp **chỉ đọc**: khoá Sửa, Đồng ý nhận thông báo, Ẩn danh hoá, Gộp (BR-M03-061); `IsAnonymized` chỉ đặt true bằng ẩn danh hoá hoặc gộp (BR-M03-064); cả hai không hoàn tác.
- **K68 và K69 là hai cách tạo hồ sơ** (chức năng khác nhau, như K01 và K02). K68 cảnh báo mềm khi trùng khách trong khách sạn (cùng số giấy tờ hoặc cùng điện thoại) và gồm lệnh "tạo hoặc tìm khách" khi gán khách vào phòng-đơn ở luồng 1. K69 ghi nhật ký khách sạn nguồn và đích nhưng không ghi số giấy tờ; **cơ sở pháp lý khi hai khách sạn là hai pháp nhân khác nhau còn chờ pháp chế** (PC-13).
- **K70 chỉ xoá khi hồ sơ chưa được tham chiếu** (BR-M03-059: đếm tham chiếu qua mọi khoá ngoại, DC-12). Đã có đơn, khách trong phòng, hoá đơn… thì không xoá được, chỉ còn ẩn danh hoá hoặc gộp.
- **K71 Ẩn danh hoá** theo yêu cầu của chủ thể dữ liệu (Nghị định 13/2023) hoặc khi hết thời hạn lưu: ghi đè họ tên, số giấy tờ, ngày sinh, điện thoại, email, địa chỉ, ghi chú (ghi đè để xoá thông tin, không phải che khi hiển thị, D90) và huỷ mọi đồng ý nhận thông báo; nhật ký chỉ ghi "ai, khi nào, khách nào". **Nhật ký của core vẫn giữ giá trị cũ của các lần sửa trước — đây là ngoại lệ pháp lý chờ pháp chế (Q-05, GAP-23, PC-4, CO-3).** Ẩn danh hoá theo lô khi hết thời hạn lưu (chia lô tối đa CF-10 khách, mỗi dòng một giao dịch) là thao tác con của K71 (A-18).
- **Hệ quả sang luồng khác** (sự kiện EV-24, không phải key của luồng này): người đặt trong đơn bị che (luồng 1); hồ sơ khai báo Đã khai báo giữ nguyên tới hết CF-25 và chỉ đánh dấu `ErasureRequestedAt` (luồng 6, rồi xoá cột cá nhân khi hết hạn); hoá đơn giữ chứng từ theo CF-09 và che dòng nháp (luồng 5); mô tả khiếu nại bị che kể cả khiếu nại chưa đóng (luồng 7). **Bản sao dữ liệu cá nhân không có khoá khách** (thông tin khách nhập tay của bill, người mua nhập tay trên hoá đơn, ghi chú đơn) **không tự che**: MOD-03 chỉ liệt kê mã đặt phòng của khách và dẫn tới chức năng xoá thông tin khách của bill ở luồng 2; phạm vi còn chờ pháp chế (PC-11).
- **K72 Gộp:** hai hồ sơ khác nhau, cùng khách sạn, chưa ẩn danh hoá, chưa bị gộp. Hồ sơ bị gộp bị che như ẩn danh hoá và `MergedIntoId` trỏ hồ sơ giữ; đồng ý nhận thông báo lấy giá trị chặt nhất của mỗi kênh cho hồ sơ giữ; các module khác tự đổi tham chiếu trong bảng của mình khi nhận sự kiện (EV-30), hồ sơ khai báo Đã khai báo của khách bị gộp chuyển sang khách giữ khi khách giữ chưa có hồ sơ cùng phòng-đơn.
- **Cổng GATE-11 là kiểm của MOD-03 gọi các module khác, không phải key:** chặn ẩn danh hoá khi khách đang ở phòng-đơn Check-in, còn hồ sơ khai báo chưa gửi, có hoá đơn nháp cần người mua; gộp thì chặn khi còn hồ sơ khai báo Sẵn sàng, Đã xuất hoặc Lỗi. Khách có phòng-đơn Booked hoặc khiếu nại chưa đóng chỉ cảnh báo.
- **Chỉ dữ liệu:** đồng ý nhận thông báo (F-03-04) ở §4; sửa hồ sơ khách là thao tác con của F-03-03. **Nhóm nguồn khách (F-03-01) và Đối tác (F-03-02) là danh mục, để ở luồng 12.**
- **Tác nhân:** SRS ghi tạo, sao chép, xoá khách là "Lễ tân, Nhân viên chăm sóc khách hàng"; ẩn danh hoá và gộp là "Quản trị viên, Người phụ trách dữ liệu". Gộp "Nhân viên chăm sóc khách hàng" vào Lễ tân và "Người phụ trách dữ liệu" vào Quản trị viên, không thêm tác nhân (Q-39).
- **Nhật ký gửi là sổ chỉ ghi thêm** (INV-01): mỗi lần xử lý ghi đúng MỘT dòng với kết quả Sent, Failed hoặc Skipped (kèm lý do); **Pending không bao giờ được ghi**. Thử lại, gửi lại bằng tay và báo thư trả lại **ghi dòng MỚI** liên kết dòng nguồn (`PreviousLogId`), dòng cũ không đổi. Vì vậy dòng nhật ký chỉ có MỘT trạng thái `TB.DaGhi`; **Sent, Failed, Skipped, Bounced là cột `Status` của dòng, không là trạng thái chuyển** (giống dòng sổ kho ở A-41 và giao dịch ở A-24). Trùng lặp bị chặn bằng khoá `DedupKey`.
- **K73 gom ba nguồn kích hoạt** (A-23): (1) sự kiện nghiệp vụ — đặt phòng, Check-in, huỷ hoặc không đến, phát hành hoá đơn, đổi thông tin khách; (2) lịch quét theo ngày hệ thống và giờ chuẩn khách sạn — nhắc trước ngày Check-in, nhắc trước giờ Check-out, sinh nhật, hạn giữ phòng (không quét khi ngày hệ thống nhỏ hơn ngày đồng hồ); (3) cảnh báo vận hành nội bộ qua kênh Internal — tồn kho âm, đóng ngày lỗi hoặc có cảnh báo, ca đóng có chênh lệch, đơn kênh không đủ phòng. Cộng việc **tự thử lại** khi Failed theo CF-22. Nút "Chạy ngay" của quản lý (F-14-05) là thao tác con.
- **Hai nhóm thông báo:** thông báo **giao dịch** (xác nhận đặt phòng, huỷ, hoá đơn) không kiểm đồng ý; thông báo **nhắc và tiếp thị** kiểm đồng ý nhận thông báo theo kênh, mặc định chưa đồng ý (luồng 10; mẫu nên có `{{OptOutText}}`, GAP-12). Nhắc hạn giữ phòng và cảnh báo vận hành là thông báo nội bộ cho quản lý, không kiểm đồng ý. Kênh email mặc định bật, SMS mặc định tắt; thông báo huỷ đã gửi không rút lại được khi hoàn tác huỷ (luồng 1).
- **K74 Gửi lại bằng tay** chỉ với dòng Failed hoặc Bounced (kênh email hoặc SMS). **Gửi lại tới địa chỉ khác là hành động nhạy cảm** (lý do bắt buộc, mục 12), nhật ký thao tác **không** ghi địa chỉ nhận (CO-3). Điểm liên quan dữ liệu cá nhân còn chờ pháp chế: nhà cung cấp gửi thông báo có thể đặt ở nước ngoài, và giờ yên tĩnh, trần số tin mỗi khách mỗi ngày chưa quyết (PC-5, PC-12).
- **K75, K76 là hệ thống:** K75 ghi dòng Bounced mới khi nhà cung cấp báo thư trả lại. **K76** là ngoại lệ duy nhất của "không bao giờ sửa": khi khách bị ẩn danh hoá (luồng 10) hoặc hết hạn lưu CF-26, địa chỉ nhận thành `***` và thông điệp lỗi thành "Đã xoá thông tin cá nhân" — ghi đè để xoá dữ liệu cá nhân, không phải che khi hiển thị; trạng thái dòng giữ nguyên (nên ghi "giữ"). Cùng loại với việc che mô tả khiếu nại (luồng 7) và xoá dữ liệu cá nhân hồ sơ khai báo (luồng 6); **nhật ký của core vẫn giữ giá trị cũ — điểm chờ pháp chế Q-05**.
- **Cấu hình ở §4:** mẫu (F-14-01), quy tắc (F-14-02), nhà cung cấp (F-14-03). Khi tạo khách sạn, hệ thống tạo bộ mẫu và quy tắc chung còn thiếu (nhận sự kiện tạo khách sạn) — thuộc **luồng 12**, không phải luồng này. **Cảnh báo vận hành nội bộ (F-14-06)** chỉ xem và đánh dấu đã xem.
- **Tác nhân:** SRS ghi F04 là "Hệ thống; Lễ tân; Quản lý khách sạn"; gán Lễ tân cho K74, Hệ thống cho K73, K75, K76 (Q-42).
- **Luồng 12 chủ yếu là cấu hình:** đa số chức năng của MOD-01…04 là danh mục có cờ **Sử dụng / Ngừng sử dụng**; theo A-18 cờ không là key nên chúng ở §4. Chỉ hai đối tượng có vòng đời thật: **khách sạn** (tạo) và **khoá phòng** (thêm, gia hạn, đóng). Việc ngừng sử dụng khách sạn hoặc phòng là cờ khi sửa, không phải key. SRS không có máy trạng thái riêng cho khách sạn và khoá phòng; ba mã `KS.SuDung`, `KP.HieuLuc`, `KP.Dong` là mô hình hoá của khung (Q-46).
- **K77 Tạo khách sạn (XF-01 bước 2):** tên, mã, giờ chuẩn nhận và trả phòng (CF-07, bắt buộc, không có mặc định), ngày hệ thống bắt đầu (điền sẵn hôm nay UTC+7, sửa được), tham số vận hành CF-10… (có mặc định, không bắt buộc nhập); sao chép mức thuế và phí mặc định; tạo Kho chính. **Cùng giao dịch:** hệ thống tạo ngày hệ thống (luồng 4; lỗi thì không tạo khách sạn — INV-24). **Ngoài giao dịch (sau commit, không đồng bộ, lỗi KHÔNG chặn tạo khách sạn):** MOD-14 bổ sung bộ mẫu và quy tắc thông báo chung còn thiếu (luồng 11; BR-M02-015). Gán người dùng vào khách sạn thuộc core (luồng phẳng, D12). **Đơn vị của lõi (A-56, A-57):** mỗi khách sạn tương ứng một `Department` của lõi, nối bằng **mã** (mã khách sạn = mã đơn vị); quản trị tạo đơn vị ở lõi **trước**, K77 chọn và kiểm đơn vị theo mã (chưa có thì từ chối) rồi tạo khách sạn — không ghi vào CSDL của lõi.
- **Điều kiện trước K77 và thứ tự cấu hình (XF-01):** chỉ quốc tịch có sẵn (SSO đồng bộ, A-58). Sáu danh mục MOD-01 thuộc riêng từng khách sạn (A-97) nên tạo SAU K77 — **không phải key**; khách sạn mới có danh mục trống cho tới khi có phần tự tạo danh mục mặc định (làm sau). Cấu hình theo thứ tự: danh mục MOD-01 của khách sạn (đơn vị tính trước dịch vụ và sản phẩm); khu vực (có ít nhất một khu vực cho thuê phòng loại Hotel) → tầng, loại phòng, phòng; loại dịch vụ và dịch vụ (Revenue có `RequireRoom`, Payment, Deposit, Refund); gán dịch vụ cấu hình (**bắt buộc `ROOM_DAY`**); nhóm nguồn khách và đối tác mặc định "Khách lẻ" (không có đối tác thì không tạo được đơn); bảng giá (bắt buộc trước khi chạy thật); cấu hình nhà cung cấp hoá đơn và thông báo. **Kiểm tra sẵn sàng (F-02-14)** liệt kê điều kiện còn thiếu; **sao chép danh mục từ khách sạn khác (F-02-15)** dựng nhanh danh mục bán khi khách sạn đích chưa có giao dịch.
- **K78 Khoá phòng:** hai loại — hỏng tạm thời (`OutOfOrder`, **bắt buộc có ngày cuối dự kiến**) và ngừng phục vụ dài hạn (`OutOfService`, không có ngày cuối); khoá nhiều phòng một lần (F-02-05) là thao tác con. **Khoá phòng đang có khách (Check-in)** bị chặn khi khoá bắt đầu trước ngày trả của phòng-đơn đó (GATE-08, luồng 1); khoá trùng đơn tương lai chỉ cảnh báo mềm, đơn bị trùng phải xếp lại phòng.
- **K79 Gia hạn** chỉ với khoá hỏng tạm thời còn hiệu lực: đóng khoá cũ và mở khoá mới cùng lý do trong một giao dịch, không hở; ngày cuối mới phải lớn hơn ngày cũ. **Khoá mới là một hồ sơ khác** (nên K79 chỉ ghi "đang hiệu lực → đã đóng", không tách thêm key tạo). **K80 Đóng khoá** đặt ngày kết thúc thực tế bằng ngày lớn hơn trong ngày hệ thống lúc đóng và ngày bắt đầu khoá. **Khoá chỉ thêm và đóng, không sửa, không xoá**, để giữ lịch sử.
- **Hiệu lực khoá** (`EffectiveFrom`, `EffectiveTo`, `IsOverdue`) là cột **tính ra** của MOD-02 (GAP-34), công bố cho MOD-05 và MOD-06, không là mã trạng thái; "quá hạn" (khoá chưa đóng mà ngày cuối dự kiến đã qua) chỉ để cảnh báo (kiểm khi đóng ngày, luồng 4). **Khoá phòng KHÔNG đổi trạng thái buồng phòng** (BR-M02-048) — hai khái niệm tách biệt, trạng thái buồng phòng ở luồng 9.
- **Quốc tịch (F-01-01):** dùng `Nationality` của lõi, nội tệ `IsMainCurrency` thay `IsDomestic` (A-11, A-15; đã ghi ở §6).
- **Luồng 13 (xem dữ liệu): 19 báo cáo MOD-15** (F-15-01…F-15-19) đều chỉ đọc qua khung nhìn của các module khác (tầng 4) nên ở §4; ô "Tác nhân" ghi người xem chính theo đề xuất, người xem chi tiết từng báo cáo chốt ở GĐ 4. **Sau luồng 12 và 13, §3 ∪ §4 phủ đủ 127 chức năng của SRS cho 15 module giai đoạn 1** (A-13); MOD-16 hoãn (A-05).
- **Tác nhân:** SRS ghi khách sạn, khu vực, tầng, loại phòng, phòng, dịch vụ… là "Quản trị viên"; khoá phòng, phòng thông nhau, ghi chú gắn phòng là "Quản lý khách sạn"; sản phẩm và danh mục kho là "Quản lý kho". K77 là Quản trị viên; K78, K79, K80 là Quản lý (Q-45).

## 3. Bảng key

`Luồng`: **1** Đặt phòng và lưu trú · **2** Ghi tiền: dịch vụ, thanh toán, sổ cái, điều chỉnh · **3** Ca làm việc · **4** Đóng ngày và ngày hệ thống · **5** Hoá đơn điện tử · **6** Khai báo lưu trú · **7** Khiếu nại và đền bù · **8** Kho: nhập, chuyển, kiểm kê · **9** Buồng phòng · **10** Hồ sơ khách: tạo, sao chép, ẩn danh hoá, gộp · **11** Thông báo tự động · **12** Khởi tạo khách sạn và cấu hình (luồng 13 không có key) — key có ở lưu đồ nào (§2) thì ghi luồng đó; máy kiểm đối chiếu hai chiều. `Tình trạng`: **chot** = có chức năng, nằm trong luồng · **hoan** = chức năng hoãn, chưa dựng (quyền "—") · **he-thong** = hệ thống tự làm (quyền "—"). Cột `Hành động nhật ký` = tên giá trị enum ghi vào nhật ký quy trình (`—` nếu không ghi); nhiều giá trị ngăn bằng ` · `. Cột `Từ → Sang`: `RR.Cancel, RR.NoShow → RR.Booked` (nhiều trạng thái nguồn ngăn bằng dấu phẩy) · `— → RR.Booked` (tạo mới) · `RR.Booked → giữ` (không đổi trạng thái) · `—` (không đổi trạng thái hồ sơ). `Hành động nhật ký` và `Quyền` là **đề xuất**, chốt ở GĐ 3 (`enums.md`) và GĐ 4 (tệp chức năng).

| Key | Luồng | Tác nhân | Thao tác | Từ → Sang | Hành động nhật ký | Chức năng | Quyền | Tình trạng |
|---|---|---|---|---|---|---|---|---|
| K01 | 1 | LE_TAN | Tạo đơn theo loại phòng | — → RR.Booked | Create | F-06-02 | Reservation/Create | chot |
| K02 | 1 | LE_TAN | Tạo đơn kéo thả từ sơ đồ phòng | — → RR.Booked | Create | F-05-04 | RoomPlan/CreateReservation | chot |
| K03 | 1 | LE_TAN | Thêm phòng vào đơn | — → RR.Booked | AddRoom | F-06-04 | Reservation/AddRoom | chot |
| K04 | 1 | LE_TAN | Xếp phòng (thủ công hoặc tự động) | RR.Booked → giữ | AssignRoom | F-06-03 · F-06-12 | Reservation/AssignRoom | chot |
| K05 | 1 | LE_TAN | Check-in | RR.Booked → RR.Checkin | CheckIn | F-06-05 | Reservation/CheckIn | chot |
| K06 | 1 | LE_TAN | Đổi phòng | RR.Checkin → giữ | ChangeRoom | F-06-06 | Reservation/ChangeRoom | chot |
| K07 | 1 | LE_TAN | Check-out | RR.Checkin → RR.Checkout | CheckOut | F-06-07 | Reservation/CheckOut | chot |
| K08 | 1 | LE_TAN | Huỷ phòng-đơn | RR.Booked → RR.Cancel | Cancel | F-06-08 | Reservation/Cancel | chot |
| K09 | 1 | LE_TAN | Đánh dấu không đến (NoShow) | RR.Booked → RR.NoShow | NoShow | F-06-08 | Reservation/NoShow | chot |
| K10 | 1 | LE_TAN | Hoàn tác Check-in | RR.Checkin → RR.Booked | UndoCheckIn | F-06-10 | Reservation/UndoCheckIn | chot |
| K11 | 1 | LE_TAN | Hoàn tác Check-out | RR.Checkout → RR.Checkin | UndoCheckOut | F-06-14 | Reservation/UndoCheckOut | chot |
| K12 | 1 | LE_TAN | Hoàn tác Huỷ hoặc NoShow | RR.Cancel, RR.NoShow → RR.Booked | UndoCancel | F-06-15 | Reservation/UndoCancel | chot |
| K13 | 2 | THU_NGAN | Ghi dịch vụ hoặc bán sản phẩm | — → GD.DaGhi | PostService | F-08-02 | Folio/PostService | chot |
| K14 | 2 | THU_NGAN | Tính tiền phòng (theo ngày, theo giờ, phụ phí đến sớm, phụ phí về muộn) | — → GD.DaGhi | PostRoomCharge | F-08-06 | Folio/PostRoomCharge | chot |
| K15 | 2 | THU_NGAN | Ghi thanh toán, đặt cọc, hoàn tiền hoặc công nợ đối tác | — → GD.DaGhi | PostPayment | F-08-03 | Folio/PostPayment | chot |
| K16 | 2 | THU_NGAN | Huỷ giao dịch | GD.DaGhi → GD.DaHuy | CancelTransaction | F-08-04 | Folio/CancelTransaction | chot |
| K17 | 2 | THU_NGAN | Chuyển trang hoặc chuyển Folio | GD.DaGhi → giữ | MoveTransaction | F-08-05 | Folio/MoveTransaction | chot |
| K18 | 2 | THU_NGAN | **ĐÃ BỎ 2026-12-11** (Folio #68) — trước là «Huỷ và ghi lại giao dịch»; nay huỷ bằng K16 rồi ghi mới bằng K13…K15. Giữ hàng để số key liên tục | GD.DaGhi → GD.DaHuy | — | F-08-04 | — | hoan |
| K19 | 2 | KE_TOAN | Điều chỉnh sau Check-out hoặc sau đóng ngày | — → GD.DaGhi | AdjustTransaction | F-08-08 | Folio/Adjust | chot |
| K20 | 2 | KE_TOAN | Thu công nợ đối tác (ghi phiếu thu) | — → PT.DaGhi | CreatePartnerReceipt | F-08-11 | PartnerReceipt/Create | chot |
| K21 | 2 | KE_TOAN | Đảo phiếu thu công nợ | PT.DaGhi → PT.DaDao | ReversePartnerReceipt | F-08-11 | PartnerReceipt/Reverse | chot |
| K22 | 4 | Hệ thống | Khởi tạo ngày hệ thống khi tạo khách sạn (nhận EV-18) | — → NG.Mo | — | F-11-01 | — | he-thong |
| K23 | 4 | LE_TAN | Đóng ngày | NG.Mo → giữ | CloseDay | F-11-02 | NightAudit/CloseDay | chot |
| K24 | 4 | QUAN_LY | Mở lại ngày | NG.Mo → giữ | ReopenDay | F-11-03 | NightAudit/ReopenDay | chot |
| K25 | 4 | QUAN_LY | Sửa ngày hệ thống | NG.Mo → giữ | SetSystemDate | F-11-05 | NightAudit/SetDate | chot |
| K26 | 3 | THU_NGAN | Mở ca | — → CA.Mo | OpenShift | F-10-01 | Shift/Open | chot |
| K27 | 3 | THU_NGAN | Đóng ca (nhập tiền đếm thực tế; Đã đóng hoặc Chờ duyệt đóng tuỳ ngưỡng CF-05) | CA.Mo → CA.Dong · CA.Mo → CA.ChoDuyet | CloseShift | F-10-02 | Shift/Close | chot |
| K28 | 3 | THU_NGAN | Rút yêu cầu đóng ca | CA.ChoDuyet → CA.Mo | WithdrawClose | F-10-02 | Shift/WithdrawClose | chot |
| K29 | 3 | QUAN_LY | Duyệt chênh lệch ca | CA.ChoDuyet → CA.Dong | ApproveShift | F-10-03 | Shift/Approve | chot |
| K30 | 3 | QUAN_LY | Từ chối duyệt chênh lệch ca | CA.ChoDuyet → CA.Mo | RejectShift | F-10-03 | Shift/Reject | chot |
| K31 | 3 | QUAN_LY | Đóng ca cưỡng bức (ca của người khác quên đóng) | CA.Mo → CA.Dong | ForceCloseShift | F-10-04 | Shift/ForceClose | chot |
| K32 | 3 | THU_NGAN | Ghi khoản nộp két hoặc chi tiền mặt (chi vượt hạn mức CF-19 thì Chờ xác nhận) | — → KT.HieuLuc · — → KT.ChoXacNhan | AddCashMovement | F-10-08 | ShiftCashMovement/Add | chot |
| K33 | 3 | THU_NGAN | Huỷ khoản nộp két hoặc chi | KT.HieuLuc, KT.ChoXacNhan, KT.DaXacNhan → KT.DaHuy | VoidCashMovement | F-10-08 | ShiftCashMovement/Void | chot |
| K34 | 3 | QUAN_LY | Xác nhận khoản chi vượt hạn mức | KT.ChoXacNhan → KT.DaXacNhan | ConfirmCashMovement | F-10-08 | ShiftCashMovement/Confirm | chot |
| K35 | 3 | QUAN_LY | Từ chối khoản chi vượt hạn mức | KT.ChoXacNhan → KT.BiTuChoi | RejectCashMovement | F-10-08 | ShiftCashMovement/Reject | chot |
| K36 | 3 | Hệ thống | Ghi mốc đóng ngày vào ca đang mở (nhận EV-10) | CA.Mo → giữ | — | F-10-07 | — | he-thong |
| K37 | 5 | KE_TOAN | Lập hoá đơn nháp từ bill của đơn hoàn tất (hoá đơn thường, hoá đơn điều chỉnh hoặc hoá đơn thay thế) | — → HD.Draft | CreateInvoiceDraft | F-09-01 · F-09-03 | EInvoice/CreateDraft | chot |
| K38 | 5 | KE_TOAN | Xoá bản nháp | HD.Draft → HD.Bo | DeleteInvoiceDraft | F-09-01 | EInvoice/DeleteDraft | chot |
| K39 | 5 | KE_TOAN | Ký hoá đơn | HD.Draft → HD.Signed | SignInvoice | F-09-02 | EInvoice/Sign | chot |
| K40 | 5 | KE_TOAN | Phát hành hoá đơn qua nhà cung cấp (phát hành hoá đơn điều chỉnh hoặc thay thế thì hoá đơn gốc chuyển sang Đã điều chỉnh hoặc Đã thay thế) | HD.Signed → HD.Issued · HD.Issued, HD.Adjusted → HD.Adjusted · HD.Issued → HD.Replaced | IssueInvoice | F-09-02 | EInvoice/Issue | chot |
| K41 | 5 | KE_TOAN | Huỷ hoá đơn đã ký (chưa phát hành) | HD.Signed → HD.Cancelled | CancelSignedInvoice | F-09-02 | EInvoice/CancelSigned | chot |
| K42 | 5 | KE_TOAN | Huỷ hoá đơn đã phát hành | HD.Issued → HD.Cancelled | CancelIssuedInvoice | F-09-03 | EInvoice/CancelIssued | chot |
| K43 | 6 | Hệ thống | Lập hồ sơ khai báo khi khách vào phòng (nhận sự kiện Check-in) | — → KB.ChuaDu | — | F-07-01 | — | he-thong |
| K44 | 6 | Hệ thống | Làm mới hồ sơ khai báo theo dữ liệu khách (nhận sự kiện khách vào, rời, đổi phòng, đổi giấy tờ…; Lễ tân có nút Làm mới) | KB.ChuaDu → KB.SanSang · KB.SanSang → KB.ChuaDu · KB.Loi → KB.ChuaDu · KB.DaXuat → KB.SanSang · KB.DaKhaiBao → KB.ChuaDu | — | F-07-01 | — | he-thong |
| K45 | 6 | LE_TAN | Xuất file khai báo (kể cả xuất lại với lô mới) | KB.SanSang → KB.DaXuat · KB.DaXuat → KB.DaXuat | ExportDeclaration | F-07-02 | Declaration/Export | chot |
| K46 | 6 | LE_TAN | Xác nhận đã khai báo | KB.DaXuat → KB.DaKhaiBao | ConfirmDeclared | F-07-03 | Declaration/Confirm | chot |
| K47 | 6 | LE_TAN | Báo lỗi xuất hoặc gửi | KB.DaXuat → KB.Loi | ReportDeclarationError | F-07-03 | Declaration/ReportError | chot |
| K48 | 6 | LE_TAN | Thử lại sau lỗi | KB.Loi → KB.SanSang | RetryDeclaration | F-07-03 | Declaration/Retry | chot |
| K49 | 6 | LE_TAN | Khai báo lại (lý do bắt buộc) | KB.DaKhaiBao → KB.SanSang | RedeclareStay | F-07-03 | Declaration/Redeclare | chot |
| K50 | 6 | Hệ thống | Xoá dữ liệu cá nhân của hồ sơ Đã khai báo khi hết thời hạn lưu (tác vụ nền) | KB.DaKhaiBao → giữ | — | F-07-06 | — | he-thong |
| K51 | 7 | LE_TAN | Ghi khiếu nại (chọn loại khiếu nại và đơn) | — → KN.Mo | CreateComplaint | F-13-01 | Complaint/Create | chot |
| K52 | 7 | LE_TAN | Nhận xử lý và chỉ định người phụ trách | KN.Mo → KN.DangXuLy | StartComplaint | F-13-03 | Complaint/Start | chot |
| K53 | 7 | LE_TAN | Đóng khiếu nại (ghi chú kết quả bắt buộc; đóng ngay không cần xử lý hoặc đóng sau xử lý) | KN.Mo, KN.DangXuLy → KN.DaXong | ResolveComplaint | F-13-03 | Complaint/Resolve | chot |
| K54 | 7 | LE_TAN | Mở lại khiếu nại (lý do bắt buộc) | KN.DaXong → KN.Mo | ReopenComplaint | F-13-03 | Complaint/Reopen | chot |
| K55 | 7 | LE_TAN | Ghi đền bù bằng tiền từ khiếu nại | KN.Mo, KN.DangXuLy → giữ | CompensateComplaint | F-13-02 | Complaint/Compensate | chot |
| K56 | 7 | Hệ thống | Che mô tả khiếu nại của khách đã ẩn danh hoá, kể cả khiếu nại chưa đóng (nhận EV-24) | KN.Mo, KN.DangXuLy, KN.DaXong → giữ | — | F-13-01 | — | he-thong |
| K57 | 8 | QUAN_LY_KHO | Lập phiếu nhập kho vào một kho, nhiều sản phẩm một phiếu (mỗi dòng ghi một dòng Import) | — → PN.DaNhap | ReceiveStock | F-12-03 | StockReceipt/Create | chot |
| K58 | 8 | QUAN_LY_KHO | Chuyển kho: một phiếu một sản phẩm, ghi Export ở kho nguồn và Import ở kho đích trong một giao dịch | — → SK.DaGhi | TransferStock | F-12-07 | StockTransfer/Create | chot |
| K59 | 8 | Hệ thống | Ghi kho tự động theo giao dịch của Folio (bán ghi Export; huỷ hoặc thay thế ghi Import đối ứng; nhận EV-05, EV-06) | — → SK.DaGhi | — | F-12-05 | — | he-thong |
| K60 | 8 | QUAN_LY_KHO | Lập phiếu kiểm kê và nhập số đếm (phiếu thuộc đúng một kho) | — → KK.Nhap | CreateStockCount | F-12-04 | StockCount/Create | chot |
| K61 | 8 | QUAN_LY_KHO | Ghi phiếu kiểm kê (Đã ghi ngay, hoặc Chờ duyệt khi có dòng lệch vượt ngưỡng CF-21) | KK.Nhap → KK.DaGhi · KK.Nhap → KK.ChoDuyet | PostStockCount | F-12-04 | StockCount/Post | chot |
| K62 | 8 | QUAN_LY_KHO | Xoá phiếu kiểm kê nháp | KK.Nhap → KK.Bo | DeleteStockCount | F-12-04 | StockCount/Delete | chot |
| K63 | 8 | QUAN_LY | Duyệt phiếu kiểm kê (người thứ hai) | KK.ChoDuyet → KK.DaGhi | ApproveStockCount | F-12-06 | StockCount/Approve | chot |
| K64 | 8 | QUAN_LY | Từ chối phiếu kiểm kê (người thứ hai) | KK.ChoDuyet → KK.TuChoi | RejectStockCount | F-12-06 | StockCount/Reject | chot |
| K65 | 9 | BUONG_PHONG | Cập nhật trạng thái buồng phòng và ghi chú của một hoặc nhiều phòng (chuyển tự do giữa năm trạng thái, GAP-15) | BP.Dirty, BP.Cleaning, BP.Clean, BP.Inspected, BP.DoNotDisturb → BP.Cleaning | UpdateHousekeeping | F-05-03 | Housekeeping/Update | chot |
| K66 | 9 | Hệ thống | Đặt phòng về Dirty khi Check-out, khi đổi phòng (phòng cũ), hoặc khi đóng ngày nếu CF-27 bật | BP.Dirty, BP.Cleaning, BP.Clean, BP.Inspected, BP.DoNotDisturb → BP.Dirty | — | F-05-03 | — | he-thong |
| K67 | 9 | Hệ thống | Trả trạng thái buồng phòng về giá trị trước Check-out khi hoàn tác Check-out | BP.Dirty → BP.Clean | — | F-05-03 | — | he-thong |
| K68 | 10 | LE_TAN | Tạo hồ sơ khách (kể cả tạo hoặc tìm khách khi gán khách vào phòng-đơn, và tạo đối tác từ khách) | — → KH.BinhThuong | CreateCustomer | F-03-03 | Customer/Create | chot |
| K69 | 10 | LE_TAN | Sao chép hồ sơ khách từ khách sạn khác (tạo hồ sơ mới ở khách sạn đang làm việc) | — → KH.BinhThuong | CopyCustomer | F-03-08 | Customer/Copy | chot |
| K70 | 10 | LE_TAN | Xoá hồ sơ khách chưa được tham chiếu | KH.BinhThuong → KH.Bo | DeleteCustomer | F-03-03 | Customer/Delete | chot |
| K71 | 10 | QUAN_TRI | Ẩn danh hoá khách (một khách hoặc theo lô; lý do bắt buộc, không hoàn tác) | KH.BinhThuong → KH.AnDanh | AnonymizeCustomer | F-03-05 | Customer/Anonymize | chot |
| K72 | 10 | QUAN_TRI | Gộp hai hồ sơ khách trùng (lý do bắt buộc, không hoàn tác) | KH.BinhThuong → KH.DaGop | MergeCustomer | F-03-07 | Customer/Merge | chot |
| K73 | 11 | Hệ thống | Gửi thông báo tự động theo sự kiện hoặc theo lịch (kể cả cảnh báo vận hành nội bộ và tự thử lại khi Failed theo CF-22; quản lý có nút Chạy ngay), ghi MỘT dòng nhật ký mỗi lần xử lý | — → TB.DaGhi | — | F-14-04 · F-14-05 | — | he-thong |
| K74 | 11 | LE_TAN | Gửi lại thông báo bằng tay (dòng Failed hoặc Bounced; hoặc gửi tới địa chỉ khác — lý do bắt buộc), ghi dòng mới liên kết dòng nguồn | — → TB.DaGhi | ResendNotification | F-14-04 | NotificationLog/Resend | chot |
| K75 | 11 | Hệ thống | Ghi nhận thư trả lại do nhà cung cấp báo: ghi dòng Bounced mới liên kết dòng Sent | — → TB.DaGhi | — | F-14-04 | — | he-thong |
| K76 | 11 | Hệ thống | Che địa chỉ nhận và thông điệp lỗi của các dòng nhật ký khi khách bị ẩn danh hoá (nhận EV-24) hoặc khi hết hạn lưu CF-26 | TB.DaGhi → giữ | — | F-14-04 | — | he-thong |
| K77 | 12 | QUAN_TRI | Tạo khách sạn (tên, mã, giờ chuẩn nhận và trả phòng, ngày hệ thống bắt đầu, tham số vận hành; kèm Kho chính và mức thuế phí mặc định) | — → KS.SuDung | CreateHotel | F-02-01 | Hotel/Create | chot |
| K78 | 12 | QUAN_LY | Khoá phòng (hỏng tạm thời hoặc ngừng phục vụ dài hạn; một hoặc nhiều phòng) | — → KP.HieuLuc | CreateRoomBlock | F-02-06 | RoomBlock/Create | chot |
| K79 | 12 | QUAN_LY | Gia hạn khoá phòng tạm thời: đóng khoá cũ và mở khoá mới cùng lý do trong một giao dịch (khoá mới là hồ sơ mới ở trạng thái đang hiệu lực) | KP.HieuLuc → KP.Dong | ExtendRoomBlock | F-02-06 | RoomBlock/Extend | chot |
| K80 | 12 | QUAN_LY | Đóng khoá phòng | KP.HieuLuc → KP.Dong | CloseRoomBlock | F-02-06 | RoomBlock/Close | chot |
| K81 | 8 | QUAN_LY_KHO | Huỷ phiếu nhập kho (lý do bắt buộc): ghi dòng Export đối ứng cho từng dòng của phiếu, không xoá dòng cũ | PN.DaNhap → PN.DaHuy | CancelStockReceipt | F-12-03 | StockReceipt/Cancel | chot |

## 4. Chức năng không đổi trạng thái (không phải key quy trình)

Mọi chức năng trong `features/` phải nằm **hoặc ở §3 hoặc ở đây** (máy kiểm đối chiếu — `§3 ∪ §4 = features/`; một chức năng chỉ ở MỘT bảng). Dưới đây là chức năng của cả 13 luồng: chức năng đọc, cấu hình, danh mục, thao tác con; luồng 13 (19 báo cáo MOD-15) chỉ có chức năng ở bảng này.

| Chức năng | Tác nhân | Là gì | Vì sao không phải key |
|---|---|---|---|
| F-06-01 | LE_TAN | Xem và tìm đơn: danh sách, chi tiết, xuất | Đọc (`Index`, `Detail`, `Export`) |
| F-06-09 | LE_TAN | Khách trong phòng: thêm, sửa, gỡ khách của phòng-đơn | Thao tác con: điều kiện của K05 (kiểm giấy tờ) và của khai báo lưu trú; không đổi trạng thái phòng-đơn |
| F-06-11 | LE_TAN | Thao tác hàng loạt trên phòng-đơn (xem trước, chạy, thử lại, xem nhật ký lô) | Thao tác con của K05, K07, K08, K09: mỗi dòng đi đúng các bước của key gốc (XF-26, A-18) |
| F-06-13 | LE_TAN | Nhập danh sách khách từ file | Thao tác con của F-06-09 |
| F-08-01 | THU_NGAN | Folio và sổ giao dịch của đơn: xem, lọc; sửa hoặc xoá thông tin khách nhập tay của bill (`FolioPageInfo`) | Đọc; `FolioPageInfo` là dữ liệu phụ để in phiếu, không đổi trạng thái giao dịch |
| F-08-07 | THU_NGAN | Phiếu thanh toán Folio: xem, in | Đọc / in |
| F-08-09 | THU_NGAN | Số dư và kiểm tra điều kiện của Folio (VW-06) | Đọc; là điều kiện (GATE-03, GATE-04) của K07, K08, K09 |
| F-08-10 | QUAN_TRI | Số trang Folio tối đa (CF-08) | Cấu hình khách sạn, không phải thao tác quy trình |
| F-11-04 | KE_TOAN | Nhật ký đóng ngày: xem, lọc | Đọc (`Index`, `Detail`) |
| F-11-06 | QUAN_LY | Rà soát dữ liệu: chạy lại các kiểm NA theo ngày ở chế độ Scan, xem, xuất kết quả | Chỉ đọc: không ghi, không khoá `TimeSystem`, không đổi dữ liệu (XF-33); xuất file chỉ ghi nhật ký người chạy |
| F-10-05 | THU_NGAN | Danh sách ca và báo cáo bàn giao ca: xem, lọc, xem chi tiết, in | Đọc / in |
| F-10-06 | QUAN_LY | Ngưỡng chênh lệch CF-05 và tham số kiểm soát ca (CF-19, CF-20, CF-44, CF-45) | Cấu hình khách sạn, không phải thao tác quy trình |
| F-10-09 | QUAN_LY | Danh mục ca (`ShiftDefinition`): thêm, sửa, ngừng, dùng lại | Danh mục có cờ Sử dụng, không phải trạng thái của hồ sơ quy trình |
| F-09-04 | QUAN_TRI | Cấu hình nhà cung cấp hoá đơn điện tử và thiết lập: thêm, sửa, thử kết nối | Cấu hình khách sạn, không phải thao tác quy trình |
| F-09-05 | KE_TOAN | Ánh xạ mức thuế: thêm, sửa, xoá, nạp mặc định | Danh mục / cấu hình |
| F-09-06 | KE_TOAN | Tra cứu hoá đơn và nhật ký nhà cung cấp: xem, xem file, xem khoá bill, xem nhật ký và nội dung gửi | Đọc |
| F-07-04 | LE_TAN | Nhắc khai báo quá hạn: xem thẻ quá hạn theo loại khách | Đọc |
| F-07-05 | QUAN_TRI | Hạn khai báo và thời hạn lưu: xem, sửa (CF-04, CF-25, CF-47…) | Cấu hình khách sạn, không phải thao tác quy trình |
| F-07-07 | LE_TAN | Danh sách khách lưu trú giao cơ quan công an: xem, xuất, in | Đọc / xuất theo yêu cầu của cơ quan có thẩm quyền, có nhật ký nhưng không đổi hồ sơ khai báo |
| F-13-04 | LE_TAN | Danh sách và tìm kiếm khiếu nại | Đọc |
| F-12-01 | QUAN_LY_KHO | Tồn kho theo sản phẩm: xem tồn hiện tại hoặc tại một ngày, theo kho | Đọc; tồn tính ra từ sổ kho, không lưu (INV-09) |
| F-12-02 | QUAN_LY_KHO | Sổ biến động kho: xem, lọc | Đọc |
| F-05-01 | LE_TAN | Lịch phòng (kiểu A): xem phòng theo ngày, mở đơn, mở form tạo đơn | Đọc; tạo đơn kéo thả là F-05-04 ở luồng 1 |
| F-05-02 | BUONG_PHONG | Bảng phòng theo tầng (kiểu B): xem phòng nhóm theo khu và tầng, mở đơn | Đọc |
| F-03-04 | LE_TAN | Đồng ý nhận thông báo theo kênh (Email, SMS): xem, sửa | Chỉnh cờ dữ liệu của hồ sơ, không đổi trạng thái hồ sơ (A-18); bị khoá khi hồ sơ đã ẩn danh hoá hoặc đã gộp |
| F-14-01 | QUAN_TRI | Mẫu thông báo: xem, thêm, sửa, xoá, xem trước, sao chép mẫu chung | Cấu hình, không phải thao tác quy trình |
| F-14-02 | QUAN_TRI | Quy tắc thông báo: xem, thêm, sửa, xoá, sao chép quy tắc chung, xem quy tắc có hiệu lực | Cấu hình |
| F-14-03 | QUAN_TRI | Cấu hình nhà cung cấp gửi thông báo: thêm, sửa, xoá, kiểm tra kết nối, thiết lập theo khách sạn | Cấu hình |
| F-14-06 | QUAN_LY | Cảnh báo vận hành nội bộ: xem, đánh dấu đã xem | Đọc; "đã xem" là cờ theo người dùng (A-18), không đổi trạng thái hồ sơ |
| F-01-01 | QUAN_TRI | Quốc tịch: dùng `Nationality` của lõi (SSO đồng bộ về, A-58); **chỉ xem / tra cứu** trong PMS (mã, tên, đầu số điện thoại, mã tiền tệ, nội tệ `IsMainCurrency`); thêm, sửa, ngừng làm ở SSO | Danh mục hệ thống do SSO sở hữu (A-58); không thêm cột `IsDomestic` (A-11, A-15) |
| F-01-02 | QUAN_TRI | Hạng khách: xem, thêm, sửa, ngừng / dùng lại | Danh mục theo khách sạn (A-97) có cờ Sử dụng |
| F-01-03 | QUAN_TRI | Đơn vị tính | Danh mục theo khách sạn (A-97) có cờ Sử dụng |
| F-01-04 | QUAN_TRI | Nguồn đặt phòng | Danh mục theo khách sạn (A-97) có cờ Sử dụng |
| F-01-05 | QUAN_TRI | Ghi chú nâng cao | Danh mục theo khách sạn (A-97) có cờ Sử dụng |
| F-01-06 | QUAN_TRI | Loại khiếu nại | Danh mục theo khách sạn (A-97) có cờ Sử dụng |
| F-01-07 | QUAN_TRI | Hình thức thanh toán (nhãn tham khảo trên đơn, D15) | Danh mục theo khách sạn (A-97) có cờ Sử dụng |
| F-02-02 | QUAN_TRI | Khu vực (có khu vực cho thuê phòng loại Hotel) | Danh mục cấu hình của khách sạn |
| F-02-03 | QUAN_TRI | Tầng | Danh mục cấu hình |
| F-02-04 | QUAN_TRI | Loại phòng | Danh mục cấu hình |
| F-02-05 | QUAN_TRI | Phòng: thêm, thêm theo dải, nhập từ file, sửa, đổi loại hoặc ghi chú hàng loạt, khoá hàng loạt | Danh mục cấu hình; khoá hàng loạt là thao tác con của K78 |
| F-02-07 | QUAN_LY | Phòng thông nhau: xem, thêm, xoá | Quan hệ cấu hình giữa hai phòng |
| F-02-08 | QUAN_LY | Ghi chú nâng cao gắn phòng: xem, thêm, xoá | Liên kết cấu hình |
| F-02-09 | QUAN_TRI | Loại dịch vụ | Danh mục cấu hình |
| F-02-10 | QUAN_TRI | Dịch vụ (kể cả giá, thuế, phí) | Danh mục cấu hình |
| F-02-11 | QUAN_LY_KHO | Sản phẩm và liên kết với dịch vụ | Danh mục cấu hình |
| F-02-12 | QUAN_TRI | Gán dịch vụ cấu hình (`ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION`) | Cấu hình |
| F-02-13 | QUAN_TRI | Thuế và phí | Danh mục cấu hình |
| F-02-14 | QUAN_TRI | Kiểm tra sẵn sàng khách sạn: liệt kê điều kiện cấu hình còn thiếu | Chỉ đọc |
| F-02-15 | QUAN_TRI | Sao chép danh mục từ khách sạn khác (dựng nhanh danh mục bán, một lần, khi khách sạn đích chưa có giao dịch) | Tiện ích dựng cấu hình, không có vòng đời; kết quả là các bản ghi danh mục |
| F-02-16 | QUAN_LY_KHO | Danh mục kho | Danh mục cấu hình |
| F-03-01 | QUAN_TRI | Nhóm nguồn khách | Danh mục cấu hình |
| F-03-02 | QUAN_TRI | Đối tác (kể cả tra cứu mã số thuế) | Danh mục cấu hình |
| F-04-01 | QUAN_LY | Bảng giá theo ngày: xem, áp dụng, sao chép giá, xoá giá | Cấu hình giá, không phải thao tác quy trình |
| F-04-02 | QUAN_LY | Bảng giá theo giờ | Cấu hình giá |
| F-04-03 | QUAN_LY | Phụ phí đến sớm và về muộn | Cấu hình giá |
| F-15-01 | QUAN_LY | Báo cáo công suất phòng (Occupancy) | Báo cáo chỉ đọc qua khung nhìn |
| F-15-02 | QUAN_LY | Báo cáo ADR (giá phòng bình quân thực thu) | Báo cáo chỉ đọc |
| F-15-03 | QUAN_LY | Báo cáo RevPAR | Báo cáo chỉ đọc |
| F-15-04 | QUAN_LY | Báo cáo doanh thu theo nhóm dịch vụ | Báo cáo chỉ đọc |
| F-15-05 | QUAN_LY | Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước, City Ledger) | Báo cáo chỉ đọc |
| F-15-06 | QUAN_LY | Danh sách khách đến và đi (Arrival, Departure) | Báo cáo chỉ đọc |
| F-15-07 | QUAN_LY | Báo cáo nhanh cuối ngày của quản lý (Daily Flash) | Báo cáo chỉ đọc |
| F-15-08 | QUAN_LY | Báo cáo Night Audit | Báo cáo chỉ đọc |
| F-15-09 | QUAN_LY | Báo cáo tồn kho | Báo cáo chỉ đọc |
| F-15-10 | QUAN_LY | Dashboard của quản lý khách sạn | Báo cáo chỉ đọc |
| F-15-11 | QUAN_LY | Đối chiếu doanh thu và hoá đơn | Báo cáo chỉ đọc |
| F-15-12 | QUAN_LY | Báo cáo kiểm soát nội bộ | Báo cáo chỉ đọc |
| F-15-13 | QUAN_LY | Doanh thu và số đêm theo nhóm nguồn khách và đối tác | Báo cáo chỉ đọc |
| F-15-14 | QUAN_LY | Khách theo quốc tịch và hạng khách | Báo cáo chỉ đọc |
| F-15-15 | QUAN_LY | Tỷ lệ huỷ và NoShow | Báo cáo chỉ đọc |
| F-15-16 | QUAN_LY | Số đêm lưu trú trung bình và số khách | Báo cáo chỉ đọc |
| F-15-17 | QUAN_LY | Danh sách dịch vụ sử dụng | Báo cáo chỉ đọc |
| F-15-18 | QUAN_LY | Báo cáo thanh toán của khách | Báo cáo chỉ đọc |
| F-15-19 | QUAN_LY | Báo cáo theo đơn | Báo cáo chỉ đọc |
| F-16-01 | QUAN_TRI | Cấu hình kết nối Hotel Link: kết nối, lịch chạy, webhook | Cấu hình khách sạn |
| F-16-02 | QUAN_TRI | Ghép loại phòng với Hotel Link và mặc định cho đơn kênh | Cấu hình khách sạn |
| F-16-04 | Hệ thống | Đẩy số phòng trống lên Hotel Link theo lịch | Không đổi hồ sơ nào của PMS; hàng đợi `ChannelChange` là dữ liệu kỹ thuật |
| F-16-05 | QUAN_LY | Đồng bộ phòng trống thủ công | Như trên, người dùng bấm |
| F-16-06 | Hệ thống | Nhận đơn từ Hotel Link | Ghi hộp thư `ChannelOrder`; chưa đụng tới đặt phòng |
| F-16-07 | Hệ thống | Áp đơn kênh vào đặt phòng, xử lý đơn vướng | Thao tác con của K01, K03, K08: tạo, sửa, huỷ đi đúng các bước của MOD-06 (CMD-08), không có key riêng |
| F-16-08 | QUAN_LY | Nhật ký Hotel Link | Đọc |

## 5. Đếm key

Mỗi dòng dưới đây được máy kiểm tính lại từ §3–§4 và báo lệch; **giữ nguyên nhãn cột 1** (công cụ tìm dòng theo nhãn). Dòng "— <nhãn tác nhân> (K..)" phải có đúng nhãn đã khai ở `flow.actors[].label`. Đã tính cho cả 12 luồng có key (luồng 13 không có key).

| Chỉ số | Số |
|---|---|
| **Tổng key quy trình** | **81** (đang dùng 80; K18 đã bỏ, giữ số) |
| — Lễ tân (K01–K12, K23, K45–K49, K51–K55, K68–K70, K74) | 27 |
| — Thu ngân (K13–K18, K26–K28, K32–K33) | 11 (đang dùng 10; K18 đã bỏ) |
| — Kế toán (K19–K21, K37–K42) | 9 |
| — Quản lý (K24–K25, K29–K31, K34–K35, K63–K64, K78–K80) | 12 |
| — Quản lý kho (K57–K58, K60–K62, K81) | 6 |
| — Buồng phòng (K65) | 1 |
| — Quản trị viên (K71–K72, K77) | 3 |
| — Hệ thống (K22, K36, K43–K44, K50, K56, K59, K66–K67, K73, K75–K76) | 12 |
| Key theo luồng: 1 Đặt phòng và lưu trú / 2 Ghi tiền / 3 Ca làm việc / 4 Đóng ngày / 5 Hoá đơn điện tử / 6 Khai báo lưu trú / 7 Khiếu nại và đền bù / 8 Kho / 9 Buồng phòng / 10 Hồ sơ khách / 11 Thông báo / 12 Khởi tạo khách sạn và cấu hình | 12 / 9 / 11 / 4 / 6 / 8 / 6 / 9 / 3 / 5 / 4 / 4 |
| Tình trạng `chot` / `hoan` / `he-thong` | 68 / 1 / 12 (`hoan` = K18 đã bỏ) |
| Quyền riêng trong mã (đếm `Controller/Action` khác nhau) | 68 |
| Chức năng ở §3 / ở §4 / tổng `features/` | 53 / 81 / 134 |

Kiểm: `node scripts/features/check-flow-keys.mjs --app PMS` (ở thư mục dự án) — in lại các con số trên từ bảng và báo lệch.

## 6. Đối chiếu với tài liệu cũ: lệch ở đâu

Tài liệu thiết kế cũ (SRS `hms-pms/doc/`) lệch tệp này thì **không sửa** (giữ làm lịch sử yêu cầu); bảng này là **danh sách việc đồng bộ** nếu sau này muốn sửa. Khi lệch: theo tệp này (luật E7, A-07).

| Chỗ | Tài liệu cũ ghi | Thực tế (tệp này, mã) | Căn cứ |
|---|---|---|---|
| Mọi luồng khác (1…5, 7…13) | *(không có chỗ lệch về luồng hoặc trạng thái so với SRS)* | Chỉ khác ở **cách mô hình hoá của khung**: gộp tác nhân SRS vào 7 tác nhân + Hệ thống (A-16, A-25, A-40, A-46); trạng thái suy từ cờ khi SRS không có máy trạng thái (A-47, A-50, A-53); gom biến thể và nguồn kích hoạt vào một key | A-16…A-54 |
| Luồng 6 — nhận biết khách trong nước (hạn khai báo CF-04, thẻ quá hạn M07-F05, báo cáo khách trong nước / nước ngoài) | SRS (XF-15 bước 1, VW-10, CF-04, BR-M01-032, 033, 037, 055) dùng cột `Nationality.IsDomestic`, đặt tay được cho nhiều quốc tịch | Quốc tịch có `IsMainCurrency` (nội tệ) của lõi — luôn đúng MỘT bản ghi; **không** thêm cột `IsDomestic` vào lõi; các luật bật / tắt cờ và cảnh báo khi tắt cờ ở BR-M01-032, 033 không áp dụng nguyên văn | A-15 |
| Quốc tịch (F-01-01, MOD-01) | SRS (M01-F01, BR-M01-043…045, 051…053) mô tả quản lý đủ: thêm, sửa, ngừng, tỷ giá 4 chữ số lẻ, 31 dòng khởi tạo | PMS **chỉ xem / tra cứu**: `Nationality` do SSO đồng bộ về (chế độ Linked) và bị SSO ghi đè; `Exchange` là `decimal(15,0)`; không nạp quốc tịch ở PMS | A-58 (Q-50) |

## 7. Dùng tệp này khi xử lý tài liệu đặc tả

1. **Trước khi liệt kê chức năng** (`/arch-features`) hoặc chia module (`/plan-modules`): đọc §2–§3, đếm key, dựng danh sách chức năng **từ key** — mỗi key quy trình ít nhất một chức năng, mỗi chức năng đổi trạng thái đúng một key.
2. **Đổi luồng** (thêm / bỏ / đổi đích một mũi tên): sửa tệp này **trước** (lưu đồ + bảng + §5), rồi mới sửa chức năng, đặc tả API, `enums.md`, mã; ghi quyết định `A-nn`. Chạy `check-flow-keys.mjs` tới khi sạch.
3. **Trước khi sinh module** (`/gen-module`): key của module phải khớp bảng này (tên quyền, từ → sang, chức năng); lệch thì dừng và hỏi.
4. Luật đầy đủ: [`_session/rules.md` mục E](_session/rules.md).
