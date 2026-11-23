---
module: TaxAndServiceCharge
project: PMS          # App.Modules.PMS
feModule: main        # features/main/tax-and-service-charge
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/TaxAndServiceCharge/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TaxAndServiceCharge*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/TaxAndServiceCharge/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/TaxAndServiceCharge/**
  - src/Apps/PMS/FE/src/app/features/main/tax-and-service-charge/**
  - src/Apps/PMS/FE/scripts/tests/tax-and-service-charge*
  - src/Apps/PMS/scripts/sql/*tax-and-service-charge*
---

# Context — TaxAndServiceCharge

## Ý nghĩa module

Danh mục mức thuế (chỉ 0 / 5 / 8 / 10) và phí dịch vụ (0–100, ≤ 2 chữ số thập phân) của MỘT khách sạn cho Quản trị viên — danh sách chọn nhanh / đầu vào của công thức thuế phí (công thức thuộc MOD-08). THEO KHÁCH SẠN (H1, `HotelId` từ vai trò). Đặc thù: duy nhất theo CẶP (Loại, Mức) thay vì Mã / Tên; số tham chiếu luôn 0 (không khoá ngoại); mức đang là MẶC ĐỊNH của khách sạn (`Hotel.DefaultTaxRate` / `DefaultServiceCharge`) không xoá / ngừng / đổi Loại hay Mức (R-02-13-10). MÀN RIÊNG route `tax-and-service-charge` (A-92) thay hộp mở từ khung dịch vụ.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-23 (12 action; 1 màn danh sách + 1 hộp form + 1 hộp xác nhận xoá; 18 quyết định). | — |
| BE | `pt-dev` 2026-11-23 vào `App.Modules.PMS`: `TaxAndServiceChargeService` (4 tệp partial) + `ITaxAndServiceChargeService` + `TaxAndServiceChargeRules` (hàm thuần) + 4 lệnh + DTO + `TaxAndServiceChargeImportService` + `TaxAndServiceChargeController` (12 endpoint) + `export.json`; DÙNG NGUYÊN model / EF / repository từ #7 / #15, THÊM `[CategoryEnum]` + `[Display]` cho enum, `[SearchDefaultSort]`, `CountByStatusAsync`. Script SSO `sso-075`. | — |
| FE | `pt-dev` 2026-11-23: `features/main/tax-and-service-charge` (model · service · util (hàm thuần) · component list + edit · i18n vi + en 36 khoá lá) · route `tax-and-service-charge` · 2 tệp node test (`tax-and-service-charge.util.test.mjs`, `tax-and-service-charge-wiring.test.mjs`). | — |
| Test | `Modules/TaxAndServiceCharge` (hành vi nhắm đích + gate bảng quyền R67 — hai dòng việc TÁCH nhau; đếm: `dotnet test --filter "FullyQualifiedName~Modules.TaxAndServiceCharge."`); đột biến BE 10 + FE 18 (sửa tại chỗ có sao lưu + `sha1sum -c`). | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «F-02-13 Mức thuế phí»: `AddRoleService<ITaxAndServiceChargeService, TaxAndServiceChargeService>` + `AddKeyedScoped<IImportService, TaxAndServiceChargeImportService>("TaxAndServiceCharge")` (repository `ITaxAndServiceChargeRepository` ĐÃ đăng ký ở khối Hotel — không đăng ký lại).
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối «TaxAndServiceCharge» (`TaxAndServiceCharge → TaxAndServiceChargeDTO`; lệnh KHÔNG ánh xạ bằng Mapster).
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — bốn hàng bảng «Hiện có gì» + hai mục test.
- `FE/src/app/features/main/main.routes.ts` — khối route `tax-and-service-charge` (module 17).
- Tệp của module #7 / #15 được THÊM (không đổi hành vi): `Domain/TaxAndServiceCharge.cs` (`[CategoryEnum]`, `[Display]`, `[SearchDefaultSort]`), `Persistence/ITaxAndServiceChargeRepository.cs` + `TaxAndServiceChargeRepository.cs` (`CountByStatusAsync`).
- `IPmsDbContext.cs` / `PmsCategoryRegistry.cs`: KHÔNG sửa (`DbSet` đã có; enum tự dò nhờ `[CategoryEnum]`).

## Việc còn mở

- **Chạy script SSO** `scripts/sql/2026-11-23_sso-075_tax-and-service-charge.sql` (dev, KHÔNG chạy SQL ở bước sinh) rồi cấp quyền `TaxAndServiceCharge/*` cho vai trò quản trị.
- Quyết định chờ coder chốt (nghiệp vụ): 2 — #8 nhật ký hàng loạt MỘT dòng tổng kết; #24 hộp Sửa có cho bật lại mức mặc định đang Ngừng sử dụng không (xem `decisions.md`).
- Xem mắt trên trình duyệt: ô Mức đổi kiểu theo Loại, khoá ba ô + pill của mức mặc định, pill «Mặc định của khách sạn» ở cột Mức — CHƯA kiểm hình dạng thật.
