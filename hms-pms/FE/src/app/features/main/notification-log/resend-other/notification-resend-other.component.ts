// resend-other/notification-resend-other.component.ts — M4 «Gửi tới địa chỉ khác» (screens.yaml NotificationResendOther; form-dialog tự dựng dialog-md — UI-14-04-6, 7, 11). Quyền Resend.
// g-note cảnh báo thao tác nhạy cảm → khung đối tượng (Loại · Kênh · Địa chỉ hiện tại) → Địa chỉ mới* (Email / SMS theo kênh dòng nguồn, chuẩn hoá như máy chủ — R-14-04-16, 17, 37) + dòng «Sẽ gửi tới»
// → Lý do* (1…500; gợi ý + kiểm «Không nhập email hoặc số điện thoại vào lý do» — R-14-04-42). Nút «Xác nhận gửi» chỉ khoá khi đang gửi / thiếu quyền (dev duyệt UI/UX đợt 5, 2026-12-09): ô sai / trống thì bấm hiện mọi lỗi và nhảy tới ô lỗi đầu. Máy chủ kiểm lại mọi giá trị.
// MỘT ý định gửi mỗi lần mở hộp (lessons #22): bấm lại cùng nội dung ⇒ cùng RequestId; đổi địa chỉ / lý do ⇒ mã mới. Thành công ⇒ đóng trả kết quả.
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { RequestIntent, readCommandOutcome } from '../../../shared/request-intent.util';
import { ADDRESS_MAX, NOTIFICATION_CHANNEL, NotificationLogDetailDTO, REASON_MAX } from '../notification-log.model';
import { NotificationLogService } from '../notification-log.service';
import { commandFingerprint, mustStop, normalizeAddress, reasonError } from '../notification-log.util';
import { newNotificationIntent } from '../notification-log.command';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-notification-resend-other',
  templateUrl: './notification-resend-other.component.html',
  imports: [SharedModule],
  providers: [NotificationLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationResendOtherComponent extends BaseDialogModuleComponent<NotificationLogDetailDTO, never, NotificationLogService> implements OnInit {
  override moduleName = 'NotificationLog';
  override modulePrefix = 'notification-log';

  readonly reasonMax = REASON_MAX;
  running = false;
  errorText = '';
  facts: CtInfoOption[] = [];

  private readonly intent: RequestIntent;
  private closed = false;
  private readonly hostElement: ElementRef<HTMLElement>;

  /** Gắn dịch vụ (và hộp) vào lớp nền; dựng form + ý định gửi của nơi này. */
  constructor(dialogRef: MatDialogRef<NotificationResendOtherComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: NotificationLogDetailDTO; roleKey: any }, injector: Injector) {
    super(injector, NotificationLogService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
    this.hostElement = injector.get(ElementRef);
    this.intent = newNotificationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `resendOther:${data.dto.id}`);
    const channel = data.dto.channel;
    this.form = this.fb.group({
      newAddress: ['', [(c: AbstractControl): ValidationErrors | null => {
        const raw = String(c.value ?? '').trim();
        if (!raw) return { required: { messageKey: 'notification-log.err.addressRequired' } };
        return raw.length <= ADDRESS_MAX && normalizeAddress(channel, raw) ? null : { address: { messageKey: this.isEmail ? 'notification-log.err.emailInvalid' : 'notification-log.err.smsInvalid' } };
      }]],
      reason: ['', [(c: AbstractControl): ValidationErrors | null => { const e = reasonError(c.value); return e ? { [e]: { messageKey: `notification-log.err.reason.${e}` } } : null; }]],
    });
  }

  /** Khởi tạo: dựng controlOptions + khung đối tượng. */
  ngOnInit(): void {
    this.initFormWithDto();
    const d = this.row;
    const t = (k: string) => this.translate.instant(k);
    this.facts = [
      { label: t('notification-log.triggerName'), value: t(`notification-log.triggers.${d.triggerCode}`), isTranslate: false },
      { label: t('notification-log.channel'), value: d.channel == null ? '—' : t(`notification-log.channels.${d.channel}`), isTranslate: false },
      { label: t('notification-log.currentAddress'), value: d.recipientAddress ?? '—', isTranslate: false },
    ];
  }

  /** Dòng nguồn. */
  get row(): NotificationLogDetailDTO { return this.data.dto; }

  /** Kênh Email (nhãn «Email mới») hay SMS («Số điện thoại mới»). */
  get isEmail(): boolean { return this.row.channel === NOTIFICATION_CHANNEL.Email; }

  /** Địa chỉ sẽ gửi tới (đã chuẩn hoá như máy chủ) hoặc rỗng. */
  get target(): string { return normalizeAddress(this.row.channel, this.form.get('newAddress')?.value) ?? ''; }

  /** Số ký tự lý do (sau cắt). */
  get length(): number { return String(this.form.get('reason')?.value ?? '').trim().length; }

  /** Nút chính khoá theo TRẠNG THÁI (đang gửi, thiếu quyền) — KHÔNG khoá theo lỗi ô: ô sai / trống thì bấm hiện lỗi và nhảy tới ô (`revealErrors`). */
  get blocked(): boolean { return this.running || !this.hasRole(this.data.roleKey?.['Resend']); }

  /** Đủ điều kiện gửi: không bị khoá và mọi ô hợp lệ. */
  get canSubmit(): boolean { return !this.blocked && this.form.valid; }

  /** Bộ của LÕI cho nút tự dựng: hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.closed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.closed = true; this.close(null); }
  }

  /** «Hủy» (không đóng khi đang gửi). */
  cancel(): void { if (!this.running) this.close(null); }

  /** Gửi K74 ResendOther theo ý định. */
  async submit(): Promise<void> {
    if (this.blocked) return;
    if (!this.form.valid) { await this.revealErrors(); return; }
    const v = this.form.getRawValue();
    const body = { logId: this.row.id, newAddress: String(v.newAddress ?? '').trim(), reason: String(v.reason ?? '').trim() };
    const turn = this.roleContext.currentDepartment;
    const attempt = this.intent.next(commandFingerprint('resendOther', body));
    this.running = true;
    this.errorText = '';
    try {
      const res = await firstValueFrom(this.service.resendOther({ ...body, requestId: attempt.requestId }));
      const outcome = readCommandOutcome(res);
      if (outcome.settled) this.intent.settle(attempt.requestId);
      else if (outcome.rejected) this.intent.reject(attempt.requestId);
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (outcome.ok && res.data) {
        this.gSnack.success({ title: outcome.duplicate ? this.translate.instant('notification-log.duplicate') : (outcome.message || this.translate.instant('notification-log.resendDone')) });
        this.closed = true;
        this.close(res.data);
        return;
      }
      this.errorText = outcome.message || this.translate.instant('notification-log.failed');
    } catch (err) {
      if (err instanceof HttpErrorResponse && err.status === 403) this.intent.reject(attempt.requestId);
      if (!mustStop(this.closed, turn, this.roleContext.currentDepartment))
        this.errorText = this.translate.instant(err instanceof HttpErrorResponse && err.status === 403 ? 'notification-log.forbidden' : 'notification-log.lostResponse');
    } finally {
      this.running = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }
}
