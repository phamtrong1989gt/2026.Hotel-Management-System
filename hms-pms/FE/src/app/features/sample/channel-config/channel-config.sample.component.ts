// channel-config.sample.component.ts — BẢN MẪU «Cấu hình Hotel Link» (decisions A-202): bốn thẻ theo thứ tự thiết lập — Kết nối → Ghép loại phòng → Mặc định cho đơn từ kênh → Đồng bộ tự động.
// Trên cùng là MỘT dải trạng thái (theo cấu hình ĐÃ LƯU) kèm công tắc «Sử dụng Hotel Link»: BẬT mới hiện bốn thẻ; tắt thì hỏi lại (A-205). Mỗi thẻ một form, một nút Lưu (ux/kinds/settings-page). Khoá xác thực đã lưu KHÔNG hiện lại. Chỉ FE, dữ liệu giả ở `channel-config.sample-data.ts`; không gọi Hotel Link.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import type { HasUnsavedChanges } from '@ui/dialogs/unsaved-changes/unsaved-changes';
import { confirmDiscard, warnBeforeUnload } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import {
  SAMPLE_BOOKING_SOURCES, SAMPLE_CASES, SAMPLE_CHANNEL_ROOMS, SAMPLE_HOOK_URL, SAMPLE_MODE, SAMPLE_PARTNERS, SAMPLE_PAYMENTS, SAMPLE_RUNS, caseOf, sampleConfig, sampleRoomMap,
} from './channel-config.sample-data';
import type { SampleCase, SampleRoomMapRow } from './channel-config.sample-data';
import { ChannelRoomMapTableComponent } from '../../main/channel-config/parts/channel-room-map-table.component';

/** Một loại phòng trên Hotel Link chỉ ghép cho MỘT loại phòng PMS. */
function uniqueCode(control: AbstractControl): ValidationErrors | null {
  const group = control.parent as FormGroup | null;
  if (!group || !control.value || control.value === '-') return null;
  const taken = Object.entries(group.controls).some(([key, other]) => key.startsWith('code_') && other !== control && other.value === control.value);
  return taken ? { duplicate: { messageKey: 'channel-config.duplicateRoom' } } : null;
}

type SampleRun = { at: string; ok: boolean; detail: string } | null;
interface StatusBand { tone: 'ok' | 'warn' | 'error' | null; icon: string; key: string; }

