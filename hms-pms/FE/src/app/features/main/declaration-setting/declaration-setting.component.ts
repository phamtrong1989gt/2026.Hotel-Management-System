// declaration-setting.component.ts — M1 «Hạn khai báo và thời hạn lưu» (screens.yaml DeclarationSettingPage, settings-page; MOD-07 · F-07-05, module #36). Gen bởi fe-developer.
// Hai thẻ: (1) bảy tham số, ba nhóm, MỘT nút Lưu (UI-07-05-2); (2) ba số khách theo loại chỉ đọc (R-07-05-16 / 17). KHÔNG máy bảng (isStaticData) — kế thừa lớp nền chỉ để lấy quyền / đầu trang.
// Quyền (R-07-05-22): chỉ Index ⇒ ô khoá, ẩn «Đặt lại» / «Lưu». Trước khi Lưu đọc lại cấu hình, ô chưa chạm lấy giá trị mới (lessons #20).
// `requestId` (R-07-05-20, `SaveIntent`): sinh khi mở trang; bấm lại / gửi lại khi form còn đúng nội dung đã gửi GIỮ mã (lần đầu đã ghi ⇒ máy chủ trả kết quả cũ ERR-DUP, không ghi lần hai, không đè người khác);
// giữ qua tải lại trang khi máy chủ còn ở mốc lần gửi đầu (lần gửi chưa rõ kết quả nằm ở trường của trang, chép ra phiên trình duyệt). Mã mới: sau Thành công, khi đổi nội dung, hoặc khi NẠP trang / «Tải lại» thấy máy chủ khác mốc.
// ERR-DUP là Thành công (bảng «Ngoại lệ & mã lỗi»): KHÔNG đổ kết quả cũ vào form, chỉ nạp lại từ máy chủ. Đang lưu / đang nạp lại ⇒ form khoá (`inert`) để chữ gõ không mất lặng lẽ.
// Khách sạn đổi giữa chừng (A-145, khuôn notification-setting): CHỈ khi đơn vị của vai trò THẬT SỰ đổi ⇒ tải lại (sửa dở thì hỏi; đang Lưu thì đợi vòng Lưu xong); Lưu DỪNG khi bản đọc lại
// có `hotelId` khác bản đang hiện (không gộp, báo `declaration-setting.hotelChanged`). Rời trang giữa lúc Lưu, hoặc hộp «Bỏ thay đổi?» đang mở ⇒ vòng Lưu dừng sau `await`, không gửi (lessons #25).

