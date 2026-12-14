# UI/UX — TicketPriceEarlyLate (màn «Phụ phí đến sớm và về muộn»)

> **Trạng thái:** bản 1 · 2026-12-13 — bản mẫu ở `features/sample`, CHỜ dev xem và chốt. Chưa đụng màn thật, spec, BE.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|---|
| Phụ phí đến sớm và về muộn (gộp M1 + M2 + M3) | danh mục — trả nợ (`ui-debt.md`), dev yêu cầu làm lại | lưới con · hai tab · dev yêu cầu | sửa một giá hiện phải qua danh sách → hộp bảng → tab → hộp mốc; không thấy loại phòng nào thiếu giá |

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Làm module này (cho dễ dùng, như «Giá theo giờ») | dev 2026-12-13 | mới — chờ dev xem bản mẫu |
| 2 | Một trang hai cột; MỘT bảng chia hai phần «Đến sớm» / «Về muộn»; lưu cả bảng một lần | dev chọn bố cục 1, 2026-12-13 | đạt ở bản mẫu |
| 3 | Đồng bộ giao diện với «Giá theo giờ» (tab loại phòng chỉ tên + biểu tượng, cột «Số giờ» vừa đủ, màn hẹp, câu lỗi / chân thẻ) | dev 2026-12-14 | đã làm trên màn thật — chờ dev xem |

## 0c. Nguồn đã nhìn
- Màn cùng phần mềm đã được dev chốt: «Giá theo giờ» (`../TicketPriceForHour/ui-design.md`, mã `features/main/ticket-price-for-hour/parts/`, ảnh màn thật 1366).
- Ảnh màn hiện có của module (danh sách tiêu đề, 2026-12-13).
- Ví dụ doc-v3 (theo màn «Giá theo giờ»): `layout/layout-split`, `table/simple-table-invalid`. Hàng tiêu đề phần dùng `cellSpan` + `rowTone` của `g-simple-table` (đọc mã control). Chưa chụp doc-v3.

## 1. Người dùng và việc chính
- Actor: Quản lý khách sạn, Quản trị viên. Máy bàn 1366–1920.
- Việc chính: đặt / đổi phụ phí đến sớm, về muộn của từng loại phòng cho từng nhóm đối tác. Hiếm khi sửa (lúc dựng khách sạn, khi đổi giá).
- Lỗi hay gặp: quên khai một loại phòng hoặc một phần (khách đến sớm không có phụ phí để thu), gõ thừa / thiếu số 0, mốc dài rẻ hơn mốc ngắn.

## 1b. Bối cảnh và chuẩn ngành `[AI-PROPOSED]`
| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được? | Cách áp dụng |
|---|---|---|---|
| Đến sớm và về muộn chung một bảng giá theo số giờ | So được hai loại phụ phí, một lần lưu | có | một `g-simple-table`, hai hàng tiêu đề phần |
| Ghi giờ chuẩn ngay ở tiêu đề phần | Biết «sớm» và «muộn» tính từ lúc nào | có | «nhận phòng trước 14:00», «trả phòng sau 12:00» |
| Cùng khuôn với bảng giá giờ | Học một lần dùng được hai màn | có | cột loại phòng + lưới + chân thẻ giống hệt |

## 2. Thiết kế

