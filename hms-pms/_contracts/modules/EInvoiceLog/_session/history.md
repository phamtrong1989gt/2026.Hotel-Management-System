# History — EInvoiceLog

Dòng MỚI NHẤT ở TRÊN. Khuôn + ý nghĩa cột: `_bmad/custom/module-session-standard.md` §2.1. Quá 20 dòng → chuyển dòng cũ nhất sang [history-archive.md](history-archive.md).

**Loại** `GEN` · `VIBE` · `SPEC` · `FIX` · `HOTFIX` — **Spec** `synced` · `drift#N` · `n/a` — **Kiểm** `khoá=giá-trị;` (build test probes review fe-review check tsc ngc screens security log perf usage; giá trị ok · warn(n) · fail · na · số) — **fp** dấu vân tay (`node _bmad/tests/module-session-check.mjs --module EInvoiceLog --print-fp`).

| Ngày | Loại | Thay đổi | Tệp | Spec | Kiểm | fp |
|---|---|---|---|---|---|---|
| 2026-12-13 | VIBE | Bỏ kiểm NA-30 của Đóng ngày (dev 2026-12-13; decisions #25). Bộ lọc «Kiểm Đóng ngày» giữ, chỉ để tra cứu; sửa chú thích và đặc tả. | src/Apps/PMS/BE/Modules/App.Modules.PMS/PmsModule.cs, src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/EInvoiceNightAuditCheck.cs (xoá), src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/EInvoiceNightCheckQuery.cs, src/Apps/PMS/FE/src/app/features/main/e-invoice-log/e-invoice-log.component.ts | synced | build=ok; test=ok; review=tu-soat; fe-review=skip(1 dong + chu thich); check=warn(3 cong do san); tsc=ok; ngc=ok; screens=ok | 0e2917e6b345b901 |
| 2026-12-03 | GEN | gen-module 35 (A-147): F-09-06 chỉ đọc — 7 endpoint, 6 màn (M6 hoãn); GATE-07/09 phía hoá đơn qua IFolioInvoiceLockGate (Folio chỉ thêm lời gọi), NA-30, VW-12; sso-119 đã chạy; review 3 vòng (3 major + 1 hồi quy R-09-06-44 đã sửa, đọc hẹp fail-closed); 4c 13✅/3⚠️/7 N/A | spec 6 tệp + BE ~45 + FE 19 + test 3 + sso-119 (scope-gaps 60/60) | synced | test=4016/0; build=ok; tsc=ok; ngc=ok; review=warn(3); fe-review=ok; screens=warn(1); check=warn(3 ngoài module); security=ok; log=ok; ui-snap=skip(chưa có tài khoản) | 6d1b21c2e18466d1 |
