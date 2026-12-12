// shift-cash-movement.component.ts — M1 tab «Khoản của ca» (list; F-10-08, R-10-08-24 / 26 / 27). Route `shift-cash-movement` = RouterLink của adm.RoleController ShiftCashMovement (script sso-100).
// Khoản của ca CHƯA ĐÓNG của chính người dùng, mới nhất trước. Nút trang: Nộp két · Chi tiền mặt (mở M2; khoá + tooltip khi chưa có ca Open / ca chờ duyệt đóng) · «Chi chờ xác nhận (n)» (sang tab 2, route
// `shift-cash-movement/pending`) · Làm mới. Hành động dòng: Xem (M5) · Huỷ khoản (M3). KHÔNG Xuất / Nhập Excel, KHÔNG chọn dòng / hàng loạt (UI-10-08-7). ĐẾM MÙ: không hàng tổng (R-10-08-9).
import { ChangeDetectionStrategy, Component, Injector, OnDestroy } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDateTime, findDateRange } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SCM_PAGE_SIZE, SCM_ROLE_ACTIONS, SCM_TYPE, ShiftCashMovementContextDTO, ShiftCashMovementDTO } from './shift-cash-movement.model';
import { ShiftCashMovementService } from './shift-cash-movement.service';
import { systemAt } from '../shift/shift.util';
import { addState, approvalKey, canVoid, dateRangeInvalid, failClosedRoleKeys, sameHotelTurn, typeKey } from './shift-cash-movement.util';
import { ShiftCashMovementAddFormComponent } from './add/shift-cash-movement-add-form.component';
import { ShiftCashMovementNoteDialogComponent } from './note/shift-cash-movement-note-dialog.component';
import { ShiftCashMovementDetailComponent } from './detail/shift-cash-movement-detail.component';