import { Component, DestroyRef, ElementRef, HostListener, Injector, ChangeDetectionStrategy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormGroup, ValidatorFn, Validators } from '@angular/forms';
import { Observable, Subscription, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { fMoney } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import { UNSAVED_CHANGES_DIALOG_ID, confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import {
  DECLARATION_SETTING_RANGES, DeclarationSettingDTO, DeclarationSettingGuestKindCountsDTO, DeclarationSettingSaveResultDTO,
} from './declaration-setting.model';
import { DeclarationSettingService } from './declaration-setting.service';
import {
  DECLARATION_SETTING_KEYS, DeclarationFormatChoice, DeclarationSettingKey, SaveIntent, buildPayload, canSave, fingerprintOf, formValuesOf, formatChoicesOf,
  isChanged, isPairInvalid, isSameHotel, mergeUntouched, serverMarkOf,
} from './declaration-setting.util';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';

/** Giờ «H:mm» / «HH:mm» 00:00…23:59 (R-07-05-4) — cùng luật máy chủ. */
const TIME_PATTERN = /^([01]?\d|2[0-3]):[0-5]\d$/;
/** Khoá phiên trình duyệt của lần Lưu chưa rõ kết quả (nối thêm đường dẫn vai trò = khách sạn đang mở). */
const PENDING_KEY = 'declaration-setting:pending:';

/** Validator của một ô số nguyên bắt buộc trong miền của máy chủ, câu nêu khoảng hợp lệ. */
function integerRange(key: keyof typeof DECLARATION_SETTING_RANGES, messageKey: string): ValidatorFn[] {
  const { min, max } = DECLARATION_SETTING_RANGES[key];
  return [Validators.required, rangeWithMessage(min, max, messageKey), patternWithMessage(/^-?\d+$/, messageKey)];
}

/** Cặp giờ (R-07-05-9): lỗi hiện dưới ô «Giờ hạn sáng hôm sau». */
function nextDayBeforeCutoff(control: AbstractControl) {
  const cutoff = control.parent?.get('domesticCutoffTime')?.value;
  return isPairInvalid(cutoff, control.value) ? { nextDayOrder: { messageKey: 'declaration-setting.nextDayNotBeforeCutoff' } } : null;
}

@Component({
  selector: 'app-declaration-setting',
  templateUrl: './declaration-setting.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [DeclarationSettingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationSettingComponent extends BaseMainModuleComponent<DeclarationSettingDTO, DeclarationSettingService> implements OnInit {
  override moduleName = 'DeclarationSetting';   // = id RoleController (Index / Edit) và tên đối tượng nhật ký (nút Lịch sử)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'declaration-setting';
  override isStaticData = true;
  override isAutoHeightTable = false;
  override columnConfigs: TableColumnConfig[] = [];

  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hostElement = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly form: FormGroup = this.fb.group({
    domesticCutoffTime: [null, [Validators.required, patternWithMessage(TIME_PATTERN, 'declaration-setting.timeInvalid')]],
    domesticNextDayDeadlineTime: [null, [Validators.required, patternWithMessage(TIME_PATTERN, 'declaration-setting.timeInvalid'), nextDayBeforeCutoff]],
    foreignDeadlineHours: [null, integerRange('foreignDeadlineHours', 'declaration-setting.foreignHoursRange')],
    exportFileRetentionHours: [null, integerRange('exportFileRetentionHours', 'declaration-setting.retentionHoursRange')],
    recordRetentionYears: [null, integerRange('recordRetentionYears', 'declaration-setting.retentionYearsRange')],
    noIdAgeThreshold: [null, integerRange('noIdAgeThreshold', 'declaration-setting.ageThresholdRange')],
    formatCode: [null],
  });
  readonly controlOptions: { [key: string]: ControlOptions } = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);

  /** Cấu hình đang hiện (bản đọc gần nhất của máy chủ); null = chưa nạp được. */
  dto: DeclarationSettingDTO | null = null;
  loading = true;
  settingFailed = false;
  saving = false;
  formatChoices: DeclarationFormatChoice[] = [];
  /** Ghi chú dưới từng ô (câu tác động + giá trị mặc định — UI-07-05-3). */
  notes: Partial<Record<DeclarationSettingKey, string>> = {};

  counts: DeclarationSettingGuestKindCountsDTO | null = null;
  countsLoading = false;
  countsFailed = false;

  /** Giá trị form của bản đã lưu — mốc «đã đổi» và mốc gộp ô chưa chạm. */
  private saved: ReturnType<typeof formValuesOf> | null = null;
  /** `requestId` theo ý định của khách sạn đang mở (dựng ở `ngOnInit`, khi đã biết đường dẫn vai trò). */
  private intent!: SaveIntent;
  /** Trang đã bị huỷ: mọi đoạn chạy tiếp sau `await` phải dừng. */
  private destroyed = false;
  /** Cần tải lại sau khi vòng Lưu kết thúc (khách sạn đổi lúc đang Lưu, hoặc bản đọc lại thuộc khách sạn khác). */
  private contextStale = false;
  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;
  /** Lượt nạp cấu hình gần nhất (huỷ trước khi nạp lượt mới — bản của khách sạn cũ về muộn không đè bản mới). */
  private loadRequest: Subscription | null = null;

  constructor(injector: Injector) {
    super(injector, DeclarationSettingService);
  }

  /** FAIL-CLOSED quyền (RD-75): màn đã khai ở danh mục mà hành động chưa có RoleAction ⇒ khoá giả để nút tự ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Khởi tạo của lớp nền, gắn hậu tố đơn vị, nối kiểm chéo hai giờ rồi nạp hai thẻ. */
  override ngOnInit() {
    super.ngOnInit();
    this.controlOptions['foreignDeadlineHours'].suffixText = this.t('unitHours');
    this.controlOptions['exportFileRetentionHours'].suffixText = this.t('unitHours');
    this.controlOptions['recordRetentionYears'].suffixText = this.t('unitYears');
    this.controlOptions['noIdAgeThreshold'].suffixText = this.t('unitAge');
    this.form.get('domesticCutoffTime')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.form.get('domesticNextDayDeadlineTime')!.updateValueAndValidity());
    this.intent = new SaveIntent(appSessionStorage, PENDING_KEY + this.roleContext.currentRoleCodePath);
    this.watchDestroy();
    this.loadSetting();
    this.loadCounts();
  }

  /** Lớp nền gọi sau thao tác chung — với trang này là «Tải lại». */
  override searchPage(): void { this.reload(); }

  /**
   * Làm mới tài khoản / quyền (`account`): CHỈ khi đơn vị của vai trò THẬT SỰ đổi (= khách sạn khác, `sameHotel`) mới tải lại (đang sửa dở thì hỏi); đang Lưu thì để vòng Lưu kết thúc rồi mới tải.
   * Cùng đơn vị ⇒ không làm gì. Đổi VAI TRÒ không đi đường này (lõi nạp lại cả trang). Tham số: `change` sự kiện ngữ cảnh của lõi.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (sameHotel(this.loadedDepartment, department)) return;
    this.loadedDepartment = department;
    if (this.saving) this.contextStale = true;
    else this.reload();
  }

  /** Đầu trang: Tải lại · Lịch sử (nhật ký của chức năng — UI-07-05-6) · Trợ giúp. */
  get pageActions() {
    return [
      { label: '', icon: 'refresh', out: true, tooltip: this.t('reload'), click: () => this.reload(), disabled: this.loading || this.saving },
      { ...this.historyPageAction, out: true },
      this.baseHelpAction,
    ];
  }

  /** Người dùng có quyền Sửa cấu hình (điều kiện mở ô và hiện nút — R-07-05-22). */
  get canEdit(): boolean { return this.hasRole(this.roleKey.Edit); }

  /** Form đang khác bản đã lưu. */
  get changed(): boolean { return isChanged(this.form.getRawValue(), this.saved); }

  /** Đang lưu hoặc đang nạp (lại) cấu hình: form khoá vì bản nạp về sẽ đổ đè lên mọi ô. */
  get locked(): boolean { return this.saving || this.loading; }

  /**
   * Nút Lưu đang bật hay không (luật thuần `canSave` — UI-07-05-8). `valid: true`: lỗi ô KHÔNG khoá nút (dev duyệt UI/UX đợt 5, 2026-12-09) —
   * bấm khi còn ô sai thì `save()` hiện mọi lỗi và nhảy tới ô lỗi đầu; nút chỉ khoá theo trạng thái (không quyền, chưa nạp, đang lưu, chưa đổi gì).
   */
  get canSaveNow(): boolean {
    return canSave({ canEdit: this.canEdit, loaded: !!this.dto && !this.loading, valid: true, saving: this.saving, isDefault: !!this.dto?.isDefault, changed: this.changed });
  }

  /** Bộ của LÕI cho nút tự dựng: hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Dòng «Quốc tịch được coi là khách trong nước…» (R-07-05-17); chưa tải được ⇒ rỗng. */
  get domesticLine(): string {
    if (!this.counts) return '';
    const { domesticNationalityCode: code, domesticNationalityName: name } = this.counts;
    return code ? this.t('domesticNationality', { name, code }) : this.t('noDomesticNationality');
  }

  /** Số đếm có dấu chấm hàng nghìn; chưa tải ⇒ «0» (ô số luôn vẽ đủ). */
  countText(value: number | null | undefined): string { return fMoney(value ?? 0); }

  /** «Tải lại»: đang sửa dở thì hỏi bỏ thay đổi trước. */
  reload(): void {
    if (!this.hasUnsaved) { this.reloadAll(); return; }
    this.askDiscard().subscribe((ok) => { if (ok && !this.destroyed) this.reloadAll(); });
  }

  /** «Đặt lại»: đưa mọi ô về giá trị đã lưu (UI-07-05-1). */
  reset(): void {
    if (!this.saved) return;
    this.form.reset(this.saved);
    this.form.get('domesticNextDayDeadlineTime')!.updateValueAndValidity();
  }

  /** Nạp cấu hình (thẻ 1), bỏ lượt nạp còn đang bay (bản cũ — có thể của khách sạn cũ — về muộn không đè bản mới). Lỗi ⇒ g-error-state «Thử lại». */
  loadSetting(): void {
    this.loadRequest?.unsubscribe();
    this.loading = true;
    this.settingFailed = false;
    this.loadRequest = this.service.getSetting().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const m = this.responseAdapter.mutation(res);
        const dto = m.ok ? this.responseAdapter.payload<DeclarationSettingDTO>(res) : null;
        if (dto) this.apply(dto);
        else {
          this.settingFailed = true;
          if (m.message) this.gSnack.warn({ title: m.message });
        }
        this.loading = false;
      },
      error: () => { this.loading = false; this.settingFailed = true; },
    });
  }

  /** Nạp ba số khách (thẻ 2): tải lại giữ số cũ, lỗi giữ ô và hiện «Thử lại». */
  loadCounts(): void {
    this.countsLoading = true;
    this.countsFailed = false;
    this.service.getGuestKindCounts().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const counts = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationSettingGuestKindCountsDTO>(res) : null;
        if (counts) this.counts = counts;
        else this.countsFailed = true;
        this.countsLoading = false;
      },
      error: () => { this.countsLoading = false; this.countsFailed = true; },
    });
  }

  /**
   * Lưu: đọc lại cấu hình ⇒ (đúng khách sạn?) gộp ô chưa chạm ⇒ kiểm lại ⇒ gửi với `requestId` của ý định ⇒ nạp lại. Lỗi giữ nguyên giá trị đã nhập.
   * Dừng, KHÔNG gửi: trang đã huỷ, bản đọc lại thuộc khách sạn khác bản đang hiện (A-145), hoặc hộp «Bỏ thay đổi?» đang mở (người dùng chưa quyết — lessons #25).
   */
  async save(): Promise<void> {
    if (!this.canSaveNow) {
      if (this.canEdit) this.form.markAllAsTouched();
      return;
    }
    if (!this.form.valid) { await this.revealErrors(); return; }
    const hotelId = this.dto?.hotelId;   // khách sạn của những ô người dùng đang sửa — lượt đọc lại phải đúng khách sạn này
    this.saving = true;
    try {
      const held = fingerprintOf(this.form.getRawValue());   // nội dung người dùng đang cầm, TRƯỚC khi gộp — quyết «gửi lại» hay «thao tác khác»
      const serverMark = await this.mergeLatest(hotelId);
      if (serverMark === null) return;
      // Đang hỏi «bỏ thay đổi?» khi rời trang / tải lại (trang chưa bị huỷ): người dùng chưa quyết nên KHÔNG ghi; chọn «ở lại» thì bấm Lưu lại.
      if (this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID)) return;
      const values = this.form.getRawValue();
      const requestId = this.intent.next(held, fingerprintOf(values), serverMark);
      const res = await firstValueFrom(this.service.saveSetting(buildPayload(values, requestId)));
      if (this.destroyed) return;
      const outcome = this.responseAdapter.mutation(res);
      if (!outcome.ok) {
        if (!placeServerFieldError(this.form, outcome.field, outcome.message)) this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
        return;
      }
      this.intent.finish();
      this.gSnack.success({ title: this.t('saved') });
      const result = this.responseAdapter.payload<DeclarationSettingSaveResultDTO>(res);
      if (result?.item && !result.isDuplicate) this.apply(result.item);   // ERR-DUP trả kết quả CŨ: có thể đã bị người khác đổi ⇒ chỉ tin bản nạp lại
      this.loadSetting();
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo; giữ giá trị đã nhập và `requestId` đang chờ để bấm lại không ghi trùng
    } finally {
      this.saving = false;
      if (this.contextStale && !this.destroyed) {   // khách sạn đổi trong lúc Lưu / bản đọc lại thuộc khách sạn khác ⇒ tải lại đúng MỘT lần sau vòng Lưu (sửa dở thì hỏi)
        this.contextStale = false;
        this.reload();
      }
    }
  }

  /** Rời trang khi còn sửa dở: hỏi bỏ thay đổi (route `canDeactivate`). */
  canLeave(): boolean | Observable<boolean> {
    return this.hasUnsaved ? this.askDiscard() : true;
  }

  /** Đóng / tải lại tab trình duyệt khi còn sửa dở: trình duyệt hỏi. */
  @HostListener('window:beforeunload', ['$event'])
  onBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.hasUnsaved) event.preventDefault();
  }

  /** Còn sửa dở của người được sửa (điều kiện hỏi trước khi tải lại / rời trang). */
  private get hasUnsaved(): boolean { return this.canEdit && this.changed; }

  /** Nạp lại cả hai thẻ. */
  private reloadAll(): void {
    this.loadSetting();
    this.loadCounts();
  }

  /** Đổ một bản cấu hình vào form: mốc so, ô chọn, ghi chú; không có quyền Sửa ⇒ khoá ô. Đây là chỗ DUY NHẤT so mốc: nạp thấy máy chủ khác mốc lần gửi đầu ⇒ bỏ lần Lưu đang chờ. */
  private apply(dto: DeclarationSettingDTO): void {
    this.intent.observe(serverMarkOf(dto));
    this.dto = dto;
    this.saved = formValuesOf(dto);
    this.formatChoices = formatChoicesOf(dto.formatOptions);
    this.buildNotes(dto);
    this.form.reset(this.saved);
    if (this.canEdit) this.form.enable({ emitEvent: false });
    else this.form.disable({ emitEvent: false });
    this.form.get('domesticNextDayDeadlineTime')!.updateValueAndValidity();
  }

  /** Dựng ghi chú dưới từng ô: câu tác động + giá trị mặc định của máy chủ. */
  private buildNotes(dto: DeclarationSettingDTO): void {
    const defaults = formValuesOf(dto.defaults);
    for (const key of DECLARATION_SETTING_KEYS) {
      const value = key === 'formatCode' ? formatChoicesOf(dto.formatOptions).find((c) => c.id === defaults.formatCode)?.name : defaults[key];
      this.notes[key] = this.t(`note.${key}`, { value });
    }
  }

  /** Đọc lại cấu hình mới nhất và gộp vào ô chưa chạm; trả mốc máy chủ vừa đọc. null = KHÔNG gửi: trang đã huỷ, không đọc được, bản đọc thuộc khách sạn khác `hotelId` (không gộp, sẽ tải lại), hoặc bản gộp không còn hợp lệ (hiện lỗi dưới ô). */
  private async mergeLatest(hotelId: number | undefined): Promise<string | null> {
    const res = await firstValueFrom(this.service.getSetting());
    if (this.destroyed) return null;
    const m = this.responseAdapter.mutation(res);
    const fresh = m.ok ? this.responseAdapter.payload<DeclarationSettingDTO>(res) : null;
    if (!fresh || !this.saved) {
      this.gSnack.warn({ title: m.message || this.t('saveFailed') });
      return null;
    }
    if (!isSameHotel(hotelId, fresh.hotelId)) {   // khách sạn đổi giữa chừng: KHÔNG gộp bản của khách sạn khác vào ô đang sửa, KHÔNG gửi; tải lại sau vòng Lưu
      this.contextStale = true;
      this.gSnack.warn({ title: this.t('hotelChanged') });
      return null;
    }
    const latest = formValuesOf(fresh);
    this.form.patchValue(mergeUntouched(this.form.getRawValue(), this.saved, latest));
    this.dto = fresh;
    this.saved = latest;
    this.form.get('domesticNextDayDeadlineTime')!.updateValueAndValidity();
    if (this.form.valid) return serverMarkOf(fresh);
    this.form.markAllAsTouched();
    return null;
  }

  /** Hộp hỏi bỏ thay đổi chưa lưu; true khi người dùng đồng ý bỏ. */
  private askDiscard(): Observable<boolean> {
    // Hộp «Bỏ thay đổi?» của LÕI (mã UNSAVED_CHANGES_DIALOG_ID — `save()` nhận ra hộp đang mở; lượt hỏi trùng dùng chung một hộp), chữ của trang này.
    return confirmDiscard(this.dialog, this.translate, { title: this.t('discardTitle'), message: this.t('discardMessage'), okLabel: this.t('discardOk') });
  }

  /** Rời trang giữa lúc đang Lưu: đánh dấu đã huỷ để vòng Lưu dừng sau `await` (không gửi, không báo, không đổ bản ghi lên trang đã đóng). */
  private watchDestroy(): void {
    this.destroyRef.onDestroy(() => { this.destroyed = true; });
  }

  /** Dịch một khoá i18n của trang này (tự nối `modulePrefix`). */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
