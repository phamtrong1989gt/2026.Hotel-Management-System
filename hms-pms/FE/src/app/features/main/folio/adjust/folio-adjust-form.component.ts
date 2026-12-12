// adjust/folio-adjust-form.component.ts — M6 «Hộp Điều chỉnh một phần» (form-dialog create-only, dialog-lg; F-08-02 K13, R-08-02-26…30). Mở từ menu Hành động của M1 với các dòng giao dịch ĐANG HIỆN đã chọn (lessons #19).
// Kiểu điều chỉnh (khoá `folioAdjustMode`, tập cố định — GAP G2): Số lượng · Sản phẩm = đúng MỘT dòng (BillType 0 / 1); Phần trăm · Số tiền = mọi dòng BillType 0 (D5). Chỉ giá trị của KIỂU đang chọn được gửi.
// Lý do bắt buộc 1–500. Xem trước số tiền điều chỉnh do máy chủ tính (phân bổ phần dư lớn nhất — R-08-02-29): FE KHÔNG tự chia. KHÔNG «LƯU & THÊM MỚI» (hideSaveNew).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_TEXT_MAX, FolioAdjustMode, FolioTransactionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { folioMoney, folioNumber, adjustModesFor, buildAdjustPayload, cleanText, moneyValueOf, isPositiveWithin, isWholeMoney, mergeItemsByProduct, mustStop, numOrNull, productsIssue } from '../folio.util';
import { adjustMaxQuantity, productsOverRemaining } from '../folio.dot2.util';

export interface FolioAdjustData extends FolioWriteData {
  /** Dòng ĐANG HIỆN đã chọn ở M1 (1–200). */
  rows: FolioTransactionDTO[];
}

/** Dòng «số lượng trả» của từng sản phẩm (kiểu Sản phẩm): lấy từ các dòng sản phẩm của giao dịch gốc; `remaining` = số lượng CÒN LẠI máy chủ trả (đã trừ các lần điều chỉnh trước — A-111 · 6a). */
export interface AdjustProductVm { productId: number; name: string; quantity: number | null; price: number | null; original: number; remaining: number }

