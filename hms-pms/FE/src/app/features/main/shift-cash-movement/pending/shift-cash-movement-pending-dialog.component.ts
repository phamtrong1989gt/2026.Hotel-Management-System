// pending/shift-cash-movement-pending-dialog.component.ts — hộp «Chi chờ xác nhận» mở từ trang «Ca làm việc» (F-10-08, R-10-08-25 / 26; list-in-dialog, dialog-2xl; dev chốt 2026-12-13 — thay trang riêng).
// Khoản Chi Chờ xác nhận chưa huỷ của MỌI ca chưa đóng trong khách sạn, cũ nhất trước (máy chủ sắp). Dòng do CHÍNH người xem chi: chỉ «Của bạn», không có nút quyết định (R-10-08-15; máy chủ vẫn chặn SAME_USER).
// Hành động dòng: Xem (M5) · Xác nhận · Từ chối (M4). KHÔNG lọc, KHÔNG chọn dòng. Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { systemAt } from '../../shift/shift.util';
import { ShiftCashMovementItemDTO } from '../shift-cash-movement.model';
import { ShiftCashMovementService } from '../shift-cash-movement.service';
import { canDecide } from '../shift-cash-movement.util';
import { ShiftCashMovementNoteDialogComponent, CashNoteKind } from '../note/shift-cash-movement-note-dialog.component';
import { ShiftCashMovementDetailComponent } from '../detail/shift-cash-movement-detail.component';

/** Số khoản tối đa một lượt đọc (bằng trần cỡ trang của máy chủ). */
const PENDING_PAGE_SIZE = 100;

export interface CashPendingData {
  dto: null;
  modulePrefix: string;
  moduleName?: string;
  /** Khoá quyền của controller ShiftCashMovement. */
  roleKey: Record<string, string | number>;
  /** Gọi sau mỗi lệnh Xác nhận / Từ chối đã ghi (hoặc máy chủ báo dữ liệu cũ). */
  onChanged: () => void;
}

@Component({
  selector: 'app-shift-cash-movement-pending-dialog',
  templateUrl: './shift-cash-movement-pending-dialog.component.html',
  imports: [SharedModule, DatePipe, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftCashMovementService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashMovementPendingDialogComponent extends BaseDialogModuleComponent<ShiftCashMovementItemDTO, never, ShiftCashMovementService> implements OnInit, OnDestroy {
  override moduleName = 'ShiftCashMovement';
  override modulePrefix = 'shift-cash-movement';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  rows: ShiftCashMovementItemDTO[] = [];
  total = 0;

  readonly columns: SimpleTableColumn<ShiftCashMovementItemDTO>[] = [
    { key: 'createdUser', label: 'shift-cash-movement.columns.createdUser', width: '150px' },
    { key: 'time', label: 'shift-cash-movement.columns.createdDate', width: '140px' },
    { key: 'amount', label: 'shift-cash-movement.columns.amount', align: 'end', width: '110px' },
    { key: 'reason', label: 'shift-cash-movement.columns.reason' },
    { key: 'action', label: 'base.action', align: 'end', width: '240px' },
  ];

  /** Ngày hệ thống + giờ trong ngày của giờ ghi (decisions #43). */
  readonly at = systemAt;

  private loadSubscription?: Subscription;
  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Dựng form rỗng (hộp không nhập liệu). */
  constructor(
    dialogRef: MatDialogRef<ShiftCashMovementPendingDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: CashPendingData,
    injector: Injector,
  ) {
    super(injector, ShiftCashMovementService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Nạp danh sách khi hộp mở. */
  ngOnInit(): void {
    this.load();
  }

  /** Huỷ lượt nạp đang chờ. */
  ngOnDestroy(): void {
    this.loadSubscription?.unsubscribe();
  }

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25); làm mới tài khoản CÙNG khách sạn thì giữ hộp. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Nạp các khoản chờ; nạp lại thì giữ dòng cũ trên màn cho tới khi có dòng mới. */
  load(): void {
    this.loadSubscription?.unsubscribe();
    if (!this.rows.length) this.state = 'loading';
    this.loadSubscription = this.service.searchPending({ pageIndex: 1, pageSize: PENDING_PAGE_SIZE }).subscribe({
      next: (res) => {
        if (!this.responseAdapter.mutation(res).ok) {
          this.state = 'failed';
        } else {
          const paged = this.responseAdapter.paged<ShiftCashMovementItemDTO>(res);
          this.rows = paged.rows;
          this.total = paged.total;
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Dòng này người xem được Xác nhận: khoản của người khác và có quyền. */
  canConfirm(row: ShiftCashMovementItemDTO): boolean { return canDecide(row) && this.hasRole(this.data.roleKey['Confirm']); }

  /** Dòng này người xem được Từ chối: khoản của người khác và có quyền. */
  canReject(row: ShiftCashMovementItemDTO): boolean { return canDecide(row) && this.hasRole(this.data.roleKey['Reject']); }

  /** Quyền xem một khoản. */
  get canView(): boolean { return this.hasRole(this.data.roleKey['Detail']); }

  /** Mở hộp xem khoản (M5). */
  openDetail(row: ShiftCashMovementItemDTO): void {
    if (!this.canView) return;
    this.dialog.open(ShiftCashMovementDetailComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey }, autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** Mở hộp Xác nhận / Từ chối (M4); xong thì đọc lại danh sách và báo trang. */
  decide(row: ShiftCashMovementItemDTO, kind: CashNoteKind): void {
    if (kind === 'confirm' ? !this.canConfirm(row) : !this.canReject(row)) return;
    this.dialog.open(ShiftCashMovementNoteDialogComponent, {
      data: {
        dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, kind,
        onChanged: () => { this.load(); this.data.onChanged(); },
      },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }
}
