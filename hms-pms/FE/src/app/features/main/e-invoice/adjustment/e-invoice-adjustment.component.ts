// adjustment/e-invoice-adjustment.component.ts — M10 «Hộp sửa nháp điều chỉnh» (screens.yaml EInvoiceAdjustmentEdit; master-detail-dialog dialog-2xl — HOÃN UI/UX, ui-debt.md). R-09-03-8, 9, 18.
// Nạp lại nháp (GetById, ExpectedStamp — lessons #20, #27) + bill khả dụng của các đơn thuộc hoá đơn gốc (SearchBills AdjustmentOf — GATE-10, cột «Có giao dịch điều chỉnh»).
// Tick / bỏ bill ⇒ dựng thử dòng chênh lệch (PrepareDraft, không gộp); KHÔNG ô nhập dòng (R-09-03-8). Sửa lý do / văn bản. Lưu ⇒ EditAdjustment (tổng gốc + điều chỉnh ≥ 0 do máy chủ kiểm).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { cellMoney } from '@ui/base/base-main-module.component';
import { RequestIntent } from '../../../shared/request-intent.util';
import { AGREEMENT_REF_MAX, EInvoiceBillDTO, EInvoiceDetailDTO, EInvoiceDraftPreviewDTO, EInvoiceIssueDTO } from '../e-invoice.model';
import { EInvoiceService } from '../e-invoice.service';
import { billKey, blocking, clean, mustStop, reasonError, toBillInput, toDateOnly, warnings } from '../e-invoice.util';
import { newEInvoiceIntent, sendEInvoiceCommand, sendFailureKey } from '../e-invoice.command';
import { LINE_COLUMNS, TAX_COLUMNS } from '../e-invoice.draft-form.base';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Cột bill khả dụng. */
const BILL_COLUMNS: readonly SimpleTableColumn<EInvoiceBillDTO>[] = [
  { key: 'select', label: 'e-invoice.select', hideLabel: true, width: '3rem' },
  { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '9rem' },
  { key: 'folioName', label: 'e-invoice.folioName' },
  { key: 'page', label: 'e-invoice.page', width: '5rem' },
  { key: 'revenueTotal', label: 'e-invoice.revenueTotal', width: '9rem', cell: cellMoney() },
  { key: 'hasAdjustmentTransaction', label: 'e-invoice.hasAdjustmentTransaction', width: '9rem' },
  { key: 'eligibilityText', label: 'e-invoice.eligibilityText' },
];