@Component({
  selector: 'app-folio-adjust-form',
  templateUrl: './folio-adjust-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioAdjustFormComponent extends FolioWriteBase implements OnInit {
  modeOptions: { id: string; name: string }[] = [];
  readonly sourceColumns: SimpleTableColumn<FolioTransactionDTO>[] = [
    { key: 'serviceName', label: 'folio.col.service' },
    { key: 'quantity', label: 'folio.col.quantity', type: 'number', format: (v) => folioNumber(v as number) },
    { key: 'total', label: 'folio.col.total', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'page', label: 'folio.col.page', type: 'number' },
  ];
  readonly productColumns: SimpleTableColumn<AdjustProductVm>[] = [
    { key: 'name', label: 'folio.product.name' },
    { key: 'original', label: 'folio.adjust.original', type: 'number', format: (v) => folioNumber(v as number) },
    { key: 'remaining', label: 'folio.adjust.remaining', type: 'number', format: (v) => folioNumber(v as number) },
    { key: 'return', label: 'folio.adjust.returnQuantity', type: 'number', width: '10rem' },
  ];
  productRows: AdjustProductVm[] = [];
  /** Số lượng CÒN LẠI của giao dịch gốc BillType 0 (máy chủ trả ở GetTransaction); null khi chưa nạp. */
  remaining: number | null = null;
  /** Trạng thái nạp chi tiết giao dịch gốc (số lượng còn lại · dòng sản phẩm): một dòng chọn thì luôn nạp, kiểu Số lượng / Sản phẩm chặn Lưu tới khi xong. */
  productsState: 'idle' | 'loading' | 'ready' | 'error' = 'idle';
  private productsSubscription?: Subscription;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (năm ô) và bộ giữ mã RequestIntent của lệnh Điều chỉnh (một ý định theo tập dòng chọn). */
  constructor(
    dialogRef: MatDialogRef<FolioAdjustFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioAdjustData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `adjust:${data.reservationId}:${[...data.rows.map((r) => r.id)].sort((a, b) => a - b).join('-')}`);
    this.form = this.fb.group({
      mode: [null, [(c: AbstractControl) => (c.value === null || c.value === '' ? { required: true } : null)]],
      quantity: [null, [(c: AbstractControl) => this.quantityRule(c)]],
      percent: [null, [(c: AbstractControl) => this.percentRule(c)]],
      amount: [null, [(c: AbstractControl) => this.amountRule(c)]],
      reason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, dựng danh sách kiểu điều chỉnh theo dòng đã chọn (G2), nạp ngữ cảnh «service» lấy ngày hệ thống. */
  ngOnInit(): void {
    this.initFormWithDto();
    const modes = adjustModesFor(this.data.rows);
    this.modeOptions = modes.map((m) => ({ id: m, name: this.translate.instant(`folio.adjust.mode.${m}`) }));
    if (modes.length === 1) this.form.get('mode')!.setValue(modes[0]);
    this.form.get('mode')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onModeChanged());
    this.onModeChanged();
    this.load();
  }

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string { return this.translate.instant('folio.adjust.title'); }

  /** Kiểu đang chọn. */
  get mode(): FolioAdjustMode | null { return (this.form?.get('mode')?.value as FolioAdjustMode | null) ?? null; }

  /** Lỗi bảng sản phẩm (kiểu Sản phẩm): ít nhất một dòng trả > 0. */
  get productsError(): string | null {
    if (this.mode !== 'products') return null;
    const issue = productsIssue(this.productRows, Number.POSITIVE_INFINITY);
    if (issue !== null) return `folio.err.products.${issue}`;
    return productsOverRemaining(this.productRows) ? 'folio.err.products.remaining' : null;
  }

  /** Nạp ngữ cảnh (lấy ngày hệ thống làm ExpectedDate); kiểu Sản phẩm nạp thêm dòng sản phẩm của giao dịch gốc. */
  load(): void {
    this.loadContext('service', null, () => this.loadProducts());
  }

  /** Nạp chi tiết giao dịch gốc: số lượng CÒN LẠI (BillType 0) hoặc dòng sản phẩm gộp theo ProductId kèm số còn lại (BillType 1); lỗi ⇒ productsState = error + nút «Nạp lại», KHÔNG để người dùng kẹt (lessons #27). */
  loadProducts(): void {
    if (this.data.rows.length !== 1) return;
    if (this.productsState === 'ready' || this.productsState === 'loading') return;
    this.productsSubscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.productsState = 'loading';
    this.productsSubscription = this.service.transaction(this.data.rows[0].id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<{ remainingQuantity?: number | null; items: { productId: number; productName: string; quantity: number; price: number; remainingQuantity?: number | null }[] }>(res) : null;
        if (!dto) {
          this.productsState = 'error';
        } else {
          this.remaining = this.data.rows[0].billType === 1 ? null : adjustMaxQuantity(dto.remainingQuantity, this.data.rows[0].quantity);
          this.productRows = this.data.rows[0].billType === 1 ? mergeItemsByProduct(dto.items ?? []).map((i) => ({ productId: i.productId, name: i.name, quantity: null, price: i.price, original: i.original, remaining: i.remaining })) : [];
          this.productsState = 'ready';
          this.form.get('quantity')?.updateValueAndValidity({ emitEvent: false });
        }
        this.cdr.markForCheck();
      },
      error: () => { this.productsState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Đổi kiểu: ô của kiểu khác khoá + xoá giá trị (chỉ giá trị của kiểu đang chọn được gửi). */
  private onModeChanged(): void {
    const mode = this.mode;
    for (const name of ['quantity', 'percent', 'amount'] as const) {
      const control = this.form.get(name)!;
      if (name === mode) control.enable({ emitEvent: false });
      else { control.setValue(null, { emitEvent: false }); control.disable({ emitEvent: false }); }
      control.updateValueAndValidity({ emitEvent: false });
    }
    this.cdr.markForCheck();
  }

  /** Số lượng trả của một sản phẩm. */
  setRow(row: AdjustProductVm, value: unknown): void {
    const n = typeof value === 'number' ? value : value === '' || value === null || value === undefined ? null : Number(value);
    row.quantity = n === null || Number.isNaN(n) ? null : n;
    this.cdr.markForCheck();
  }

  /** Kiểm ô số lượng theo luật máy chủ (dương, tối đa 3 chữ số lẻ, trong giới hạn). */
  private quantityRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    const max = this.data?.rows?.length === 1 ? adjustMaxQuantity(this.remaining, this.data.rows[0].quantity) : Number.POSITIVE_INFINITY;
    return isPositiveWithin(value, 3, max) ? null : { quantity: { messageKey: 'folio.err.adjustQuantity' } };
  }

  /** Kiểm ô phần trăm (lớn hơn 0, không quá 100, tối đa 3 chữ số lẻ). */
  private percentRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isPositiveWithin(value, 3, 100) ? null : { percent: { messageKey: 'folio.err.percent' } };
  }

  /** Kiểm ô số tiền (số nguyên đồng dương). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isWholeMoney(value) && value > 0 ? null : { amount: { messageKey: 'folio.err.amount' } };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if ((this.mode === 'products' || this.mode === 'quantity') && this.productsState !== 'ready') return this.errorResult(this.translate.instant('folio.adjust.productsLoadError'));
    if (!this.canSend || !this.form.valid || this.productsError) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Điều chỉnh theo ý định (xác nhận bằng chính nút «Điều chỉnh»; hộp không có bước hỏi riêng trong SRS). */
  private async save(): Promise<any> {
    const ids = this.data.rows.map((r) => r.id);
    const draft = buildAdjustPayload(this.form.getRawValue(), this.reservationId, ids, this.productRows.map((p) => ({ productId: p.productId, quantity: p.quantity, price: numOrNull(p.price) })), this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.adjustPartial({ ...draft, requestId }), { kind: 'service', paymentKind: null });
  }
}
