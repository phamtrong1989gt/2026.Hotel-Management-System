# 4c — tự rà theo `so-sai-sot.md` (MeasureUnit, 2026-11-21)

Điều phối rà từng dòng của `_bmad/custom/templates/gen-module/so-sai-sot.md`. Lệnh chạy ở thư mục LÕI trừ khi ghi khác. Lượt này chạy bằng chuẩn agent 1.0.3 / 1.0.4 (§16 envelope + `tab-lock`).

| # | Kết quả | Lệnh / lý do |
|---|---|---|
| 1 | ✅ | Điểm kẹt khung (spec G1–G4, BE G1, FE G1) đều xác minh trước khi xếp loại: `commandOnly` là khoá HỢP LỆ (`grep commandOnly _bmad/custom/skills/spec-lint.md:2622`) ⇒ không phải gap, lỗi diễn đạt của prep-prompt; mã lỗi chuỗi / sqlCache sắp Name = nhiễu; `trigger` confirm = cùng GuestClass #4; hàm kiểm ô dùng chung = gợi ý gom (backlog). KHÔNG ghi `_pending` mới. |
| 2 | ✅ | Số liệu từ lệnh: `dotnet test App.Tests.PMS -c Release` → 109 đạt / 0 đỏ (điều phối chạy lại, +2 so với GuestClass: bảng quyền R67 + `CatalogMutationCacheContract` tự sinh cho `Unit`); `Product` 15 / 15 cột, `Service` 23 / 23 cột (reviewer đối chiếu DDL; envelope của điều phối ghi nhầm 26 — lỗi của điều phối). |
| 3 | N/A | DDL lấy nguyên `sql-table/{Unit,Product,Service}.sql`, không sửa; bảng chưa tạo ở CSDL nào (MISSING). |
| 4 | ✅ | Không viết probe mới; kiểm vệ sinh script SSO bằng `grep -nE '\$\{|\{\{|scriptssql'` = 0 (agent + điều phối + test-runner chạy độc lập). |
| 5 | N/A | Không sao artifact của module khác. |
| 6 | ✅ | Đề xuất phỏng vấn đối chiếu `GuestClass` (module sinh gần nhất): cùng khuôn, khác ở đổi tên / hai bảng chi-doc; trạng thái icon vs pill dùng cùng quyết định #10 chờ dev. |
| 7 | ✅ | Không có prompt `_pending` mới ở lượt này. |
| 8 | N/A | Không có test hành vi tự viết (D-32/S11); gate kiến trúc dùng lớp nền lõi, 109 đạt ngay lần đầu. |
| 9 | ⚠️ | Có điểm KHÁC bản dev đã duyệt (nêu ở báo cáo cuối "KHÁC VỚI BẢN DEV ĐÃ OK"): Trạng thái icon (không pill) · không nút «Lưu và thêm mới» (`hideSaveNew`, đúng UI-01-03-3) · câu báo trùng dài hơn PRD (kèm `Field` ⇒ vẫn dưới đúng ô) · cột Mã 190px (N chưa chốt). |
| 10 | ✅ | `dotnet build -c Release` 0 lỗi 0 cảnh báo (cả `--no-incremental`); mọi `dotnet` / `tsc` / `ngc` / `npm` qua `tab-lock run --name build` — KHÔNG lần nào BẬN. `ActivityLogRulesTests` (R68) vẫn cứng BDS = RD-90 (reviewer soi tay log trước Save trong giao dịch). R79 không chạy (không có baseline / DB) ⇒ KHÔNG ghi PASS. |
| 11 | N/A | Không có danh sách con. |
| 12 | ✅ | Prompt chỉ trỏ `sql-table/…`, không dán DDL. |
| 13 | ✅ | `entity-reuse-check --prompt` → 3 bảng ĐỦ · 0 trùng (trước: 3 CHƯA CÓ); `git status` tệp cũ bị sửa chỉ là điểm nối chung (`PmsModule.cs`, `IPmsDbContext.cs`, `PmsMappingProfile.cs`, `PmsCategoryRegistry.cs` — chú thích, `README.md` ×2, `main.routes.ts` +9) + GuestClass (hệ quả của sửa lõi). |
| 14 | ⚠️ | `check-features --app PMS` 0 lỗi. Điểm khác bản đã duyệt — dòng 9. |
| 15 | N/A | Không có bản đồ. |
| 16 | ✅ | `fe-layout-lint` PASS 8 tệp · `fe-status-chips-lint` 0 lỗi; luật L7 (CTA gác quyền) + L8 (cột Mã 190px) + «Không trang mới» (`grep navigate` = 0). Chưa xem trình duyệt. |
| 17 / 18 / 22 | ✅ | `grep -rniE "UploadFile|File\.WriteAll|FileStream|ct-upload"` mã nguồn = 0. |
| 19 | ✅ | `grep -rnE "GetCustomAttributes?|DateTime\.(Utc)?Now" …/App.Modules.PMS --include=*.cs` = 0; `grep -rnE "\bswitch\b" Application Domain` = 0. |
| 20 | ✅ | `grep -rn BuildPredicate Application` = 4 chỗ (Unit + GuestClass); `grep "Expression<Func<Unit, bool>>"` = 0. |
| 21 | ✅ | `grep -rnE "byte\[\]\? *[A-Za-z]+Enc\b" Domain` = 0. |
| 23 | ✅ | `grep -rnE "AllowAnonymous|RequireTls\s*=\s*false|DisableApiEncryption|AllowAutoRedirect\s*=\s*true"` mã nguồn = 0. Script `sso-059`: `@DryRun = 1`, `@ConfirmDb` rỗng, không ghi `adm.RoleDetail`. |

**Lỗi của chính điều phối ở lượt này:** (a) prep-prompt ghi "`ConfirmUnitRename` khai ở api.yaml, không ở model fields" trong khi khung dùng `commandOnly: true` ở model.yaml — agent làm đúng và báo DEVIATION; (b) envelope BE ghi `Service.sql` 26 cột trong khi DDL thật 23 (reviewer bắt); (c) giờ ghi ở file state viết trước giờ thật (đã sửa).
