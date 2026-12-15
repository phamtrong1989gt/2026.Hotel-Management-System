// detail/stock-receipt-detail.component.ts — M3 «Hộp xem phiếu nhập» (screens.yaml StockReceiptDetail, detail-dialog `dialog-lg`; F-12-03 «Xem / huỷ phiếu», quyền Detail; «Huỷ phiếu» quyền Cancel).
// Đầu hộp «Phiếu nhập số [n]» + nhãn trạng thái; ct-info (Số phiếu · Ngày nhập · Kho · Nhà cung cấp · Người nhập · Lập lúc · Ghi chú; phiếu đã huỷ thêm Người huỷ · Huỷ lúc · Lý do huỷ) + bảng dòng chỉ xem.
// «Huỷ phiếu» CHỈ khi phiếu Đã nhập và có quyền Cancel: hộp xác nhận của lõi (`openConfirmWithNote`) đòi lý do (bắt buộc), liệt kê số phiếu · kho · số sản phẩm và «Sẽ âm kho: …» tính từ `tồn hiện tại − số lượng nhập < 0`.
// Phiếu nạp TRƯỚC khi mở (`data.ready`, form/stock-receipt-entry) nên hộp mở ra đã đủ nội dung; chậm thì khung xương có trễ (`LoadGate`). Phiếu không còn: g-empty-state; lỗi tải: g-error-state + «Thử lại».
// RequestId của lệnh huỷ theo `RequestIntent` (khoá `cancel:<số phiếu>`): giữ nguyên khi bấm lại sau mất kết quả; khép khi máy chủ trả kết quả đã lưu. changeDetection PHẢI tường minh: Eager.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, map, tap } from 'rxjs';
import type { ApiResponseData } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { appSessionStorage } from '@core/storage/ns-storage';
import { formatMoneyVi } from '@core/utils/money.util';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { isConfirmWithNoteDone, openConfirmWithNote } from '@ui/dialogs/confirm-with-note/confirm-with-note';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';
import { STOCK_RECEIPT_DECIMALS, STOCK_RECEIPT_RESULT, STOCK_RECEIPT_STATUS, StockReceiptDTO, StockReceiptDetailDTO, StockReceiptSaveResultDTO } from '../stock-receipt.model';
import { StockReceiptService } from '../stock-receipt.service';
import { ReceiptLineRow, STOCK_RECEIPT_PENDING_PREFIX, formatDmy, isPosted, negativeOnCancel, negativeText, sentenceNumber } from '../stock-receipt.util';
import { StockReceiptLinesComponent } from '../parts/stock-receipt-lines.component';

/** Dữ liệu mở hộp: số phiếu lấy từ dòng danh sách (hoặc dòng sổ); `ready` = lượt nạp phiếu đã gọi trước khi mở; `askCancel` = mở thẳng hộp xác nhận «Huỷ phiếu». */
export interface StockReceiptDetailData {
  dto: Pick<StockReceiptDTO, 'id'> & Partial<StockReceiptDTO>;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  ready?: Observable<ApiResponseData<StockReceiptDetailDTO>> | null;
  askCancel?: boolean;
}

