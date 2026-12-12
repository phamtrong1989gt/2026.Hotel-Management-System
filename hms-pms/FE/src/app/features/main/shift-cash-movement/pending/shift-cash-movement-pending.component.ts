// pending/shift-cash-movement-pending.component.ts — M1 tab «Chi chờ xác nhận (n)» (list; F-10-08, R-10-08-25 / 26). Route `shift-cash-movement/pending` (cùng controller ShiftCashMovement, quyền Index / Detail / Confirm / Reject).
// Khoản Chi Chờ xác nhận chưa huỷ của MỌI ca chưa đóng trong khách sạn, cũ nhất trước (máy chủ sắp). Dòng do CHÍNH người xem chi: nút Xác nhận / Từ chối ẩn (R-10-08-15; máy chủ vẫn chặn SAME_USER).
// Hành động dòng: Xem (M5) · Xác nhận / Từ chối (M4). KHÔNG lọc, KHÔNG chọn dòng / hàng loạt / Excel.
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDateTime, cellUser } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { SCM_PAGE_SIZE, SCM_ROLE_ACTIONS, ShiftCashMovementDTO } from '../shift-cash-movement.model';
import { ShiftCashMovementService } from '../shift-cash-movement.service';
import { systemAt } from '../../shift/shift.util';
import { canDecide, failClosedRoleKeys } from '../shift-cash-movement.util';
import { ShiftCashMovementNoteDialogComponent, CashNoteKind } from '../note/shift-cash-movement-note-dialog.component';
import { ShiftCashMovementDetailComponent } from '../detail/shift-cash-movement-detail.component';

@Component({
  selector: 'app-shift-cash-movement-pending',
  templateUrl: './shift-cash-movement-pending.component.html',
  imports: [SharedModule, GEmptyStateComponent, DatePipe],
  providers: [ShiftCashMovementService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashMovementPendingComponent extends BaseMainModuleComponent<ShiftCashMovementDTO, ShiftCashMovementService> {
  override moduleName = 'ShiftCashMovement';
  override tableColumnSettingKey = 'ShiftCashMovementPending';
  override modulePrefix = 'shift-cash-movement';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '100px', sortable: false, cell: cellText('strong') }),
    col('createdUser', { width: '180px', sortable: false, cell: cellUser('createdUserObject') }),
    col('createdDate', { width: '170px', sortable: false, cell: cellDateTime() }),
    col('amount', { width: '140px', sortable: false, cell: cellText() }),
    col('reason', { width: '300px', sortable: false, cell: cellText() }),
    colAction(),
  ];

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

  /** Bảng chờ dùng endpoint SearchPending thay cho SearchPaged mặc định. */
  override searchPageApi(): Observable<any> {
    return this.service.searchPending(this.convertArrayParamsToString(this.params));
  }

  /** Về trang 1, cỡ trang mặc định rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize };
    this.searchPage();
  }

  /** Đổi tài khoản / khách sạn: đọc lại bảng của khách sạn mới. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind();
    else this.search();
  }

  /** Ngày hệ thống + giờ trong ngày của giờ ghi (decisions #43). */
  readonly at = systemAt;

  /** Số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nút trên đầu trang. */
  get pageActions() {
    return [
      pageBtn('savings', this.translate.instant('shift-cash-movement.backToMine'), () => this.backToMine(), { role: this.roleKey.Index, primary: true, out: true, readSafe: true }),
      pageBtn('refresh', this.translate.instant('shift-cash-movement.refresh'), () => this.search(), { role: this.roleKey.Index, out: true, readSafe: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động của từng dòng: Xem · Xác nhận · Từ chối (ẩn trên dòng của chính người xem — R-10-08-15). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: ShiftCashMovementDTO) => this.openDetail(el), {
        label: this.translate.instant('shift-cash-movement.view'), tooltip: this.translate.instant('shift-cash-movement.view'), role: this.roleKey.Detail, out: true,
      }),
      rowBtn('task_alt', (el: ShiftCashMovementDTO) => this.decide(el, 'confirm'), {
        label: this.translate.instant('shift-cash-movement.confirm.open'), tooltip: this.translate.instant('shift-cash-movement.confirm.open'), role: this.roleKey.Confirm, out: true,
        show: (el: ShiftCashMovementDTO) => canDecide(el),
      }),
      rowBtn('cancel', (el: ShiftCashMovementDTO) => this.decide(el, 'reject'), {
        label: this.translate.instant('shift-cash-movement.reject.open'), tooltip: this.translate.instant('shift-cash-movement.reject.open'), role: this.roleKey.Reject, out: true,
        show: (el: ShiftCashMovementDTO) => canDecide(el),
      }),
    ];
  }

  /** Mở hộp xem khoản (M5). */
  openDetail(row: ShiftCashMovementDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ShiftCashMovementDetailComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** Mở hộp Xác nhận / Từ chối (M4) cho khoản của người khác. */
  decide(row: ShiftCashMovementDTO | null, kind: CashNoteKind): void {
    if (!row || !canDecide(row)) return;
    if (!this.hasRole(kind === 'confirm' ? this.roleKey.Confirm : this.roleKey.Reject)) return;
    this.dialog.open(ShiftCashMovementNoteDialogComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, kind, onChanged: () => this.search() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Quay về tab «Khoản của ca». */
  backToMine(): void {
    void this.injector.get(Router).navigate(['/manage', this.roleContext.currentRoleCodePath, 'shift-cash-movement']);
  }
}
