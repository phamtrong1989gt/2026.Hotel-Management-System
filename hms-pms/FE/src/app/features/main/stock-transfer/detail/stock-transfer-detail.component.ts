// detail/stock-transfer-detail.component.ts — M3 «Hộp xem phiếu» (screens.yaml StockTransferDetail, detail-dialog `dialog-lg`, CHỈ ĐỌC, footer chỉ «Đóng»; F-12-07 «Xem một phiếu», quyền Detail).
// Đầu hộp «Phiếu chuyển kho [số] · [dd/MM/yyyy]»; hai nhóm ct-info (Phiếu · Kho và người ghi, ô rỗng «—») + bảng chỉ xem «Hai dòng sổ kho của phiếu». KHÔNG Sửa / Huỷ / Lịch sử.
// Danh sách nạp TRƯỚC khi mở (`data.ready`, form/stock-transfer-entry) nên hộp mở ra đã đủ nội dung; chậm thì khung xương có trễ (`LoadGate`). Phiếu không còn (hoặc khách sạn khác) g-empty-state «Dữ liệu không tồn tại» · lỗi tải g-error-state + «Thử lại». changeDetection PHẢI tường minh: Eager.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { STOCK_TRANSFER_DECIMALS, StockTransferDTO, StockTransferDetailDTO, StockTransferMovementDTO } from '../stock-transfer.model';
import { StockTransferService } from '../stock-transfer.service';
import { MovementRow, formatDmy, movementRows, warehouseLabel } from '../stock-transfer.util';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';
import { movementColumns } from './stock-transfer-detail.columns';
import { TransferDetailLoad, loadTransferDetail } from './stock-transfer-detail.source';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Một dòng bảng sổ kho kèm nhãn Loại đã dịch. */
type MovementViewRow = MovementRow & { typeText: string };

@Component({
  selector: 'app-stock-transfer-detail',
  templateUrl: './stock-transfer-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [StockTransferService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockTransferDetailComponent extends BaseDialogModuleComponent<StockTransferDTO, never, StockTransferService> implements OnInit, OnDestroy {
  override moduleName = 'StockTransfer';
  override modulePrefix = 'stock-transfer';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  /** Nhóm «Phiếu» (hai cột). */
  slipInfo: CtInfoOption[] = [];
  /** Ghi chú — nguyên một hàng. */
  noteInfo: CtInfoOption[] = [];
  /** Nhóm «Kho và người ghi» (hai cột). */
  warehouseInfo: CtInfoOption[] = [];
  rows: MovementViewRow[] = [];
  readonly columns = movementColumns();

  private loadSubscription?: Subscription;

  /** Khung xương có trễ: API về nhanh thì không thấy chớp. */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp: phiếu đang xem là của khách sạn cũ. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Gắn service và dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<StockTransferDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: StockTransferDTO; modulePrefix: string; roleKey: any; moduleName?: string; ready?: Observable<TransferDetailLoad> | null },
    injector: Injector,
  ) {
    super(injector, StockTransferService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({});
  }

  /** Mở hộp thì nạp phiếu (GET GetById). */
  ngOnInit() {
    this.reload();
  }

  /** Huỷ lượt đọc còn đang bay khi đóng hộp. */
  ngOnDestroy() {
    this.loadSubscription?.unsubscribe();
    this.loadGate.dispose();
  }

  /** «Phiếu chuyển kho [số] · [dd/MM/yyyy]» (lấy từ dòng danh sách để hiện ngay). */
  get titleText(): string {
    return this.translate.instant('stock-transfer.modal-detail', { id: this.data.dto?.id ?? '', date: formatDmy(this.data.dto?.date) });
  }

  /** Nạp phiếu và hai dòng sổ kho theo Id (huỷ lượt cũ nếu còn); đủ cả hai mới hiện. Lần đầu dùng lượt nạp trước của nơi mở hộp, «Thử lại» gọi mới. */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    this.loadGate.start();
    this.loadSubscription = takeReady(this.data, () => loadTransferDetail(this.service, this.data.dto.id)).subscribe({
      next: ({ slip, lines }) => {
        this.loadGate.stop();
        const result = this.responseAdapter.mutation(slip);
        const dto = result.ok ? this.responseAdapter.payload<StockTransferDetailDTO>(slip) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = result.message ?? '';
        } else if (!this.responseAdapter.mutation(lines).ok) {
          this.loadState = 'error';
        } else {
          this.show(dto, this.responseAdapter.payload<StockTransferMovementDTO[]>(lines) ?? []);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadGate.stop(); this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng các hàng chỉ đọc (nhãn đã dịch sẵn ⇒ `isTranslate: false`). */
  private show(dto: StockTransferDetailDTO, movements: StockTransferMovementDTO[]): void {
    const suffix = this.translate.instant('stock-transfer.stoppedSuffix');
    const number = (n: number) => formatMoneyVi(n, { maxDecimals: STOCK_TRANSFER_DECIMALS });
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`stock-transfer.${key}`), isTranslate: false, value: value === '' ? null : value, ...extra });
    this.slipInfo = [
      row('id', dto.id),
      row('date', dto.date, { type: 'date' }),
      row('productName', [dto.productName, dto.productCode ? `(${dto.productCode})` : ''].filter(Boolean).join(' ')),
      row('unitName', dto.unitName),
      row('quantity', number(dto.quantity), { valueClass: 'g-text--strong' }),
    ];
    this.noteInfo = [row('note', dto.note ?? '')];
    this.warehouseInfo = [
      row('fromWarehouseName', warehouseLabel(dto.fromWarehouseName, dto.fromWarehouseActive, suffix)),
      row('toWarehouseName', warehouseLabel(dto.toWarehouseName, dto.toWarehouseActive, suffix)),
      row('createdUser', dto.createdUserObject?.displayName || dto.createdUserObject?.userName || ''),
      row('createdDate', dto.createdDate, { type: 'datetime' }),
    ];
    this.rows = movementRows(movements, suffix, number).map((m) => ({ ...m, typeText: this.translate.instant(m.typeKey) }));
  }
}
