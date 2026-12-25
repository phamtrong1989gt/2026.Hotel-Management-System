// notification-setting.component.ts — M1 «Tham số gửi thông báo» (screens.yaml NotificationSettingPage, settings-page; MOD-14 · F-14-03, module #44). Gen bởi fe-developer.
// MỘT thẻ, chín ô bốn nhóm, MỘT nút «Lưu tham số» (UI-14-03-4). KHÔNG máy bảng (isStaticData) — kế thừa lớp nền chỉ để lấy quyền / đầu trang.
// Quyền (R-14-03-34): chỉ Index ⇒ ô khoá, ẩn nút Lưu. Trước khi Lưu đọc lại tham số, ô chưa chạm lấy giá trị mới (lessons #20).
// Cảnh báo (R-14-03-25 / 26, M5): máy chủ trả CONFIRM_REQUIRED ⇒ hộp xác nhận gộp mọi cảnh báo; đồng ý ⇒ gửi lại kèm cờ (cờ chỉ gắn khi bản gửi và mốc máy chủ chưa đổi); từ chối ⇒ không ghi, giữ giá trị đã nhập.
// Rời trang còn sửa dở: guard + beforeunload của lõi. Đang lưu / đang nạp lại ⇒ form khoá (`inert`). Rời trang giữa lúc Lưu ⇒ vòng Lưu dừng, hộp xác nhận đóng.
// Khách sạn đổi giữa chừng (làm mới tài khoản): tải lại, đang sửa dở thì hỏi; Lưu DỪNG khi bản đọc lại thuộc khách sạn khác bản đang hiện (A-83).

import { Component, DestroyRef, ElementRef, Injector, ChangeDetectionStrategy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, ValidatorFn } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, firstValueFrom, map } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import type { HasUnsavedChanges } from '@ui/dialogs/unsaved-changes/unsaved-changes';
import { UNSAVED_CHANGES_DIALOG_ID, confirmDiscard, warnBeforeUnload } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import {
  NOTIFICATION_SETTING_RANGES, NOTIFICATION_SETTING_RETRY_WINDOW_EXCEEDED, NotificationSettingDTO, NotificationSettingFormValues, NotificationSettingSaveResultDTO,
  NotificationSettingWarningDTO,
} from './notification-setting.model';
import { NotificationSettingService } from './notification-setting.service';
import {
  NOTIFICATION_SETTING_NUMBER_KEYS, NOTIFICATION_SETTING_RETRY_WINDOW_KEYS, NotificationSettingConfirmation, NotificationSettingKey, NotificationSettingNumberKey, buildPayload, canSave, confirmMessageOf,
  confirmedCodesFor, fingerprintOf, formValuesOf, isChanged, isRetryWindowExceeded, isSameHotel, mergeUntouched, serverMarkOf, valueErrorOf, warningsToConfirm,
} from './notification-setting.util';

