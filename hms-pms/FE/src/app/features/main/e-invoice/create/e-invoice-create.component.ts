// create/e-invoice-create.component.ts — M4 «Hộp lập hoá đơn nháp» (screens.yaml EInvoiceDraftCreate; form-dialog create-only, dialog-xl — HOÃN UI/UX, ui-debt.md). K37 CreateDraft.
// Mở ⇒ dựng thử (PrepareDraft): dòng, tổng, tổng hợp thuế, người mua + hình thức thanh toán điền sẵn (R-09-01-26, 27, 30), vướng. Đổi Gộp dòng ⇒ dựng thử lại.
// Vượt trần (R-09-01-10): thanh cảnh báo hai lựa chọn «Bật gộp dòng» / «Tách thành k hoá đơn nháp» (SplitWhenOverLimit). Lưu ⇒ đóng trả kết quả (k nháp).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import { EInvoiceService } from '../e-invoice.service';
import { CreateEInvoiceDraftCommand, EInvoiceCreateDialogData } from '../e-invoice.model';
import { EInvoiceDraftFormBase } from '../e-invoice.draft-form.base';
import { sendEInvoiceCommand, sendFailureKey } from '../e-invoice.command';
import { mustStop } from '../e-invoice.util';

@Component({
  selector: 'app-e-invoice-create',
  templateUrl: './e-invoice-create.component.html',
  imports: [SharedModule, GSkeletonComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceCreateComponent extends EInvoiceDraftFormBase<EInvoiceCreateDialogData> implements OnInit {
  /** Người dùng chọn tách k nháp khi vượt trần. */
  split = false;
  loading = true;

  constructor(dialogRef: MatDialogRef<EInvoiceCreateComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceCreateDialogData; roleKey: any }, injector: Injector) {
    super(injector, dialogRef, 'create');
  }

  /** Danh mục + dựng thử lần đầu (điền sẵn người mua / thanh toán). */
  async ngOnInit(): Promise<void> {
    this.initOptions();
    this.form.get('linesMerged')!.valueChanges.subscribe(() => { this.split = false; void this.refreshPreview(this.data.dto.bills, null); });
    const preview = await this.refreshPreview(this.data.dto.bills, null);
    this.loading = false;
    if (!preview) return;
    this.applyBuyer(preview.buyer);
    if (preview.paymentMethod != null) this.form.patchValue({ paymentMethod: preview.paymentMethod }, { emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Mã đơn của các bill (khách gán phòng-đơn đứng trước khi tìm khách). */
  get reservationIds(): number[] { return [...new Set(this.data.dto.bills.map((b) => b.reservationId))]; }

  /** Lưu dùng được: form hợp lệ, không vướng Chặn, không đang gửi, vượt trần thì đã chọn cách xử lý. */
  get canSave(): boolean {
    return !this.busy && !this.loading && this.form.valid && this.blockIssues.length === 0 && (!this.preview?.overLimit || this.split) && this.hasRole(this.data.roleKey?.CreateDraft);
  }

  /** «Bật gộp dòng». */
  mergeLines(): void { this.form.patchValue({ linesMerged: true }); }

  /** «Tách thành k hoá đơn nháp». */
  chooseSplit(): void { this.split = true; }

  /** K37: gửi CreateDraft theo ý định; thành công ⇒ đóng trả kết quả; vướng ⇒ giữ hộp + hiện vướng. */
  async save(): Promise<void> {
    if (!this.canSave) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    const content: Omit<CreateEInvoiceDraftCommand, 'requestId'> = {
      bills: this.data.dto.bills, splitWhenOverLimit: this.split, linesMerged: !!v.linesMerged, invoiceType: Number(v.invoiceType), hasTaxAuthorityCode: !!v.hasTaxAuthorityCode,
      paymentMethod: v.paymentMethod == null ? null : Number(v.paymentMethod), buyer: this.buyerValue(),
    };
    const turn = this.roleContext.currentDepartment;
    this.busy = true;
    this.errorText = '';
    try {
      const sent = await sendEInvoiceCommand(this.responseAdapter, this.intent, 'createDraft', content as unknown as Record<string, unknown>, (requestId) => this.service.createDraft({ ...content, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (sent.lost || sent.forbidden) { this.errorText = this.translate.instant(sendFailureKey(sent)); return; }
      if (sent.outcome?.ok && sent.data) {
        this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : 'e-invoice.draftCreated', { n: sent.data.invoiceIds.length }) });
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
