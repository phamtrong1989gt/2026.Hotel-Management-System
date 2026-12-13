// setting/shift-setting-form.component.ts — M16 «Hộp tham số kiểm soát ca» (form-dialog, dialog-lg, hai cột; F-10-06, R-10-06-3…22) + M17 cảnh báo mềm «khách sạn ít người» (confirm). UI/UX HOÃN (ui-debt.md).
// Ba công tắc «Dùng ngưỡng / hạn mức / giới hạn đếm lại» KHÔNG lưu cột: tắt ⇒ ô giá trị khoá và gửi trống (R-10-06-10). Năm giá trị lưu CHUNG một lượt (CF-24 đã bỏ ở #47), `requestId` theo ý định, `expectedUpdatedDate` = NGUYÊN CHUỖI máy chủ trả.
// Trước Lưu: ĐỌC LẠI, gộp ô chưa chạm (lessons #20), so khách sạn trước khi gộp, dừng sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnDestroy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ShiftDTO, ShiftSettingDTO, ShiftSettingSaveResultDTO } from '../shift.model';
import { ShiftService } from '../shift.service';
import { SettingForm, buildSettingPayload, fewUsersWarning, fingerprintOf, isIntInRange, isWholeMoney, mergeSetting, mustStop, outcomeKind, settingFormOf, settingUnchanged } from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

const CONTROL_OF_FIELD: Record<string, string> = {
  differenceThreshold: 'differenceThreshold', payoutApprovalLimit: 'payoutApprovalLimit', maxRecountCount: 'maxRecountCount',
  sharedCashDrawer: 'sharedCashDrawer', maxShiftHours: 'maxShiftHours',
};

/** Bốn công tắc của hộp: nhãn do lõi tự nối «-label» vào options.label (khoá phẳng shift.<ô>-label). */
const TOGGLES = new Set(['useThreshold', 'useLimit', 'useRecount', 'sharedCashDrawer']);