### 2.1 Phụ phí đến sớm và về muộn (trang, `.fix-page--fill` + `.g-split`)
| Khối | Vị trí | Nội dung | Luôn thấy 1366×768? | Trạng thái của khối | Ví dụ |
|---|---|---|---|---|---|
| ① Đầu trang | hàng trên | Tiêu đề màn | có | — | `layout/layout-page-shell` |
| ② Cột loại phòng | trái (≈1/5) | «Loại phòng · n/N có phụ phí», ô «Nhóm đối tác», tab dọc một dòng: tên + biểu tượng trạng thái, chú giải «x mốc sớm · y mốc muộn» / đang tắt / chưa có giá / thiếu giá giờ đầu (dev 2026-12-14, đồng bộ «Giá theo giờ»; trước đó là chữ ở dòng hai) | có | khách sạn chưa có loại phòng ⇒ câu dẫn tới danh mục | `layout/layout-split` |
| ③ Bảng phụ phí | phải (≈4/5) | Đầu thẻ: loại phòng · nhóm · chọn bảng (khi ≥ 2) · «Đang áp dụng» · ⋮. Thân: MỘT lưới hai phần. Chân đứng yên: số ô đã đổi · «Hoàn tác» · «Lưu bảng phụ phí» | có | chưa có bảng ⇒ khối rỗng + «Tạo bảng phụ phí»; đang tải ⇒ khung xương; lỗi ⇒ Thử lại; chỉ xem ⇒ chữ, không nút | `table/simple-table-invalid` |

**Thứ tự mắt đọc = thứ tự Tab:** nhóm đối tác → loại phòng → giờ của mốc → T2 … CN → mốc kế (đến sớm rồi về muộn) → Lưu.

**Hình phác:**
```
 Phụ phí đến sớm và về muộn
 +-- Loại phòng 1/5 --+ +-- Standard đơn · Khách lẻ ----------------- (o) Đang áp dụng  ⋮ --+
 | Nhóm đối tác [v]   | | Số giờ (i)          T2       T3     …    T7       CN             |
 | > Standard đơn     | | → Đến sớm   nhận phòng trước 14:00                               |
 |   2 sớm · 2 muộn   | | [2]              100.000  100.000  …  150.000  150.000       x    |
 |   Standard đôi     | | + Thêm mốc đến sớm                                               |
 |   Đang tắt         | | ← Về muộn   trả phòng sau 12:00                                  |
 |   Deluxe           | | [3]              120.000  120.000  …  180.000  180.000       x    |
 |   Chưa có giá      | | + Thêm mốc về muộn                                               |
 +--------------------+ |                         1 ô đã đổi  [Hoàn tác] [Lưu bảng phụ phí] |
                        +------------------------------------------------------------------+
```

**Ô trong lưới**
| Ô | Control | Tham số | Bắt buộc | Ghi chú | Nguồn |
|---|---|---|---|---|---|
| Số giờ | `ct-field type="number"` sm | 0…24, nguyên, không trùng TRONG CÙNG PHẦN, tối đa 25 mốc mỗi phần | có | lỗi đọc ở chân thẻ | R-04-03-15, -16, -27 |
| Giá T2…CN | `ct-money` sm, `currency=null` | đồng nguyên 0…9.999.999.999.999 | đủ 7 | rời ô ⇒ điền ô trống cùng mốc; Enter ⇒ ô kế | R-04-03-17 (đổi), -18 |
| Mốc nào được tính (ⓘ) | `gPopover` ở tiêu đề cột giờ | rộng 320 | — | khoảng giờ từng mốc theo hai phần, quá mốc cuối, ân hạn, cách tính (đổi ở màn Giá theo giờ) | R-04-03-32…35 |
| Đang áp dụng | `ct-slide-toggle` | — | — | khoá khi hai phần đều chưa có mốc | R-04-03-10, -11 |

**Nút:** chính «Lưu bảng phụ phí»; phụ «Hoàn tác», «Thêm mốc đến sớm», «Thêm mốc về muộn»; ⋮: «Đổi tên bảng», «Thêm bảng khác», «Xoá bảng phụ phí», «Lịch sử».

**Màu ô:** đã đổi = `info`; bất thường (R-04-03-19, so trong cùng phần) = `warn`; sai = `error`; T7 / CN = `muted`; hàng tiêu đề phần = `primary`.

