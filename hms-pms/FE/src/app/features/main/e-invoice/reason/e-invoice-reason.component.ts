// reason/e-invoice-reason.component.ts — HỘP LÝ DO dùng chung (form-dialog dialog-md): M9 «Huỷ hoá đơn đã phát hành» (K42 — screens.yaml EInvoiceCancelIssued) · Huỷ hoá đơn đã ký (K41)
// · Lập nháp điều chỉnh / thay thế (K37 — R-09-03-7, 11). Ô: Lý do* (5…500) · Số văn bản thoả thuận (≤ 100) · Ngày văn bản (không sau ngày hệ thống — máy chủ kiểm) — hai ô văn bản không có ở Huỷ đã ký.
// Ô tick: Huỷ đã ký đã thử phát hành mà không tra cứu được ⇒ «đã kiểm tra trên cổng» (R-09-02-26); Huỷ đã phát hành khi nhà cung cấp không có Huỷ ⇒ «đã huỷ trên cổng» (R-09-03-5, bắt buộc).
// Nút chính KHÔNG khoá theo `form.valid` (dev 2026-12-24 — validate chuẩn form): chỉ khoá khi đang gửi, thiếu quyền, hoặc chưa tick xác nhận tay; Lý do trống / ngắn / dài thì nút vẫn bấm được ⇒ `submit()` hiện MỌI lỗi dưới ô + đưa con trỏ tới ô lỗi đầu (của LÕI).
// Nhắc không nhập dữ liệu cá nhân vào lý do (R-09-03-24). MỘT RequestId cho mỗi lần mở hộp (lessons #22). Thành công ⇒ đóng trả kết quả (nháp quan hệ: Id nháp mới).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { RequestIntent } from '../../../shared/request-intent.util';
import { AGREEMENT_REF_MAX, EInvoiceReasonDialogData, REASON_MAX } from '../e-invoice.model';
import { EInvoiceService } from '../e-invoice.service';
import { clean, mustStop, reasonError, toDateOnly } from '../e-invoice.util';
import { EInvoiceSendResult, newEInvoiceIntent, sendEInvoiceCommand, sendFailureKey } from '../e-invoice.command';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Quyền theo chế độ. */
const ROLE_OF = { cancelSigned: 'CancelSigned', cancelIssued: 'CancelIssued', adjust: 'CreateDraft', replace: 'CreateDraft' } as const;

