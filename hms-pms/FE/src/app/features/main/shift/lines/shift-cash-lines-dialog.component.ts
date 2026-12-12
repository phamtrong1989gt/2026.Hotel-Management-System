// lines/shift-cash-lines-dialog.component.ts — hộp «Chi tiết» của MỘT khoản trong «Tiền trong ca» (decisions #41; dialog-lg, CHỈ ĐỌC): các dòng cấu thành số tổng — thu / hoàn tiền mặt (giao dịch) hoặc nộp két / chi (khoản của ca).
// Dữ liệu từ `GET Shift/GetCashLines` (quyền Close, ca đang mở của chính người mở hộp; máy chủ lọc cùng điều kiện với số tổng nên cộng các dòng = số tổng). Mới nhất trước, tối đa 100 dòng; nhiều hơn ⇒ ghi rõ đang hiện bao nhiêu.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { SHIFT_LINE_KIND, ShiftCashLineDTO, ShiftDTO, ShiftLineKind } from '../shift.model';
import { ShiftService } from '../shift.service';
import { systemAt } from '../shift.util';

export interface ShiftCashLinesData {
  dto: ShiftDTO | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Khoản cần xem chi tiết. */
  kind: ShiftLineKind;
}

/** Nhãn dịch của từng loại khoản (cùng nhãn với dòng trong bảng «Tiền trong ca»). */
const KIND_LABEL: Record<ShiftLineKind, string> = {
  [SHIFT_LINE_KIND.Receipt]: 'shift.calc.cashIn',
  [SHIFT_LINE_KIND.Refund]: 'shift.calc.cashOut',
  [SHIFT_LINE_KIND.Drop]: 'shift.diff.totalDrop',
  [SHIFT_LINE_KIND.Payout]: 'shift.diff.totalPayout',
};

@Component({
  selector: 'app-shift-cash-lines-dialog',
  templateUrl: './shift-cash-lines-dialog.component.html',
  imports: [SharedModule, DatePipe, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftCashLinesDialogComponent extends BaseDialogModuleComponent<ShiftDTO, never, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  loadState: 'loading' | 'ready' | 'error' = 'loading';
  rows: ShiftCashLineDTO[] = [];
  total = 0;

  /** Giờ ghi hiện «ngày hệ thống + giờ» (decisions #43); rê chuột xem giờ máy thật. */
  readonly columns: SimpleTableColumn<ShiftCashLineDTO>[] = [
    { key: 'time', label: 'shift.movement.createdDate', width: '150px' },
    { key: 'content', label: 'shift.movement.content' },
    { key: 'note', label: 'shift.lines.note', width: '220px' },
    { key: 'amount', label: 'shift.movement.amount', align: 'end', width: '130px' },
  ];

  /** Ngày hệ thống + giờ trong ngày của giờ ghi. */
  readonly at = systemAt;

  private loadSubscription?: Subscription;
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Dựng hộp chỉ đọc (form rỗng để dùng lớp nền hộp). */
  constructor(
    dialogRef: MatDialogRef<ShiftCashLinesDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ShiftCashLinesData,
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Nạp các dòng khi hộp mở. */
  ngOnInit(): void {
    this.reload();
  }

  /** Huỷ lượt nạp đang chờ khi hộp đóng. */
  ngOnDestroy(): void {
    this.loadSubscription?.unsubscribe();
  }

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (số của khách sạn cũ không được nằm lại trên màn). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề hộp: «Chi tiết · » + tên khoản. */
  get titleText(): string { return `${this.translate.instant('shift.lines.title')} · ${this.translate.instant(KIND_LABEL[this.data.kind])}`; }

  /** Khoản của nhóm giao dịch (thu / hoàn) mang mã đơn; nộp két / chi thì cột ghi chú là người nhận. */
  get isTransaction(): boolean { return this.data.kind === SHIFT_LINE_KIND.Receipt || this.data.kind === SHIFT_LINE_KIND.Refund; }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nạp (hoặc nạp lại) các dòng chi tiết: lỗi ⇒ trạng thái lỗi kèm «Thử lại». */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.loadSubscription = this.service.cashLines(this.data.kind).subscribe({
      next: (res) => {
        if (!this.responseAdapter.mutation(res).ok) {
          this.fail();
          return;
        }
        const page = this.responseAdapter.paged<ShiftCashLineDTO>(res);
        this.rows = page.rows;
        this.total = page.total;
        this.loadState = 'ready';
        this.cdr.markForCheck();
      },
      error: () => this.fail(),
    });
  }

  /** Báo nạp lỗi (không giữ số cũ). */
  private fail(): void {
    this.rows = [];
    this.loadState = 'error';
    this.cdr.markForCheck();
  }
}
