// movement-detail/stock-movement-detail.component.ts — M3 «Hộp xem một dòng sổ» (screens.yaml StockMovementDetail, detail-dialog `dialog-lg`, CHỈ ĐỌC, footer chỉ «Đóng»; F-12-02, quyền Detail).
// Đầu hộp «[Loại] · [Sản phẩm] · [dd/MM/yyyy]»; nút phụ «Xem tồn» và (dòng Tự sinh có giao dịch nguồn) «Xem giao dịch». Ba nhóm ct-info table (Biến động · Nguồn · Ghi nhận); ô rỗng «—».
// Mã dòng chi tiết chỉ ở dòng Tự sinh; số phiếu chuyển kho chỉ ở dòng chuyển kho (F-12-02 M2). Nạp g-skeleton · không còn g-empty-state «Dữ liệu không tồn tại» · lỗi g-error-state + «Thử lại».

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
import { STOCK_DECIMALS, StockMovementDTO, StockMovementDetailDTO } from '../stock.model';
import { StockService } from '../stock.service';
import { formatDmy, mustStop, signedChange, warehouseLabel } from '../stock.util';
import { openSourceTransaction } from '../parts/stock-transaction';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-stock-movement-detail',
  templateUrl: './stock-movement-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [StockService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockMovementDetailComponent extends BaseDialogModuleComponent<StockMovementDTO, never, StockService> implements OnInit {
  override moduleName = 'Stock';
  override modulePrefix = 'stock';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  /** Dòng đã nạp (null khi chưa có). */
  detail: StockMovementDetailDTO | null = null;
  /** Nhóm «Biến động» (hai cột). */
  movementInfo: CtInfoOption[] = [];
  /** Nhóm «Nguồn» (hai cột) + Ghi chú cả hàng. */
  sourceInfo: CtInfoOption[] = [];
  noteInfo: CtInfoOption[] = [];
  /** Nhóm «Ghi nhận». */
  recordInfo: CtInfoOption[] = [];

  private loadSubscription?: Subscription;
  private destroyed = false;

  /** Gắn service và dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<StockMovementDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: StockMovementDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, StockService, dialogRef);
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

  /** «[Loại] · [Sản phẩm] · [dd/MM/yyyy]» (lấy từ dòng danh sách để hiện ngay). */
  get titleText(): string {
    const row = this.detail ?? this.data.dto;
    return this.translate.instant('stock.movementDetail.title', { type: this.translate.instant(`stock.types.${row?.type ?? 0}`), product: row?.productName ?? '', date: formatDmy(row?.date) });
  }

  /** Nút đầu hộp: «Xem tồn» (M1 lọc mã sản phẩm) · «Xem giao dịch» (chỉ dòng Tự sinh có giao dịch nguồn). */
  get headerActions(): HeaderAction[] {
    const row = this.detail;
    if (!row) return [];
    const actions = [pageBtn('inventory', this.translate.instant('stock.viewStock'), () => this.openInventory(row), { out: true, readSafe: true })];
    if (row.isAuto && row.transactionId) actions.push(pageBtn('receipt_long', this.translate.instant('stock.viewTransaction'), () => openSourceTransaction(this.dialog, row.transactionId), { out: true, readSafe: true }));
    return actions;
  }

  /** Nạp lại dòng theo Id (huỷ lượt cũ nếu còn). */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    const turn = this.roleContext.currentDepartment;
    this.loadSubscription = this.service.movementDetail(this.data.dto.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const result = this.responseAdapter.mutation(res);
        const dto = result.ok ? this.responseAdapter.payload<StockMovementDetailDTO>(res) : null;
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
  private show(dto: StockMovementDetailDTO): void {
    this.detail = dto;
    const suffix = this.translate.instant('stock.stoppedSuffix');
    const number = (n: number) => formatMoneyVi(n, { maxDecimals: STOCK_DECIMALS });
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`stock.${key}`), isTranslate: false, value: value === '' || value === undefined ? null : value, ...extra });
    this.movementInfo = [
      row('date', dto.date, { type: 'date' }),
      row('type', this.translate.instant(`stock.types.${dto.type}`)),
      row('productName', [dto.productName, dto.productCode ? `(${dto.productCode})` : ''].filter(Boolean).join(' ')),
      row('unitName', dto.unitName),
      row('warehouseName', warehouseLabel(dto.warehouseName, dto.warehouseActive, suffix)),
      row('quantity', number(dto.quantity)),
      row('stockChange', signedChange(dto.stockChange, number), { valueClass: 'g-text--strong' }),
    ];
    this.sourceInfo = [
      row('isAuto', this.translate.instant(`stock.sources.${dto.isAuto ? 1 : 0}`)),
      ...(dto.isAuto ? [row('referenceTransactionItemId', dto.referenceTransactionItemId ?? null)] : []),
      ...(dto.transferId ? [row('transferId', dto.transferId)] : []),
    ];
    this.noteInfo = [row('note', dto.note ?? '')];
    this.recordInfo = [
      row('createdUser', dto.createdUser === 0 ? this.translate.instant('stock.systemUser') : dto.createdUserObject?.displayName || dto.createdUserObject?.userName || String(dto.createdUser)),
      row('createdDate', dto.createdDate, { type: 'datetime' }),
    ];
  }

  /** «Xem tồn»: đóng hộp rồi mở M1 lọc theo mã sản phẩm. */
  private openInventory(row: StockMovementDetailDTO): void {
    this.close();
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock'], { queryParams: { key: row.productCode } });
  }
}