@Component({
  selector: 'app-e-invoice-adjustment',
  templateUrl: './e-invoice-adjustment.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceAdjustmentComponent extends BaseDialogModuleComponent<{ id: number }, never, EInvoiceService> implements OnInit {
  override moduleName = 'EInvoice';
  override modulePrefix = 'e-invoice';

  readonly billColumns = BILL_COLUMNS;
  readonly lineColumns = LINE_COLUMNS;
  readonly taxColumns = TAX_COLUMNS;
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  detail: EInvoiceDetailDTO | null = null;
  candidates: EInvoiceBillDTO[] = [];
  selected = new Set<string>();
  preview: EInvoiceDraftPreviewDTO | null = null;
  serverIssues: EInvoiceIssueDTO[] = [];
  busy = false;
  errorText = '';

  private readonly intent: RequestIntent;
  private closed = false;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  constructor(dialogRef: MatDialogRef<EInvoiceAdjustmentComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: { id: number }; roleKey: any }, injector: Injector) {
    super(injector, EInvoiceService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
    this.intent = newEInvoiceIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `adjustment:${data.dto.id}`);
    this.form = this.fb.group({
      reason: ['', [(c: AbstractControl): ValidationErrors | null => { const e = reasonError(c.value); return e ? { [e]: { messageKey: `e-invoice.err.reason.${e}` } } : null; }]],
      agreementRef: ['', [Validators.maxLength(AGREEMENT_REF_MAX)]],
      agreementDate: [null],
    });
  }

  /** Khởi tạo: dựng controlOptions rồi nạp dữ liệu của hộp. */
  ngOnInit(): void {
    this.initFormWithDto();
    void this.load();
  }

  /** Nạp lại nháp + bill khả dụng (R-09-03-9). */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data || res.data.relatedInvoiceId == null) { this.loadState = 'failed'; return; }
      const d = res.data;
      this.detail = d;
      this.form.patchValue({ reason: d.relationReason ?? '', agreementRef: d.relationAgreementRef ?? '', agreementDate: d.relationAgreementDate ?? null }, { emitEvent: false });
      const bills = await firstValueFrom(this.service.searchBills({ adjustmentOf: d.relatedInvoiceId, editingInvoiceId: d.id, pageIndex: 1, pageSize: 50 }));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      const own = d.bills;
      const known = new Set((bills?.data ?? []).map(billKey));
      this.candidates = [...own.filter((b) => !known.has(billKey(b))), ...(bills?.data ?? [])];
      this.selected = new Set(own.map(billKey));
      this.preview = {
        lines: d.items, taxSummaries: d.taxSummaries, bills: own, totalAmountBeforeTax: d.totalAmountBeforeTax, totalTaxAmount: d.totalTaxAmount, totalAmount: d.totalAmount,
        amountInWords: d.amountInWords, orderCount: new Set(own.map((b) => b.reservationId)).size, overLimit: false, groupCount: 1, issues: [],
      };
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    } finally {
      this.cdr.markForCheck();
    }
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.closed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.closed = true; this.close(null); }
  }

  /** Tiêu đề hộp (kèm số nháp / hoá đơn). */
  get titleText(): string { return this.translate.instant('e-invoice.adjustDialog.title', { no: this.detail?.displayNumber ?? this.data.dto.id }); }
  /** Bill có đang được tick không. */
  isSelected(b: EInvoiceBillDTO): boolean { return this.selected.has(billKey(b)); }
  /** Vướng mức Chặn (dựng thử + máy chủ). */
  get blockIssues(): EInvoiceIssueDTO[] { return [...blocking(this.preview?.issues), ...blocking(this.serverIssues)]; }
  /** Vướng mức Cảnh báo (dựng thử + máy chủ). */
  get warnIssues(): EInvoiceIssueDTO[] { return [...warnings(this.preview?.issues), ...warnings(this.serverIssues)]; }
  /** Bill đang tick theo thứ tự danh sách. */
  get selectedBills(): EInvoiceBillDTO[] { return this.candidates.filter((b) => this.selected.has(billKey(b))); }
  /** Dòng hoá đơn để vẽ (loại thuế suất đổi sang chữ). */
  get lineRows(): any[] { return (this.preview?.lines ?? []).map((l) => ({ ...l, taxRateType: this.translate.instant(`e-invoice.taxRateTypes.${l.taxRateType}`) })); }
  /** Dòng tổng hợp thuế để vẽ (loại thuế suất đổi sang chữ). */
  get taxRows(): any[] { return (this.preview?.taxSummaries ?? []).map((x) => ({ ...x, taxRateType: this.translate.instant(`e-invoice.taxRateTypes.${x.taxRateType}`) })); }
  /** Dòng bill để vẽ (cờ đổi sang chữ). */
  get billRows(): any[] {
    return this.candidates.map((b) => ({ ...b, hasAdjustmentTransaction: this.translate.instant(b.hasAdjustmentTransaction ? 'e-invoice.yes' : 'e-invoice.no') }));
  }

  /** Nút Lưu dùng được: đã nạp, form hợp lệ, không vướng Chặn, không đang gửi, có quyền. */
  get canSave(): boolean {
    return this.loadState === 'ready' && !this.busy && this.form.valid && this.selected.size > 0 && this.blockIssues.length === 0 && this.hasRole(this.data.roleKey?.CreateDraft);
  }

  /** Tick / bỏ một bill ⇒ dựng thử lại dòng chênh lệch. */
  async toggle(b: EInvoiceBillDTO, on: boolean): Promise<void> {
    if (on && !b.isEligible) return;
    const key = billKey(b);
    if (on) this.selected.add(key); else this.selected.delete(key);
    this.selected = new Set(this.selected);
    if (!this.selected.size) { this.preview = null; this.cdr.markForCheck(); return; }
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.prepareDraft(this.selectedBills.map(toBillInput), false, this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      this.preview = res?.status ? (res.data ?? null) : this.preview;
      if (!res?.status) this.errorText = res?.message ?? '';
    } catch {
      this.errorText = this.translate.instant('e-invoice.failed');
    }
    this.cdr.markForCheck();
  }

  /** «Huỷ» / «Đóng» (không đóng khi đang gửi). */
  cancel(): void { if (!this.busy) this.close(null); }

  /** Lưu nháp điều chỉnh theo ý định. */
  async save(): Promise<void> {
    if (!this.canSave || !this.detail) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    const body = {
      id: this.detail.id, expectedStamp: this.detail.stamp, bills: this.selectedBills.map(toBillInput), reason: String(v.reason ?? '').trim(),
      agreementRef: clean(v.agreementRef), agreementDate: toDateOnly(v.agreementDate),
    };
    const turn = this.roleContext.currentDepartment;
    this.busy = true;
    this.errorText = '';
    try {
      const sent = await sendEInvoiceCommand(this.responseAdapter, this.intent, 'editAdjustment', body, (requestId) => this.service.editAdjustment({ ...body, requestId }));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (sent.lost || sent.forbidden) { this.errorText = this.translate.instant(sendFailureKey(sent)); return; }
      if (sent.outcome?.ok && sent.data) {
        this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : 'e-invoice.saved') });
        this.closed = true;
        this.close(sent.data);
        return;
      }
      this.serverIssues = sent.data?.issues ?? [];
      this.errorText = sent.outcome?.message || this.translate.instant('e-invoice.failed');
    } finally {
      this.busy = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }
}
