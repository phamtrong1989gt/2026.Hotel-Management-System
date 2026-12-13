// process-dialog/declaration-process-dialog.component.ts — M8 «Xác nhận đã khai báo» · M9 «Báo lỗi» · M10 «Khai báo lại» (screens.yaml DeclarationConfirmDialog / DeclarationReportErrorDialog /
// DeclarationRedeclareDialog — confirm `dialog-md` tự dựng; F-07-03 UI-07-03-4, -6). MỘT component theo `action` (cùng lệnh DeclarationProcessCommand, khác ô và câu).
// Thân theo khung confirm: g-note (info cho Xác nhận, warn cho Báo lỗi / Khai báo lại) → khung đối tượng (Số hồ sơ) → ô văn bản: Ghi chú (tuỳ chọn) / Lý do* (1…500), đếm ký tự,
// chuỗi ≥ 9 chữ số ⇒ dòng cảnh báo + ô tick «Đây không phải số giấy tờ» chặn nút tới khi tick (R-07-03-20, decisions #15). Nút chính khoá khi ô chưa hợp lệ / đang gửi.
// RequestId THEO Ý ĐỊNH (lessons #22): ghi lần chờ TRƯỚC khi gửi; khép khi máy chủ đã lưu; trừ khi bị từ chối rõ; mất phản hồi ⇒ giữ mã. Dấu chứa chữ ở dạng BĂM (DEV CHỐT 4).
// Gửi ĐỦ bốn trường (lessons #13). Dừng sau await khi hộp đã đóng / đổi khách sạn (lessons #25). Thành công ⇒ đóng hộp trả DeclarationProcessResultDTO.

import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import { DECLARATION_TEXT_MAX, DeclarationProcessDialogData, DeclarationProcessResultDTO } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { buildProcessCommand, containsIdNumber, messageText, mustStop, processFingerprint, processTextError, processTextRequired } from '../declaration.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Chữ chỉ có khoảng trắng cũng là «trống» (BE cắt khoảng trắng trước khi kiểm bắt buộc — `processTextError`): cùng khoá `required` để ô hiện đúng câu «không được để trống». */
const blankText = (control: AbstractControl): ValidationErrors | null => (`${control.value ?? ''}`.trim() === '' ? { required: true } : null);

/** Quyền của từng lệnh (DeclarationController). */
const ROLE_OF = { confirm: 'Confirm', reportError: 'ReportError', redeclare: 'Redeclare' } as const;

@Component({
  selector: 'app-declaration-process-dialog',
  templateUrl: './declaration-process-dialog.component.html',
  imports: [SharedModule],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationProcessDialogComponent extends BaseDialogModuleComponent<DeclarationProcessDialogData, never, DeclarationService> implements OnInit, OnDestroy {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';

  readonly textMax = DECLARATION_TEXT_MAX;
  /** Tên ô của form: Ghi chú (Xác nhận) hoặc Lý do (Báo lỗi, Khai báo lại). */
  readonly controlName: 'note' | 'reason';
  readonly info: CtInfoOption[];
  /** Ô tick «Đây không phải số giấy tờ». */
  notIdNumberConfirmed = false;
  running = false;
  errorText = '';

  private readonly intent: RequestIntent;
  private readonly hostElement: ElementRef<HTMLElement>;
  private closed = false;

  /** Gắn service (+ dialogRef với hộp) vào lớp nền; dựng dữ liệu hiển thị từ dữ liệu mở màn / hộp. */
  constructor(
    dialogRef: MatDialogRef<DeclarationProcessDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: DeclarationProcessDialogData; roleKey: any },
    injector: Injector,
  ) {
    super(injector, DeclarationService, dialogRef);
    this.hostElement = injector.get(ElementRef);
    const action = data.dto.action;
    this.controlName = processTextRequired(action) ? 'reason' : 'note';
    this.form = this.fb.group({
      [this.controlName]: ['', processTextRequired(action) ? [Validators.required, blankText, Validators.maxLength(DECLARATION_TEXT_MAX)] : [Validators.maxLength(DECLARATION_TEXT_MAX)]],
    });
    this.intent = new RequestIntent(appSessionStorage, pendingKey('declaration', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, action));
    this.info = [{ label: this.translate.instant('declaration.processDialog.count'), isTranslate: false, value: data.dto.ids.length }];
  }

  /** Dựng `controlOptions` của ô. */
  ngOnInit(): void {
    this.initFormWithDto();
  }

  /** Đóng hộp: đánh dấu để dừng xử lý kết quả về muộn (lessons #25). */
  ngOnDestroy(): void { this.closed = true; }

  /** Khoá i18n theo lệnh. */
  get action() { return this.data.dto.action; }

  /** Chữ đang nhập. */
  get text(): string { return `${this.form.get(this.controlName)?.value ?? ''}`; }

  /** Có chuỗi số giấy tờ (hiện cảnh báo + ô tick). */
  get hasIdNumber(): boolean { return containsIdNumber(this.text); }

  /** Lỗi ô (theo thứ tự của BE) hoặc null. */
  get textError(): string | null {
    const e = processTextError(this.action, this.text, this.notIdNumberConfirmed);
    return e ? `declaration.processDialog.err.${e}` : null;
  }

  /** Nút chính khoá THEO TRẠNG THÁI, không theo lỗi ô: đang gửi · thiếu quyền · chuỗi ≥ 9 chữ số chưa tick «Đây không phải số giấy tờ» (chặn CÓ CHỦ ĐÍCH, decisions #15; ô tick nằm ngay dưới ô). Ô lý do trống / quá dài thì nút vẫn bấm được ⇒ `submit()` hiện lỗi + nhảy tới ô. */
  get blocked(): boolean { return this.running || !this.hasRole(this.data.roleKey?.[ROLE_OF[this.action]]) || (this.hasIdNumber && !this.notIdNumberConfirmed); }

  /** Đủ điều kiện gửi: không bị khoá theo trạng thái và ô chữ hợp lệ. */
  get canSubmit(): boolean { return !this.blocked && !this.textError; }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind !== 'account' || this.closed || sameHotel(this.openedHotel, this.roleContext.currentDepartment)) return;
    this.closed = true;
    this.close(null);
  }

  /** Bộ của LÕI cho nút tự dựng: hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** «Hủy» (không đóng khi đang gửi). */
  cancel(): void {
    if (!this.running) this.close(null);
  }

  /** Gửi lệnh (K46 / K47 / K49) với RequestId theo ý định. */
  async submit(): Promise<void> {
    if (this.blocked) return;
    if (this.form.invalid || this.textError) { await this.revealErrors(); return; }
    const body = buildProcessCommand(this.action, this.data.dto.ids, this.text, this.notIdNumberConfirmed, '');
    const { requestId: _unused, ...content } = body;
    const attempt = this.intent.next(processFingerprint(this.action, content));
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    this.errorText = '';
    try {
      const res = await firstValueFrom(this.service.process(this.action, { ...body, requestId: attempt.requestId }));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment, false)) return;
      const outcome = readCommandOutcome(res);
      if (outcome.settled) this.intent.settle(attempt.requestId);
      else if (outcome.rejected) this.intent.reject(attempt.requestId);
      const result = outcome.ok ? this.responseAdapter.payload<DeclarationProcessResultDTO>(res) : null;
      if (result) {
        this.closed = true;
        this.close(result);
        return;
      }
      this.errorText = messageText(outcome.message) || this.translate.instant('declaration.process.failed');
    } catch {
      if (!this.closed) this.errorText = this.translate.instant('declaration.lostResponse');
    } finally {
      this.running = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }
}
