# 4c — tự rà theo `so-sai-sot.md` (BookingStatus, 2026-11-21)

Điều phối rà từng dòng của `_bmad/custom/templates/gen-module/so-sai-sot.md` (23 dòng). Lệnh chạy từ thư mục `hms-pms` trừ khi ghi khác.

| # | Kết quả | Lệnh / lý do |
|---|---|---|
| 1 | ✅ | Điểm kẹt khung (spec G1–G5, BE G-BE1…3, FE G1–G2) đều xác minh trước khi xếp loại: G5 / D2 = luật bắt buộc R53.E (`grep -n "R53.E" _bmad/custom/skills/spec-lint.md` :2274 — executor ghi MỘT dòng tổng kết) ⇒ loại (b), nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK»; G2 = tầng 3 tuỳ chỉnh có tiền lệ `NationalityService` ⇒ không phải gap; G-BE1 = việc của dev (export.xlsx); G3 / FE G1 = khoảng trống thật (`grep -n -i bulk fe-ui-catalog.yaml` :241 — chỉ `statusBulkButtons()`, không xác nhận theo số đếm) ⇒ MỘT prompt `_pending` (degrade). Điều phối CHƯA đọc lại `status-list-base.component.ts` ⇒ ghi «chưa kiểm lại» trong prompt. |
| 2 | ✅ | Số liệu từ lệnh: `dotnet test BE/Tests/App.Tests.PMS -c Release` → 111 đạt / 0 đỏ / 0 skip (chạy lại SAU khi sửa `isReadOnly`); `Reservation` 26 cột (reviewer đếm DDL bằng awk / grep — brief của điều phối ghi nhầm «28 cột», lỗi của điều phối); 14 endpoint (`grep -cE "\[Http(Get\|Post\|Put\|Delete)" Controllers/BookingStatusController.cs`). |
| 3 | N/A | DDL lấy nguyên `sql-table/{BookingStatus,Reservation}.sql`, không sửa; bảng chưa tạo ở CSDL nào (MISSING — việc của dev / `/migrate`). |
| 4 | ✅ | Không viết probe mới; `grep -rnE '\{\{\|\$\{\|scriptssql'` ở sso-060 + export.json = 0 (agent BE + điều phối chạy độc lập). |
| 5 | ✅ | `export.json` do bộ sinh tạo, KHÔNG sao `.xlsx` của module khác; `ls BE/App.Api.PMS/Export/BookingStatus` chỉ có `export.json`. |
| 6 | ✅ | Đề xuất phỏng vấn đối chiếu `MeasureUnit` (module sinh gần nhất: cùng khuôn danh mục, khác ở xuất / nhập / hàng loạt / không đổi tên); cột Trạng thái icon vs pill dùng cùng quyết định #10 chờ dev. |
| 7 | ✅ | Prompt `_pending` mới: mục «Bằng chứng» chỉ gồm lệnh đã chạy / tệp đã đọc trong phiên, phần dựa agent gắn «chưa kiểm lại». |
| 8 | N/A | Không có test hành vi tự viết (D-32 / S11); gate kiến trúc dùng lớp nền lõi, 111 đạt. |
| 9 | ⚠️ | Có điểm KHÁC bản dev đã duyệt — nêu ở báo cáo cuối «KHÁC VỚI BẢN DEV ĐÃ OK»: nhật ký lô MỘT dòng tổng kết (≠ chữ R-01-04-20) · Trạng thái icon (không pill) · cột Mã 190px · Nhập Excel bỏ qua dòng lỗi · máy chủ không ép xác nhận ngừng sử dụng · thêm `CountReferencesBatch`. |
| 10 | ✅ | `dotnet test -c Release` qua `tab-lock run --name build` (không BẬN, không vướng khoá DLL); `ActivityLogRulesTests` (PTCore.Tests) không chạy ở PMS — reviewer soi tay log trước Save; R79 KHÔNG chạy (không baseline / DB) ⇒ KHÔNG ghi PASS. `check:all` 16/19, 3 đỏ nền RD-90 (grep `booking` = 0). |
| 11 | N/A | Không có danh sách con. |
| 12 | ✅ | Prompt chỉ trỏ `sql-table/…`, không dán DDL; `entity-reuse-check` sau Bước 3: BookingStatus + Reservation ĐỦ. |
| 13 | ✅ | `entity-reuse-check --app PMS --prompt …03-BookingStatus.md` → 2 bảng ĐỦ · 0 trùng (trước: 2 CHƯA CÓ); `git status` tệp cũ bị sửa chỉ là điểm nối chung (`PmsModule.cs`, `IPmsDbContext.cs`, `PmsMappingProfile.cs`, `PmsCategoryRegistry.cs` — chú thích, `README.md` ×2, `main.routes.ts` +9). |
| 14 | ⚠️ | `check-features --app PMS` → 0 lỗi; `check-flow-keys --app PMS` → 0 lỗi. Giao diện đã `[dev duyệt 2026-11-21]` (kể cả phần đảo UI-01-04-2 do dev chốt ở phỏng vấn); điểm khác bản đã duyệt — dòng 9. |
| 15 | N/A | Không có bản đồ. |
| 16 | ✅ | `node _bmad/tests/probes/fe-layout-lint.mjs <thư mục module>` → PASS (8 tệp); `fe-status-chips-lint` 0 lỗi (agent FE + reviewer); `grep navigate` ở FE module = 0 (không trang mới). CHƯA xem bằng trình duyệt. |
| 17 / 18 / 22 | ✅ | `grep -rniE "UploadFile\|File\.WriteAll\|FileStream\|ct-upload"` BE + FE module = 0 (Nhập Excel dùng `GImportDialog` + `CatalogImportBase` của lõi, không tự viết tải tệp). |
| 19 | ✅ | `grep -rnE "GetCustomAttributes?\|DateTime\.(Utc)?Now"` ở mã BookingStatus = 0; `grep -rnE "\bswitch\b"` Service + Domain = 0. |
| 20 | ✅ | `grep -n BuildPredicate Application/BookingStatusService.cs` = 2 (SearchPaged + Count); `Expression<Func<BookingStatus, bool>>` chỉ ở chữ ký repository đếm theo trạng thái, không phải predicate lọc tự viết. |
| 21 | ✅ | `grep -rnE "byte\[\]\? *[A-Za-z]+Enc\b" Domain` = 0. |
| 23 | ✅ | `grep -rnE "AllowAnonymous\|RequireTls\s*=\s*false\|DisableApiEncryption\|AllowAutoRedirect\s*=\s*true"` BE + FE module = 0. Script sso-060: `@DryRun = 1`, `@ConfirmDb` rỗng, không ghi `adm.RoleDetail` (THROW 52188). Reviewer BE bắt 1 blocker thật `isReadOnly: true` (nới nguồn đọc) ⇒ đã bỏ cờ, test chạy lại 111 / 0. |

**Lỗi của chính điều phối ở lượt này:** (a) brief BE ghi `Reservation` «28 cột» trong khi DDL thật 26 (reviewer bắt); (b) ban đầu chưa chạy `scope-gaps` với đường dẫn LOGIC nên báo thiếu 37 tệp — đã sửa scope `context.md` và chạy lại: phủ đủ 37 tệp; (c) tạm bỏ sót `main.routes.ts` / `PmsModule.cs` ở scope (cố ý: tệp dùng chung, ghi ở «Điểm nối dùng chung»).