@Component({
  selector: 'app-shift-setting-form',
  templateUrl: './shift-setting-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftSettingFormComponent extends BaseDialogModuleComponent<ShiftDTO, unknown, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  base: ShiftSettingDTO | null = null;

  private readonly intent: RequestIntent;
  private loadSubscription?: Subscription;
  private destroyed = false;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form năm tham số + công tắc «Dùng …», luật cấp hộp «y nguyên ⇒ khoá Lưu» và bộ giữ mã RequestIntent của lệnh Lưu. */
  constructor(
    dialogRef: MatDialogRef<ShiftSettingFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: ShiftDTO | null; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.intent = newShiftIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'setting');
    this.form = this.fb.group({
      useThreshold: [false],
      differenceThreshold: [null, [(c: AbstractControl) => this.moneyRule(c, 'shift.err.threshold')]],
      useLimit: [false],
      payoutApprovalLimit: [null, [(c: AbstractControl) => this.moneyRule(c, 'shift.err.limit')]],
      useRecount: [false],
      maxRecountCount: [null, [(c: AbstractControl) => this.rangeRule(c, 0, 99, 'shift.err.recount')]],
      sharedCashDrawer: [true],   // mặc định khi khách sạn chưa lưu tham số (decisions #49); giá trị thật do máy chủ trả rồi nạp vào
      maxShiftHours: [null, [(c: AbstractControl) => (c.value === null || c.value === undefined || c.value === '' ? null : this.rangeRule(c, 1, 168, 'shift.err.hours'))]],
    }, { validators: [() => (this.unchanged ? { unchanged: true } : null)] });   // FORM-REQ-NA: luật cấp hộp «năm giá trị y nguyên so với bản đã đọc» chỉ khoá nút Lưu (R-10-06-22), không phải ô bắt buộc
  }

  /** Gắn nhãn, đăng ký ba công tắc «Dùng …» (tắt ⇒ khoá và xoá ô giá trị) rồi nạp tham số. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of Object.keys(this.form.controls)) {
      const options = this.controlOptions?.[name];
      if (options && !TOGGLES.has(name)) options.label = `shift.setting.${name}`;   // nhãn dài của hộp cho ô nhập; công tắc GIỮ khoá phẳng shift.<ô> vì lõi tự nối «-label» (shift.<ô>-label) — ghi đè sang shift.setting.<ô> làm nhãn công tắc hiện khoá thô
    }
    for (const [toggle, value] of [['useThreshold', 'differenceThreshold'], ['useLimit', 'payoutApprovalLimit'], ['useRecount', 'maxRecountCount']] as const) {
      this.form.get(toggle)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((on) => this.syncValue(value, !!on));
    }
    this.load();
  }

  /** Đánh dấu hộp đã đóng và huỷ lượt nạp tham số đang chờ. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Có quyền sửa tham số (Edit) hay không. */
  get canEdit(): boolean { return this.hasRole(this.data.roleKey.Edit); }

  /** Năm giá trị y nguyên so với bản đã đọc ⇒ nút Lưu khoá. */
  get unchanged(): boolean { return !!this.base && settingUnchanged(this.values, this.base); }

  /** Giá trị hiện tại của form tham số dưới dạng SettingForm. */
  get values(): SettingForm { return this.form.getRawValue() as SettingForm; }

  /** Luật ô tiền của tham số: chỉ kiểm khi công tắc «Dùng …» bật. */
  private moneyRule(control: AbstractControl, messageKey: string): { [key: string]: unknown } | null {
    const on = control.parent?.get(control === control.parent?.get('differenceThreshold') ? 'useThreshold' : 'useLimit')?.value;
    return on && !isWholeMoney(control.value) ? { wholeMoney: { messageKey } } : null;
  }

  /** Luật ô số nguyên trong khoảng cho trước (chỉ khi công tắc tương ứng bật). */
  private rangeRule(control: AbstractControl, min: number, max: number, messageKey: string): { [key: string]: unknown } | null {
    const useRecount = control.parent?.get('useRecount')?.value;
    if (control === control.parent?.get('maxRecountCount') && !useRecount) return null;
    return isIntInRange(control.value, min, max) ? null : { range: { messageKey } };
  }

  /** Công tắc tắt ⇒ ô giá trị khoá và để trống (R-10-06-10). */
  private syncValue(name: string, on: boolean): void {
    const control = this.form.get(name)!;
    if (on && this.canEdit) control.enable({ emitEvent: false });
    else {
      control.setValue(null, { emitEvent: false });
      control.disable({ emitEvent: false });
    }
    control.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Đổ một bản tham số (hoặc bản đã gộp) vào form, đặt công tắc, khoá ô theo quyền và đặt lại trạng thái chạm. */
  private apply(dto: ShiftSettingDTO, form: SettingForm = settingFormOf(dto)): void {
    this.base = dto;
    this.form.reset(form as unknown as Record<string, unknown>, { emitEvent: false });
    this.syncValue('differenceThreshold', form.useThreshold);
    this.form.get('differenceThreshold')!.setValue(form.differenceThreshold, { emitEvent: false });
    this.syncValue('payoutApprovalLimit', form.useLimit);
    this.form.get('payoutApprovalLimit')!.setValue(form.payoutApprovalLimit, { emitEvent: false });
    this.syncValue('maxRecountCount', form.useRecount);
    this.form.get('maxRecountCount')!.setValue(form.maxRecountCount, { emitEvent: false });
    if (!this.canEdit) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
    this.form.updateValueAndValidity();
  }

  /** Nạp tham số kiểm soát ca hiện hành (chưa có dòng ⇒ mặc định) và đổ vào form. */
  load(): void {
    this.loadSubscription?.unsubscribe();
    this.state = 'loading';
    this.topNote = null;
    this.loadSubscription = this.service.setting().subscribe({
      next: (res) => {
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftSettingDTO>(res) : null;
        if (!dto) this.state = 'failed';
        else {
          this.apply(dto);
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Tên ô (nhóm công tắc + giá trị) người dùng ĐÃ chạm. */
  private touchedFields(): Set<string> {
    const touched = new Set<string>();
    const dirty = (name: string) => !!this.form.get(name)?.dirty;
    if (dirty('useThreshold') || dirty('differenceThreshold')) touched.add('differenceThreshold');
    if (dirty('useLimit') || dirty('payoutApprovalLimit')) touched.add('payoutApprovalLimit');
    if (dirty('useRecount') || dirty('maxRecountCount')) touched.add('maxRecountCount');
    for (const name of ['sharedCashDrawer', 'maxShiftHours']) if (dirty(name)) touched.add(name);
    return touched;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.state !== 'ready' || !this.canEdit || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Đọc lại tham số, gộp ô chưa chạm, hỏi cảnh báo mềm (khách sạn ít người) rồi gửi lệnh Lưu kèm mốc ExpectedUpdatedDate. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const stop = () => mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID));
    try {
      // 1) đọc lại, gộp ô chưa chạm; bản đọc lại phải đúng khách sạn của những ô đang sửa
      const fresh = await firstValueFrom(this.service.setting());
      if (stop()) return null;
      const freshDto = this.responseAdapter.mutation(fresh).ok ? this.responseAdapter.payload<ShiftSettingDTO>(fresh) : null;
      if (!freshDto) {
        this.topNote = { tone: 'error', text: this.translate.instant('shift.loadError.title') };
        return null;
      }
      const merged = mergeSetting(this.values, freshDto, this.touchedFields());
      const issues = Object.keys(this.formIssues(merged));
      if (issues.length) {
        this.apply(freshDto, merged);
        return this.errorResult(this.translate.instant('validate.format'));
      }
      const draft = buildSettingPayload(merged, freshDto.updatedDate, '');
      // 2) cảnh báo mềm (M17): đặt ngưỡng / hạn mức mà khách sạn chỉ có một người dùng
      if (fewUsersWarning(draft, freshDto.knownUserCount) && !(await this.askFewUsers())) return null;
      if (stop()) return null;
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.saveSetting({ ...draft, requestId }));
      if (stop()) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        return null;
      }
      if (kind === 'ok' || kind === 'dup') return { ...(sent.res as object), message: this.translate.instant('shift.setting.saved') };
      if (kind === 'field') {
        const name = CONTROL_OF_FIELD[sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1)];
        if (name && this.form.get(name)?.enabled) return { ...(sent.res as object), field: name };
      }
      if (kind === 'state') {
        const result = this.responseAdapter.payload<ShiftSettingSaveResultDTO>(sent.res);
        this.apply(freshDto, merged);   // giữ giá trị đã nhập (gộp trên bản mới nhất); bấm Lưu lại với mốc mới
        this.base = result?.setting ?? freshDto;
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.saveFailed') };
      return null;
    } catch {
      return null;   // lỗi mạng: interceptor đã báo; giữ giá trị + mã chờ
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Lỗi theo ô của bộ giá trị đã gộp (kiểm lại sau khi đọc lại). */
  private formIssues(values: SettingForm): Record<string, string> {
    const issues: Record<string, string> = {};
    if (values.useThreshold && !isWholeMoney(values.differenceThreshold)) issues['differenceThreshold'] = 'x';
    if (values.useLimit && !isWholeMoney(values.payoutApprovalLimit)) issues['payoutApprovalLimit'] = 'x';
    if (values.useRecount && !isIntInRange(values.maxRecountCount, 0, 99)) issues['maxRecountCount'] = 'x';
    if (values.maxShiftHours !== null && !isIntInRange(values.maxShiftHours, 1, 168)) issues['maxShiftHours'] = 'x';
    return issues;
  }

  /** Hộp xác nhận mềm M17 khi khách sạn chỉ có một người dùng mà đặt ngưỡng / hạn mức; trả true nếu vẫn lưu. */
  private async askFewUsers(): Promise<boolean> {
    const ask: ConfirmationDialogData = {
      title: this.translate.instant('shift.setting.fewUsers.title'), message: this.translate.instant('shift.setting.fewUsers.message'),
      okLabel: this.translate.instant('shift.setting.fewUsers.ok'), cancelLabel: this.translate.instant('shift.close'), variant: 'warn',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data: ask, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }
}