@Component({
  selector: 'app-channel-config-sample',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ChannelRoomMapTableComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-config.sample.component.html',
  styleUrls: ['../../main/channel-config/channel-config.component.scss', './channel-config.sample.component.scss'],
})
export class ChannelConfigSampleComponent implements OnInit, HasUnsavedChanges {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly appCommon = inject(AppCommonService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly dialog = inject(MatDialog);
  private readonly fb = inject(FormBuilder);

  readonly cases = SAMPLE_CASES;
  state: SampleCase = 'default';

  readonly activeForm = this.fb.group({ isActive: [false] });
  readonly connectForm = this.fb.group({
    propertyCode: ['', [Validators.required, Validators.maxLength(100)]],
    // Khoá đã lưu thì để trống = giữ nguyên; chưa lưu thì bắt buộc (đặt ở `boot`).
    authKey: ['', [Validators.maxLength(200)]],
    mode: [0 as number, [Validators.required]],
  });
  readonly defaultsForm = this.fb.group({
    bookingStatusId: [null as number | null, [Validators.required]],
    partnerId: [null as number | null, [Validators.required]],
    paymentId: [null as number | null, [Validators.required]],
  });
  readonly jobsForm = this.fb.group({
    pushEnabled: [false],
    pushIntervalMinutes: [5 as number, [Validators.required, Validators.min(1), Validators.max(1440)]],
    pushDays: [365 as number, [Validators.required, Validators.min(1), Validators.max(720)]],
    pullEnabled: [false],
    pullIntervalMinutes: [1 as number, [Validators.required, Validators.min(1), Validators.max(1440)]],
    pullLookbackDays: [3 as number, [Validators.required, Validators.min(1), Validators.max(30)]],
  });
  readonly activeOptions = this.appCommon.getAllControlOptions(this.activeForm, 'channel-config');
  connectOptions = this.appCommon.getAllControlOptions(this.connectForm, 'channel-config');
  readonly defaultOptions = this.appCommon.getAllControlOptions(this.defaultsForm, 'channel-config');
  readonly jobOptions = this.appCommon.getAllControlOptions(this.jobsForm, 'channel-config');

  mapForm = new FormGroup<Record<string, FormControl>>({});
  mapOptions: Record<string, ControlOptions> = {};
  roomRows: SampleRoomMapRow[] = [];
  channelChoices: { id: string; name: string }[] = [];
  pushRun: SampleRun = null;
  pullRun: SampleRun = null;

  modes: { id: number; name: string }[] = [];
  readonly sources = SAMPLE_BOOKING_SOURCES;
  readonly partners = SAMPLE_PARTNERS;
  readonly payments = SAMPLE_PAYMENTS;

  pageActions: HeaderAction[] = [];
  /** Địa chỉ Hotel Link gọi vào để đẩy đơn (mỗi khách sạn một mã riêng trong địa chỉ). */
  readonly hookUrl = SAMPLE_HOOK_URL;
  hookLast: string | null = null;
  testing = false;
  /** Khoá xác thực đã lưu (không hiện lại). */
  keySaved = false;
  /** Kết quả kiểm tra của mã + khoá ĐANG NHẬP; null = chưa kiểm (sửa một trong hai ô là về null). */
  authOk: boolean | null = null;
  // Cấu hình ĐÃ LƯU — dải trạng thái đọc từ đây, không đọc ô đang sửa dở.
  private savedMode: number = SAMPLE_MODE.Test;
  private savedPush = false;
  private linkFailed = false;

  readonly allow = (): boolean => true;
  /** Hotel Link đang bật cho khách sạn (đã xác nhận — khác giá trị công tắc trong lúc đang hỏi tắt). */
  active = false;

  get viewer(): boolean { return this.state === 'viewer'; }
  get isTest(): boolean { return this.connectForm.controls.mode.value === SAMPLE_MODE.Test; }

  /** Mức tổng = mức đáng chú ý nhất (ux-global: một dải ở đầu màn cấu hình). */
  get band(): StatusBand {
    if (!this.active) return { tone: null, icon: 'power_settings_new', key: 'off' };
    if (!this.keySaved) return { tone: 'warn', icon: 'link_off', key: 'unset' };
    if (this.linkFailed) return { tone: 'error', icon: 'error', key: 'failed' };
    if (this.savedMode === SAMPLE_MODE.Test) return { tone: 'warn', icon: 'science', key: 'test' };
    if (!this.savedPush) return { tone: 'warn', icon: 'pause_circle', key: 'noPush' };
    return { tone: 'ok', icon: 'check_circle', key: 'ok' };
  }

  constructor() {
    warnBeforeUnload(this);
  }

  hasUnsavedChanges(): boolean {
    return !this.viewer && [this.connectForm, this.mapForm, this.defaultsForm, this.jobsForm].some((form) => form.dirty);
  }

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.activeForm.controls.isActive.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((on) => this.toggleActive(on === true));
    this.modes = [SAMPLE_MODE.Test, SAMPLE_MODE.Live].map((id) => ({ id, name: this.translate.instant(`channel-config.modes.${id}`) }));
    this.pageActions = [{ label: this.translate.instant('channel-config.reload'), icon: 'refresh', out: true, readSafe: true, click: () => this.reload() }];
    // Gõ lại mã hoặc khoá thì kết quả kiểm tra cũ không còn đúng cho giá trị đang thấy (boot / lưu đặt giá trị bằng mã ⇒ ô chưa bẩn, không tính).
    for (const control of [this.connectForm.controls.propertyCode, this.connectForm.controls.authKey]) {
      control.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
        if (!control.dirty) return;
        this.authOk = null;
        this.cdr.markForCheck();
      });
    }
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      this.state = caseOf(q.get('state'));
      this.boot();
    });
  }

  /** «Tải lại»: còn ô sửa dở thì hỏi trước khi nạp đè. */
  private reload(): void {
    if (!this.hasUnsavedChanges()) { this.boot(); return; }
    confirmDiscard(this.dialog, this.translate).subscribe((discard) => { if (discard) this.boot(); });
  }

  /** Dựng lại ca đang xem. */
  boot(): void {
    const isNew = this.state === 'new';
    const config = sampleConfig(isNew);
    this.testing = false;
    this.keySaved = !isNew;
    this.authOk = this.state === 'auth-error' ? false : isNew ? null : true;
    this.savedMode = config.mode;
    this.savedPush = config.pushEnabled;
    this.linkFailed = this.state === 'auth-error';

    const key = this.connectForm.controls.authKey;
    key.setValidators(this.keySaved ? [Validators.maxLength(200)] : [Validators.required, Validators.maxLength(200)]);
    this.dialog.closeAll();
    for (const form of [this.activeForm, this.connectForm, this.defaultsForm, this.jobsForm]) form.enable({ emitEvent: false });
    this.active = this.state !== 'off';
    this.activeForm.reset({ isActive: this.active }, { emitEvent: false });
    this.connectForm.reset({ propertyCode: config.propertyId, authKey: '', mode: config.mode });
    this.defaultsForm.reset({ bookingStatusId: config.sourceId, partnerId: config.partnerId, paymentId: config.paymentId });
    this.jobsForm.reset({
      pushEnabled: config.pushEnabled, pushIntervalMinutes: config.pushMinutes, pushDays: config.pushDays,
      pullEnabled: config.pullEnabled, pullIntervalMinutes: config.pullMinutes, pullLookbackDays: config.pullLookbackDays,
    });
    this.connectOptions = this.appCommon.getAllControlOptions(this.connectForm, 'channel-config');

    this.channelChoices = [{ id: '-', name: this.translate.instant('channel-config.notMapped') }, ...(isNew ? [] : SAMPLE_CHANNEL_ROOMS)];
    this.buildMap(sampleRoomMap(isNew));

    this.hookLast = isNew ? null : '16/12 10:43';
    const failed = this.state === 'auth-error';
    this.pushRun = isNew ? null : failed ? SAMPLE_RUNS.pushFailed : SAMPLE_RUNS.push;
    this.pullRun = isNew ? null : failed ? SAMPLE_RUNS.pullFailed : SAMPLE_RUNS.pull;
    if (this.viewer) for (const form of [this.activeForm, this.connectForm, this.defaultsForm, this.jobsForm, this.mapForm]) form.disable({ emitEvent: false });
    this.cdr.markForCheck();
  }

  private buildMap(rows: SampleRoomMapRow[]): void {
    const controls: Record<string, FormControl> = {};
    for (const row of rows) {
      controls[`code_${row.roomTypeId}`] = new FormControl(row.channelCode || '-', [uniqueCode]);
      controls[`keep_${row.roomTypeId}`] = new FormControl(row.reserveRooms, [Validators.required, Validators.min(0), Validators.max(row.roomCount)]);
    }
    this.mapForm = new FormGroup(controls);
    this.mapOptions = this.appCommon.getAllControlOptions(this.mapForm, '');
    for (const option of Object.values(this.mapOptions)) option.label = '';
    this.roomRows = rows;
    // Đổi một ô chọn ⇒ kiểm lại các ô chọn khác (lỗi trùng nằm ở cả hai dòng).
    for (const [name, control] of Object.entries(controls)) {
      if (!name.startsWith('code_')) continue;
      control.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.revalidateCodes(control));
    }
  }

  private revalidateCodes(changed: FormControl): void {
    for (const [name, control] of Object.entries(this.mapForm.controls)) {
      if (!name.startsWith('code_') || control === changed) continue;
      control.updateValueAndValidity({ emitEvent: false });
      control.markAsTouched();
    }
  }

  /** Mã khách sạn và khoá đủ để gọi Hotel Link. */
  private canCall(): boolean {
    const { propertyCode, authKey } = this.connectForm.controls;
    propertyCode.markAsTouched();
    authKey.markAsTouched();
    this.cdr.markForCheck();
    return propertyCode.valid && authKey.valid;
  }

  testConnection(): void {
    if (!this.canCall()) return;
    this.testing = true;
    setTimeout(() => {
      this.testing = false;
      this.authOk = this.state !== 'auth-error';
      if (this.authOk) this.snack.success({ title: this.translate.instant('channel-config.connected') });
      else this.snack.error({ title: this.translate.instant('channel-config.authFailed') });
      this.cdr.markForCheck();
    }, 800);
  }

  fetchRooms(): void {
    if (!this.canCall()) return;
    this.channelChoices = [this.channelChoices[0], ...SAMPLE_CHANNEL_ROOMS];
    this.snack.success({ title: this.translate.instant('channel-config.fetched', { n: SAMPLE_CHANNEL_ROOMS.length }) });
  }

  /** Đổi chế độ là bắt đầu hoặc ngừng ghi lên kênh bán ⇒ cả hai chiều đều hỏi lại trước khi lưu. */
  saveConnect(): void {
    const form = this.connectForm;
    const next = Number(form.controls.mode.value);
    if (next === this.savedMode) { this.commitConnect(); return; }
    form.markAllAsTouched();
    this.cdr.markForCheck();
    if (form.invalid) return;
    const ask = next === SAMPLE_MODE.Live ? 'channel-config.goLive' : 'channel-config.goTest';
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: { title: this.translate.instant(`${ask}Title`), message: this.translate.instant(`${ask}Message`), variant: 'warn', okLabel: this.translate.instant(`${ask}Ok`) },
      panelClass: ['dialog-md', 'dialog-confirmation'],
    });
    ref.afterClosed().subscribe((ok) => { if (ok === true) this.commitConnect(); });
  }

  private commitConnect(): void {
    if (!this.save(this.connectForm, 'channel-config.savedConnect')) return;
    this.keySaved = true;
    this.savedMode = Number(this.connectForm.controls.mode.value);
    this.connectForm.controls.authKey.setValue('');
  }

  saveRooms(): void { this.save(this.mapForm, 'channel-config.savedRooms'); }
  saveDefaults(): void { this.save(this.defaultsForm, 'channel-config.savedDefaults'); }
  saveJobs(): void {
    if (this.save(this.jobsForm, 'channel-config.savedJobs')) this.savedPush = this.jobsForm.controls.pushEnabled.value === true;
  }

  private save(form: FormGroup, doneKey: string): boolean {
    form.markAllAsTouched();
    this.cdr.markForCheck();
    if (form.invalid) return false;
    form.markAsPristine();
    this.snack.success({ title: this.translate.instant(doneKey) });
    return true;
  }

  /** Bật thì hiện các thẻ; tắt thì hỏi lại vì số trên kênh bán đứng yên từ lúc đó — đồng ý mới ẩn thẻ, không đồng ý thì trả công tắc về Bật. */
  private toggleActive(on: boolean): void {
    this.cdr.markForCheck();
    if (on) {
      this.active = true;
      this.snack.success({ title: this.translate.instant('channel-config.turnedOn') });
      return;
    }
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: { title: this.translate.instant('channel-config.turnOffTitle'), message: this.translate.instant('channel-config.turnOffMessage'), variant: 'warn', okLabel: this.translate.instant('channel-config.turnOffOk') },
      panelClass: ['dialog-md', 'dialog-confirmation'],
    });
    ref.afterClosed().subscribe((ok) => {
      if (ok === true) {
        this.active = false;
        this.snack.success({ title: this.translate.instant('channel-config.turnedOff') });
      } else this.activeForm.controls.isActive.setValue(true, { emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  copyHook(): void {
    void navigator.clipboard?.writeText(this.hookUrl);
    this.snack.success({ title: this.translate.instant('channel-config.hookCopied') });
  }

  go(state: SampleCase): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }
}
