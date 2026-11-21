// guest-class.component.ts — M1 «Danh sách hạng khách» (screens.yaml GuestClassList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18).
// Khác khuôn thường: KHÔNG Xuất / Nhập Excel, KHÔNG thao tác hàng loạt, KHÔNG nút xoá ở dòng (listStandard.exclude [export, import]; bulkActions: []; rowActions: [edit] — UI-01-02-2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Trạng thái, không ô tìm nhanh riêng (UI-01-02-1, luật L4). Xoá chỉ từ hộp Sửa (M2) vì phải đếm tham chiếu trước (M3, R-01-02-9).

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction,
  addBtn, editRow,
  cellName, cellText, cellBoolIcon, cellStatus, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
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
    col('code', { sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    col('note', { cell: cellText(), sortable: false }),
    col('isHighlighted', { width: '110px', cell: cellBoolIcon('check_circle', '', 'success', undefined, this.translate.instant('guest-class.isHighlightedTip')) }),   // [AI-PROPOSED] spec không khai tham số boolIcon: chỉ hiện dấu ✓ khi nổi bật (PRD §12 «dấu ✓»), tắt thì để trống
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
    super(injector, GuestClassService);
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('statusChips.flagOn') }, { id: 0, name: this.translate.instant('statusChips.flagOff') }];
  }

  /**
   * Đặt cỡ trang mặc định = 50 (R-01-02-18) khi URL chưa mang `pageSize`: lớp nền cố định 20 và không có móc cho cỡ trang mặc định (xem `_session/decisions.md` #2, #12, #21; `_bmad/_pending/2026-11-21_GuestClass_co-trang-mac-dinh-…`). Gọi `super.initParams()` trước (giữ hành vi gốc).
   * Deep-link / tải lại trang giữ nguyên cỡ trang người dùng đã chọn (URL có `pageSize`).
   */
  override initParams(): void {
    super.initParams();
    if (!new URLSearchParams(location.search).has('pageSize')) this.params.pageSize = GUEST_CLASS_PAGE_SIZE;
  }

  /**
   * «Xóa bộ lọc»: đặt lại tham số về mặc định của màn — trang 1, cỡ trang 50 (lớp nền cứng 20) — rồi tải lại bằng `search()` (cùng đường: về trang 1, hàng chip tự về dấu chờ và đếm lại). Tác dụng phụ: thay `params`, gọi mạng.
   */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: GUEST_CLASS_PAGE_SIZE };
    this.search();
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
      this.historyRowAction,
    ];
  }

  /** Mở hộp Thêm / Sửa hạng khách (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: GuestClassDTO | null) {
    super.openEditDialog(GuestClassEditComponent, data, 'dialog-md');
  }
}