**Cảnh báo:** thiếu giá giờ đầu (R-04-03-31) = nhãn vàng ngay trên hàng tiêu đề của phần thiếu. Giá bất thường ⇒ hộp «Vẫn lưu / Sửa lại». Bật bảng khi cặp đang có bảng bật khác ⇒ hộp xác nhận (đọc lại dữ liệu ngay trước khi hỏi — dev chốt 2026-12-14). Rời bảng đang sửa dở ⇒ «Bỏ thay đổi?».

**Câu chữ đổi:** «tiêu đề phụ phí» → «bảng phụ phí»; «CheckIn sớm / CheckOut muộn» → «Đến sớm / Về muộn»; «Nhóm nguồn khách» → «Nhóm đối tác».

## 3. Lệch luật lõi (`ux/kinds`, `ux-global`)
| Điểm | Luật lõi | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| Lưới nhập thẳng trên trang thay danh sách + hộp Thêm / Sửa | `kinds/list.md`, bất biến «màn phức tạp = modal toàn màn» | list + master-detail-dialog | trang `.g-split` + `g-simple-table` | so giá hai phần và thấy chỗ thiếu; cùng khuôn «Giá theo giờ» | dev | dev duyệt 2026-12-13 (chọn bố cục 1) |

## 4. Ánh xạ cho `/analyst` (gợi ý)
- `TicketPriceEarlyLateList` thành màn làm việc (`kind: workspace`: lọc + danh sách chọn + lưới sửa). Hộp M2, M3 bỏ; M4, M5 giữ; M6 (xoá mốc) bỏ — xoá mốc chỉ mất khi bấm Lưu; M7 giữ, đổi chữ.
- API mới (lượt sau, như «Giá theo giờ»): một lệnh ĐỌC theo nhóm đối tác (loại phòng + bảng + mốc hai phần + cách tính + phút ân hạn + giờ chuẩn nhận / trả) và lệnh LƯU cả bảng, XOÁ bảng, trong một giao dịch; giữ khoá lạc quan, nhật ký từng trường (R-04-03-41), sự kiện giá (R-04-03-40), phạm vi khách sạn (R-04-03-1). Không đổi CSDL.

## 5. CẦN CONTROL MỚI
không có.

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI
Không có mới — như «Giá theo giờ» (lưới ma trận nhập).

## 6. Điểm cần dev quyết (đã áp mặc định trong bản mẫu)
| Mã | Đề xuất mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-E-1 | Bảng mới bật sẵn «Đang áp dụng» khi cặp chưa có bảng bật (như «Giá theo giờ») | Luôn tắt như R-04-03-9: lưu rồi phải bật và lưu lần hai |
| UI-E-2 | «Xoá bảng phụ phí» xoá luôn các mốc sau một lần xác nhận (như «Giá theo giờ») | Giữ R-04-03-22 «còn mốc thì không xoá được» |
| UI-E-3 | Bỏ «Ngừng hoạt động / Xoá hàng loạt» (R-04-03-45, -46): không còn danh sách để chọn dòng | Giữ thêm màn danh sách cũ |
| UI-E-4 | Cột giá T2 → CN, gõ một ô thì ô trống cùng mốc tự điền (đổi UI-04-03-10, R-04-03-17) | CN → T7 và gõ đủ bảy ô |
| UI-E-5 | Chưa có «Chép giá từ loại phòng khác» | Thêm nút ở khối «chưa có phụ phí»: chép vào lưới rồi Lưu |

