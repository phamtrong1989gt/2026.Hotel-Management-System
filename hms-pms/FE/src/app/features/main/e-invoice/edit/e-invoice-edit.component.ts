// edit/e-invoice-edit.component.ts — M5 «Hộp sửa nháp» (screens.yaml EInvoiceDraftEdit; multi-tab-dialog toàn màn, KHÔNG footer — HOÃN UI/UX, ui-debt.md). Sửa nháp thường và nháp thay thế (R-09-01-38, R-09-03-11).
// Nạp lại nháp mới nhất (GetById — chặn Lưu tới khi nạp xong, lessons #27); ExpectedStamp = dấu của lần nạp (lệch ⇒ ERR-STATE, lessons #20). Nút ở đầu hộp: Kiểm tra · Xem trước · Lưu.
// Sửa: người mua / loại hoá đơn / có mã / thanh toán / gộp dòng · Mô tả · Mã hàng · Đơn vị tính từng dòng (ô nhỏ dưới bảng dòng) · bỏ bill · thêm bill đủ điều kiện (tìm theo mã đặt phòng, GATE-10).
// Đổi gộp dòng hoặc bill ⇒ dựng lại dòng (bỏ sửa tay — R-09-01-38).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { FormControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { EInvoiceService } from '../e-invoice.service';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { EditEInvoiceDraftCommand, EInvoiceBillDTO, EInvoiceBillInput, EInvoiceDetailDTO, EInvoiceLineInput, RELATION_TYPE } from '../e-invoice.model';
import { EInvoiceDraftFormBase } from '../e-invoice.draft-form.base';
import { sendEInvoiceCommand, sendFailureKey } from '../e-invoice.command';
import { billKey, blocking, distinctBills, mustStop, toBillInput, warnings } from '../e-invoice.util';

/** Cột bảng bill của nháp. */
const BILL_COLUMNS: readonly SimpleTableColumn<EInvoiceBillDTO>[] = [
  { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '9rem' },
  { key: 'folioName', label: 'e-invoice.folioName' },
  { key: 'page', label: 'e-invoice.page', width: '5rem' },
  { key: 'action', label: 'e-invoice.actions', hideLabel: true, width: '8rem' },
];

