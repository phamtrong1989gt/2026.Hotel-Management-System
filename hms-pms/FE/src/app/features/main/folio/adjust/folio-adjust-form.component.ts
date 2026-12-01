// adjust/folio-adjust-form.component.ts — M6 «Hộp Điều chỉnh một phần» (form-dialog create-only, dialog-lg; F-08-02 K13, R-08-02-26…30). Mở từ menu Hành động của M1 với các dòng giao dịch ĐANG HIỆN đã chọn (lessons #19).
// Kiểu điều chỉnh (khoá `folioAdjustMode`, tập cố định — GAP G2): Số lượng · Sản phẩm = đúng MỘT dòng (BillType 0 / 1); Phần trăm · Số tiền = mọi dòng BillType 0 (D5). Chỉ giá trị của KIỂU đang chọn được gửi.
// Lý do bắt buộc 1–500. Xem trước số tiền điều chỉnh do máy chủ tính (phân bổ phần dư lớn nhất — R-08-02-29): FE KHÔNG tự chia. KHÔNG «LƯU & THÊM MỚI» (hideSaveNew).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_TEXT_MAX, FolioAdjustMode, FolioTransactionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { adjustModesFor, buildAdjustPayload, cleanText, isPositiveWithin, isWholeMoney, mergeItemsByProduct, mustStop, numOrNull, productsIssue, readMoney } from '../folio.util';

export interface FolioAdjustData extends FolioWriteData {
  /** Dòng ĐANG HIỆN đã chọn ở M1 (1–200). */
  rows: FolioTransactionDTO[];
}

/** Dòng «số lượng trả» của từng sản phẩm (kiểu Sản phẩm): lấy từ các dòng sản phẩm của giao dịch gốc. */
export interface AdjustProductVm { productId: number; name: string; quantity: number | null; price: number | null; original: number }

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
  productRows: AdjustProductVm[] = [];
  /** Trạng thái nạp dòng sản phẩm của giao dịch gốc (chỉ kiểu Sản phẩm cần). */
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
    return issue === null ? null : `folio.err.products.${issue}`;
  }

  /** Nạp ngữ cảnh (lấy ngày hệ thống làm ExpectedDate); kiểu Sản phẩm nạp thêm dòng sản phẩm của giao dịch gốc. */
  load(): void {
    this.loadContext('service', null, () => this.loadProducts());
  }

  /** Nạp dòng sản phẩm của giao dịch gốc (gộp theo ProductId); lỗi ⇒ productsState = error + nút «Nạp lại», KHÔNG để người dùng kẹt (lessons #27). */
  loadProducts(): void {
    if (this.data.rows.length !== 1 || this.data.rows[0].billType !== 1) return;
    if (this.productsState === 'ready' || this.productsState === 'loading') return;
    this.productsSubscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.productsState = 'loading';
    this.productsSubscription = this.service.transaction(this.data.rows[0].id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<{ items: { productId: number; productName: string; quantity: number; price: number }[] }>(res) : null;
        if (!dto) {
          this.productsState = 'error';
        } else {
          this.productRows = mergeItemsByProduct(dto.items ?? []).map((i) => ({ productId: i.productId, name: i.name, quantity: null, price: i.price, original: i.original }));
          this.productsState = 'ready';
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

  /** Kiểm ô số lượng theo luật máy chủ (dương, tối đa 3 chữ số lẻ, trong giới hạn); giữ lỗi `moneyInput` của ô tiền (lessons #18). */
  private quantityRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return { required: true };
    const max = this.data?.rows?.length === 1 ? this.data.rows[0].quantity : Number.POSITIVE_INFINITY;
    return isPositiveWithin(read.value, 3, max) ? null : { quantity: { messageKey: 'folio.err.adjustQuantity' } };
  }

  /** Kiểm ô phần trăm (lớn hơn 0, không quá 100, tối đa 3 chữ số lẻ); giữ lỗi `moneyInput` của ô tiền (lessons #18). */
  private percentRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return { required: true };
    return isPositiveWithin(read.value, 3, 100) ? null : { percent: { messageKey: 'folio.err.percent' } };
  }

  /** Kiểm ô số tiền (số nguyên đồng dương); giữ lỗi `moneyInput` của ô tiền (lessons #18). */
  private amountRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (control.disabled) return null;
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return { required: true };
    return isWholeMoney(read.value) && read.value > 0 ? null : { amount: { messageKey: 'folio.err.amount' } };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (this.mode === 'products' && this.productsState !== 'ready') return this.errorResult(this.translate.instant('folio.adjust.productsLoadError'));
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