## 7. Tự kiểm
- 0b: #1 chờ dev xem · #2 đạt ở bản mẫu.
- Vừa 1366×768: đạt — bảy cột giá hiện đủ, không cuộn ngang; nhiều mốc thì lưới cuộn bên trong, chân thẻ đứng yên (ảnh `20261214-0013`, ca `many`).
- Luật đã đối chiếu: U1, U9, U10, U12, U23, U24. Ô bắt buộc của DDL (tên, loại phòng, nhóm, giờ, bảy giá) có chỗ: tên tự đặt «{loại phòng} · {nhóm}», đổi ở ⋮.
- Máy kiểm (2026-12-13): `ngc --noEmit` sạch · `fe-layout-lint` PASS thư mục mẫu · `check:i18n`, `check:controls`, `check:cells`, `check:module-parity`, `check:arch`, `check:doc-v3`, `check:glue` đạt.
- Ảnh đã soi (2026-12-14, dev cho phép): `default · dirty · invalid · abnormal · gap · new · onlylate · many · long · two · off`. Đã sửa theo ảnh: tiêu đề màn hiện khoá thô; chân thẻ rớt hai dòng khi có lỗi (câu «Giá mới…» nhường chỗ).
- **Chưa soi:** `readonly · loading · error · empty` và ảnh sau lần sửa chân thẻ (ảnh trắng do FE đang dựng lại vì phiên khác sửa tệp; lần chụp cuối đăng nhập bị từ chối do phiên khác dùng cùng tài khoản). Chưa thử gõ tay: tự điền ô trống, Enter sang ô kế, lưu / xoá bảng.

## 7b. Bản mẫu (module sample)
- Dev «chốt UI»: **2026-12-14** («ok chốt, đưa vào màn thật đi»), kèm mặc định mục 6 (UI-E-1…E-5).
- Bản mẫu đã CHUYỂN thành màn thật: `parts/` sang `features/main/ticket-price-early-late/parts/`; thư mục `features/sample/ticket-price-early-late/` và dòng route mẫu đã gỡ.
- Ảnh của bản mẫu: `0.Core/.local/ui-snap/` `20261214-0008` (11 ca ở 1366) · `20261214-0013` (khung 768: `many`, `abnormal`).

## 8. VIỆC ÁP DỤNG (đã áp bằng `/vibe` ngày 2026-12-14; còn soi màn thật)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| (i) FE `ticket-price-early-late.component.*` | Thay danh sách bằng trang hai cột | `git mv` `parts/` từ sample; nối service | mất bộ lọc / hàng loạt cũ (UI-E-3) |
| (i) FE `edit/`, `item/`, `item-edit/` | Bỏ | xoá sau khi trang mới chạy | test nối dây cũ phải viết lại |
| (i) FE cột loại phòng | Cân nhắc gộp với `tpfh-room-list` thành một khối ở `features/shared` | sau khi phiên «Giá theo giờ» commit xong | đụng tệp đang sửa dở của phiên khác |
| (ii) BE + `api.yaml` | Lệnh đọc theo nhóm, lệnh lưu cả bảng, xoá bảng | theo mục 4 | giữ khoá lạc quan, nhật ký, sự kiện giá, phạm vi khách sạn |
| (ii) `screens.yaml`, F-04-03 | Màn mới, sửa R-04-03-9, -17, -22, -45, -46, UI-04-03-10 theo mục 6 | `spec-update` | — |

## 9. Vòng duyệt
| Vòng | Ngày | Ảnh | Dev nhận xét | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-14 | `20261214-0008`, `20261214-0013` | «ok chốt, đưa vào màn thật đi» | chốt | đã áp vào màn thật; chưa soi ảnh màn thật |
| thật-1 | 2026-12-14 | chụp màn thật 1366 / 1024 (bảng mới chưa lưu) | «đồng bộ giao diện ticket-price-early-late và ticket-price-for-hour», «chụp 2 màn soi lại đi» | đồng bộ | lấy «Giá theo giờ» làm chuẩn: tab một dòng + biểu tượng, cột «Số giờ» 84px, màn ≤ 1100px tab thành hàng nút, điện thoại đầu thẻ xuống dòng, «Đang cập nhật» không chiếm chỗ, ô giờ bỏ trống báo ở chân thẻ. Giữ khác biệt: hai phần, không nút «Cách tính giờ», KHÔNG ghim cột giờ khi cuộn ngang (lõi không cho ô trải vượt khối dính — ghim thì hàng tiêu đề phần bó vào một cột; đã gặp và gỡ) |
