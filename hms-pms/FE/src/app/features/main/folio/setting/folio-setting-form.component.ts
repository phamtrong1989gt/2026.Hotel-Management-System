// setting/folio-setting-form.component.ts — M25 «Hộp Cấu hình Folio» (form-dialog edit-only, dialog-md; F-08-10 R-08-10-2…18). Ba ô: Số trang tối đa (1–99) · Số lượng tối đa của một dòng (1–9.999,999; ≤ 3 lẻ) · Cho nhập tay tiền giờ (công tắc).
// Chặn Lưu tới khi tải xong + «Nạp lại» (lessons #27); `ExpectedUpdatedDate` = NGUYÊN CHUỖI `version`; ERR-STATE ⇒ «Nạp lại» chỉ đổi ô CHƯA chạm (lessons #20); giảm MaxPage dưới trang đang dùng ⇒ lỗi dưới ô Số trang (MAX_PAGE_IN_USE).
// Không có quyền Edit ⇒ chế độ đọc (ô khoá, ẩn Lưu). `requestId` theo ý định (lessons #22). Nút «Lịch sử» chuẩn khung do đầu hộp lo.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { FOLIO_CODES, FolioSettingDTO, FolioSettingSaveResultDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { SettingForm, buildSettingPayload, fieldKey, fingerprintOf, moneyValueOf, isPositiveWithin, mergeSetting, mustStop, outcomeKind, settingFormOf, settingUnchanged } from '../folio.util';
import { dupIsSame, newFolioIntent, sendWithIntent } from '../folio.intent';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

export interface FolioSettingData {
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

@Component({
  selector: 'app-folio-setting-form',
  templateUrl: './folio-setting-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioSettingFormComponent extends BaseDialogModuleComponent<FolioSettingDTO, unknown, FolioService> implements OnInit {
  override moduleName = 'Folio';
  override modulePrefix = 'folio';

  state: 'loading' | 'ready' | 'failed' = 'loading';
  saving = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  setting: FolioSettingDTO | null = null;

  private version: string | null = null;
  private readonly intent: RequestIntent;
  private destroyed = false;
  private loadSubscription?: Subscription;

  /** Dựng form ba ô và bộ giữ mã RequestIntent của lệnh Lưu cấu hình. */
  constructor(
    dialogRef: MatDialogRef<FolioSettingFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioSettingData,
    injector: Injector,
  ) {
    super(injector, FolioService, dialogRef);
    this.intent = newFolioIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'setting');
    this.form = this.fb.group({
      maxPage: [null, [(c: AbstractControl) => this.maxPageRule(c)]],
      maxQuantity: [null, [(c: AbstractControl) => this.maxQuantityRule(c)]],
      allowManualHourPrice: [false, [(c: AbstractControl) => (typeof c.value === 'boolean' ? null : { required: true })]],
    });
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.loadSubscription?.unsubscribe(); });
  }

  /** Dựng nhãn ô và nạp dữ liệu đầu tiên của hộp. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.load(false);
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Dựng tiêu đề hộp từ khoá dịch của chức năng. */
  get titleText(): string { return this.translate.instant('folio.setting.title', { hotel: this.setting?.hotelName ?? '' }); }

  /** Không có quyền sửa cấu hình ⇒ chế độ đọc. */
  get readOnly(): boolean { return !this.hasRole(this.data.roleKey.Edit); }

  /** Nạp bản đọc. `keepDirty` (nạp lại sau ERR-STATE): ô đã sửa giữ nguyên, ô chưa chạm lấy giá trị mới (lessons #20). */
  load(keepDirty: boolean): void {
    this.loadSubscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.state = 'loading';
    this.loadSubscription = this.service.setting().subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioSettingDTO>(res) : null;
        if (!dto) {
          this.state = 'failed';
        } else {
          this.apply(dto, keepDirty);
          this.state = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.state = 'failed'; this.cdr.markForCheck(); },
    });
  }

  /** Áp bản đọc mới nhất vào màn / form theo quy tắc gộp của hộp (ô người dùng đã sửa được giữ khi nạp lại — lessons #20). */
  private apply(dto: FolioSettingDTO, keepDirty: boolean): void {
    this.setting = dto;
    this.version = dto.version ?? null;
    const touched = new Set(keepDirty ? ['maxPage', 'maxQuantity', 'allowManualHourPrice'].filter((n) => this.form.get(n)!.dirty) : []);
    const merged = mergeSetting(this.currentForm(), dto, touched);
    this.form.patchValue({ maxPage: merged.maxPage, maxQuantity: merged.maxQuantity, allowManualHourPrice: merged.allowManualHourPrice }, { emitEvent: false });
    if (!keepDirty) this.form.markAsPristine();
    if (this.readOnly) this.form.disable({ emitEvent: false });
  }

  /** Nút «Nạp lại» (sau ERR-STATE hoặc lỗi nạp). */
  reload(): void {
    this.topNote = null;
    this.load(true);
  }

  /** Đọc ba giá trị cấu hình đang nhập. */
  private currentForm(): SettingForm {
    const raw = this.form.getRawValue();
    return { maxPage: typeof raw.maxPage === 'number' ? raw.maxPage : null, maxQuantity: typeof raw.maxQuantity === 'number' ? raw.maxQuantity : null, allowManualHourPrice: raw.allowManualHourPrice === true };
  }

  /** Số trang tối đa: số nguyên 1–99. */
  private maxPageRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return Number.isInteger(value) && value >= 1 && value <= 99 ? null : { maxPage: { messageKey: 'folio.setting.errMaxPage' } };
  }

  /** Số lượng tối đa: 1–9.999,999, tối đa 3 chữ số lẻ. */
  private maxQuantityRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isPositiveWithin(value, 3, 9999.999) && value >= 1 ? null : { maxQuantity: { messageKey: 'folio.setting.errMaxQuantity' } };
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.state !== 'ready' || this.readOnly || this.saving || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    if (this.setting && settingUnchanged(this.currentForm(), settingFormOf(this.setting))) return this.errorResult(this.translate.instant('folio.setting.unchanged'));
    return this.save();
  };

  /** Gửi lệnh Lưu cấu hình theo ý định; OK ⇒ toast + đóng; ERR-STATE ⇒ báo «Nạp lại»; MAX_PAGE_IN_USE ⇒ lỗi dưới ô Số trang. */
  private async save(): Promise<any> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildSettingPayload(this.currentForm(), this.version, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.saveSetting({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return null;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const result = this.responseAdapter.payload<FolioSettingSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupIsSame(sent) && result?.setting && this.matches(result.setting))) {
        this.data.onChanged?.();
        return { ...(sent.res as object), message: this.translate.instant('folio.setting.saved') };
      }
      if (kind === 'dup') {
        this.topNote = { tone: 'warn', text: this.translate.instant('folio.duplicateCheck') };
        return null;
      }
      if (sent.outcome.code === FOLIO_CODES.MaxPageInUse && this.form.get('maxPage')?.enabled) return { ...(sent.res as object), field: 'maxPage' };
      if (kind === 'field') {
        const key = fieldKey(sent.outcome.field);
        if (this.form.get(key)?.enabled) return { ...(sent.res as object), field: key };
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('folio.saveFailed') };
      return null;
    } catch {
      return null;   // lỗi mạng / HTTP: giữ giá trị + mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Bản lưu máy chủ trả (ERR-DUP) có khớp ba giá trị vừa gửi không. */
  private matches(saved: FolioSettingDTO): boolean {
    return settingUnchanged(this.currentForm(), settingFormOf(saved));
  }
}
