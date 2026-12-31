// channel-config.component.ts — «Cấu hình Hotel Link» (screens.yaml ChannelConfigPage, settings-page; MOD-16 · F-16-01, F-16-02; bố cục và câu chữ theo bản mẫu đã chốt `features/sample/channel-config`).
// Dải trạng thái (theo cấu hình ĐÃ LƯU) kèm công tắc; bật mới hiện bốn thẻ, MỖI thẻ một form, một nút Lưu, một lệnh. Quyền: chỉ Index ⇒ ô khoá, ẩn nút ghi.
// Lưu xong nạp lại nhẹ: ô đang gõ dở (dirty) ở thẻ khác giữ nguyên, ô chưa chạm lấy giá trị máy chủ. Khoá xác thực đã lưu không bao giờ hiện lại; để trống = giữ khoá cũ.
// Khoá lạc quan (A-142): bốn lệnh Lưu gửi mốc đã nạp; lệch ⇒ hiện câu máy chủ rồi nạp bản mới vào thẻ đó. Đang nạp lại thì khoá nút Lưu (mốc cũ còn trên màn).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, firstValueFrom, map } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { copyText } from '@core/utils/clipboard.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import type { HasUnsavedChanges } from '@ui/dialogs/unsaved-changes/unsaved-changes';
import { confirmDiscard, warnBeforeUnload } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { isStaleReply, sameHotel } from '../../shared/catalog-edit-stamp.util';
import { LoadGate } from '../../shared/stable-load.util';
import type { ChannelConnectionDTO, ChannelRoomMapRowDTO } from './channel-config.model';
import { ChannelConfigService } from './channel-config.service';
import {
  CHANNEL_LIMITS, CHANNEL_MODE, ChannelBandLook, ChannelRun, NOT_MAPPED, authStateOf, bandLookOf, channelChoicesOf, connectValuesOf, dayTimeOf, defaultsValuesOf,
  dropServerErrors, finishLoad, isKeyRequired, isSaveBlocked, isSwitchLocked, isWholeOrEmpty, keepLimitOf, linkCallStep, losesPushDays, roomMapLinesOf, runOf, runSwitch, sameCodeFields, scheduleValuesOf, unmappedNamesOf,
} from './channel-config.util';
import { ChannelRoomMapTableComponent } from './parts/channel-room-map-table.component';

/** Ô số: phải là số nguyên. */
function wholeNumber(control: AbstractControl): ValidationErrors | null {
  return isWholeOrEmpty(control.value) ? null : { wholeNumber: { messageKey: 'channel-config.integerOnly' } };
}

/** Một loại phòng trên Hotel Link chỉ ghép cho MỘT loại phòng PMS (R-16-02-1): lỗi hiện ở cả hai dòng. */
function uniqueCode(control: AbstractControl): ValidationErrors | null {
  const group = control.parent as FormGroup | null;
  if (!group || !control.value || control.value === NOT_MAPPED) return null;
  const taken = Object.entries(group.controls).some(([key, other]) => key.startsWith('code_') && other !== control && other.value === control.value);
  return taken ? { duplicate: { messageKey: 'channel-config.duplicateRoom' } } : null;
}

const numberIn = (limit: { min: number; max: number }) => [Validators.required, Validators.min(limit.min), Validators.max(limit.max), wholeNumber];

type Card = 'connect' | 'rooms' | 'defaults' | 'jobs';

@Component({
  selector: 'app-channel-config',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ChannelRoomMapTableComponent],
  providers: [ChannelConfigService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-config.component.html',
  styleUrl: './channel-config.component.scss',
})
export class ChannelConfigComponent extends BaseMainModuleComponent<ChannelConnectionDTO, ChannelConfigService> implements OnInit, HasUnsavedChanges {
  override moduleName = 'ChannelConfig';   // = id RoleController (Index / Edit)
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'channel-config';
  override isStaticData = true;
  override isAutoHeightTable = false;
  override columnConfigs: TableColumnConfig[] = [];

  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly stopUnloadWarning = warnBeforeUnload(this);

