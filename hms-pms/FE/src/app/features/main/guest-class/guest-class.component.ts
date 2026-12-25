// guest-class.component.ts — M1 «Danh sách hạng khách» (screens.yaml GuestClassList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18).
// Danh mục THEO KHÁCH SẠN (A-97): máy chủ lọc / gán khách sạn theo vai trò — màn KHÔNG gửi HotelId, không có ô chọn khách sạn; làm mới tài khoản / quyền thì tải lại trang lưới đang xem (đổi vai trò = nạp lại cả trang).
// Khác khuôn thường: KHÔNG Xuất / Nhập Excel, KHÔNG thao tác hàng loạt, KHÔNG nút xoá ở dòng (listStandard.exclude [export, import]; bulkActions: []; rowActions: [edit] — UI-01-02-2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Trạng thái, không ô tìm nhanh riêng (UI-01-02-1, luật L4). Xoá chỉ từ hộp Sửa (M2) vì phải đếm tham chiếu trước (M3, R-01-02-9).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction,
  addBtn, editRow,
  cellBoolPillPreset, cellName, cellText, cellBoolIcon, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { StatusOption } from '@ui/status-chips';
import { GUEST_CLASS_PAGE_SIZE, GuestClassDTO } from './guest-class.model';
import { GuestClassService } from './guest-class.service';
import { GuestClassEditComponent } from './edit/guest-class-edit.component';

@Component({
  selector: 'app-guest-class',
  templateUrl: './guest-class.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [GuestClassService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class GuestClassComponent extends BaseMainModuleComponent<GuestClassDTO, GuestClassService> {
  override moduleName = 'GuestClass';                 // = id adm.RoleController đăng ký ở SSO (script sso-058) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'guest-class';             // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml GuestClassList.columns (thứ tự + độ rộng): STT · Mã (sticky, đậm) · Tên (nhấn) · Ghi chú (cắt, rê chuột xem đủ) · Nổi bật (dấu ✓) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  // `note` KHÔNG sắp được: BE chỉ cho sắp Id, Code, Name, IsHighlighted, Status, CreatedDate, UpdatedDate (model.yaml search.sortableFields) — cột lạ rơi về thứ tự mặc định, nên tắt `sortable` cho khỏi hứa suông.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    col('note', { width: '190px', cell: cellText(undefined, { wrap: true }), sortable: false }),
    col('isHighlighted', { cell: cellBoolIcon('check_circle', '', 'success', undefined, this.translate.instant('guest-class.isHighlightedTip')) }),   // [AI-PROPOSED] spec không khai tham số boolIcon: chỉ hiện dấu ✓ khi nổi bật (PRD §12 «dấu ✓»), tắt thì để trống
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    col('createdDate', { width: '120px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '120px', hidden: true, cell: cellUpdatedDate() }),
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
    super(injector, GuestClassService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu khi đổi khách sạn) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-01-02-18; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. Deep-link / tải lại giữ cỡ trang người dùng đã chọn (URL có `pageSize`). BE kẹp tối đa 100 (`ListStandard.ClampPageSize` ở `GuestClassService`).
   */
  protected override get defaultPageSize(): number { return GUEST_CLASS_PAGE_SIZE; }

  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; A-140 C7 — khuôn của booking-status.component.ts). Chỉ xử lý `account`. Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại TRANG ĐANG XEM, GIỮ bộ lọc.
   * Đổi đơn vị ⇒ khách sạn khác: bỏ NGAY dòng + tổng số + số đếm chip của khách sạn cũ (kể cả khi lượt tải mới lỗi), rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay).
   * Hộp Thêm / Sửa đang mở tự chặn Lưu / Xoá (`hotelChanged` của hộp). Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.searchPage();
      return;
    }
    this.loadedDepartment = department;
    this.listData = [];
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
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
      editRow((el: GuestClassDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  /** Mở hộp Thêm / Sửa hạng khách (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: GuestClassDTO | null) {
    super.openEditDialog(GuestClassEditComponent, data, 'dialog-md');
  }
}
