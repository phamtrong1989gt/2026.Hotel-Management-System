// open/shift-open-form.component.ts — M2 «Hộp Mở ca» (form-dialog create-only, dialog-md; F-10-01, R-10-01-8…22). UI/UX HOÃN (ui-debt.md): control có sẵn, không SCSS riêng.
// Tiền đầu ca điền sẵn số bàn giao (máy chủ tính, KHÔNG lấy từ form); lý do CHỈ khi khác số bàn giao; ca chọn sẵn theo giờ máy chủ; `requestId` theo ý định (lessons #22) — giữ khi bấm lại, mã mới sau OK / ERR-STATE.
// Lỗi / từ chối: giữ hộp + mọi giá trị, thông điệp ở ĐẦU thân (R-10-01-7).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnDestroy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { SHIFT_TEXT_MAX, ShiftDTO, ShiftDefinitionOptionDTO, ShiftOpenContextDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { buildOpenPayload, cleanText, fingerprintOf, isWholeMoney, openBlocked, openingReasonRequired, outcomeKind, mustStop } from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';

interface TopNote {
  tone: 'warn' | 'error';
  text: string;
}

@Component({
  selector: 'app-shift-open-form',
  templateUrl: './shift-open-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftOpenFormComponent extends BaseDialogModuleComponent<ShiftDTO, unknown, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: TopNote | null = null;
  context: ShiftOpenContextDTO | null = null;
  definitionChoices: ShiftDefinitionOptionDTO[] = [];

  private readonly intent: RequestIntent;
  private loadSubscription?: Subscription;
  private destroyed = false;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form Mở ca (tiền đầu ca, lý do, ca, ghi chú) và bộ giữ mã RequestIntent của lệnh Mở ca. */
  constructor(
    dialogRef: MatDialogRef<ShiftOpenFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: ShiftDTO | null; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.intent = newShiftIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'open');
    this.form = this.fb.group({
      openingCash: [null, [(c: AbstractControl) => this.cashRule(c)]],
      openingReason: [null, [(c: AbstractControl) => this.reasonRule(c), Validators.maxLength(SHIFT_TEXT_MAX)]],
      shiftDefinitionId: [null],
      openNote: [null, [Validators.maxLength(SHIFT_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, đăng ký «đổi tiền nhập ⇒ kiểm lại ô lý do» và nạp ngữ cảnh Mở ca. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['openingCash', 'openingReason', 'shiftDefinitionId', 'openNote']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `shift.form.${name}`;
    }
    this.form.get('openingCash')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('openingReason')!.updateValueAndValidity({ emitEvent: false }));
    this.load();
  }

  /** Đánh dấu hộp đã đóng và huỷ lượt nạp ngữ cảnh đang chờ. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
  }

  /** Số bàn giao đầu ca do máy chủ tính (trống nếu chưa có). */
  get suggested(): number | null { return this.context?.suggestedOpeningCash ?? null; }

  /** Mở ca đang bị chặn (đã có ca chưa đóng / két chung còn ca của người khác). */
  get blocked(): boolean { return openBlocked(this.context?.blockedCode); }

  /** Ô lý do chỉ hiện khi có số bàn giao (R-10-01-12). */
  get showReason(): boolean { return this.suggested !== null; }

  /** Khi tiền nhập khác số bàn giao thì lý do bắt buộc. */
  get reasonRequired(): boolean { return openingReasonRequired(this.form.get('openingCash')?.value, this.suggested); }

  /** Nạp ngữ cảnh hộp Mở ca: số bàn giao, ca chọn sẵn, danh sách ca và lý do chặn. */
  load(): void {
    this.loadSubscription?.unsubscribe();
    this.state = 'loading';
    this.loadSubscription = this.service.openContext().subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        const context = outcome.ok ? this.responseAdapter.payload<ShiftOpenContextDTO>(res) : null;
        if (!context) {
          this.state = 'failed';
        } else {
          this.context = context;
          this.definitionChoices = context.definitions;
          this.form.patchValue({ openingCash: context.suggestedOpeningCash, shiftDefinitionId: context.preselectedDefinitionId }, { emitEvent: false });
          this.form.get('openingReason')!.updateValueAndValidity({ emitEvent: false });
          if (context.blockedMessage) this.topNote = { tone: 'warn', text: context.blockedMessage };
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Nút «Dùng số bàn giao» điền lại số bàn giao (R-10-01-12). */
  useSuggested(): void {
    this.form.get('openingCash')!.setValue(this.suggested);
    this.form.markAsDirty();
  }

  /** Luật ô tiền đầu ca: bắt buộc, số nguyên đồng từ 0, tối đa 13 chữ số (R-10-01-8). */
  private cashRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return { required: true };
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey: 'shift.err.openingCash' } };
  }

  /** Luật ô lý do: bắt buộc khi điều kiện nghiệp vụ của hộp đòi hỏi. */
  private reasonRule(control: AbstractControl): { [key: string]: unknown } | null {
    return this.showReason && this.reasonRequired && cleanText(control.value) === null ? { required: true } : null;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.state !== 'ready' || this.blocked || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Gửi lệnh Mở ca theo ý định; OK / ERR-DUP đóng hộp, lỗi và từ chối giữ hộp + giá trị với thông điệp ở đầu thân. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildOpenPayload(this.form.getRawValue(), '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.open({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') return { ...(sent.res as object), message: this.translate.instant(kind === 'dup' ? 'shift.openDuplicate' : 'shift.opened') };
      if (kind === 'field' && this.form.get(sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1))?.enabled) {
        return { ...(sent.res as object), field: sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1) };
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.saveFailed') };
      if (kind === 'blocked' && openBlocked(sent.outcome.code)) this.context = { ...(this.context as ShiftOpenContextDTO), blockedCode: sent.outcome.code, blockedMessage: sent.outcome.message };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: interceptor đã báo; giữ giá trị + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
