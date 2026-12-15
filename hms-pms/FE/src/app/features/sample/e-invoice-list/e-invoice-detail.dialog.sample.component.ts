// e-invoice-detail.dialog.sample.component.ts — BẢN MẪU «Chi tiết hoá đơn» (decisions #38): MỘT màn cho mọi trạng thái, xếp dọc, không chia tab:
// Người mua (theo NĐ 254/2026) → Hoá đơn → Dòng hoá đơn (gom tiền phòng) + tổng + bằng chữ → Bill nguồn. Nháp sửa được; từ Đã ký trở đi chỉ đọc, nút đổi theo trạng thái.
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, Validators } from '@angular/forms';
import type { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { delay, of } from 'rxjs';
import { AppCommonService } from '@core/services/app.common.service';
import { cellDate } from '@ui/base/table-builders';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { EINVOICE_STATUS as S } from '../../main/e-invoice/e-invoice.model';
import type { EInvoiceLineDTO } from '../../main/e-invoice/e-invoice.model';
import { dmy, issuedActions, moneyText, signActions } from '../../main/e-invoice/e-invoice.util';
import { EINVOICE_STATUS_PILL } from '../../main/e-invoice/parts/e-invoice-pills';
import { EInvoiceLinesTableComponent } from '../../main/e-invoice/parts/e-invoice-lines-table.component';
import { EInvoiceTotalsComponent } from '../../main/e-invoice/parts/e-invoice-totals.component';
import { EInvoiceBillPickDialogSampleComponent } from './e-invoice-bill-pick.dialog.sample.component';
import type { SampleBillPickData } from './e-invoice-bill-pick.dialog.sample.component';
import { EInvoiceLinesEditComponent } from './parts/e-invoice-lines-edit.component';
import { BUYER_KIND, SAMPLE_COMPANIES, SAMPLE_CONTEXT, SAMPLE_NATIONALITIES, buyerOf, moneyInWords, sampleInvoiceLines } from './e-invoice-list.sample-data';
import type { SampleBillRow, SampleBuyer, SampleInvoiceRow } from './e-invoice-list.sample-data';

export interface SampleDetailData {
  /** Hoá đơn đang xem; vắng = nháp mới từ các bill vừa chọn. */
  invoice?: SampleInvoiceRow;
  bills: SampleBillRow[];
  /** Người chỉ có quyền xem. */
  viewer: boolean;
  /** Mở sẵn ở chế độ điều chỉnh dòng. */
  editing?: boolean;
  /** Ghi đè người mua điền sẵn (ca demo tra mã số thuế). */
  buyer?: Partial<SampleBuyer>;
}

export interface SampleDetailResult {
  bills: SampleBillRow[];
  buyerName: string;
  total: number;
  /** Có ⇒ dòng đã điều chỉnh tay, không dựng lại từ bill. */
  manualLines?: EInvoiceLineDTO[];
}

@Component({
  selector: 'app-e-invoice-detail-dialog-sample',
  standalone: true,
  imports: [SharedModule, EInvoiceLinesTableComponent, EInvoiceLinesEditComponent, EInvoiceTotalsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-detail.dialog.sample.component.html',
  styleUrl: './e-invoice-detail.dialog.sample.component.scss',
})
export class EInvoiceDetailDialogSampleComponent {
  readonly data = inject<SampleDetailData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<EInvoiceDetailDialogSampleComponent, SampleDetailResult>);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);

  readonly invoice = this.data.invoice;
  private readonly status = this.invoice?.status ?? S.Draft;
  readonly readOnly = this.data.viewer || this.status !== S.Draft;
  readonly pill = EINVOICE_STATUS_PILL[this.status as keyof typeof EINVOICE_STATUS_PILL];
  // Nháp đã tự ghi «Nháp số …»; hoá đơn có số thì thêm chữ «Hoá đơn».
  readonly title: string = !this.invoice
    ? this.translate.instant('e-invoice.detail.newTitle')
    : this.invoice.invoiceNumber ? this.translate.instant('e-invoice.detail.title', { no: this.invoice.invoiceNumber }) : this.invoice.displayNumber;

  readonly bills = signal<SampleBillRow[]>(this.data.bills);
  readonly groupRoom = signal(true);
  /** Dòng tự dựng từ bill. */
  private readonly autoLines = computed(() => sampleInvoiceLines(this.bills(), this.groupRoom()));
  /** Dòng đã điều chỉnh tay (decisions #39); `null` = đang theo bill. */
  readonly manualLines = signal<EInvoiceLineDTO[] | null>(this.data.invoice?.manualLines ?? null);
  readonly lines = computed(() => this.manualLines() ?? this.autoLines());
  readonly editing = signal(false);
  readonly editStart = signal<readonly EInvoiceLineDTO[]>([]);
  private readonly editor = viewChild(EInvoiceLinesEditComponent);
  private readonly sourceTotal = computed(() => this.bills().reduce((sum, b) => sum + b.revenueTotal, 0));
  readonly totals = computed(() => {
    const before = this.lines().reduce((sum, l) => sum + l.amountBeforeTax, 0);
    const tax = this.lines().reduce((sum, l) => sum + l.taxAmount, 0);
    return { before, tax, total: before + tax };
  });
  readonly words = computed(() => moneyInWords(this.totals().total));
  /** Tổng hoá đơn lệch tiền dịch vụ của bill (chỉ có khi điều chỉnh tay) ⇒ không cho lưu. */
  readonly mismatch = computed(() => {
    const total = this.totals().total;
    const diff = total - this.sourceTotal();
    return diff ? { total: moneyText(total), source: moneyText(this.sourceTotal()), diff: (diff > 0 ? '+' : '') + moneyText(diff) } : null;
  });

  private readonly buyer: SampleBuyer = { ...buyerOf(this.invoice ? this.invoice.buyerName ?? '' : this.data.bills[0]?.partnerName ?? '', this.invoice?.buyerTaxCode), ...this.data.buyer };
  readonly form = inject(FormBuilder).group({
    buyerKind: [this.buyer.kind],
    buyerName: [this.buyer.name, [Validators.required, Validators.maxLength(200)]],
    consumerName: [{ value: this.translate.instant('e-invoice.detail.consumerName'), disabled: true }],
    buyerIdCard: [this.buyer.idCard, [Validators.required, Validators.maxLength(12)]],
    passport: [this.buyer.passport, [Validators.required, Validators.maxLength(20)]],
    nationality: [this.buyer.nationality, [Validators.required]],
    foreigner: [this.buyer.foreigner],
    buyerAddress: [this.buyer.address, [Validators.required, Validators.maxLength(500)]],
    foreignAddress: ['', [Validators.maxLength(500)]],
    buyerTaxCode: [this.buyer.taxCode, [Validators.maxLength(20), (c: AbstractControl) => this.taxOrBudget(c)]],
    buyerBudgetUnitCode: ['', [Validators.maxLength(7)]],
    buyerEmail: [this.buyer.email, [Validators.email, Validators.maxLength(100)]],
    invoiceDate: [{ value: dmy(this.invoice?.invoiceDate ?? SAMPLE_CONTEXT.systemDate), disabled: true }],
    seriesSymbol: [{ value: this.invoice?.seriesSymbol ?? 'C26TAA', disabled: true }],
    paymentMethod: [1, [Validators.required]],
    invoiceType: [this.invoice?.invoiceType ?? 0, [Validators.required]],
  });
  readonly options = inject(AppCommonService).getAllControlOptions(this.form, 'e-invoice');

  readonly kinds = [BUYER_KIND.Person, BUYER_KIND.Unit, BUYER_KIND.Consumer].map((id) => ({ id, name: this.translate.instant(`e-invoice.detail.kinds.${id}`) }));
  readonly nationalities = SAMPLE_NATIONALITIES;
  readonly paymentMethods = [0, 1].map((id) => ({ id, name: this.translate.instant(`e-invoice.paymentMethods.${id}`) }));
  readonly invoiceTypes = [0, 1].map((id) => ({ id, name: this.translate.instant(`e-invoice.invoiceTypes.${id}`) }));

  readonly billColumns: readonly SimpleTableColumn<SampleBillRow>[] = [
    { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '10rem', mono: true },
    { key: 'partnerName', label: 'e-invoice.pick.guest', ellipsis: true },
    { key: 'completedDate', label: 'e-invoice.pick.completedDate', width: '9rem', cell: cellDate() },
    { key: 'folioName', label: 'e-invoice.pick.room', width: '8rem' },
    { key: 'page', label: 'e-invoice.page', width: '4rem', type: 'number', decimals: 0 },
    { key: 'revenueTotal', label: 'e-invoice.pick.money', width: '8rem', type: 'number', decimals: 0 },
    ...(this.data.viewer ? [] : [{ key: 'remove', label: 'e-invoice.actions', width: '3.5rem', align: 'center' as const, hideLabel: true }]),
  ];

  readonly actions: DialogHeaderAction[] = this.buildActions();

  constructor() {
    const names: Record<string, string> = {
      buyerKind: 'e-invoice.detail.kind', buyerName: 'e-invoice.detail.name', consumerName: 'e-invoice.detail.name', buyerIdCard: 'e-invoice.detail.citizenId', passport: 'e-invoice.detail.passport',
      nationality: 'e-invoice.detail.nationality', foreigner: 'e-invoice.detail.foreigner', foreignAddress: 'e-invoice.buyerAddress', invoiceDate: 'e-invoice.invoiceDate',
    };
    for (const [key, label] of Object.entries(names)) this.options[key].label = label;
    this.form.controls.buyerKind.valueChanges.subscribe(() => this.applyKind());
    this.form.controls.foreigner.valueChanges.subscribe(() => this.applyKind());
    this.form.controls.buyerBudgetUnitCode.valueChanges.subscribe(() => this.form.controls.buyerTaxCode.updateValueAndValidity());
    this.applyKind();
    if (this.data.editing && !this.readOnly) this.startEdit();
  }

  /** Đang / đã điều chỉnh tay ⇒ khoá việc dựng lại dòng (gom tiền phòng, thêm / bỏ bill) để không mất phần đã sửa. */
  get locked(): boolean { return this.editing() || !!this.manualLines(); }

  startEdit(): void {
    this.editStart.set(this.lines());
    this.editing.set(true);
  }

  /** «Xong»: còn ô lỗi thì ở lại; sửa rồi trả về như cũ thì coi như chưa điều chỉnh. */
  finishEdit(): boolean {
    if (!this.editor()?.validate()) return false;
    const key = (lines: readonly EInvoiceLineDTO[]): string => JSON.stringify(lines.map((l) => [l.description, l.unit, l.quantity, l.unitPrice, l.amountBeforeTax, l.taxRateType, l.taxAmount]));
    const manual = this.manualLines();
    if (manual && key(manual) === key(this.autoLines())) this.manualLines.set(null);
    this.editing.set(false);
    return true;
  }

  /** «Bỏ điều chỉnh»: dựng lại dòng từ bill. */
  resetEdit(): void {
    this.manualLines.set(null);
    this.editing.set(false);
  }

  get kind(): number { return Number(this.form.controls.buyerKind.value); }
  get foreign(): boolean { return this.kind === BUYER_KIND.Person && !!this.form.controls.foreigner.value; }

  /** Đơn vị phải có mã số thuế HOẶC mã đơn vị quan hệ ngân sách. */
  private taxOrBudget(control: AbstractControl): ValidationErrors | null {
    return control.parent && !control.value && !control.parent.get('buyerBudgetUnitCode')?.value ? { required: true } : null;
  }

  /** Bật / khoá ô theo kiểu người mua — ô khoá không bị kiểm. */
  private applyKind(): void {
    if (this.readOnly) { this.form.disable({ emitEvent: false }); return; }
    const person = this.kind === BUYER_KIND.Person;
    const unit = this.kind === BUYER_KIND.Unit;
    const set = (name: string, on: boolean): void => {
      const control = this.form.get(name)!;
      if (on) control.enable({ emitEvent: false });
      else control.disable({ emitEvent: false });
    };
    set('buyerName', person || unit);
    set('buyerIdCard', person && !this.foreign);
    set('passport', this.foreign);
    set('nationality', this.foreign);
    set('buyerAddress', (person || unit) && !this.foreign);
    set('foreignAddress', this.foreign);
    set('buyerTaxCode', unit);
    set('buyerBudgetUnitCode', unit);
    set('buyerEmail', person || unit);
  }

  private buildActions(): DialogHeaderAction[] {
    const t = (key: string): string => this.translate.instant(key);
    const later = (key: string, icon: string, opts: Partial<DialogHeaderAction> = {}): DialogHeaderAction =>
      ({ label: t(key), icon, out: true, click: () => this.snack.info({ title: this.translate.instant('e-invoice.sample.notDrawn', { name: t(key) }) }), ...opts });
    if (this.data.viewer) return [];
    if (this.status === S.Draft) {
      return [
        later('e-invoice.validate', 'fact_check'),
        later('e-invoice.preview', 'picture_as_pdf'),
        ...(this.invoice ? [later('e-invoice.deleteDraft', 'delete', { out: false, color: 'danger' })] : []),
        { label: t('e-invoice.detail.save'), icon: 'save', out: true, primary: true, click: () => this.save() },
      ];
    }
    const row = this.invoice!;
    const sign = signActions(row, SAMPLE_CONTEXT);
    const done = issuedActions(row, SAMPLE_CONTEXT);
    return [
      ...(sign.issue ? [later('e-invoice.issue', 'publish', { primary: true })] : []),
      ...(done.adjust ? [later('e-invoice.adjust', 'tune')] : []),
      ...(done.replace ? [later('e-invoice.replace', 'swap_horiz')] : []),
      ...(sign.cancelSigned ? [later('e-invoice.cancelSigned', 'block', { out: false, color: 'danger' })] : []),
      ...(done.cancel ? [later('e-invoice.cancelIssued', 'block', { out: false, color: 'danger' })] : []),
    ];
  }

  readonly looking = signal(false);

  /** Tra theo mã số thuế rồi điền tên + địa chỉ. Bản mẫu: sổ giả; thật: máy chủ gọi nguồn đã cấu hình. */
  lookupTaxCode(): void {
    const control = this.form.controls.buyerTaxCode;
    const code = (control.value ?? '').trim();
    if (!code) { control.markAsTouched(); this.snack.warn({ title: this.translate.instant('e-invoice.detail.lookupNeedCode') }); return; }
    this.looking.set(true);
    of(SAMPLE_COMPANIES[code]).pipe(delay(700), takeUntilDestroyed(this.destroyRef)).subscribe((company) => {
      this.looking.set(false);
      if ((control.value ?? '').trim() !== code) return; // đã gõ mã khác trong lúc chờ
      if (!company) { this.snack.warn({ title: this.translate.instant('e-invoice.detail.lookupNotFound', { code }) }); return; }
      this.form.patchValue({ buyerName: company.name, buyerAddress: company.address });
      this.snack.success({ title: this.translate.instant('e-invoice.detail.lookupDone') });
    });
  }

  /** Điền cá nhân từ khách của đơn đầu tiên (dữ liệu giả). */
  fillFromGuest(): void {
    const guest = buyerOf(this.bills()[0]?.partnerName ?? '');
    if (guest.kind !== BUYER_KIND.Person) { this.snack.warn({ title: this.translate.instant('e-invoice.detail.noGuest') }); return; }
    this.form.patchValue({ buyerKind: BUYER_KIND.Person, foreigner: false, buyerName: guest.name, buyerIdCard: guest.idCard, buyerAddress: guest.address });
  }

  addBill(): void {
    const data: SampleBillPickData = { mode: 'add', draftNo: this.invoice?.displayNumber ?? this.translate.instant('e-invoice.detail.newTitle'), state: 'default', exclude: this.bills().map((b) => b.id) };
    this.dialog.open(EInvoiceBillPickDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-2xl', 'pms-dialog-tall'] })
      .afterClosed().subscribe((added?: SampleBillRow[]) => { if (added?.length) this.bills.update((list) => [...list, ...added]); });
  }

  removeBill(row: SampleBillRow): void {
    if (this.bills().length === 1) { this.snack.warn({ title: this.translate.instant('e-invoice.lastBill') }); return; }
    this.bills.update((list) => list.filter((b) => b.id !== row.id));
  }

  /** Không khoá nút Lưu: bấm thì lõi hiện lỗi dưới ô còn thiếu. */
  save(): void {
    this.form.markAllAsTouched();
    const linesOk = !this.editing() || !!this.editor()?.validate();
    if (this.form.invalid || !linesOk) return;
    // Tổng phải khớp bill mới cho lưu (decisions #39).
    if (this.mismatch()) { this.snack.error({ title: this.translate.instant('e-invoice.detail.mismatchSave') }); return; }
    if (this.editing()) this.finishEdit();
    const value = this.form.getRawValue();
    const buyerName = (this.kind === BUYER_KIND.Consumer ? value.consumerName : value.buyerName) ?? '';
    this.ref.close({ bills: this.bills(), buyerName, total: this.totals().total, manualLines: this.manualLines() ?? undefined });
  }

  readonly closeFn = (): void => this.ref.close();
}
