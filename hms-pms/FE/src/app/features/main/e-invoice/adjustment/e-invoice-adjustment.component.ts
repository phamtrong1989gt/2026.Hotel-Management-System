// adjustment/e-invoice-adjustment.component.ts — M10 «Hộp sửa nháp điều chỉnh» (screens.yaml EInvoiceAdjustmentEdit; master-detail-dialog dialog-2xl; hình thức theo bản mẫu đã chốt). R-09-03-8, 9, 18.
// MỘT thân cuộn, không tab: khối CHA «Điều chỉnh» (thông tin gốc chỉ đọc + Lý do* · Số văn bản · Ngày văn bản) → khối CON 1 «Bill điều chỉnh» (bật / tắt bill khả dụng) → khối CON 2 «Dòng điều chỉnh» (CHỈ XEM — R-09-03-8)
// → dải tổng cuối hộp: Tổng gốc + Đã phát hành + Nháp này = Tổng sau điều chỉnh (ÂM ⇒ đỏ + câu nói rõ; máy chủ mới là nơi quyết — ExpectedStamp / EditAdjustment).
// Nạp lại nháp (GetById, ExpectedStamp — lessons #20, #27) + bill khả dụng của các đơn thuộc hoá đơn gốc (SearchBills AdjustmentOf — GATE-10, cột «Có giao dịch điều chỉnh»).
// Bật / tắt bill ⇒ dựng thử dòng chênh lệch (PrepareDraft, không gộp). Lưu ở CHÂN hộp (`g-dialog-footer [jumpToInvalid]`: không khoá khi form lỗi); đầu hộp: Kiểm tra · ⋮ Lịch sử · Xoá nháp.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import type { InvalidFocusHook } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { CtInfoComponent } from '@ui/forms/ct-info/ct-info.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableCellTone, SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { AGREEMENT_REF_MAX, EINVOICE_STATUS, EInvoiceBillDTO, EInvoiceDetailDTO, EInvoiceDraftPreviewDTO, EInvoiceIssueDTO, EInvoiceLineDTO } from '../e-invoice.model';
import { EInvoiceService } from '../e-invoice.service';
import { EInvoiceDialogBase, type EInvoiceSaveEnvelope } from '../e-invoice.dialog.base';
import { billKey, blocking, clean, countsAsIssuedAdjustment, dmy, moneyText, mustStop, reasonError, toBillInput, toDateOnly, totalAfterAdjust, warnings } from '../e-invoice.util';
import { EInvoiceLinesTableComponent } from '../parts/e-invoice-lines-table.component';
import { EINVOICE_STATUS_PILL } from '../parts/e-invoice-pills';
import { EInvoiceIssuesComponent } from '../parts/e-invoice-issues.component';

const NO_LINES: readonly EInvoiceLineDTO[] = [];

