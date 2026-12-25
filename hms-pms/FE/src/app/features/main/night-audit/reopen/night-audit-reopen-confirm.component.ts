// reopen/night-audit-reopen-confirm.component.ts — F-11-03 M2 «Hộp cảnh báo trách nhiệm» (screens.yaml NightAuditReopenConfirm, confirm, `dialog-md`, variant warn).
// HỘP TỰ DỰNG theo khuôn confirm có ghi chú của dự án (Shift M7 / M9 / M10) thay `confirmWithNote` của lõi (UI-11-03-2 phương án khác): M3 cần kết cục theo mã mà hộp lõi không làm được —
// ERR-BUSY / lỗi ghi phải GIỮ hộp + `g-note` trong hộp (hộp lõi chỉ toast), ERR-DAY / ERR-STATE / GATE_BLOCKED phải ĐÓNG hộp và tải lại M1 (hộp lõi giữ hộp khi lệnh không thành công); nhãn ô đúng chữ SRS «Lý do».
// Thân theo confirm.md: hậu quả (g-note warn, chữ SRS) → đối tượng (ct-info: Khách sạn · Ngày hệ thống hiện tại → sau khi mở lại · Ngày được mở lại · Đóng lúc · Hạn mở lại) → ô Lý do bắt buộc 1–500 (sau khi bỏ khoảng trắng).
// Gửi ReopenDay theo Ý ĐỊNH (lessons #22): ExpectedDate + ExpectedLogId của lượt xem trước đang xem (R-11-03-21), Note = lý do.