  readonly activeForm = this.fb.group({ isActive: [false] });
  readonly connectForm = this.fb.group({
    propertyCode: ['', [Validators.required, Validators.maxLength(CHANNEL_LIMITS.propertyCode)]],
    authKey: ['', [Validators.maxLength(CHANNEL_LIMITS.authKey)]],   // bắt buộc hay không đặt ở `apply`
    mode: [CHANNEL_MODE.Test as number, [Validators.required]],
  });
  readonly defaultsForm = this.fb.group({
    bookingStatusId: [null as number | null, [Validators.required]],
    partnerId: [null as number | null, [Validators.required]],
    paymentId: [null as number | null, [Validators.required]],
  });
  readonly jobsForm = this.fb.group({
    pushEnabled: [false],
    pushIntervalMinutes: [null as number | null, numberIn(CHANNEL_LIMITS.pushIntervalMinutes)],
    pushDays: [null as number | null, numberIn(CHANNEL_LIMITS.pushDays)],
    pullEnabled: [false],
    pullIntervalMinutes: [null as number | null, numberIn(CHANNEL_LIMITS.pullIntervalMinutes)],
    pullLookbackDays: [null as number | null, numberIn(CHANNEL_LIMITS.pullLookbackDays)],
  });
  readonly activeOptions = this.appCommon.getAllControlOptions(this.activeForm, this.modulePrefix);
  connectOptions = this.appCommon.getAllControlOptions(this.connectForm, this.modulePrefix);
  readonly defaultOptions = this.appCommon.getAllControlOptions(this.defaultsForm, this.modulePrefix);
  readonly jobOptions = this.appCommon.getAllControlOptions(this.jobsForm, this.modulePrefix);

  /** Bảng ghép: ô `code_<mã loại phòng>` / `keep_<mã loại phòng>`, thêm bớt theo danh sách loại phòng (giữ nguyên ô đã có khi nạp lại). */
  readonly mapForm = new FormGroup<Record<string, FormControl>>({});
  mapOptions: Record<string, ControlOptions> = {};
  roomRows: ChannelRoomMapRowDTO[] = [];
  channelChoices: { id: string; name: string }[] = [];
  modes: { id: number; name: string }[] = [];

  /** Bản đọc gần nhất; null = chưa nạp được. */
  dto: ChannelConnectionDTO | null = null;
  loadFailed = false;
  readonly gate = new LoadGate(() => this.cdr.markForCheck());
  reloading = false;
  /** Thẻ đang gửi lệnh Lưu. */
  saving: Card | null = null;
  switching = false;
  testing = false;
  fetching = false;

  private destroyed = false;
  /** Đơn vị (khách sạn) của bản đang hiện; lượt gửi của khách sạn cũ bị bỏ khi `hotelTurn` đổi. */
  private loadedDepartment = 0;
  private hotelTurn = 0;
  /** «Tải lại» đã đồng ý bỏ thay đổi: bản nạp kế tiếp đè mọi ô. */
  private discardTyped = false;
  private loadRequest: Subscription | null = null;
  private confirmRef: MatDialogRef<ConfirmationDialogComponent> | null = null;

  constructor(injector: Injector) {
    super(injector, ChannelConfigService);
  }