@Component({
  selector: 'app-e-invoice-adjustment',
  templateUrl: './e-invoice-adjustment.component.html',
  styleUrl: './e-invoice-adjustment.component.scss',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent, GEmptyStateComponent, CtInfoComponent, EInvoiceLinesTableComponent, EInvoiceIssuesComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceAdjustmentComponent extends EInvoiceDialogBase<{ id: number }> implements OnInit {
  loadFailed = false;
  detail: EInvoiceDetailDTO | null = null;
  /** Hoá đơn gốc (số, ký hiệu, ngày, tổng) — chưa nạp được ⇒ null (dải tổng nói «—»). */
  original: EInvoiceDetailDTO | null = null;
  /** Tổng các hoá đơn điều chỉnh KHÁC đã phát hành của cùng gốc; chưa biết đủ ⇒ null. */
  issuedTotal: number | null = null;
  candidates: EInvoiceBillDTO[] = [];
  /** Khoá các bill đang bật. */
  picked: ReadonlySet<string> = new Set();
  /** Dựng thử dòng chênh lệch của các bill đang bật. */
  preview: EInvoiceDraftPreviewDTO | null = null;
  /** Hàng của khối «thông tin gốc» (dựng sau khi nạp; giữ trong trường). */
  parentInfo: CtInfoOption[] = [];

  private previewSeq = 0;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  constructor(dialogRef: MatDialogRef<EInvoiceAdjustmentComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: { id: number }; roleKey: any }, injector: Injector) {
    super(injector, dialogRef, `adjustment:${data.dto.id}`);
    this.form = this.fb.group({
      reason: ['', [(c: AbstractControl): ValidationErrors | null => { const e = reasonError(c.value); return e ? { [e]: { messageKey: `e-invoice.err.reason.${e}` } } : null; }]],
      agreementRef: ['', [Validators.maxLength(AGREEMENT_REF_MAX)]],
      agreementDate: [null],
      // Ô ẨN của mô hình: «đã bật ≥ 1 bill». Lỗi của nó hiện DƯỚI BẢNG (mẫu `simple-table-invalid` của lõi) — không có ô nhập để gắn.
      billsPicked: [0, [(x: AbstractControl): ValidationErrors | null => (Number(x.value) >= 1 ? null : { billsPicked: true })]],
    });
  }

  /** Khởi tạo: bộ ô rồi nạp dữ liệu của hộp. */
  ngOnInit(): void {
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    void this.load();
  }

  // ── Nạp ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Nạp lại nháp + bill khả dụng + hoá đơn gốc / các điều chỉnh đã phát hành (R-09-03-9). Nội dung cũ giữ nguyên tới khi có kết quả (stable-load). */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadFailed = false;
    this.loadGate.start();
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      // Tải LẠI hỏng khi hộp đã có nội dung ⇒ nội dung cũ giữ nguyên, câu lỗi hiện ở đầu thân (không im lặng).
      if (!res?.status || !res.data || res.data.relatedInvoiceId == null) { this.loadFailed = true; this.errorText = res?.message || this.translate.instant('e-invoice.loadError'); return; }
      const d = res.data;
      const [bills, totals] = await Promise.all([
        firstValueFrom(this.service.searchBills({ adjustmentOf: d.relatedInvoiceId, editingInvoiceId: d.id, pageIndex: 1, pageSize: 50 })),
        this.loadTotals(d),
      ]);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.detail = d;
      this.original = totals.original;
      this.issuedTotal = totals.issued;
      const own = d.bills;
      const known = new Set((bills?.data ?? []).map(billKey));
      this.candidates = [...own.filter((b) => !known.has(billKey(b))), ...(bills?.data ?? [])];
      this.picked = new Set(own.map(billKey));
      this.preview = {
        lines: d.items, taxSummaries: d.taxSummaries, bills: own, totalAmountBeforeTax: d.totalAmountBeforeTax, totalTaxAmount: d.totalTaxAmount, totalAmount: d.totalAmount,
        amountInWords: d.amountInWords, orderCount: new Set(own.map((b) => b.reservationId)).size, overLimit: false, groupCount: 1, issues: [],
      };
      if (this.isDraft && this.form.disabled) this.form.enable({ emitEvent: false });
      this.form.patchValue({ reason: d.relationReason ?? '', agreementRef: d.relationAgreementRef ?? '', agreementDate: d.relationAgreementDate ?? null, billsPicked: this.picked.size }, { emitEvent: false });
      this.errorText = '';
      this.serverIssues = [];
      this.rebuildParentInfo();
      this.form.markAsPristine();
      this.form.markAsUntouched();
      if (!this.isDraft) this.form.disable({ emitEvent: false });
      // Dựng lại bộ ô SAU khi khoá: bộ ô giữ trạng thái khoá của control, ct-* vẽ sau đó không bật lại ô.
      this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    } catch {
      this.loadFailed = true;
      this.errorText = this.translate.instant('e-invoice.loadError');
    } finally {
      this.loadGate.stop();
      this.cdr.markForCheck();
    }
  }

  /** Hoá đơn gốc + tổng các điều chỉnh đã phát hành khác (cùng điều kiện máy chủ dùng khi kiểm «tổng sau điều chỉnh ≥ 0»). Không nạp đủ ⇒ phần đó null — dải tổng nói «—» và để MÁY CHỦ quyết. */
  private async loadTotals(d: EInvoiceDetailDTO): Promise<{ original: EInvoiceDetailDTO | null; issued: number | null }> {
    const total = async (id: number): Promise<EInvoiceDetailDTO | null> => {
      try { const r = await firstValueFrom(this.service.detail(id)); return r?.status ? (r.data ?? null) : null; } catch { return null; }
    };
    const issuedRels = (d.relations ?? []).filter((r) => countsAsIssuedAdjustment(r, d.id));
    const [original, ...issuedDetails] = await Promise.all([total(d.relatedInvoiceId!), ...issuedRels.map((r) => total(r.id))]);
    const issued = issuedDetails.some((x) => x == null) ? null : issuedDetails.reduce((sum, x) => sum + (x?.totalAmount ?? 0), 0);
    return { original, issued };
  }

  /** Khối thông tin gốc chỉ đọc: Số HĐ gốc · Ký hiệu · Ngày hoá đơn · Tổng gốc · Người mua (chép từ gốc, không sửa). */
  private rebuildParentInfo(): void {
    const d = this.detail;
    if (!d) { this.parentInfo = []; return; }
    const t = (k: string): string => this.translate.instant(k);
    const row = (labelKey: string, value: unknown, cls?: string): CtInfoOption => ({ label: t(labelKey), value: value == null || value === '' ? '—' : value, isTranslate: false, ...(cls ? { class: cls } : {}) });
    const o = this.original;
    const originalNumber = o?.invoiceNumber || o?.displayNumber || d.relations?.find((r) => r.isOriginal)?.displayNumber;
    this.parentInfo = [
      row('e-invoice.adjustBox.originalNumber', originalNumber), row('e-invoice.seriesSymbol', o?.seriesSymbol), row('e-invoice.legalInvoiceDate', o?.legalInvoiceDate ? dmy(o.legalInvoiceDate) : null),
      row('e-invoice.adjustBox.originalTotal', o ? moneyText(o.totalAmount) : null),
      row('e-invoice.buyerName', d.buyer?.name, 'g-col-2'), row('e-invoice.buyerTaxCode', d.buyer?.taxCode), row('e-invoice.buyerIdCard', d.buyer?.idCard),
    ];
  }

  // ── Trạng thái hiển thị ────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Nháp còn sửa được (chưa nạp xong coi như còn Nháp). */
  get isDraft(): boolean { return !this.detail || this.detail.status === EINVOICE_STATUS.Draft; }
  /** Nháp không còn ở trạng thái Nháp ⇒ mọi ô chỉ đọc, chỉ còn nút Lịch sử, không có Lưu. */
  get readOnly(): boolean { return !!this.detail && this.detail.status !== EINVOICE_STATUS.Draft; }
  /** Pha vẽ của thân hộp: đang nạp lần đầu · lỗi nạp · sẵn sàng. */
  get phase(): 'loading' | 'error' | 'ready' { return this.loading && !this.detail ? 'loading' : this.loadFailed && !this.detail ? 'error' : 'ready'; }
  /** Được sửa và lưu: đã nạp và còn là Nháp. */
  get canEdit(): boolean { return this.phase === 'ready' && !!this.detail && this.isDraft; }
  /** Chip trạng thái ở đầu hộp. */
  get statusPill() { return EINVOICE_STATUS_PILL[(this.detail?.status ?? EINVOICE_STATUS.Draft) as keyof typeof EINVOICE_STATUS_PILL]; }
  /** Mã quyền «Lập hoá đơn» — chân hộp khoá nút Lưu khi thiếu. */
  get createRole(): string { return this.data.roleKey?.CreateDraft ?? ''; }
  /** Tiêu đề: «Điều chỉnh» + số nháp; không còn Nháp ⇒ «Chi tiết» + số. */
  get titleText(): string {
    return this.translate.instant(this.readOnly ? 'e-invoice.detailDialog.title' : 'e-invoice.adjustDialog.title', { no: this.detail?.displayNumber ?? this.data.dto.id });
  }

  /** Vướng Chặn / Cảnh báo (dựng thử + máy chủ). */
  override get blockIssues(): EInvoiceIssueDTO[] { return [...blocking(this.preview?.issues), ...blocking(this.serverIssues)]; }
  /** Cảnh báo của dựng thử + máy chủ (không chặn lưu). */
  override get warnIssues(): EInvoiceIssueDTO[] { return [...warnings(this.preview?.issues), ...warnings(this.serverIssues)]; }

  // ── Bill (khối con 1) ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Ô bật / tắt của bảng bill gắn theo khoá bill (không theo số thứ tự dòng). */
  readonly trackBill = (_index: number, b: EInvoiceBillDTO): string => billKey(b);
  readonly billColumns: readonly SimpleTableColumn<EInvoiceBillDTO>[] = [
    { key: 'pick', label: 'e-invoice.select', width: '4.5rem', align: 'center' },
    { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '9rem', mono: true },
    { key: 'folioName', label: 'e-invoice.folioName', width: '8rem' },
    { key: 'page', label: 'e-invoice.page', width: '4.5rem', type: 'number', decimals: 0 },
    { key: 'revenueCount', label: 'e-invoice.revenueCount', width: '7rem', type: 'number', decimals: 0 },
    { key: 'revenueTotal', label: 'e-invoice.revenueTotal', width: '9rem', type: 'number', decimals: 0 },
    { key: 'hasAdjustmentTransaction', label: 'e-invoice.hasAdjustmentTransaction', width: '9rem' },
    { key: 'eligibilityText', label: 'e-invoice.eligibilityText' },
  ];

  /** Bill vướng (không đủ điều kiện, chưa bật) hiện xám. */
  readonly rowTone = (row: EInvoiceBillDTO): SimpleTableCellTone | null => (row.isEligible || this.isPicked(row) ? null : 'muted');
  /** Bill đang được bật vào lần điều chỉnh này. */
  isPicked(b: EInvoiceBillDTO): boolean { return this.picked.has(billKey(b)); }
  /** Công tắc khoá khi chỉ đọc; bill không đủ điều kiện chỉ TẮT được (như cũ: chỉ chặn BẬT bill không đủ điều kiện). */
  toggleDisabled(b: EInvoiceBillDTO): boolean { return this.readOnly || (!b.isEligible && !this.isPicked(b)); }
  /** Câu «Điều kiện» của một bill KHÔNG đủ điều kiện: câu của máy chủ (`eligibilityText`), thiếu thì câu của vướng đầu — KHÔNG hiện mã vướng (dev 2026-12-24). */
  eligibilityOf(b: EInvoiceBillDTO): string { return b.isEligible ? '' : (b.eligibilityText?.trim() || b.issues?.[0]?.message || ''); }
  /** Lý do một bill không bật được (tooltip + công tắc khoá): cùng câu với cột «Điều kiện». */
  reasonOf(b: EInvoiceBillDTO): string { return this.eligibilityOf(b); }
  /** Chưa bật bill nào mà ô đã bị chạm (Lưu bấm khi thiếu) ⇒ khung bảng tông lỗi + câu lỗi dưới bảng. */
  get billsInvalid(): boolean { const c = this.form.get('billsPicked'); return !!c && c.invalid && c.touched; }

  /** Bật / tắt một bill ⇒ dựng thử lại dòng chênh lệch. */
  async toggle(b: EInvoiceBillDTO, on: boolean): Promise<void> {
    if (on && !b.isEligible) return;
    const key = billKey(b);
    const next = new Set(this.picked);
    if (on) next.add(key); else next.delete(key);
    this.picked = next;
    this.serverIssues = [];
    const ctl = this.form.get('billsPicked')!;
    ctl.setValue(next.size);
    ctl.markAsTouched();
    this.form.markAsDirty();
    await this.refreshLines();
  }

  /** Bill đang bật theo thứ tự danh sách. */
  private get selectedBills(): EInvoiceBillDTO[] { return this.candidates.filter((b) => this.picked.has(billKey(b))); }

  /** Dựng thử dòng chênh lệch của các bill đang bật (không gộp). Chưa bật bill nào ⇒ bỏ dòng. Trả lời của lần dựng CŨ bị bỏ. */
  private async refreshLines(): Promise<void> {
    const seq = ++this.previewSeq;
    if (!this.picked.size) { this.preview = null; this.cdr.markForCheck(); return; }
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.prepareDraft(this.selectedBills.map(toBillInput), false, false, this.data.dto.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment) || seq !== this.previewSeq) return;
      if (res?.status) { this.preview = res.data ?? null; this.errorText = ''; } else this.errorText = res?.message ?? this.translate.instant('e-invoice.failed');
    } catch {
      if (seq === this.previewSeq && !this.destroyed) this.errorText = this.translate.instant('e-invoice.failed');
    }
    this.cdr.markForCheck();
  }

  // ── Dòng (khối con 2, chỉ xem) + dải tổng ──────────────────────────────────────────────────────────────────────────────────────────────
  /** Dòng chênh lệch của lần dựng thử gần nhất (tham chiếu ổn định khi rỗng). */
  get lines(): readonly EInvoiceLineDTO[] { return this.preview?.lines ?? NO_LINES; }
  /** Máy chủ có trả loại thuế của dòng gốc không — chưa trả thì KHÔNG vẽ cột «Thuế gốc» (ô «—» dễ bị đọc là «không lệch»). */
  get hasOriginalTax(): boolean { return this.lines.some((l) => l.originalTaxRateType != null); }
  /** Có dòng đổi loại thuế so với hoá đơn gốc ⇒ hiện câu giải thích. */
  get anyTaxDiffers(): boolean { return this.lines.some((l) => l.originalTaxRateType != null && l.originalTaxRateType !== l.taxRateType); }
  /** Tổng tiền của riêng lần điều chỉnh này. */
  get draftTotal(): number { return this.preview?.totalAmount ?? 0; }
  /** Tổng sau điều chỉnh = tổng gốc + điều chỉnh đã phát hành + nháp này (R-09-03-8); chưa biết đủ số ⇒ null. */
  get afterTotal(): number | null { return totalAfterAdjust(this.original?.totalAmount, this.issuedTotal, this.draftTotal); }
  /** Tổng sau điều chỉnh bị âm ⇒ cảnh báo ở dải tổng (máy chủ mới là nơi chặn). */
  get afterNegative(): boolean { const t = this.afterTotal; return t != null && t < 0; }

  // ── Nút ở đầu hộp ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Kiểm tra · Xoá nháp (nút hiện thẳng, dev 2026-12-15) · Lịch sử (menu ⋮). Nháp không còn Nháp ⇒ chỉ Lịch sử. */
  get headerActions(): DialogHeaderAction[] {
    const t = (k: string): string => this.translate.instant(k);
    const roles = this.data.roleKey ?? {};
    const id = this.data.dto.id;
    return [
      { label: t('e-invoice.validate'), icon: 'fact_check', out: true, show: this.canEdit && this.hasRole(roles.CreateDraft), disabled: this.busy, click: () => void this.validate() },
      ...this.historyMenuActions,
      { label: t('e-invoice.deleteDraft'), icon: 'delete', out: true, show: this.canEdit && this.hasRole(roles.DeleteDraft), color: 'danger', disabled: this.busy, click: () => void this.deleteThisDraft(id, this.detail?.displayNumber ?? String(id)) },
    ];
  }

  /** Kiểm tra (R-09-01-40): cờ «Cần kiểm lại» được xoá ⇒ máy chủ đổi dấu nháp ⇒ lấy lại dấu (không nạp lại cả hộp — phần đang chọn giữ nguyên). */
  async validate(): Promise<void> {
    if (!this.detail || this.busy) return;
    if (!(await this.validateDraft(this.detail.id))) return;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment) || !res?.status || !res.data || !this.detail) return;
      this.detail = { ...this.detail, stamp: res.data.stamp, needsRecheck: res.data.needsRecheck };
    } catch { /* dấu cũ còn đó; lệch ⇒ ERR-STATE khi Lưu như thường */ }
    this.cdr.markForCheck();
  }

  // ── Lưu ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /**
   * Lỗi «chưa bật bill» không có ô nhập của form: khối bill / ô công tắc mang lớp `ng-invalid` (xem mẫu) để LÕI tự cuộn + focus công tắc đầu còn bấm được — móc này chỉ vẽ lớp đó
   * ra trước khi lõi tìm (lõi đã `markAllAsTouched()`). Không tự focus: lõi tìm lại ô lỗi sau móc và sẽ kéo con trỏ đi.
   */
  readonly beforeFocusInvalid: InvalidFocusHook = async (info) => {
    if (info.path === 'billsPicked') this.cdr.detectChanges();
  };

  /**
   * Lưu nháp điều chỉnh theo ý định (lõi đã kiểm lỗi theo ô + nhảy tới ô lỗi đầu trước khi gọi tới đây). Còn vướng Chặn ⇒ báo, không gửi. «Tổng sau điều chỉnh ≥ 0» do MÁY CHỦ kiểm
   * (dải tổng chỉ báo trước bằng số đã nạp). Thành công ⇒ phong bì cho lõi (toast + đóng trả kết quả); từ chối ⇒ giữ hộp + hiện ở đầu thân.
   */
  override readonly saveApi = async (): Promise<EInvoiceSaveEnvelope | null> => {
    if (this.busy || this.loading || !this.detail || !this.isDraft) return null;
    // Chỉ vướng của DỰNG THỬ (bill đang bật) chặn gửi; vướng máy chủ của lượt trước chỉ để đọc — máy chủ xét lại.
    if (blocking(this.preview?.issues).length) { this.gSnack.warn({ title: this.translate.instant('e-invoice.saveBlocked') }); return null; }
    const v = this.form.getRawValue();
    const body = {
      id: this.detail.id, expectedStamp: this.detail.stamp, bills: this.selectedBills.map(toBillInput), reason: String(v.reason ?? '').trim(),
      agreementRef: clean(v.agreementRef), agreementDate: toDateOnly(v.agreementDate),
    };
    return this.sendWrite('editAdjustment', body, (requestId) => this.service.editAdjustment({ ...body, requestId }), 'e-invoice.saved');
  };

  /** Chuỗi hiển thị tiền (dải tổng) — vắng số ⇒ «—». */
  money(value: number | null | undefined): string { return value == null ? '—' : moneyText(value); }
}