@Component({
  selector: 'app-notification-setting',
  templateUrl: './notification-setting.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [NotificationSettingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationSettingComponent extends BaseMainModuleComponent<NotificationSettingDTO, NotificationSettingService> implements OnInit, HasUnsavedChanges {
  override moduleName = 'NotificationSetting';   // = id RoleController (Index / Edit) và tên đối tượng nhật ký (nút Lịch sử)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'notification-setting';
  override isStaticData = true;
  override isAutoHeightTable = false;
  override columnConfigs: TableColumnConfig[] = [];

  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hostElement = inject<ElementRef<HTMLElement>>(ElementRef);
  /** Đóng / tải lại tab khi còn sửa dở: trình duyệt hỏi. */
  private readonly stopUnloadWarning = warnBeforeUnload(this);

  readonly form: FormGroup = this.fb.group({
    groupThreshold: [null, this.valueValidator('groupThreshold')],
    retryCount: [null, this.valueValidator('retryCount')],
    retryIntervalMinutes: [null, this.valueValidator('retryIntervalMinutes')],
    retryWindowHours: [null, this.valueValidator('retryWindowHours')],
    batchWaitRetryCount: [null, this.valueValidator('batchWaitRetryCount')],
    batchWaitMinutes: [null, this.valueValidator('batchWaitMinutes')],
    scanIntervalMinutes: [null, this.valueValidator('scanIntervalMinutes')],
    addressRetentionDays: [null, this.valueValidator('addressRetentionDays')],
    sendChannelOrderNotices: [false],
  });
  readonly controlOptions: { [key: string]: ControlOptions } = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);

  /** Tham số đang hiện (bản đọc gần nhất của máy chủ); null = chưa nạp được. */
  dto: NotificationSettingDTO | null = null;
  loading = true;
  loadFailed = false;
  saving = false;
  /** Ghi chú dưới từng ô (khoảng giá trị + mặc định). */
  notes: Partial<Record<NotificationSettingKey, string>> = {};

  /** Giá trị form của bản đã lưu — mốc «đã đổi» và mốc gộp ô chưa chạm. */
  private saved: NotificationSettingFormValues | null = null;
  /** Trang đã bị huỷ: mọi đoạn chạy tiếp sau `await` phải dừng. */
  private destroyed = false;
  /** Cần tải lại sau khi vòng Lưu kết thúc (ngữ cảnh đổi lúc đang Lưu, hoặc bản đọc lại thuộc khách sạn khác). */
  private contextStale = false;
  /** Hộp xác nhận cảnh báo đang mở (đóng khi rời trang). */
  private confirmRef: MatDialogRef<ConfirmationDialogComponent> | null = null;
  /** Lượt nạp tham số gần nhất (huỷ trước khi nạp lượt mới). */
  private loadRequest: Subscription | null = null;

  constructor(injector: Injector) {
    super(injector, NotificationSettingService);
  }

  /** FAIL-CLOSED quyền (RD-75): màn đã khai ở danh mục mà hành động chưa có RoleAction ⇒ khoá giả để nút tự ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Khởi tạo của lớp nền rồi nạp tham số. */
  override ngOnInit() {
    super.ngOnInit();
    this.watchDestroy();
    this.watchRetryWindow();
    this.load();
  }

  /** Lớp nền gọi sau thao tác chung — với trang này là «Tải lại». */
  override searchPage(): void { this.reload(); }

  /**
   * Làm mới tài khoản / quyền (`account`): đơn vị của vai trò có thể đã trỏ khách sạn khác ⇒ tải lại (đang sửa dở thì hỏi); đang Lưu thì để vòng Lưu kết thúc rồi mới tải.
   * Đổi VAI TRÒ không đi đường này (lõi nạp lại cả trang). Ngữ cảnh đổi kiểu khác: không làm gì.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    if (this.saving) this.contextStale = true;
    else this.reload();
  }

  /** Đầu trang: Tải lại · Lịch sử (nhật ký của chức năng) · Trợ giúp. */
  get pageActions() {
    return [
      { label: '', icon: 'refresh', out: true, tooltip: this.t('reload'), click: () => this.reload(), disabled: this.loading || this.saving },
      { ...this.historyPageAction, out: true },
      this.baseHelpAction,
    ];
  }

  /** Tiêu đề trang kèm tên khách sạn đang mở. */
  get pageTitle(): string { return this.dto ? `${this.t('title')} · ${this.dto.hotelName}` : ''; }

  /** Người dùng có quyền sửa tham số (R-14-03-34). */
  get canEdit(): boolean { return this.hasRole(this.roleKey.Edit); }

  /** Form đang khác bản đã lưu. */
  get changed(): boolean { return isChanged(this.form.getRawValue(), this.saved); }

  /** Đang lưu hoặc đang nạp (lại): form khoá vì bản nạp về sẽ đổ đè lên mọi ô. */
  get locked(): boolean { return this.saving || this.loading; }

  /**
   * Nút «Lưu tham số» đang bật hay không (luật thuần `canSave`). `valid: true`: lỗi ô KHÔNG khoá nút (dev duyệt UI/UX đợt 5, 2026-12-09) — bấm khi còn ô sai thì `save()`
   * hiện mọi lỗi và nhảy tới ô lỗi đầu; kiểm chéo thử lại cũng là lỗi của bốn ô (validator từng ô) nên KHÔNG khoá nút (dev 2026-12-24); không quyền, đang lưu, chưa đổi gì vẫn khoá.
   */
  get canSaveNow(): boolean {
    return canSave({
      canEdit: this.canEdit, loaded: !!this.dto && !this.loading, valid: true, saving: this.saving,
      isDefault: !!this.dto?.isDefault, changed: this.changed, dirty: this.form.dirty,
    });
  }

  /** Bộ của LÕI cho nút tự dựng: hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Còn sửa dở mà người dùng lưu được (hợp đồng guard rời trang của lõi). */
  hasUnsavedChanges(): boolean { return this.canEdit && this.changed; }

  /** «Tải lại»: đang sửa dở thì hỏi bỏ thay đổi trước. */
  reload(): void {
    if (!this.hasUnsavedChanges()) { this.load(); return; }
    confirmDiscard(this.dialog, this.translate).subscribe((discard) => { if (discard && !this.destroyed) this.load(); });
  }

  /** Nạp tham số, bỏ lượt nạp còn đang bay (bản cũ về muộn không đè bản mới). Lỗi ⇒ g-error-state «Thử lại». */
  load(): void {
    this.loadRequest?.unsubscribe();
    this.loading = true;
    this.loadFailed = false;
    this.loadRequest = this.service.getSetting().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<NotificationSettingDTO>(res) : null;
        if (dto) this.apply(dto);
        else {
          this.loadFailed = true;
          if (outcome.message) this.gSnack.warn({ title: outcome.message });
        }
        this.loading = false;
      },
      error: () => { this.loading = false; this.loadFailed = true; },
    });
  }

  /** Lưu: đọc lại ⇒ gộp ô chưa chạm ⇒ kiểm lại ⇒ gửi; còn cảnh báo ⇒ hỏi rồi gửi lại kèm cờ. Lỗi và từ chối giữ nguyên giá trị đã nhập. Trang bị huỷ hoặc khách sạn đổi ⇒ dừng. */
  async save(): Promise<void> {
    if (!this.canSaveNow) {
      if (this.canEdit) this.form.markAllAsTouched();
      return;
    }
    if (!this.form.valid) { await this.revealErrors(); return; }
    const hotelId = this.dto?.hotelId;   // khách sạn của những ô người dùng đang sửa — mọi lượt đọc lại phải đúng khách sạn này
    this.saving = true;
    try {
      let confirmation: NotificationSettingConfirmation | null = null;
      for (;;) {
        const serverMark = await this.mergeLatest(hotelId);
        if (serverMark === null) return;
        const values = this.form.getRawValue();
        const fingerprint = fingerprintOf(values);
        // Đang hỏi «bỏ thay đổi?» khi rời trang (trang chưa bị huỷ): người dùng chưa quyết nên KHÔNG ghi; chọn «ở lại» thì bấm Lưu lại.
        if (this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID)) return;
        const res = await firstValueFrom(this.service.saveSetting(buildPayload(values, confirmedCodesFor(confirmation, serverMark, fingerprint))));
        if (this.destroyed) return;
        const outcome = this.responseAdapter.mutation(res);
        const result = this.responseAdapter.payload<NotificationSettingSaveResultDTO>(res);
        if (outcome.ok) {
          this.gSnack.success({ title: this.t('saved') });
          if (result?.item) this.apply(result.item);
          else this.load();
          return;
        }
        const warnings = warningsToConfirm(result);
        if (warnings.length) {
          const agreed = await firstValueFrom(this.askConfirm(warnings));
          if (this.destroyed || !agreed) return;
          confirmation = { serverMark, fingerprint, codes: warnings.map((w) => w.code) };
          continue;
        }
        if (result?.resultCode === NOTIFICATION_SETTING_RETRY_WINDOW_EXCEEDED) this.placeRetryWindowServerError(outcome.message ?? this.t('retryWindowExceeded'));
        else if (!placeServerFieldError(this.form, outcome.field, outcome.message)) this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
        return;
      }
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo; giữ giá trị đã nhập để bấm lại
    } finally {
      this.saving = false;
      if (this.contextStale && !this.destroyed) {
        this.contextStale = false;
        this.reload();
      }
    }
  }

  /** Đổ một bản tham số vào form: mốc so, ghi chú; không có quyền sửa ⇒ khoá ô. */
  private apply(dto: NotificationSettingDTO): void {
    this.dto = dto;
    this.saved = formValuesOf(dto);
    this.buildNotes(dto);
    this.form.reset(this.saved);
    if (this.canEdit) this.form.enable({ emitEvent: false });
    else this.form.disable({ emitEvent: false });
  }

  /** Dựng ghi chú dưới từng ô: khoảng giá trị và giá trị mặc định của máy chủ. */
  private buildNotes(dto: NotificationSettingDTO): void {
    for (const key of NOTIFICATION_SETTING_NUMBER_KEYS) {
      const noteKey = key === 'retryCount' ? 'note.retryCount' : 'note.range';
      this.notes[key] = this.t(noteKey, { ...NOTIFICATION_SETTING_RANGES[key], value: dto.defaults[key] });
    }
    this.notes.sendChannelOrderNotices = this.t('note.sendChannelOrderNotices', { value: this.t(dto.defaults.sendChannelOrderNotices ? 'on' : 'off') });
  }

  /** Rời trang giữa lúc đang Lưu: đánh dấu đã huỷ để vòng Lưu dừng và đóng hộp xác nhận còn mở (không để hộp nổi trên trang khác). */
  private watchDestroy(): void {
    this.destroyRef.onDestroy(() => {
      this.destroyed = true;
      this.confirmRef?.close(false);
    });
  }

  /**
   * Đọc lại tham số mới nhất và gộp vào ô chưa chạm; trả mốc máy chủ vừa đọc. null = KHÔNG gửi: trang đã huỷ, không đọc được, bản đọc thuộc khách sạn khác `hotelId` (không gộp, sẽ tải lại), hoặc bản gộp không còn hợp lệ (hiện lỗi).
   */
  private async mergeLatest(hotelId: number | undefined): Promise<string | null> {
    const res = await firstValueFrom(this.service.getSetting());
    if (this.destroyed) return null;
    const outcome = this.responseAdapter.mutation(res);
    const fresh = outcome.ok ? this.responseAdapter.payload<NotificationSettingDTO>(res) : null;
    if (!fresh || !this.saved) {
      this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
      return null;
    }
    if (!isSameHotel(hotelId, fresh.hotelId)) {
      this.contextStale = true;
      this.gSnack.warn({ title: this.t('hotelChanged') });
      return null;
    }
    const latest = formValuesOf(fresh);
    this.form.patchValue(mergeUntouched(this.form.getRawValue(), this.saved, latest));
    this.dto = fresh;
    this.saved = latest;
    if (this.form.valid) return serverMarkOf(fresh);
    this.form.markAllAsTouched();
    return null;
  }

  /** Hộp xác nhận cảnh báo (M5): «Xác nhận» / «Từ chối»; true chỉ khi người dùng bấm xác nhận. */
  private askConfirm(warnings: NotificationSettingWarningDTO[]): Observable<boolean> {
    const data: ConfirmationDialogData = {
      title: this.t('confirmTitle'),
      message: confirmMessageOf(warnings),
      okLabel: this.t('confirmOk'),
      cancelLabel: this.t('confirmCancel'),
      variant: 'warn',
    };
    this.confirmRef = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return this.confirmRef.afterClosed().pipe(map((ok) => ok === true));
  }

  /**
   * Validator của một ô số: câu «để trống» / «phải là số nguyên» / «phải từ … đến …» kèm tên ô (R-14-03-22 / 23). Bốn ô của kiểm chéo thử lại (R-14-03-24) còn mang thêm câu chéo
   * khi chính ô hợp lệ mà cả nhóm vượt tuổi tối đa — đọc ba ô kia qua `control.parent` (dev 2026-12-24, review UX S5a: cả bốn ô cùng đỏ, không còn dải báo dưới thẻ).
   */
  private valueValidator(key: NotificationSettingNumberKey): ValidatorFn {
    const inRetryWindow = (NOTIFICATION_SETTING_RETRY_WINDOW_KEYS as readonly string[]).includes(key);
    return (control) => {
      const error = valueErrorOf(key, control.value);
      if (error) {
        const params = { ...NOTIFICATION_SETTING_RANGES[key], label: this.t(key) };
        return { settingValue: { messageKey: `${this.modulePrefix}.error.${error}`, params } };
      }
      if (inRetryWindow && control.parent && isRetryWindowExceeded(control.parent.getRawValue())) {
        return { settingValue: { messageKey: `${this.modulePrefix}.retryWindowExceeded` } };
      }
      return null;
    };
  }

  /** Đổi một trong bốn ô kiểm chéo ⇒ kiểm lại ba ô kia (không phát sự kiện — cùng cách các form khác của dự án) để cả nhóm đỏ / hết đỏ cùng lúc. */
  private watchRetryWindow(): void {
    for (const key of NOTIFICATION_SETTING_RETRY_WINDOW_KEYS) {
      this.form.get(key)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
        for (const other of NOTIFICATION_SETTING_RETRY_WINDOW_KEYS) if (other !== key) this.form.get(other)!.updateValueAndValidity({ emitEvent: false });
      });
    }
  }

  /** Máy chủ từ chối vì kiểm chéo thử lại (giao diện đã chặn trước, đây là lớp dự phòng): đặt câu của máy chủ lên CẢ BỐN ô thay cho dải báo riêng. */
  private placeRetryWindowServerError(message: string): void {
    for (const key of NOTIFICATION_SETTING_RETRY_WINDOW_KEYS) placeServerFieldError(this.form, key, message);
  }

  /** Dịch một khoá i18n của trang này (tự nối `modulePrefix`). */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