@Component({
  selector: 'app-stock-receipt-detail',
  templateUrl: './stock-receipt-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, StockReceiptLinesComponent],
  providers: [StockReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockReceiptDetailComponent extends BaseDialogModuleComponent<StockReceiptDTO, never, StockReceiptService> implements OnInit, OnDestroy {
  override moduleName = 'StockReceipt';
  override modulePrefix = 'stock-receipt';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  receipt: StockReceiptDetailDTO | null = null;
  /** Nhóm thông tin phiếu (ba cột). */
  info: CtInfoOption[] = [];
  /** Ghi chú (và lý do huỷ) — nguyên một hàng. */
  noteInfo: CtInfoOption[] = [];
  rows: ReceiptLineRow[] = [];

  private loadSubscription?: Subscription;
  /** Phiếu đã đổi (huỷ xong / máy chủ báo đã huỷ trước đó) ⇒ đóng hộp trả `true` để danh sách tải lại. */
  private changed = false;
  /** Lần huỷ vừa rồi bị máy chủ báo trạng thái đã đổi (ERR-STATE) ⇒ sau khi hộp xác nhận đóng, đọc lại phiếu. */
  private stale = false;
  private askedCancel = false;

  /** Khung xương có trễ: API về nhanh thì không thấy chớp. */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());

  /** Mã ý định của lệnh huỷ phiếu này (khoá theo người dùng + khách sạn + số phiếu). */
  private readonly intent: RequestIntent;

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp: phiếu đang xem là của khách sạn cũ. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Gắn service và dialogRef vào lớp nền; form rỗng vì hộp chỉ đọc. */
  constructor(
    dialogRef: MatDialogRef<StockReceiptDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockReceiptDetailData,
    injector: Injector,
  ) {
    super(injector, StockReceiptService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({});
    this.intent = new RequestIntent(appSessionStorage, pendingKey(STOCK_RECEIPT_PENDING_PREFIX, this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `cancel:${data.dto.id}`));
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

  /** «Phiếu nhập số [n]» (số lấy từ dòng danh sách để hiện ngay). */
  get titleText(): string {
    return this.translate.instant('stock-receipt.modal-detail', { id: sentenceNumber(this.data.dto?.id) });
  }

  /** Phiếu đã ở trạng thái Đã huỷ (đầu hộp hiện nhãn «Đã huỷ», khối thông tin có người / lúc huỷ). */
  get cancelled(): boolean { return this.receipt?.status === STOCK_RECEIPT_STATUS.Cancelled; }

  /** «Huỷ phiếu» chỉ khi phiếu Đã nhập, có quyền Cancel. */
  get canCancel(): boolean { return isPosted(this.receipt) && this.hasRole(this.data.roleKey?.Cancel); }

  /** Đóng hộp: trả `true` khi phiếu đã đổi để nơi mở tải lại danh sách. */
  closeDialog = (): void => this.close(this.changed ? true : null);

  /** Nạp phiếu theo số (huỷ lượt cũ nếu còn). Lần đầu dùng lượt nạp trước của nơi mở hộp, «Thử lại» và đọc lại sau khi huỷ gọi mới. */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    this.loadGate.start();
    this.loadSubscription = takeReady(this.data, () => this.service.detail(this.data.dto.id)).subscribe({
      next: (res) => {
        this.loadGate.stop();
        const result = this.responseAdapter.mutation(res);
        const dto = result.ok ? this.responseAdapter.payload<StockReceiptDetailDTO>(res) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = result.message ?? '';
        } else {
          this.show(dto);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
        this.askCancelOnce();
      },
      error: () => { this.loadGate.stop(); this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Mở từ nút «Huỷ phiếu» ở dòng danh sách: sau khi phiếu hiện (một lần) mở thẳng hộp xác nhận. */
  private askCancelOnce(): void {
    if (this.askedCancel || !this.data.askCancel) return;
    this.askedCancel = true;
    if (this.canCancel) this.cancel();
  }

  /** Dựng các hàng chỉ đọc (nhãn đã dịch sẵn ⇒ `isTranslate: false`). */
  private show(dto: StockReceiptDetailDTO): void {
    this.receipt = dto;
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption =>
      ({ label: this.translate.instant(`stock-receipt.${key}`), isTranslate: false, value: value === '' ? null : value, ...extra });
    const user = (u: StockReceiptDTO['createdUserObject']) => u?.displayName || u?.userName || '';
    this.info = [
      row('id', dto.id),
      row('date', dto.date, { type: 'date' }),
      row('warehouseName', this.warehouseText(dto)),
      row('supplierName', dto.supplierName ?? ''),
      row('createdUser', user(dto.createdUserObject)),
      row('createdDate', dto.createdDate, { type: 'datetime' }),
      ...(this.cancelled ? [row('cancelledUser', user(dto.cancelledUserObject)), row('cancelledDate', dto.cancelledDate ?? '', { type: 'datetime' })] : []),
    ];
    this.noteInfo = [row('note', dto.note ?? ''), ...(this.cancelled ? [row('cancelReasonLabel', dto.cancelReason ?? '')] : [])];
    this.rows = (dto.lines ?? []).map((l) => ({ productId: l.productId, productCode: l.productCode, productName: l.productName, unitName: l.unitName, stock: l.currentStock, quantity: l.quantity }));
  }

  /** Tên kho, kho đã ngừng kèm «(đã ngừng)». */
  private warehouseText(dto: StockReceiptDTO): string {
    return dto.warehouseActive === false ? `${dto.warehouseName} ${this.translate.instant('stock-receipt.stoppedSuffix')}` : dto.warehouseName;
  }

  /** Số kiểu Việt Nam, tối đa 3 chữ số lẻ. */
  private number(n: number): string { return formatMoneyVi(n, { maxDecimals: STOCK_RECEIPT_DECIMALS }); }

  // ─── Huỷ phiếu ───

  /**
   * «Huỷ phiếu»: hộp xác nhận của lõi đòi lý do; facts nêu số phiếu, kho, số sản phẩm và «Sẽ âm kho: …» khi có sản phẩm mà tồn hiện tại − số lượng nhập < 0 (chỉ báo trước — vẫn huỷ được, máy chủ ghi và báo âm kho).
   * Lệnh chạy NGAY TRONG hộp xác nhận: lỗi ⇒ toast + giữ hộp; thành công ⇒ đóng hộp xác nhận, đọc lại phiếu (hiện «Đã huỷ» + người / lúc / lý do) và đánh dấu để danh sách tải lại.
   */
  cancel(): void {
    const receipt = this.receipt;
    if (!receipt || !this.canCancel) return;
    const negatives = negativeOnCancel(receipt.lines);
    const t = (key: string, params?: Record<string, unknown>): string => this.translate.instant(key, params);
    const facts: CtInfoOption[] = [
      { label: t('stock-receipt.id'), isTranslate: false, value: sentenceNumber(receipt.id) },
      { label: t('stock-receipt.warehouseName'), isTranslate: false, value: this.warehouseText(receipt) },
      { label: t('stock-receipt.products'), isTranslate: false, value: t('stock-receipt.lineSummary', { n: sentenceNumber(receipt.lineCount) }) },
      ...(negatives.length ? [{ label: t('stock-receipt.willBeNegative'), isTranslate: false, value: negativeText(negatives, (n) => this.number(n)) }] : []),
    ];
    this.stale = false;
    const day = formatDmy(receipt.systemDate);
    openConfirmWithNote(this.dialog, {
      title: t('stock-receipt.cancelTitle', { no: sentenceNumber(receipt.id) }),
      message: t('stock-receipt.cancelMessage', { date: day ? t('stock-receipt.cancelDate', { date: day }) : t('stock-receipt.cancelToday') }),
      facts,
      noteRequired: true,
      noteLabel: t('stock-receipt.cancelReason'),
      notePlaceholder: t('stock-receipt.cancelReasonHint'),
      confirmLabel: t('stock-receipt.cancel'),
      cancelLabel: t('stock-receipt.keep'),
      confirmColor: 'warn',
    }, (note) => this.cancelCall(receipt, note)).subscribe((res) => {
      if (isConfirmWithNoteDone(res)) {
        this.changed = true;
        this.reload();
      } else if (this.stale) {
        this.stale = false;
        this.changed = true;
        this.reload();
      }
    });
  }

  /** Gọi lệnh huỷ với mã ý định giữ nguyên khi bấm lại; kết quả `ok` mang câu toast có số phiếu (và sản phẩm âm kho nếu có). */
  private cancelCall(receipt: StockReceiptDetailDTO, note?: string): Observable<ApiResponseData<StockReceiptSaveResultDTO>> {
    const reason = (note ?? '').trim();
    const { requestId } = this.intent.next(JSON.stringify([receipt.id, reason]));
    return this.service.cancelReceipt({ requestId, id: receipt.id, reason }).pipe(
      tap((res) => {
        const outcome = readCommandOutcome(res);
        if (outcome.settled) this.intent.settle(requestId);
        else if (outcome.rejected) this.intent.reject(requestId);
        if (outcome.code === STOCK_RECEIPT_RESULT.ErrState) this.stale = true;
      }),
      map((res) => {
        if (!readCommandOutcome(res).ok) return res;
        const negatives = this.responseAdapter.payload<StockReceiptSaveResultDTO>(res)?.negativeProducts ?? [];
        const base = this.translate.instant('stock-receipt.cancelled', { no: sentenceNumber(receipt.id) });
        const extra = negatives.length
          ? ` ${this.translate.instant('stock-receipt.negativeAfter', { list: negatives.map((n) => `${n.productName} (${this.number(n.stockAfter)})`).join(', ') })}`
          : '';
        return { ...res, message: base + extra };
      }),
    );
  }
}
