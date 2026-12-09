// reverse/partner-receipt-reverse-dialog.component.ts — M5 «Đảo phiếu thu?» (confirm có lý do BẮT BUỘC 1–500, dialog-md; F-08-11 R-08-11-35…37; UI-08-11-9).
// Hộp tự dựng cùng bố cục `confirmWithNote` (g-note hậu quả + facts + một ô lý do) vì lệnh K21 phải mang `RequestId` theo ý định và `ExpectedDate` (R-08-11-32 / 33) — `confirmWithNote` của khung không mang (DEVIATION UI-08-11-9).
// ExpectedDate = ngày hệ thống đọc lúc mở hộp (GetPartnerDebt của hộp cha). ERR-DAY ⇒ làm mới ngày, giữ lý do; OK / ERR-DUP / ERR-STATE ⇒ hộp cha nạp lại (lessons #22, #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { formatMoneyVi } from '@core/utils/money.util';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { PR_TEXT_MAX, PartnerDebtSummaryDTO, PartnerReceiptItemDTO } from '../partner-receipt.model';
import { PartnerReceiptService } from '../partner-receipt.service';
import { buildReversePayload, cleanText, fingerprintOf, formatDate, mustStop, outcomeKind, trimmedMaxLength } from '../partner-receipt.util';
import { dupIsSame, newReceiptIntent, sendWithIntent } from '../partner-receipt.intent';

export interface PartnerReceiptReverseData {
  dto: PartnerReceiptItemDTO;
  partner: PartnerDebtSummaryDTO | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Gọi sau khi lệnh ĐÃ ghi hoặc ERR-STATE — hộp cha nạp lại. */
  onChanged?: () => void;
}

@Component({
  selector: 'app-partner-receipt-reverse-dialog',
  templateUrl: './partner-receipt-reverse-dialog.component.html',
  imports: [SharedModule],
  providers: [PartnerReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerReceiptReverseDialogComponent extends BaseDialogModuleComponent<PartnerReceiptItemDTO, unknown, PartnerReceiptService> implements OnInit, OnDestroy {
  override moduleName = 'PartnerReceipt';
  override modulePrefix = 'partner-receipt';

  saving = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  /** Ngày hệ thống lúc mở hộp (ExpectedDate). */
  expectedDate: string | null;

  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng form một ô lý do bắt buộc và bộ giữ mã RequestIntent theo phiếu. */
  constructor(
    dialogRef: MatDialogRef<PartnerReceiptReverseDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: PartnerReceiptReverseData,
    injector: Injector,
  ) {
    super(injector, PartnerReceiptService, dialogRef);
    this.expectedDate = data.partner?.systemDate ?? null;
    this.intent = newReceiptIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `reverse:${data.dto?.id ?? 0}`);
    this.form = this.fb.group({
      reason: [null, [(c: AbstractControl) => (cleanText(c.value) === null ? { required: true } : null), (c: AbstractControl) => trimmedMaxLength(c.value, PR_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn dịch cho ô lý do. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['reason'];
    if (options) options.label = 'partner-receipt.reverse.reason';
  }

  /** Đánh dấu hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Câu hậu quả (UI M5). */
  get consequenceText(): string {
    const dto = this.data.dto;
    return this.translate.instant('partner-receipt.reverse.consequence', { name: this.data.partner?.name ?? '', amount: formatMoneyVi(dto?.amount ?? 0, { maxDecimals: 0 }), n: dto?.allocationCount ?? 0 });
  }

  /** Facts: Đối tác · Ngày phiếu · Dịch vụ · Mã tham chiếu · Số tiền. */
  get infoRows(): CtInfoOption[] {
    const dto = this.data.dto;
    const row = (label: string, value: string) => ({ label: this.translate.instant(label), value, isTranslate: false }) as CtInfoOption;
    return [
      row('partner-receipt.columns.partner', `${this.data.partner?.code ?? ''} ${this.data.partner?.name ?? ''}`.trim()),
      row('partner-receipt.columns.dateSystem', formatDate(dto?.dateSystem)),
      row('partner-receipt.columns.serviceName', dto?.serviceName ?? ''),
      row('partner-receipt.columns.paymentRef', dto?.paymentRef || '—'),
      row('partner-receipt.columns.amount', formatMoneyVi(dto?.amount ?? 0, { maxDecimals: 0 })),
    ];
  }

  override saveApi = (_isEdit: boolean): any => {
    if (!this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi K21 kèm lý do; xong / ERR-DUP / ERR-STATE thì hộp cha nạp lại; ERR-DAY làm mới ngày rồi người dùng bấm lại. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildReversePayload(this.data.dto?.id ?? null, this.form.getRawValue().reason, this.expectedDate, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.reverseReceipt({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'ok' || kind === 'dup' || kind === 'state') this.data.onChanged?.();
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('partner-receipt.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') return { ...(sent.res as object), message: this.translate.instant('partner-receipt.reverse.done') };
      if (kind === 'day') await this.refreshDate();
      if (kind === 'field' && /reason/i.test(sent.outcome.field)) return { ...(sent.res as object), field: 'reason' };
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('partner-receipt.saveFailed') };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: interceptor đã báo; giữ lý do + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** ERR-DAY: đọc lại ngày hệ thống (GetPartnerDebt) làm ExpectedDate mới. */
  private async refreshDate(): Promise<void> {
    const partnerId = this.data.partner?.id;
    if (!partnerId) return;
    try {
      const res = await firstValueFrom(this.service.partnerDebt(partnerId));
      const summary = this.responseAdapter.payload<PartnerDebtSummaryDTO>(res);
      if (summary?.systemDate) this.expectedDate = summary.systemDate;
    } catch {
      // giữ ngày cũ — lần bấm sau máy chủ báo lại ERR-DAY
    }
  }
}
