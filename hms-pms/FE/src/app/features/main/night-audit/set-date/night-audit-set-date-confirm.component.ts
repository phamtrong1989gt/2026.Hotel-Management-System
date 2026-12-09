// set-date/night-audit-set-date-confirm.component.ts — F-11-05 M2 «Hộp xác nhận sửa ngày hệ thống» (screens.yaml NightAuditSetDateConfirm, confirm, `dialog-md`, variant warn — đợt 3, A-135).
// HỘP TỰ DỰNG theo khuôn hộp Mở lại ngày (decisions #23): kết cục theo mã — ERR-BUSY / lỗi ghi GIỮ hộp + `g-note`; ERR-DAY / ERR-STATE / GATE_BLOCKED ĐÓNG hộp và màn đọc lại.
// Thân: câu SRS «Sửa ngày hệ thống từ [D] sang [N]? Mọi form đang mở ở ngày cũ sẽ phải tải lại.» → đối tượng (ct-info) → ô Lý do bắt buộc 1–500 (R-11-05-18).
// Gửi SetDate theo Ý ĐỊNH (lessons #22; R-11-05-20): mã giữ khi bấm lại / tải lại, mới sau OK / ERR-STATE; N + ExpectedDate + ExpectedLogId của lượt xem trước đang xem.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { NightAuditSetDatePreviewDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import { NIGHT_AUDIT_TEXT_MAX, cleanLength, cleanText, dayText, fingerprintOf, isValidReopenReason, nightAuditHotelLabel, outcomeKind, staleTurn } from '../night-audit.util';
import { dupIsSame, newNightAuditIntent, sendWithIntent } from '../night-audit.intent';
import { buildSetDateCommand, setDateConfirmParams } from './night-audit-set-date.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Dữ liệu mở hộp: lượt xem trước đang xem ở M1 + `onDone(done)` (M1 đọc lại; `done` = đã sửa xong). */
export interface NightAuditSetDateConfirmData {
  dto: null;
  modulePrefix: string;
  moduleName?: string;
  roleKey: any;
  preview: NightAuditSetDatePreviewDTO;
  onDone?: (done: boolean) => void;
}

/** Ô Lý do: bắt buộc («Vui lòng nhập lý do sửa ngày hệ thống.») và ≤ 500 ký tự sau khi bỏ khoảng trắng (REASON_REQUIRED · NOTE_TOO_LONG) — cùng độ dài lý do Mở lại ngày. */
const reasonValidator = (c: AbstractControl): ValidationErrors | null => {
  if (isValidReopenReason(c.value)) return null;
  return cleanText(c.value) === null ? { required: { messageKey: 'night-audit.setDateConfirm.reasonRequired' } } : { noteLength: { messageKey: 'night-audit.confirm.noteTooLong' } };
};

@Component({
  selector: 'app-night-audit-set-date-confirm',
  templateUrl: './night-audit-set-date-confirm.component.html',
  imports: [SharedModule],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditSetDateConfirmComponent extends BaseDialogModuleComponent<NightAuditSetDatePreviewDTO, never, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';

  /** Đang gửi lệnh. */
  saving = false;
  /** Ghi chú trong hộp (kết cục giữ hộp). */
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;

  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng hộp: một ô Lý do bắt buộc và bộ giữ mã theo (người dùng, khách sạn, `set-date`). */
  constructor(
    dialogRef: MatDialogRef<NightAuditSetDateConfirmComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: NightAuditSetDateConfirmData,
    injector: Injector,
  ) {
    super(injector, NightAuditService, dialogRef);
    this.intent = newNightAuditIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'set-date');
    this.form = this.fb.group({ note: [null, [Validators.required, reasonValidator]] });
  }

  /** Dựng nhãn / ràng buộc của ô Lý do. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['note'];
    if (options) options.label = 'night-audit.setDateConfirm.reason';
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

  /** Tiêu đề «Sửa ngày hệ thống». */
  get titleText(): string {
    return this.translate.instant('night-audit.setDate.title');
  }

  /** Câu hỏi xác nhận của SRS (bước SET_DATE 1). */
  get questionText(): string {
    return this.translate.instant('night-audit.setDateConfirm.question', setDateConfirmParams(this.data.preview));
  }

  /** Bốn hàng đối tượng. */
  get facts(): CtInfoOption[] {
    const p = this.data.preview;
    return [
      { label: this.translate.instant('night-audit.hotelName'), isTranslate: false, value: nightAuditHotelLabel(p.hotelCode, p.hotelName) },
      { label: this.translate.instant('night-audit.setDateConfirm.dates'), isTranslate: false, value: `${dayText(p.businessDate)} → ${dayText(p.newDate)}`, valueClass: 'g-text--strong' },
      { label: this.translate.instant('night-audit.setDate.lastClosed'), isTranslate: false, value: dayText(p.lastClosedDate) },
      { label: this.translate.instant('night-audit.setDate.fromDate'), isTranslate: false, value: dayText(p.fromDate) },
    ];
  }

  /** Bộ đếm «n/500» (đếm sau khi bỏ khoảng trắng). */
  get counter(): string {
    return `${cleanLength(this.form.get('note')?.value)}/${NIGHT_AUDIT_TEXT_MAX}`;
  }

  /** Nút «Xác nhận sửa ngày» mở khi lý do hợp lệ và không đang gửi (R-11-05-30). */
  get canConfirm(): boolean {
    return !this.saving && this.form.valid;
  }

  /** «Hủy» / ×: đóng hộp, không đổi gì (khoá khi đang gửi). */
  readonly cancel = (): void => {
    if (!this.saving) this.dialogRef?.close(false);
  };

  /** «Xác nhận sửa ngày»: lý do trống ⇒ hiện lỗi, không gửi; hợp lệ ⇒ gửi SetDate theo ý định rồi xử lý kết cục. */
  async confirm(): Promise<void> {
    if (!this.canConfirm) { this.form.markAllAsTouched(); return; }
    const payload = buildSetDateCommand(this.data.preview, this.form.getRawValue().note);
    const turn = this.roleContext.currentDepartment;
    this.saving = true;
    this.topNote = null;
    try {
      const sent = await sendWithIntent(this.intent, fingerprintOf(payload), (requestId) => this.service.setDate({ ...payload, requestId }));
      if (staleTurn(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      const message = sent.outcome.message;
      switch (outcomeKind(sent.outcome)) {
        case 'ok':
          this.finish('success', message || this.translate.instant('night-audit.setDateConfirm.done'), true);
          return;
        case 'dup':
          if (dupIsSame(sent)) this.finish('success', message || this.translate.instant('night-audit.setDateConfirm.done'), true);
          else this.finish('warn', this.translate.instant('night-audit.confirm.dupOther'), true);
          return;
        case 'day':
        case 'state':
          this.finish('error', message, false);
          return;
        case 'blocked':
          this.finish('warn', message, false);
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

  /** Kết thúc hộp: toast theo tông, màn M1 đọc lại, đóng hộp. */
  private finish(tone: 'success' | 'warn' | 'error', title: string, done: boolean): void {
    if (tone === 'success') this.gSnack.success({ title });
    else if (tone === 'warn') this.gSnack.warn({ title });
    else this.gSnack.error({ title });
    this.data.onDone?.(done);
    this.dialogRef?.close(true);
  }
}
