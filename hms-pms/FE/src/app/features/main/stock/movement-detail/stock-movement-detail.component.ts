// movement-detail/stock-movement-detail.component.ts — M3 «Hộp xem một dòng sổ» (screens.yaml StockMovementDetail, detail-dialog `dialog-lg`, CHỈ ĐỌC, footer chỉ «Đóng»; F-12-02, quyền Detail).
// Đầu hộp «[Nghiệp vụ] · [Sản phẩm] · [dd/MM/yyyy]» (cùng tên với cột Nghiệp vụ của lưới); nút phụ «Xem tồn», (dòng Tự sinh có giao dịch nguồn) «Xem giao dịch», (dòng chuyển kho, quyền StockTransfer/Detail) «Xem phiếu chuyển kho», (dòng có số phiếu nhập, quyền StockReceipt/Detail) «Xem phiếu nhập» và (dòng kiểm kê, quyền StockCount/Detail) «Xem phiếu kiểm kê». Ba nhóm ct-info table (Biến động · Nguồn · Ghi nhận); ô rỗng «—».
// Nhóm «Nguồn»: Nghiệp vụ · Chứng từ (khớp lưới — R-12-02-25, 26) · mã dòng chi tiết (chỉ dòng Tự sinh) · Ghi chú. Nạp g-skeleton · không còn g-empty-state «Dữ liệu không tồn tại» · lỗi g-error-state + «Thử lại».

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
import { StockMovementService } from '../movement/stock-movement.service';
import { documentOf, formatDmy, minusNumber, mustStop, signedChange, warehouseLabel } from '../stock.util';
import { openSourceTransaction } from '../parts/stock-transaction';
import { documentRoleKey } from '../parts/stock-document';
import { stockRoleKey } from '../parts/stock-role';
import { StockTransferService } from '../../stock-transfer/stock-transfer.service';
import { StockTransferDetailComponent } from '../../stock-transfer/detail/stock-transfer-detail.component';
import { StockTransferEntry } from '../../stock-transfer/form/stock-transfer-entry';
import { StockReceiptService } from '../../stock-receipt/stock-receipt.service';
import { StockReceiptDetailComponent } from '../../stock-receipt/detail/stock-receipt-detail.component';
import { StockReceiptEntry } from '../../stock-receipt/form/stock-receipt-entry';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-stock-movement-detail',
  templateUrl: './stock-movement-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [StockMovementService, StockTransferService, StockReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockMovementDetailComponent extends BaseDialogModuleComponent<StockMovementDTO, never, StockMovementService> implements OnInit {
  override moduleName = 'StockMovement';   // = id adm.RoleController (script sso-130)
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
  private readonly transferEntry: StockTransferEntry;
  private readonly receiptEntry: StockReceiptEntry;
  /** Phiếu nhập của dòng đã bị huỷ trong hộp xem phiếu chồng lên ⇒ đóng hộp trả `true` để sổ biến động tải lại. */
  private changed = false;

  /** Gắn service và dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<StockMovementDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: StockMovementDTO; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, StockMovementService, dialogRef);
    this.form = this.fb.group({});
    this.transferEntry = new StockTransferEntry(injector.get(StockTransferService), this.roleContext);
    this.receiptEntry = new StockReceiptEntry(injector.get(StockReceiptService), this.roleContext);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.loadSubscription?.unsubscribe(); this.transferEntry.dispose(); this.receiptEntry.dispose(); });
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

  /** «[Nghiệp vụ] · [Sản phẩm] · [dd/MM/yyyy]» (lấy từ dòng danh sách để hiện ngay); dòng không có Nghiệp vụ thì dùng Loại. */
  get titleText(): string {
    const row = this.detail ?? this.data.dto;
    const operation = row?.operation;
    const kind = operation === null || operation === undefined ? `stock.types.${row?.type ?? 0}` : `stock.operations.${operation}`;
    return this.translate.instant('stock.movementDetail.title', { type: this.translate.instant(kind), product: row?.productName ?? '', date: formatDmy(row?.date) });
  }

  /** Nút đầu hộp: «Xem tồn» (M1 lọc mã sản phẩm) · «Xem giao dịch» (chỉ dòng Tự sinh có giao dịch nguồn) · «Xem phiếu chuyển kho» (dòng chuyển kho, có StockTransfer/Detail) · «Xem phiếu nhập» (dòng có số phiếu nhập, có StockReceipt/Detail) · «Xem phiếu kiểm kê» (dòng kiểm kê, có StockCount/Detail). */
  get headerActions(): HeaderAction[] {
    const row = this.detail;
    if (!row) return [];
    // «Xem tồn» sang màn Tồn kho = controller Stock: kiểm quyền Stock/Index của màn ĐÍCH (fail-closed, RD-75).
    const actions = [pageBtn('inventory', this.translate.instant('stock.viewStock'), () => this.openInventory(row), { role: stockRoleKey(this.roleContext, 'Stock', 'Index'), out: true, readSafe: true })];
    if (row.isAuto && row.transactionId) actions.push(pageBtn('receipt_long', this.translate.instant('stock.viewTransaction'), () => openSourceTransaction(this.dialog, row.transactionId), { out: true, readSafe: true }));
    if (row.transferId && this.hasRole(this.transferEntry.roleKey['Detail'])) actions.push(pageBtn('swap_horiz', this.translate.instant('stock.viewTransfer'), () => this.openTransferSlip(row), { out: true, readSafe: true }));
    if (row.stockReceiptId && this.hasRole(this.receiptEntry.roleKey['Detail'])) actions.push(pageBtn('post_add', this.translate.instant('stock.viewReceipt'), () => this.openReceiptSlip(row), { out: true, readSafe: true }));
    const count = row.stockCountId;
    if (count && this.hasRole(documentRoleKey(this.roleContext, 'count', ''))) actions.push(pageBtn('fact_check', this.translate.instant('stock.viewCount'), () => this.openCountSlip(count), { out: true, readSafe: true }));
    return actions;
  }

  /** «Xem phiếu kiểm kê»: đóng hộp rồi mở màn phiếu kiểm kê với số phiếu (`stock-count?id=`). */
  private openCountSlip(id: number): void {
    this.close();
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'stock-count'], { queryParams: { id } });
  }

  /** Mở «Hộp xem phiếu» chuyển kho chồng lên hộp này (đóng nó trở lại dòng sổ). */
  private openTransferSlip(row: StockMovementDetailDTO): void {
    const id = row.transferId;
    if (!id) return;
    this.transferEntry.openDetail(id, (extra) => this.openEditDialog(StockTransferDetailComponent, { id, date: row.date }, 'dialog-lg', () => undefined, extra));
  }

  /** Mở «Hộp xem phiếu» nhập kho chồng lên hộp này (đóng nó trở lại dòng sổ). */
  private openReceiptSlip(row: StockMovementDetailDTO): void {
    const id = row.stockReceiptId;
    if (!id) return;
    this.receiptEntry.openDetail(id, (extra) => this.openEditDialog(StockReceiptDetailComponent, { id, date: row.date }, 'dialog-lg', (changed: unknown) => {
      if (changed !== true || this.destroyed) return;
      this.changed = true;
      this.reload();
    }, extra));
  }

  /** Đóng hộp: trả `true` khi phiếu nhập của dòng đã đổi để nơi mở tải lại sổ biến động. */
  closeDialog = (): void => this.close(this.changed ? true : null);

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
      row('quantity', minusNumber(dto.quantity, number)),
      row('stockChange', signedChange(dto.stockChange, number), { valueClass: 'g-text--strong' }),
    ];
    const document = documentOf(dto);
    this.sourceInfo = [
      row('operation', dto.operation === null || dto.operation === undefined ? null : this.translate.instant(`stock.operations.${dto.operation}`)),
      row('document', document ? this.translate.instant(`stock.documents.${document.kind}`, { id: document.id }) : null),
      ...(dto.isAuto ? [row('referenceTransactionItemId', dto.referenceTransactionItemId ?? null)] : []),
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