  /** FAIL-CLOSED quyền (RD-75): màn đã khai ở danh mục mà hành động chưa có RoleAction ⇒ khoá giả để nút tự ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng chữ, nối công tắc và nạp trang; rời trang thì đóng hộp xác nhận và dừng hẹn giờ khung xương. */
  override ngOnInit() {
    super.ngOnInit();
    this.destroyRef.onDestroy(() => {
      this.destroyed = true;
      this.confirmRef?.close(false);
      this.gate.dispose();
    });
    this.buildTexts();
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.buildTexts());
    this.activeForm.controls.isActive.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((on) => this.toggleActive(on === true));
    this.load();
  }

  /** Lớp nền gọi sau thao tác chung — với trang này là «Tải lại». */
  override searchPage(): void { this.reload(); }

  /** Đơn vị của vai trò đổi ⇒ khách sạn khác: bỏ form, không giữ chữ cũ. Vẫn khách sạn đó ⇒ tải lại (đang sửa dở thì hỏi). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    if (sameHotel(this.loadedDepartment, this.roleContext.currentDepartment)) { this.reload(); return; }
    this.hotelTurn++;
    this.confirmRef?.close(false);
    this.dto = null;
    // Mọi ô thành «chưa sửa» ⇒ bản của khách sạn mới đè hết, kể cả khi lượt nạp đầu hỏng rồi mới thử lại.
    for (const form of [this.connectForm, this.mapForm, this.defaultsForm, this.jobsForm]) form.markAsPristine();
    this.load();
  }

  /** Đầu trang: Tải lại · Lịch sử · Trợ giúp. */
  get pageActions() {
    return [
      { label: '', icon: 'refresh', out: true, readSafe: true, tooltip: this.t('reload'), click: () => this.reload() },
      { ...this.historyPageAction, out: true },
      this.baseHelpAction,
    ];
  }

  /** Người dùng được sửa cấu hình (`ChannelConfig/Edit`). */
  get canEdit(): boolean { return this.hasRole(this.roleKey.Edit); }
  /** Chỉ xem: ô khoá, ẩn nút ghi. */
  get viewer(): boolean { return !this.canEdit; }
  /** Hotel Link đang bật theo cấu hình đã lưu. */
  get active(): boolean { return this.dto?.active === true; }
  /** Đang gửi lệnh hoặc đang nạp lại: chưa bấm Lưu được (mốc trên màn sắp đổi). */
  get busy(): boolean {
    return isSaveBlocked({ saving: this.saving !== null, switching: this.switching, reloading: this.reloading, loadFailed: this.loadFailed });
  }
  /** Mức, màu và biểu tượng của dải trạng thái. */
  get band(): ChannelBandLook { return bandLookOf(this.dto?.band ?? 'off'); }
  /** Máy chủ chưa có tài khoản Hotel Link và kênh đang tắt ⇒ không bật được (R-16-01-3). */
  get unavailable(): boolean { return !!this.dto && !this.dto.available && !this.dto.active; }
  /** Ô Chế độ đang chọn Chạy thử. */
  get isTest(): boolean { return this.connectForm.controls.mode.value === CHANNEL_MODE.Test; }
  /** Ghi chú dưới ô khoá: khoá đã lưu không đọc được, hoặc đã có khoá. */
  get keyNote(): string {
    if (this.dto?.authKeyUnreadable) return this.t('keyUnreadable');
    return this.dto?.hasAuthKey ? this.t('keySaved') : '';
  }
  /** Kết quả kiểm tra cạnh tiêu đề thẻ Kết nối; null = chưa kiểm. */
  get authState(): boolean | null {
    const { propertyCode, authKey } = this.connectForm.controls;
    return authStateOf(this.dto?.lastAuthOk, propertyCode.dirty || authKey.dirty);
  }
  /** Lần đẩy phòng trống gần nhất. */
  get pushRun(): ChannelRun | null { return runOf(this.dto?.lastPushAt, this.dto?.lastPushOk, this.dto?.lastPushMessage, this.dto?.lastPushCells); }
  /** Lần kéo đơn gần nhất. */
  get pullRun(): ChannelRun | null { return runOf(this.dto?.lastPullAt, this.dto?.lastPullOk, this.dto?.lastPullMessage, this.dto?.lastPullOrders); }
  /** Giờ nhận đơn gần nhất; chuỗi rỗng = chưa nhận đơn nào. */
  get lastOrderAt(): string { return dayTimeOf(this.dto?.lastOrderAt); }

  /** Chi tiết một lần chạy: câu của máy chủ, không có thì số ô / số đơn. */
  runText(run: ChannelRun, countKey: 'pushCells' | 'pullOrders'): string {
    return run.message ?? (run.count === null ? '' : this.t(countKey, { n: run.count }));
  }

  /** Còn ô sửa dở trên thẻ đang hiện (hợp đồng guard rời trang của lõi). */
  hasUnsavedChanges(): boolean {
    return this.canEdit && this.active && [this.connectForm, this.mapForm, this.defaultsForm, this.jobsForm].some((form) => form.dirty);
  }

  /** «Tải lại»: còn ô sửa dở thì hỏi trước khi nạp đè. */
  reload(): void {
    if (!this.hasUnsavedChanges()) { this.load(); return; }
    confirmDiscard(this.dialog, this.translate).subscribe((discard) => {
      if (!discard || this.destroyed) return;
      this.discardTyped = true;
      this.load();
    });
  }

  /** Nạp cả trang, bỏ lượt còn đang bay. Đã có nội dung thì giữ trên màn trong lúc nạp; khung xương chỉ ở lần đầu. */
  load(): void {
    this.loadRequest?.unsubscribe();
    this.loadFailed = false;
    this.reloading = true;
    this.loadedDepartment = this.roleContext.currentDepartment;
    if (!this.dto) this.gate.start();
    this.loadRequest = this.service.getConnection().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ChannelConnectionDTO>(res) : null;
        if (dto) this.apply(dto);
        else if (outcome.message) this.gSnack.warn({ title: outcome.message });
        this.loaded(!!dto);
      },
      error: () => this.loaded(false),
    });
  }

  /** Kết thúc một lượt nạp: mở lại nút và tắt khung xương. */
  private loaded(ok: boolean): void {
    ({ discardTyped: this.discardTyped, loadFailed: this.loadFailed } = finishLoad(ok));
    this.reloading = false;
    this.syncSwitch();
    this.gate.stop();
    this.cdr.markForCheck();
  }

  /** Lưu thẻ Kết nối; đổi chế độ (cả hai chiều) thì hỏi trước. */
  async saveConnect(card: HTMLElement): Promise<void> {
    const turn = this.hotelTurn;
    if (!(await this.ready(this.connectForm, card))) return;
    const next = Number(this.connectForm.controls.mode.value);
    if (next !== this.dto?.mode) {
      const ask = next === CHANNEL_MODE.Live ? 'goLive' : 'goTest';
      if (!(await firstValueFrom(this.ask(this.t(`${ask}Title`), this.t(`${ask}Message`), this.t(`${ask}Ok`))))) return;
      if (turn !== this.hotelTurn) return;
    }
    const { propertyCode, authKey, mode } = this.connectForm.getRawValue();
    await this.send('connect', this.connectForm, this.service.saveConnection({
      propertyCode: (propertyCode ?? '').trim(), authKey: authKey?.trim() || null, mode: Number(mode), expectedUpdatedDate: this.stamp,
    }), 'savedConnect', () => this.connectForm.controls.authKey.setValue(''));
  }

  /** Lưu cả bảng ghép loại phòng. */
  async saveRooms(card: HTMLElement): Promise<void> {
    const turn = this.hotelTurn;
    if (!(await this.ready(this.mapForm, card))) return;
    const values = this.mapForm.getRawValue();
    // Đang chạy thật mà bỏ ghép hoặc đổi mã: số trên kênh của mã cũ đứng yên ⇒ hỏi (R-16-02-5).
    const removed = this.dto?.mode === CHANNEL_MODE.Live ? unmappedNamesOf(this.roomRows, values) : [];
    if (removed.length && !(await firstValueFrom(this.ask(this.t('unmapTitle'), this.t('unmapMessage', { name: removed.join(', ') }), this.t('unmapOk'))))) return;
    if (turn !== this.hotelTurn) return;
    await this.send('rooms', this.mapForm, this.service.saveRoomMap({ lines: roomMapLinesOf(this.roomRows, values), expectedUpdatedDate: this.stamp }), 'savedRooms');
  }

  /** Lưu ba mặc định cho đơn từ kênh. */
  async saveDefaults(card: HTMLElement): Promise<void> {
    if (!(await this.ready(this.defaultsForm, card))) return;
    const { bookingStatusId, partnerId, paymentId } = this.defaultsForm.getRawValue();
    await this.send('defaults', this.defaultsForm, this.service.saveDefaults({
      bookingStatusId: bookingStatusId!, partnerId: partnerId!, paymentId: paymentId!, expectedUpdatedDate: this.stamp,
    }), 'savedDefaults');
  }

  /** Lưu lịch đẩy phòng trống và kéo đơn. */
  async saveJobs(card: HTMLElement): Promise<void> {
    const turn = this.hotelTurn;
    if (!(await this.ready(this.jobsForm, card))) return;
    const v = this.jobsForm.getRawValue();
    const days = Number(v.pushDays);
    if (losesPushDays(this.dto?.mode === CHANNEL_MODE.Live, this.dto?.pushDays, days)
      && !(await firstValueFrom(this.ask(this.t('fewerDaysTitle'), this.t('fewerDaysMessage', { n: days }), this.t('fewerDaysOk'))))) return;
    if (turn !== this.hotelTurn) return;
    await this.send('jobs', this.jobsForm, this.service.saveSchedule({
      pushEnabled: v.pushEnabled === true, pushIntervalMinutes: Number(v.pushIntervalMinutes), pushDays: days,
      pullEnabled: v.pullEnabled === true, pullIntervalMinutes: Number(v.pullIntervalMinutes), pullLookbackDays: Number(v.pullLookbackDays),
      expectedUpdatedDate: this.stamp,
    }), 'savedJobs');
  }

  /** Kiểm tra bằng cấu hình ĐÃ LƯU ⇒ chưa lưu hoặc đang sửa dở mã / khoá thì phải lưu trước. Được hay hỏng đều nạp lại: dải trạng thái đổi theo kết quả. */
  async testConnection(): Promise<void> {
    if (this.testing || !this.canCall()) return;
    const turn = this.hotelTurn;
    this.testing = true;
    try {
      const outcome = this.responseAdapter.mutation(await firstValueFrom(this.service.testConnection()));
      if (this.destroyed || turn !== this.hotelTurn) return;
      if (outcome.ok) this.gSnack.success({ title: this.t('connected') });
      else this.gSnack.error({ title: outcome.message || this.t('saveFailed') });
      this.load();
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo
    } finally {
      this.testing = false;
      this.cdr.markForCheck();
    }
  }

  /** Lỗi thì máy chủ giữ danh sách cũ. */
  async fetchRooms(): Promise<void> {
    if (this.fetching || !this.canCall()) return;
    const turn = this.hotelTurn;
    this.fetching = true;
    try {
      const res = await firstValueFrom(this.service.fetchRoomTypes());
      if (this.destroyed || turn !== this.hotelTurn) return;
      const outcome = this.responseAdapter.mutation(res);
      if (outcome.ok) this.gSnack.success({ title: this.t('fetched', { n: (this.responseAdapter.payload<unknown[]>(res) ?? []).length }) });
      else this.gSnack.error({ title: outcome.message || this.t('saveFailed') });
      this.load();
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo
    } finally {
      this.fetching = false;
      this.cdr.markForCheck();
    }
  }

  /** Chép địa chỉ webhook và báo kết quả. */
  async copyHook(): Promise<void> {
    if (await copyText(this.dto?.webhookUrl)) this.gSnack.success({ title: this.t('hookCopied') });
    else this.gSnack.warn({ title: this.t('hookCopyFailed') });
  }

  /** Mốc của cấu hình đã nạp, gửi nguyên chuỗi. */
  private get stamp(): string | null { return this.dto?.updatedDate ?? null; }

  /** Form hợp lệ và không có lệnh khác đang gửi; còn ô sai ⇒ hiện mọi lỗi và nhảy tới ô đầu (bộ của lõi). */
  private async ready(form: FormGroup, card: HTMLElement): Promise<boolean> {
    if (!this.canEdit || this.busy) return false;
    dropServerErrors(Object.values(form.controls));
    if (form.valid) return true;
    form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(card);
    return false;
  }

  /** Được gọi Hotel Link chưa: thẻ Kết nối hợp lệ và mã / khoá không còn sửa dở. */
  private canCall(): boolean {
    const { propertyCode, authKey } = this.connectForm.controls;
    const step = linkCallStep({
      canEdit: this.canEdit, busy: this.busy, savedCode: !!this.dto?.propertyCode, savedKey: this.dto?.hasAuthKey === true,
      editing: propertyCode.dirty || authKey.dirty,
    });
    if (step === 'saveFirst') this.gSnack.warn({ title: this.t('saveFirst') });
    return step === 'call';
  }

  /** Gửi một lệnh Lưu: được ⇒ thẻ đó hết «đang sửa» rồi nạp lại; người khác vừa đổi ⇒ nạp bản mới; từ chối khác ⇒ lỗi về đúng ô, giữ giá trị đã nhập. */
  private async send(card: Card, form: FormGroup, request: Observable<unknown>, doneKey: string, after?: () => void): Promise<void> {
    const turn = this.hotelTurn;
    this.saving = card;
    this.syncSwitch();
    try {
      const outcome = this.responseAdapter.mutation(await firstValueFrom(request));
      if (this.destroyed || turn !== this.hotelTurn) return;
      if (outcome.ok) {
        this.gSnack.success({ title: this.t(doneKey) });
        after?.();
        form.markAsPristine();
        this.load();
      } else if (isStaleReply(outcome)) {
        this.gSnack.warn({ title: outcome.message ?? '' });
        after?.();
        form.markAsPristine();
        this.load();
      } else if (placeServerFieldError(form, outcome.field, outcome.message)) {
        for (const other of sameCodeFields(form.getRawValue(), outcome.field ?? '')) placeServerFieldError(form, other, outcome.message);
      } else {
        this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
      }
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo; giữ giá trị đã nhập để bấm lại
    } finally {
      this.saving = null;
      this.syncSwitch();
      this.cdr.markForCheck();
    }
  }

  /** Một cú gạt công tắc (luật ở `runSwitch`). */
  private toggleActive(desired: boolean): void {
    const turn = this.hotelTurn;
    const gone = (): boolean => this.destroyed || turn !== this.hotelTurn;
    void runSwitch({ desired, dirty: this.hasUnsavedChanges() }, {
      confirmDiscard: async () => (await firstValueFrom(confirmDiscard(this.dialog, this.translate))) === true && !gone(),
      confirmOff: async () => (await firstValueFrom(this.ask(this.t('turnOffTitle'), this.t('turnOffMessage'), this.t('turnOffOk')))) && !gone(),
      discard: () => { if (this.dto) this.fillCards(this.dto, true); },
      send: (active) => this.sendActive(active),
      restore: () => this.restoreSwitch(),
    });
  }

  /** Gọi SetActive; hỏng thì trả công tắc về giá trị máy chủ đang giữ. */
  private async sendActive(active: boolean): Promise<void> {
    const turn = this.hotelTurn;
    this.switching = true;
    this.syncSwitch();
    let done = false;
    try {
      const outcome = this.responseAdapter.mutation(await firstValueFrom(this.service.setActive(active)));
      if (this.destroyed || turn !== this.hotelTurn) return;
      done = outcome.ok;
      if (done) {
        this.gSnack.success({ title: this.t(active ? 'turnedOn' : 'turnedOff') });
        this.load();
      } else this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo
    } finally {
      this.switching = false;
      if (!done) this.restoreSwitch();
      this.syncSwitch();
      this.cdr.markForCheck();
    }
  }

  /** Trả công tắc về giá trị máy chủ đang giữ. */
  private restoreSwitch(): void {
    this.activeForm.controls.isActive.setValue(this.active, { emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Khoá / mở công tắc theo `isSwitchLocked`. */
  private syncSwitch(): void {
    const locked = isSwitchLocked({
      canEdit: this.canEdit, unavailable: this.unavailable, saving: this.saving !== null, switching: this.switching, loadFailed: this.loadFailed,
    });
    if (locked) this.activeForm.disable({ emitEvent: false });
    else this.activeForm.enable({ emitEvent: false });
  }

  /** Mở hộp xác nhận; true chỉ khi người dùng đồng ý. */
  private ask(title: string, message: string, okLabel: string): Observable<boolean> {
    const data: ConfirmationDialogData = { title, message, okLabel, variant: 'warn' };
    this.confirmRef = this.dialog.open(ConfirmationDialogComponent, { data, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return this.confirmRef.afterClosed().pipe(map((ok) => ok === true));
  }

  /** Đổ một bản đọc vào màn. Ô đang gõ dở (dirty) giữ nguyên, trừ khi người dùng vừa đồng ý bỏ thay đổi hoặc khách sạn đã đổi. */
  private apply(dto: ChannelConnectionDTO): void {
    this.dto = dto;
    this.activeForm.controls.isActive.reset(dto.active, { emitEvent: false });
    this.fillCards(dto, this.discardTyped);
    this.channelChoices = channelChoicesOf(dto, this.t('notMapped'));

    const forms: FormGroup[] = [this.connectForm, this.mapForm, this.defaultsForm, this.jobsForm];
    for (const form of forms) {
      // Chỉ gọi khi đổi trạng thái: `enable()` chạy lại bộ kiểm và xoá lỗi máy chủ đang hiện.
      if (!this.canEdit) form.disable({ emitEvent: false });
      else if (form.disabled) form.enable({ emitEvent: false });
    }
  }

  /** Đổ giá trị của bốn thẻ; `discard` = đè cả ô đang gõ dở (kể cả ô khoá). */
  private fillCards(dto: ChannelConnectionDTO, discard: boolean): void {
    const key = this.connectForm.controls.authKey;
    key.setValidators(isKeyRequired(dto) ? [Validators.required, Validators.maxLength(CHANNEL_LIMITS.authKey)] : [Validators.maxLength(CHANNEL_LIMITS.authKey)]);
    this.fill(this.connectForm, connectValuesOf(dto), discard);
    this.connectOptions = this.appCommon.getAllControlOptions(this.connectForm, this.modulePrefix);
    this.fill(this.defaultsForm, defaultsValuesOf(dto), discard);
    this.fill(this.jobsForm, scheduleValuesOf(dto), discard);
    this.fillRoomMap(dto, discard);
  }

  /** Đổ giá trị máy chủ vào các ô chưa sửa (hoặc mọi ô khi bỏ thay đổi). */
  private fill(form: FormGroup, values: Record<string, unknown>, discard: boolean): void {
    for (const [name, value] of Object.entries(values)) {
      const control = form.controls[name];
      if (discard || control.pristine) control.reset(value, { emitEvent: false });
    }
  }

  /** Thêm / bớt ô của bảng ghép theo danh sách loại phòng rồi đổ giá trị. */
  private fillRoomMap(dto: ChannelConnectionDTO, discard: boolean): void {
    const wanted = new Set<string>();
    const values: Record<string, unknown> = {};
    for (const row of dto.roomTypes) {
      const code = `code_${row.roomTypeId}`;
      const keep = `keep_${row.roomTypeId}`;
      wanted.add(code).add(keep);
      values[code] = row.channelRoomCode || NOT_MAPPED;
      values[keep] = row.reserveRooms;
      if (!this.mapForm.controls[code]) {
        const control = new FormControl(NOT_MAPPED, [uniqueCode]);
        control.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.revalidateCodes(control); this.syncKeep(row.roomTypeId); });
        this.mapForm.addControl(code, control, { emitEvent: false });
      }
      if (!this.mapForm.controls[keep]) this.mapForm.addControl(keep, new FormControl(null), { emitEvent: false });
    }
    for (const name of Object.keys(this.mapForm.controls)) if (!wanted.has(name)) (this.mapForm as FormGroup).removeControl(name, { emitEvent: false });
    this.fill(this.mapForm, values, discard);
    this.roomRows = dto.roomTypes;
    // Sau khi mọi ô đã có giá trị mới: kiểm lại trùng mã và trần «giữ lại».
    for (const row of dto.roomTypes) {
      const code = this.mapForm.controls[`code_${row.roomTypeId}`];
      if (code.pristine) code.updateValueAndValidity({ emitEvent: false });
      this.syncKeep(row.roomTypeId);
    }

    const fresh = this.appCommon.getAllControlOptions(this.mapForm, '');
    const options: Record<string, ControlOptions> = {};
    for (const name of Object.keys(fresh)) {
      options[name] = this.mapOptions[name] ?? fresh[name];
      options[name].label = '';
    }
    this.mapOptions = options;
  }

  /** Ô «Giữ lại» chỉ bị kiểm khi dòng đang ghép (`keepLimitOf`). */
  private syncKeep(roomTypeId: number): void {
    const keep = this.mapForm.controls[`keep_${roomTypeId}`];
    const row = this.roomRows.find((r) => r.roomTypeId === roomTypeId);
    if (!keep || !row) return;
    const limit = keepLimitOf(this.mapForm.controls[`code_${roomTypeId}`]?.value, row.roomCount);
    keep.setValidators(limit ? numberIn(limit) : null);
    if (!limit || !keep.errors?.['server']) keep.updateValueAndValidity({ emitEvent: false });
  }

  /** Đổi một ô chọn ⇒ kiểm lại các ô chọn khác (lỗi trùng nằm ở cả hai dòng). */
  private revalidateCodes(changed: FormControl): void {
    for (const [name, control] of Object.entries(this.mapForm.controls)) {
      if (!name.startsWith('code_') || control === changed) continue;
      control.updateValueAndValidity({ emitEvent: false });
      control.markAsTouched();
    }
  }

  /** Chữ dựng bằng `instant`: dựng lại khi đổi ngôn ngữ. */
  private buildTexts(): void {
    this.modes = [CHANNEL_MODE.Test, CHANNEL_MODE.Live].map((id) => ({ id, name: this.t(`modes.${id}`) }));
    if (this.dto) this.channelChoices = channelChoicesOf(this.dto, this.t('notMapped'));
  }

  /** Dịch một khoá i18n của trang. */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