@Component({
  selector: 'app-e-invoice-reason',
  templateUrl: './e-invoice-reason.component.html',
  imports: [SharedModule],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceReasonComponent extends BaseDialogModuleComponent<EInvoiceReasonDialogData, never, EInvoiceService> implements OnInit {
  override moduleName = 'EInvoice';
  override modulePrefix = 'e-invoice';

  readonly reasonMax = REASON_MAX;
  running = false;
  errorText = '';
  manualConfirmed = false;

  private readonly intent: RequestIntent;
  private readonly hostElement: ElementRef<HTMLElement>;
  private closed = false;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  constructor(dialogRef: MatDialogRef<EInvoiceReasonComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceReasonDialogData; roleKey: any }, injector: Injector) {
    super(injector, EInvoiceService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
    this.intent = newEInvoiceIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `${data.dto.mode}:${data.dto.row.id}`);
    this.hostElement = injector.get(ElementRef);
    this.form = this.fb.group({
      reason: ['', [(c: AbstractControl): ValidationErrors | null => { const e = reasonError(c.value); return e ? { [e]: { messageKey: `e-invoice.err.reason.${e}` } } : null; }]],
      agreementRef: ['', [Validators.maxLength(AGREEMENT_REF_MAX)]],
      agreementDate: [null],
    });
  }

  /** Khởi tạo: dựng controlOptions rồi nạp dữ liệu của hộp. */
  ngOnInit(): void { this.initFormWithDto(); }

  /** Chế độ của hộp. */
  get mode() { return this.data.dto.mode; }
  /** Hoá đơn đang thao tác. */
  get row() { return this.data.dto.row; }

  /** Ô văn bản thoả thuận (không có ở Huỷ đã ký). */
  get showAgreement(): boolean { return this.mode !== 'cancelSigned'; }

  /** Ô tick ghi nhận / xác nhận tay. */
  get manualKind(): 'reconcile' | 'cancel' | null {
    if (this.mode === 'cancelSigned' && this.row.issueAttemptCount > 0 && !this.data.dto.context?.supportsQuery) return 'reconcile';
    if (this.mode === 'cancelIssued' && !this.data.dto.context?.supportsCancel) return 'cancel';
    return null;
  }

  /** Số ký tự lý do đã nhập (sau cắt). */
  get length(): number { return String(this.form.get('reason')?.value ?? '').trim().length; }

  /** Nút chính khoá THEO TRẠNG THÁI, không theo lỗi ô: đang gửi · thiếu quyền · chưa tick «đã huỷ trên cổng» (bắt buộc, R-09-03-5). Ô Lý do sai thì nút vẫn bấm được — `submit()` hiện lỗi + nhảy tới ô. */
  get blocked(): boolean {
    return this.running || (this.manualKind === 'cancel' && !this.manualConfirmed) || !this.hasRole(this.data.roleKey?.[ROLE_OF[this.mode]]);
  }

  /** Đủ điều kiện gửi: không bị khoá theo trạng thái và form hợp lệ. */
  get canSubmit(): boolean { return !this.blocked && this.form.valid; }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.closed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.closed = true; this.close(null); }
  }

  /** «Huỷ» / «Đóng» (không đóng khi đang gửi). */
  cancel(): void { if (!this.running) this.close(null); }

  /** Bộ của LÕI cho nút tự dựng: hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Gửi lệnh theo chế độ. */
  async submit(): Promise<void> {
    if (this.blocked) return;
    if (this.form.invalid) { await this.revealErrors(); return; }
    const v = this.form.getRawValue();
    const id = this.row.id;
    const reason = String(v.reason ?? '').trim();
    const agreementRef = this.showAgreement ? clean(v.agreementRef) : null;
    const agreementDate = this.showAgreement ? toDateOnly(v.agreementDate) : null;
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    this.errorText = '';
    try {
      let sent: EInvoiceSendResult;
      switch (this.mode) {
        case 'cancelSigned': {
          const body = { id, reason, manualReconcileConfirmed: this.manualConfirmed };
          sent = await sendEInvoiceCommand(this.responseAdapter, this.intent, 'cancelSigned', body, (requestId) => this.service.cancelSigned({ ...body, requestId }));
          break;
        }
        case 'cancelIssued': {
          const body = { id, reason, agreementRef, agreementDate, manualCancelConfirmed: this.manualConfirmed };
          sent = await sendEInvoiceCommand(this.responseAdapter, this.intent, 'cancelIssued', body, (requestId) => this.service.cancelIssued({ ...body, requestId }));
          break;
        }
        default: {
          const body = { originalId: id, reason, agreementRef, agreementDate };
          sent = this.mode === 'adjust'
            ? await sendEInvoiceCommand(this.responseAdapter, this.intent, 'adjust', body, (requestId) => this.service.createAdjustment({ ...body, requestId }))
            : await sendEInvoiceCommand(this.responseAdapter, this.intent, 'replace', body, (requestId) => this.service.createReplacement({ ...body, requestId }));
        }
      }
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (sent.lost || sent.forbidden) { this.errorText = this.translate.instant(sendFailureKey(sent)); return; }
      if (sent.outcome?.ok && sent.data) {
        this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : `e-invoice.done.${this.mode}`) });
        this.closed = true;
        this.close(sent.data);
        return;
      }
      this.errorText = sent.outcome?.message || this.translate.instant('e-invoice.failed');
    } finally {
      this.running = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }
}