import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { NightAuditReopenPreviewDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import {
  NIGHT_AUDIT_TEXT_MAX, buildReopenCommand, cleanLength, cleanText, dayText, deadlineView, fingerprintOf, isValidReopenReason, nightAuditHotelLabel, outcomeKind, staleTurn, timeText,
} from '../night-audit.util';
import { dupIsSame, newNightAuditIntent, sendWithIntent } from '../night-audit.intent';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Dữ liệu mở hộp: lượt xem trước đang xem ở M1 + `onDone` (M1 xem trước lại). */
export interface NightAuditReopenConfirmData {
  dto: null;
  modulePrefix: string;
  moduleName?: string;
  roleKey: any;
  preview: NightAuditReopenPreviewDTO;
  onDone?: () => void;
}

/** Ô Lý do: bắt buộc («Vui lòng nhập lý do mở lại ngày.») và ≤ 500 ký tự sau khi bỏ khoảng trắng (REASON_REQUIRED · NOTE_TOO_LONG). */
const reasonValidator = (c: AbstractControl): ValidationErrors | null => {
  if (isValidReopenReason(c.value)) return null;
  return cleanText(c.value) === null ? { required: { messageKey: 'night-audit.reopenConfirm.reasonRequired' } } : { noteLength: { messageKey: 'night-audit.confirm.noteTooLong' } };
};

@Component({
  selector: 'app-night-audit-reopen-confirm',
  templateUrl: './night-audit-reopen-confirm.component.html',
  imports: [SharedModule],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditReopenConfirmComponent extends BaseDialogModuleComponent<NightAuditReopenPreviewDTO, never, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';

  /** Đang gửi lệnh. */
  saving = false;
  /** Ghi chú trong hộp (kết cục giữ hộp). */
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;

  private readonly intent: RequestIntent;
  private destroyed = false;
  private readonly host: ElementRef<HTMLElement>;

  /** Dựng hộp: một ô Lý do bắt buộc và bộ giữ mã theo (người dùng, khách sạn, `reopen`). */
  constructor(
    dialogRef: MatDialogRef<NightAuditReopenConfirmComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: NightAuditReopenConfirmData,
    injector: Injector,
  ) {
    super(injector, NightAuditService, dialogRef);
    this.host = injector.get<ElementRef<HTMLElement>>(ElementRef);
    this.intent = newNightAuditIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'reopen');
    this.form = this.fb.group({ note: [null, [Validators.required, reasonValidator]] });   // reasonValidator SAU required: lỗi `required` mang câu riêng đè `true` của Validators.required
  }

  /** Dựng nhãn / ràng buộc của ô Lý do. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['note'];
    if (options) options.label = 'night-audit.reopenConfirm.reason';
  }

  /** Đánh dấu hộp đã đóng để lượt gửi đang bay không báo kết quả lên hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (!this.saving && change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.dialogRef?.close(false);
  }

  /** Tiêu đề «Mở lại ngày [D]?». */
  get titleText(): string {
    return this.translate.instant('night-audit.reopenConfirm.title', { date: dayText(this.data.preview.reopenDate) });
  }

  /** Câu cảnh báo trách nhiệm của SRS. */
  get warningText(): string {
    return this.translate.instant('night-audit.reopenConfirm.warning', { date: dayText(this.data.preview.reopenDate) });
  }

  /** Năm hàng đối tượng. */
  get facts(): CtInfoOption[] {
    const p = this.data.preview;
    const deadline = deadlineView(p.deadlineState, p.deadline);
    return [
      { label: this.translate.instant('night-audit.hotelName'), isTranslate: false, value: nightAuditHotelLabel(p.hotelCode, p.hotelName) },
      { label: this.translate.instant('night-audit.reopenConfirm.dates'), isTranslate: false, value: `${dayText(p.businessDate)} → ${dayText(p.reopenDate)}`, valueClass: 'g-text--strong' },
      { label: this.translate.instant('night-audit.reopen.reopenDate'), isTranslate: false, value: dayText(p.reopenDate) },
      { label: this.translate.instant('night-audit.reopenConfirm.closedAt'), isTranslate: false, value: timeText(p.closedAt) },
      { label: this.translate.instant('night-audit.reopen.deadline'), isTranslate: false, value: deadline.text ? this.translate.instant(deadline.text.key, deadline.text.params) : null },
    ];
  }

  /** Bộ đếm «n/500» (đếm sau khi bỏ khoảng trắng). */
  get counter(): string {
    return `${cleanLength(this.form.get('note')?.value)}/${NIGHT_AUDIT_TEXT_MAX}`;
  }

  /** Nút «Xác nhận mở lại ngày» mở khi không đang gửi. KHÔNG khoá theo ô lý do (dev 2026-12-24 S5a, UD-10): bấm khi lý do trống thì lõi tô đỏ ô và nhảy tới ô. */
  get canConfirm(): boolean {
    return !this.saving;
  }

  /** «Huỷ» / ×: đóng hộp, không đổi gì (khoá khi đang gửi). */
  readonly cancel = (): void => {
    if (!this.saving) this.dialogRef?.close(false);
  };

  /** Hỏi trước khi đóng (S10, UL26): đã gõ lý do thì hỏi «Bỏ thay đổi chưa lưu?»; đang gửi ⇒ giữ hộp. */
  readonly confirmClose = async (): Promise<boolean> => {
    if (this.saving) return false;
    if (!this.form.dirty) return true;
    return !!(await firstValueFrom(confirmDiscard(this.dialog, this.translate)));
  };

  /** Nút «Huỷ»: hỏi (nếu đã gõ) rồi đóng. */
  async requestCancel(): Promise<void> {
    if (await this.confirmClose()) this.cancel();
  }

  /** Bấm nút chính khi lý do chưa hợp lệ: lõi tô đỏ ô và nhảy tới ô (S5a; Validate = chỉ lõi). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }

  /** «Xác nhận mở lại ngày»: lý do trống ⇒ hiện lỗi, không gửi; hợp lệ ⇒ gửi ReopenDay theo ý định rồi xử lý kết cục (M3). */
  async confirm(): Promise<void> {
    if (!this.canConfirm) return;
    if (!this.form.valid) {
      await this.revealErrors();
      return;
    }
    const payload = buildReopenCommand(this.data.preview, this.form.getRawValue().note);
    const turn = this.roleContext.currentDepartment;
    this.saving = true;
    this.topNote = null;
    try {
      const sent = await sendWithIntent(this.intent, fingerprintOf(payload), (requestId) => this.service.reopenDay({ ...payload, requestId }));
      if (staleTurn(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      const message = sent.outcome.message;
      switch (outcomeKind(sent.outcome)) {
        case 'ok':
          this.finish('success', message || this.translate.instant('night-audit.reopenConfirm.done'));
          return;
        case 'dup':
          if (dupIsSame(sent)) this.finish('success', message || this.translate.instant('night-audit.reopenConfirm.done'));
          else this.finish('warn', this.translate.instant('night-audit.confirm.dupOther'));
          return;
        case 'day':
        case 'state':
          this.finish('error', message);
          return;
        case 'blocked':
          this.finish('warn', message);
          return;
        case 'busy':
          this.topNote = { tone: 'warn', text: message };
          return;
        default:
          this.topNote = { tone: 'error', text: message || this.translate.instant('night-audit.confirm.sendFailed') };
      }
    } catch {
      if (!this.destroyed) this.topNote = { tone: 'error', text: this.translate.instant('night-audit.confirm.sendFailed') };
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Kết thúc hộp: toast theo tông, màn M1 xem trước lại, đóng hộp. */
  private finish(tone: 'success' | 'warn' | 'error', title: string): void {
    if (tone === 'success') this.gSnack.success({ title });
    else if (tone === 'warn') this.gSnack.warn({ title });
    else this.gSnack.error({ title });
    this.data.onDone?.();
    this.dialogRef?.close(true);
  }
}