@Component({
  selector: 'app-shift-cash-movement',
  templateUrl: './shift-cash-movement.component.html',
  imports: [SharedModule, GEmptyStateComponent, DatePipe],
  providers: [ShiftCashMovementService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashMovementComponent extends BaseMainModuleComponent<ShiftCashMovementDTO, ShiftCashMovementService> implements OnDestroy {
  override moduleName = 'ShiftCashMovement';               // = id adm.RoleController đăng ký ở SSO (script sso-100)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'shift-cash-movement';           // kebab = khoá i18n gốc = tên thư mục

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '100px', cell: cellText('strong') }),
    col('createdDate', { width: '170px', cell: cellDateTime(), find: { ...findDateRange(), param: 'createdDate' } }),
    col('type', { width: '150px', cell: cellText() }),
    col('amount', { width: '140px', cell: cellText() }),
    col('reason', { width: '260px', sortable: false, cell: cellText() }),
    col('isVoided', { width: '170px', sortable: false, cell: cellText() }),
    col('approvalStatus', { width: '150px', sortable: false, cell: cellText() }),
    col('recipient', { width: '180px', sortable: false, cell: cellText(), hidden: true }),
    col('voidReason', { width: '220px', sortable: false, cell: cellText(), hidden: true }),
    colAction(),
  ];

  /** Ngữ cảnh trang (ca của tôi + số khoản chờ) — null khi chưa nạp. */
  context: ShiftCashMovementContextDTO | null = null;
  rangeInvalid = false;

  readonly typeOptions: { id: string; name: string }[] = [];
  readonly approvalOptions: { id: string; name: string }[] = [];

  private contextSubscription?: Subscription;

  /** Khởi tạo màn với dịch vụ khoản. */
  constructor(injector: Injector) {
    super(injector, ShiftCashMovementService);
  }

  /** Cỡ trang mặc định (50, máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return SCM_PAGE_SIZE; }

  /** Nạp khoá quyền rồi áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, SCM_ROLE_ACTIONS);
  }

  /** Dựng lựa chọn của hai ô lọc (Loại, Xác nhận), nạp ngữ cảnh rồi khởi tạo danh sách. */
  override ngOnInit() {
    this.typeOptions.push({ id: '', name: this.translate.instant('shift-cash-movement.filter.all') });
    this.typeOptions.push({ id: String(SCM_TYPE.NopKet), name: this.translate.instant('shift-cash-movement.typeValue.drop') });
    this.typeOptions.push({ id: String(SCM_TYPE.ChiTienMat), name: this.translate.instant('shift-cash-movement.typeValue.payout') });
    this.approvalOptions.push({ id: '', name: this.translate.instant('shift-cash-movement.filter.all') });
    for (const [i, key] of ['pending', 'confirmed', 'rejected'].entries()) this.approvalOptions.push({ id: String(i), name: this.translate.instant(`shift-cash-movement.approvalValue.${key}`) });
    this.loadContext();
    super.ngOnInit();
  }

  /** Huỷ lượt nạp ngữ cảnh đang chờ khi rời màn. */
  ngOnDestroy(): void {
    this.contextSubscription?.unsubscribe();
  }

  /** Nạp ngữ cảnh (ca của tôi + số khoản chờ); bản đọc về chỉ gộp khi còn cùng khách sạn của lượt gọi (lessons #25). */
  loadContext(): void {
    this.contextSubscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.contextSubscription = this.service.context().subscribe({
      next: (res) => {
        if (!sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.context = outcome.ok ? this.responseAdapter.payload<ShiftCashMovementContextDTO>(res) : null;
        this.cdr.markForCheck();
      },
      error: () => { this.context = null; this.cdr.markForCheck(); },
    });
  }

  /** Xoá bộ lọc: về trang 1, cỡ trang mặc định rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize };
    this.rangeInvalid = false;
    this.searchPage();
  }

  /** Chặn gọi khi khoảng ngày sai (máy chủ cũng từ chối) rồi tìm. */
  override searchPage(): void {
    this.rangeInvalid = dateRangeInvalid(this.params as unknown as Record<string, unknown>);
    if (this.rangeInvalid) {
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Đổi tài khoản / khách sạn: bỏ ngữ cảnh cũ, nạp lại ngữ cảnh và danh sách (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    this.context = null;
    this.loadContext();
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
  }

  /** Làm mới cả ngữ cảnh lẫn danh sách (nút Làm mới, sau mỗi lệnh ghi). */
  readonly refreshAll = (): void => {
    this.loadContext();
    this.search();
  };

  readonly runSearch = (): void => this.search();

  /** Khoá tham số của ô lọc cột (ưu tiên `find.param` — lessons #23). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày do ô khoảng của lõi giữ Từ ≤ Đến; `searchPage` vẫn chặn khoảng sai trước khi gọi máy chủ). */
  setFindValue(column: any, value: unknown): void {
    (this.params as any)[this.findKey(column)] = value;
  }

  /** Giá trị ô lọc chọn-một (`type` / `approvalStatus`) suy ngược từ tham số. */
  selectFilter(key: 'type' | 'approvalStatus'): string { const v = (this.params as any)[key]; return v === undefined || v === null || v === '' ? '' : String(v); }

  /** Đặt ô lọc chọn-một (trống = tất cả; còn lại là mã của máy chủ) rồi tìm lại. */
  setSelectFilter(key: 'type' | 'approvalStatus', value: string | null): void {
    const params = this.params as unknown as Record<string, unknown>;
    if (value === null || value === '') delete params[key]; else params[key] = Number(value);
    this.search();
  }

  /** Trạng thái hai nút ghi khoản theo ca (R-10-08-2). */
  get addButtons() { return addState(this.context); }

  /** Ngày hệ thống + giờ trong ngày của giờ ghi (decisions #43). */
  readonly at = systemAt;

  /** Số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nhãn loại đã dịch. */
  typeText(row: ShiftCashMovementDTO): string { return this.translate.instant(`shift-cash-movement.typeValue.${typeKey(row.type)}`); }

  /** Nhãn trạng thái xác nhận đã dịch («—» khi không cần xác nhận). */
  approvalText(row: ShiftCashMovementDTO): string {
    const key = approvalKey(row.approvalStatus);
    return key === null ? '—' : this.translate.instant(`shift-cash-movement.approvalValue.${key}`);
  }

  /** Nút trên đầu trang, lọc theo quyền; hai nút ghi khoá kèm tooltip khi ca không Open. */
  get pageActions() {
    const add = this.addButtons;
    const tip = add.reasonKey ? this.translate.instant(add.reasonKey) : undefined;
    const pending = this.context?.pendingCount ?? 0;
    return [
      pageBtn('savings', this.translate.instant('shift-cash-movement.addDrop'), () => this.openAdd(SCM_TYPE.NopKet), { role: this.roleKey.Add, primary: true, out: true, disabled: !add.enabled, tooltip: tip }),
      pageBtn('payments', this.translate.instant('shift-cash-movement.addPayout'), () => this.openAdd(SCM_TYPE.ChiTienMat), { role: this.roleKey.Add, primary: true, out: true, disabled: !add.enabled, tooltip: tip }),
      pageBtn('pending_actions', this.translate.instant('shift-cash-movement.pendingTab', { n: pending }), () => this.openPending(), { role: this.roleKey.Index, out: true, readSafe: true }),
      pageBtn('refresh', this.translate.instant('shift-cash-movement.refresh'), () => this.refreshAll(), { role: this.roleKey.Index, out: true, readSafe: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động của từng dòng: Xem (Detail) · Huỷ khoản (Void, chỉ khoản chưa huỷ, không Bị từ chối, ca Open). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: ShiftCashMovementDTO) => this.openDetail(el), {
        label: this.translate.instant('shift-cash-movement.view'), tooltip: this.translate.instant('shift-cash-movement.view'), role: this.roleKey.Detail, out: true,
      }),
      rowBtn('block', (el: ShiftCashMovementDTO) => this.openVoid(el), {
        label: this.translate.instant('shift-cash-movement.void.open'), tooltip: this.translate.instant('shift-cash-movement.void.open'), role: this.roleKey.Void, out: true,
        show: (el: ShiftCashMovementDTO) => canVoid(el),
      }),
    ];
  }

  /** Mở hộp ghi khoản (M2) với loại CỐ ĐỊNH theo nút đã bấm (UI-10-08-2). */
  openAdd(type: number): void {
    if (!this.hasRole(this.roleKey.Add) || !this.addButtons.enabled) return;
    this.dialog.open(ShiftCashMovementAddFormComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, type, onChanged: () => this.refreshAll() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Mở hộp xem khoản (M5, quyền Detail). */
  openDetail(row: ShiftCashMovementDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ShiftCashMovementDetailComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** Mở hộp huỷ khoản (M3). */
  openVoid(row: ShiftCashMovementDTO | null): void {
    if (!row || !canVoid(row) || !this.hasRole(this.roleKey.Void)) return;
    this.dialog.open(ShiftCashMovementNoteDialogComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, kind: 'void', onChanged: () => this.refreshAll() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Sang tab «Chi chờ xác nhận» (route shift-cash-movement/pending). */
  openPending(): void {
    void this.injector.get(Router).navigate(['/manage', this.roleContext.currentRoleCodePath, 'shift-cash-movement', 'pending']);
  }

  /** Đi tới màn «Ca làm việc» để mở ca (UI-10-08-9). */
  openShift(): void {
    void this.injector.get(Router).navigate(['/manage', this.roleContext.currentRoleCodePath, 'shift']);
  }
}
