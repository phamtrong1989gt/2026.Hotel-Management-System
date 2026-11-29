// measure-unit.component.ts — M1 «Danh sách đơn vị tính» (screens.yaml MeasureUnitList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18).
// Danh mục THEO KHÁCH SẠN (A-97): máy chủ lọc / gán khách sạn theo vai trò — màn KHÔNG gửi HotelId, không có ô chọn khách sạn; đổi vai trò thì tải lại lưới.
// Khác khuôn thường: KHÔNG Xuất / Nhập Excel, KHÔNG thao tác hàng loạt, KHÔNG nút xoá ở dòng (listStandard.exclude [export, import]; bulkActions: []; rowActions: [edit] — UI-01-03-2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Trạng thái, không ô tìm nhanh riêng (UI-01-03-1, luật L4). Xoá chỉ từ hộp Sửa (M2) vì phải đếm tham chiếu trước (M3, R-01-03-9).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction,
  addBtn, editRow,
  cellName, cellText, cellStatus, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { StatusOption } from '@ui/status-chips';
import { MEASURE_UNIT_PAGE_SIZE, UnitDTO } from './measure-unit.model';
import { MeasureUnitService } from './measure-unit.service';
import { MeasureUnitEditComponent } from './edit/measure-unit-edit.component';

@Component({
  selector: 'app-measure-unit',
  templateUrl: './measure-unit.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [MeasureUnitService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class MeasureUnitComponent extends BaseMainModuleComponent<UnitDTO, MeasureUnitService> {
  override moduleName = 'MeasureUnit';                 // = id adm.RoleController đăng ký ở SSO (script sso-059) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'measure-unit';            // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml MeasureUnitList.columns (thứ tự + độ rộng): STT · Mã (sticky, đậm) · Tên (nhấn) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N (decisions #23) ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px;
    // dev chốt N ⇒ khai `// CODE-LEN: N` và `width = N × 9 + 20` (không quickFilter).
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    col('status', { width: '150px', cell: cellStatus('active'), find: findBool() }),
    col('createdDate', { width: '150px', cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · CountReferences) · Edit (Create · Edit) · Delete. Hàng chip gọi `Count` (Index): thiếu quyền ⇒ lớp nền giữ dấu chờ.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, MeasureUnitService);
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('statusChips.flagOn') }, { id: 0, name: this.translate.instant('statusChips.flagOff') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-01-03-18; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. Deep-link / tải lại giữ cỡ trang người dùng đã chọn (URL có `pageSize`). BE kẹp tối đa 100 (`UnitService.NormalizePageSize`).
   */
  protected override get defaultPageSize(): number { return MEASURE_UNIT_PAGE_SIZE; }

  /** Đổi VAI TRÒ (`account`) ⇒ khách sạn đang mở đổi (A-83, A-97): dòng và số đếm đang hiện là của khách sạn cũ ⇒ tải lại lưới. Ngữ cảnh đổi kiểu khác: không làm gì. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.search();
  }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (form-dialog) + Lịch sử (lõi) — KHÔNG Xuất Excel / Nhập Excel.
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow: xoá chỉ từ hộp Sửa vì phải đếm tham chiếu trước (screens.yaml rowActions: [edit]; M3).
  get rowActions() {
    return [
      editRow((el: UnitDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      this.historyRowAction,
    ];
  }

  /** Mở hộp Thêm / Sửa đơn vị tính (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: UnitDTO | null) {
    super.openEditDialog(MeasureUnitEditComponent, data, 'dialog-md');
  }
}