@Component({
  selector: 'app-e-invoice-edit',
  templateUrl: './e-invoice-edit.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceEditComponent extends EInvoiceDraftFormBase<{ id: number }> implements OnInit {
  readonly billColumns = BILL_COLUMNS;
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  detail: EInvoiceDetailDTO | null = null;
  /** Bill hiện tại của nháp (sau thêm / bỏ). */
  bills: EInvoiceBillDTO[] = [];
  /** Bill tìm được để thêm. */
  candidates: EInvoiceBillDTO[] = [];
  /** Sửa tay dòng theo số dòng. */
  edits = new Map<number, EInvoiceLineInput>();
  editLineNo: number | null = null;
  /** Đã đổi bill / gộp dòng (dòng dựng lại — bỏ sửa tay). */
  structureChanged = false;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  constructor(dialogRef: MatDialogRef<EInvoiceEditComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: { id: number }; roleKey: any }, injector: Injector) {
    super(injector, dialogRef, `edit:${data.dto.id}`);
    // Ô phụ (không gửi đi): chọn dòng + ba ô sửa tay + mã đặt phòng để thêm bill — khai TRƯỚC initFormWithDto để có controlOptions.
    this.form.addControl('editLineNo', new FormControl<number | null>(null));
    this.form.addControl('editDescription', new FormControl(''));
    this.form.addControl('editItemCode', new FormControl(''));
    this.form.addControl('editUnit', new FormControl(''));
    this.form.addControl('bookingRefSearch', new FormControl(''));
    this.form.get('editLineNo')!.valueChanges.subscribe((no) => this.pickLine(no));
  }

  /** Khởi tạo: dựng controlOptions rồi nạp dữ liệu của hộp. */
  ngOnInit(): void {
    this.initOptions();
    this.form.get('linesMerged')!.valueChanges.subscribe(() => { this.structureChanged = true; this.edits.clear(); void this.refreshPreview(this.billInputs, this.data.dto.id); });
    void this.load();
  }

  /** Nạp lại nháp mới nhất (R-09-01-38). */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.loadState = 'failed'; this.errorText = res?.message ?? ''; return; }
      const d = res.data;
      this.detail = d;
      this.bills = d.bills;
      this.applyBuyer(d.buyer);
      this.form.patchValue({ invoiceType: d.invoiceType, hasTaxAuthorityCode: d.hasTaxAuthorityCode, paymentMethod: d.paymentMethod, linesMerged: d.linesMerged }, { emitEvent: false });
      this.preview = {
        lines: d.items, taxSummaries: d.taxSummaries, bills: d.bills, totalAmountBeforeTax: d.totalAmountBeforeTax, totalTaxAmount: d.totalTaxAmount, totalAmount: d.totalAmount,
        amountInWords: d.amountInWords, orderCount: new Set(d.bills.map((b) => b.reservationId)).size, overLimit: false, groupCount: 1, issues: d.warnings ?? [],
      };
      this.edits.clear();
      this.structureChanged = false;
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    } finally {
      this.cdr.markForCheck();
    }
  }

  /** Tiêu đề hộp (kèm số nháp / hoá đơn). */
  get titleText(): string {
    const kind = this.detail?.relationType === RELATION_TYPE.Replacement ? 'e-invoice.editDialog.titleReplacement' : 'e-invoice.editDialog.title';
    return this.translate.instant(kind, { no: this.detail?.displayNumber ?? this.data.dto.id });
  }

  /** Bill hiện tại dạng gửi lên. */
  get billInputs(): EInvoiceBillInput[] { return this.bills.map(toBillInput); }
  /** Mã đơn của các bill (khách gán phòng-đơn đứng trước khi tìm khách). */
  get reservationIds(): number[] { return [...new Set(this.bills.map((b) => b.reservationId))]; }

  /** Dòng bảng sau sửa tay. */
  override get lineRows(): any[] {
    return super.lineRows.map((l) => ({ ...l, ...(this.edits.get(l.lineNo) ?? {}) }));
  }

  /** Nút Lưu dùng được: đã nạp, form hợp lệ, không vướng Chặn, không đang gửi, có quyền. */
  get canSave(): boolean {
    return this.loadState === 'ready' && !this.busy && this.form.valid && this.bills.length > 0 && blocking(this.preview?.issues).length === 0 && this.hasRole(this.data.roleKey?.CreateDraft);
  }

  /** Nút đầu hộp (KHÔNG footer — screens.yaml M5). */
  get headerActions(): HeaderAction[] {
    return [
      { icon: 'rule', label: this.translate.instant('e-invoice.validate'), out: true, click: () => void this.validate(), disabled: this.loadState !== 'ready' || this.busy },
      { icon: 'save', label: this.translate.instant('e-invoice.save'), out: true, primary: true, click: () => void this.save(), disabled: !this.canSave, loading: this.busy },
    ];
  }

  /** Chọn một dòng để sửa tay. */
  pickLine(lineNo: number | null): void {
    const line = this.lineRows.find((l) => l.lineNo === Number(lineNo));
    this.editLineNo = line ? line.lineNo : null;
    this.form.patchValue({ editDescription: line?.description ?? '', editItemCode: line?.itemCode ?? '', editUnit: line?.unit ?? '' }, { emitEvent: false });
  }

  /** Ghi sửa tay của dòng đang chọn (chỉ khi chưa đổi bill / gộp dòng). */
  applyLineEdit(): void {
    if (this.editLineNo == null || this.structureChanged) return;
    const v = this.form.getRawValue();
    const description = String(v.editDescription ?? '').trim();
    const unit = String(v.editUnit ?? '').trim();
    if (!description || !unit) { this.gSnack.warn({ title: this.translate.instant('e-invoice.lineEditRequired') }); return; }
    this.edits.set(this.editLineNo, { lineNo: this.editLineNo, description: description.slice(0, 500), itemCode: String(v.editItemCode ?? '').trim().slice(0, 50) || null, unit: unit.slice(0, 50) });
  }

  /** Bỏ một bill (bỏ cả dòng của bill — R-09-01-38). */
  async removeBill(bill: EInvoiceBillDTO): Promise<void> {
    if (this.bills.length <= 1) { this.gSnack.warn({ title: this.translate.instant('e-invoice.lastBill') }); return; }
    this.bills = this.bills.filter((b) => billKey(b) !== billKey(bill));
    this.structureChanged = true;
    this.edits.clear();
    await this.refreshPreview(this.billInputs, this.data.dto.id);
  }

  /** Tìm bill đủ điều kiện theo mã đặt phòng để thêm. */
  async searchCandidates(): Promise<void> {
    const refs = String(this.form.get('bookingRefSearch')?.value ?? '').trim();
    if (!refs) return;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.searchBills({ bookingReferences: refs, editingInvoiceId: this.data.dto.id, showIneligible: false, pageIndex: 1, pageSize: 50 }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      const have = new Set(this.bills.map(billKey));
      this.candidates = (res?.data ?? []).filter((b) => b.isEligible && !have.has(billKey(b)));
      if (!this.candidates.length) this.gSnack.warn({ title: this.translate.instant('e-invoice.noEligible') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    }
    this.cdr.markForCheck();
  }

  /** Thêm một bill đủ điều kiện. */
  async addBill(bill: EInvoiceBillDTO): Promise<void> {
    this.bills = distinctBills([...this.bills, bill]);
    this.candidates = this.candidates.filter((b) => billKey(b) !== billKey(bill));
    this.structureChanged = true;
    this.edits.clear();
    await this.refreshPreview(this.billInputs, this.data.dto.id);
  }

  /** Kiểm tra (R-09-01-40) — vướng hiện ở đầu hộp. */
  async validate(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.validate(this.data.dto.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.serverIssues = res?.data?.issues ?? [];
      if (res?.status && !blocking(this.serverIssues).length) this.gSnack.success({ title: this.translate.instant(warnings(this.serverIssues).length ? 'e-invoice.validateWarnOnly' : 'e-invoice.validateOk') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    }
    this.cdr.markForCheck();
  }

  /** Lưu sửa nháp theo ý định; thành công ⇒ đóng trả kết quả. */
  async save(): Promise<void> {
    if (!this.canSave || !this.detail) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    const content: Omit<EditEInvoiceDraftCommand, 'requestId'> = {
      id: this.detail.id, expectedStamp: this.detail.stamp, bills: this.billInputs, linesMerged: !!v.linesMerged, invoiceType: Number(v.invoiceType),
      hasTaxAuthorityCode: !!v.hasTaxAuthorityCode, paymentMethod: v.paymentMethod == null ? null : Number(v.paymentMethod), buyer: this.buyerValue(),
      lines: this.structureChanged ? [] : [...this.edits.values()],
    };
    const turn = this.roleContext.currentDepartment;
    this.busy = true;
    this.errorText = '';
    try {
      const sent = await sendEInvoiceCommand(this.responseAdapter, this.intent, 'editDraft', content as unknown as Record<string, unknown>, (requestId) => this.service.editDraft({ ...content, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (sent.lost || sent.forbidden) { this.errorText = this.translate.instant(sendFailureKey(sent)); return; }
      if (sent.outcome?.ok && sent.data) {
        this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : 'e-invoice.saved') });
        this.destroyed = true;
        this.close(sent.data);
        return;
      }
      this.serverIssues = sent.data?.issues ?? [];
      this.errorText = sent.outcome?.message || this.translate.instant('e-invoice.failed');
    } finally {
      this.busy = false;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }
}
