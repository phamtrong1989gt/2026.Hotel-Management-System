// reconciliation-detail/stock-reconciliation-detail.component.ts — M6 «Chi tiết dòng kho» (screens.yaml StockReconciliationDetail, detail-dialog `dialog-xl`, CHỈ ĐỌC, chân hộp chỉ «Đóng»; F-12-05, quyền Detail).
// Đầu hộp «Dòng kho [Id] · [Sản phẩm]» + nút «Xem giao dịch» (hộp giao dịch của MOD-08). Hai nhóm ct-info: Dòng kho · Giao dịch nguồn; giá trị rỗng «—»; Trang kèm «Đã huỷ» khi 100.

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { pageBtn } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { STOCK_CANCELLED_PAGE, STOCK_DECIMALS, StockReconciliationDTO } from '../stock.model';
import { StockReconciliationService } from '../reconciliation/stock-reconciliation.service';
import { formatDmy, mustStop, warehouseLabel } from '../stock.util';
import { openSourceTransaction } from '../parts/stock-transaction';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-stock-reconciliation-detail',
  templateUrl: './stock-reconciliation-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [StockReconciliationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockReconciliationDetailComponent extends BaseDialogModuleComponent<StockReconciliationDTO, never, StockReconciliationService> implements OnInit {
  override moduleName = 'StockReconciliation';   // = id adm.RoleController (script sso-130)
  override modulePrefix = 'stock';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  detail: StockReconciliationDTO | null = null;
  /** Nhóm «Dòng kho». */
  lineInfo: CtInfoOption[] = [];
  /** Nhóm «Giao dịch nguồn». */
  sourceInfo: CtInfoOption[] = [];

  private loadSubscription?: Subscription;
  private destroyed = false;

  /** Gắn service và dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<StockReconciliationDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: StockReconciliationDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, StockReconciliationService, dialogRef);
    this.form = this.fb.group({});
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.loadSubscription?.unsubscribe(); });
  }

  /** Mở hộp thì nạp dòng (GET GetById). */
  ngOnInit() {
    this.reload();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** «Dòng kho · [Sản phẩm] · [dd/MM/yyyy]» (dev 2026-12-24 chốt review UX S1c: không Id nội bộ trên tiêu đề). */
  get titleText(): string {
    const row = this.detail ?? this.data.dto;
    return this.translate.instant('stock.reconciliationDetail.title', { product: row?.productName ?? '', date: formatDmy(row?.date) });
  }

  /** Nút đầu hộp «Xem giao dịch» (khi đã biết giao dịch nguồn). */
  get headerActions(): HeaderAction[] {
    const id = this.detail?.transactionId;
    return id ? [pageBtn('receipt_long', this.translate.instant('stock.viewTransaction'), () => openSourceTransaction(this.dialog, id), { out: true, readSafe: true })] : [];
  }

  /** Nạp lại dòng theo Id (huỷ lượt cũ nếu còn). */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    const turn = this.roleContext.currentDepartment;
    this.loadSubscription = this.service.reconciliationDetail(this.data.dto.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const result = this.responseAdapter.mutation(res);
        const dto = result.ok ? this.responseAdapter.payload<StockReconciliationDTO>(res) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = result.message ?? '';
        } else {
          this.show(dto);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng các hàng chỉ đọc (nhãn đã dịch sẵn ⇒ `isTranslate: false`). */
  private show(dto: StockReconciliationDTO): void {
    this.detail = dto;
    const suffix = this.translate.instant('stock.stoppedSuffix');
    const number = (n: number | null | undefined) => (typeof n === 'number' ? formatMoneyVi(n, { maxDecimals: STOCK_DECIMALS }) : null);
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`stock.${key}`), isTranslate: false, value: value === '' || value === undefined ? null : value, ...extra });
    this.lineInfo = [
      row('date', dto.date, { type: 'date' }),
      row('productName', [dto.productName, dto.productCode ? `(${dto.productCode})` : ''].filter(Boolean).join(' ')),
      row('warehouseName', warehouseLabel(dto.warehouseName, dto.warehouseActive, suffix)),
      row('type', this.translate.instant(`stock.types.${dto.type}`)),
      row('quantity', number(dto.quantity), { valueClass: 'g-text--strong' }),
      row('sourceKind', dto.sourceKind == null ? '-' : this.translate.instant(`stock.sourceKinds.${dto.sourceKind}`)),
      row('note', dto.note ?? ''),
      row('createdUser', dto.createdUser === 0 ? this.translate.instant('stock.systemUser') : dto.createdUserObject?.displayName || dto.createdUserObject?.userName || String(dto.createdUser)),
      row('createdDate', dto.createdDate, { type: 'datetime' }),
    ];
    const page = dto.page === STOCK_CANCELLED_PAGE ? `${dto.page} (${this.translate.instant('stock.cancelledPage')})` : dto.page ?? null;
    this.sourceInfo = [
      row('transactionDate', dto.transactionDate ?? null, { type: 'date' }),   // bỏ dòng «Mã giao dịch» / «Mã dòng chi tiết giao dịch» (Id nội bộ — dev 2026-12-24); nút «Xem giao dịch» ở đầu hộp là lối mở
      row('serviceName', dto.serviceName ?? ''),
      row('itemQuantity', number(dto.itemQuantity)),
      row('page', page),
    ];
  }
}
