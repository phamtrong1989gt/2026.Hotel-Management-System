// channel-sync.sample.component.ts — BẢN MẪU «Đồng bộ phòng trống» (decisions A-202, A-204, A-205): lịch kênh đẩy THỦ CÔNG.
// Dải số tổng quan → thanh ngày (Hôm nay ‹ từ ngày › · số ngày · loại phòng · đọc kênh) → bảng lịch (cột Quỹ phòng, hai dòng mỗi loại: Hotel Link · ô đẩy) → thanh đẩy ở đáy.
// Chỉ gửi ô KHÁC số Hotel Link đang giữ (đúng các ô tô màu), không có đẩy cả khoảng: Hotel Link báo lỗi khi gửi cả khoảng (decisions A-205, A-206).
// Đầu trang: Lịch sử đẩy (hộp danh sách). KHÔNG có «Sửa hàng loạt»: không thực tế (decisions A-206). Chỉ FE, dữ liệu giả ở `channel-sync.sample-data.ts`; không gọi Hotel Link.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import type { Subscription } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import type { HasUnsavedChanges } from '@ui/dialogs/unsaved-changes/unsaved-changes';
import { warnBeforeUnload } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { addDaysIso, datesInRange, dateValueToIso, weekdayOf } from '../../main/ticket-price-for-day/ticket-price-for-day.util';
import { ChannelSyncHistoryDialogSampleComponent } from './channel-sync-history.dialog.sample.component';
import {
  SAMPLE_CASES, SAMPLE_DRIFT, SAMPLE_JOB_MINUTES, SAMPLE_NOW, SAMPLE_PULL, SAMPLE_PUSH_UNTIL, SAMPLE_ROOMS, SAMPLE_SYSTEM_DATE, SAMPLE_UNMAPPED, SYNC_OP, SYNC_RESULT, caseOf, freeRooms, holdsOf, offsetOf, pushValue, sampleLog,
} from './channel-sync.sample-data';
import type { SampleCase, SampleSyncLog } from './channel-sync.sample-data';
import { ChannelSyncBoardComponent, isDrift, toneOf } from '../../main/channel-sync/parts/channel-sync-board.component';
import { ChannelSyncResultComponent } from '../../main/channel-sync/parts/channel-sync-result.component';
import { applyPush, cellKey, cellValue, failureLines, remainingSummary, isLocked, keepTyped, pushTargets } from '../../main/channel-sync/channel-sync.util';
import type { CellOutcome, FailureLine, HeldCell, PushSummary, PushTarget } from '../../main/channel-sync/channel-sync.util';
import type { ChannelSyncPushCellDTO } from '../../main/channel-sync/channel-sync.model';
import type { ChannelSyncCell, ChannelSyncDay, ChannelSyncRoom } from '../../main/channel-sync/parts/channel-sync-board.component';

const DAY_CHOICES = [7, 14, 31];
const DEFAULT_DAYS = 31;
const SHIFT_DAYS = 7;
/** Câu minh hoạ của máy chủ cho ô hỏng. */
const SAMPLE_REFUSED = 'Hotel Link không còn loại phòng này';
const SAMPLE_TIMEOUT = 'Chưa gửi hết trong lượt này';
const SAMPLE_TEST = 'Chạy thử: không gửi';

const toDate = (iso: string): Date => {
  const [year, month, day] = iso.split('-').map(Number);
  return new Date(year, month - 1, day);
};

/** Không đẩy số cho ngày đã qua. */
function notPast(control: AbstractControl): ValidationErrors | null {
  const iso = dateValueToIso(control.value);
  return iso && iso < SAMPLE_SYSTEM_DATE ? { past: { messageKey: 'channel-sync.pastDate' } } : null;
}

/** Số phòng là số nguyên — ô số của trình duyệt vẫn cho gõ số lẻ. */
function wholeNumber(control: AbstractControl): ValidationErrors | null {
  const value = control.value;
  return value === null || value === '' || Number.isInteger(Number(value)) ? null : { wholeNumber: { messageKey: 'channel-sync.wholeNumber' } };
}

@Component({
  selector: 'app-channel-sync-sample',
  standalone: true,
  imports: [SharedModule, DatePipe, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, ChannelSyncBoardComponent, ChannelSyncResultComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-sync.sample.component.html',
  styleUrls: ['../../main/channel-sync/channel-sync.component.scss', './channel-sync.sample.component.scss'],
})
export class ChannelSyncSampleComponent implements OnInit, HasUnsavedChanges {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly appCommon = inject(AppCommonService);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  @ViewChild(ChannelSyncBoardComponent) private board?: ChannelSyncBoardComponent;

  readonly cases = SAMPLE_CASES;
  readonly jobMinutes = SAMPLE_JOB_MINUTES;
  readonly pull = SAMPLE_PULL;
  /** Mốc mở ca — số «phút trước» tự chạy tiếp từ «bây giờ» minh hoạ. */
  private bootedAt = Date.now();
  state: SampleCase = 'default';
  readonly unmapped = SAMPLE_UNMAPPED.join(', ');
  readonly unmappedCount = SAMPLE_UNMAPPED.length;
  readonly minDate = toDate(SAMPLE_SYSTEM_DATE);

  readonly form = inject(FormBuilder).group({
    fromDate: [toDate(SAMPLE_SYSTEM_DATE) as Date | null, [Validators.required, notPast]],
    days: [DEFAULT_DAYS as number, [Validators.required]],
    roomTypeIds: [SAMPLE_ROOMS.map((r) => r.id) as number[], [Validators.required]],
  });
  readonly options = this.appCommon.getAllControlOptions(this.form, 'channel-sync');
  readonly roomChoices = SAMPLE_ROOMS.map((r) => ({ id: r.id, name: r.name }));
  dayChoices: { id: number; name: string }[] = [];
  pageActions: HeaderAction[] = [];

  boardDays: ChannelSyncDay[] = [];
  rooms: ChannelSyncRoom[] = [];
  reading = false;
  pushing = false;
  /** Đã đọc số bên Hotel Link cho khoảng đang xem. */
  read = false;
  readAt = '';
  log: SampleSyncLog[] = [];
  /** Số kênh đang giữ của ô đã đẩy trong phiên. */
  private readonly held = new Map<string, HeldCell>();
  /** Số người dùng sửa tay (khác PMS) — giữ lại tới khi đẩy được hoặc bỏ sửa. */
  private readonly edited = new Map<string, number | null>();
  private readonly outcomes = new Map<string, CellOutcome>();
  pushSummary: PushSummary | null = null;
  failures: { lines: FailureLine[]; more: number } = { lines: [], more: 0 };
  /** Ô nhập của lịch, tên ô = khoá «loại:số ngày lệch». */
  private cellForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  private cellOptions: Record<string, ControlOptions> = {};
  private cellChanges?: Subscription;

  readonly allow = (): boolean => true;
  readonly loadHolds = holdsOf;

  get viewer(): boolean { return this.state === 'viewer'; }
  get autoPush(): boolean { return this.state !== 'auto-off'; }
  get pushUntil(): string | null { return this.autoPush ? null : SAMPLE_PUSH_UNTIL; }
  get testMode(): boolean { return this.state === 'test'; }
  get fromIso(): string { return dateValueToIso(this.form.controls.fromDate.value) ?? SAMPLE_SYSTEM_DATE; }
  get canGoBack(): boolean { return this.fromIso > SAMPLE_SYSTEM_DATE; }
  get cells(): ChannelSyncCell[] { return this.rooms.flatMap((r) => r.cells); }
  get driftCount(): number { return this.cells.filter(isDrift).length; }
  /** Ô kênh mở nhiều hơn số sẽ đẩy — rủi ro bán trùng, đếm riêng. */
  get overCount(): number { return this.rooms.reduce((sum, r) => sum + r.over, 0); }
  /** Không lấy hiệu của hai số trên: ô nhập sai cũng khác Hotel Link nhưng không có chiều lệch. */
  get underCount(): number { return this.rooms.reduce((sum, r) => sum + r.cells.filter((c) => isDrift(c) && c.tone === 'under').length, 0); }
  get soldOutCount(): number { return this.cells.filter((c) => c.push === 0 && !c.locked).length; }
  get editedCount(): number { return [...this.edited.keys()].filter((key) => key in this.cellForm.controls).length; }
  get hiddenEditedCount(): number { return this.edited.size - this.editedCount; }
  get autoRun(): SampleSyncLog | undefined { return this.log.find((l) => l.op === SYNC_OP.Push && !l.user); }
  get manualRun(): SampleSyncLog | undefined { return this.log.find((l) => l.op === SYNC_OP.Push && !!l.user); }
  get autoFailed(): boolean { return this.autoRun?.result === SYNC_RESULT.Failed; }
  /** Quá hai chu kỳ chưa chạy lại = job có thể đã dừng. */
  get autoLate(): boolean { return !!this.autoRun && this.minutesSince(this.autoRun.at) > SAMPLE_JOB_MINUTES * 2; }

  constructor() {
    warnBeforeUnload(this);
  }

  /** Còn số đã sửa mà chưa gửi — tính cả ô đang ẩn. */
  hasUnsavedChanges(): boolean { return !this.viewer && this.edited.size > 0; }

  private minutesSince(at: string): number { return Math.max(0, Math.floor((Date.parse(SAMPLE_NOW) + (Date.now() - this.bootedAt) - Date.parse(at)) / 60_000)); }

  /** «Vừa xong» · «3 phút trước» · «2 giờ trước». */
  ago(at: string): string {
    const minutes = this.minutesSince(at);
    if (minutes < 1) return this.translate.instant('channel-sync.justNow');
    return minutes < 60 ? this.translate.instant('channel-sync.minutesAgo', { n: minutes }) : this.translate.instant('channel-sync.hoursAgo', { n: Math.floor(minutes / 60) });
  }

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    // Số «phút trước» phải tự nhích khi để màn mở.
    const tick = setInterval(() => this.cdr.markForCheck(), 30_000);
    this.destroyRef.onDestroy(() => clearInterval(tick));
    this.dayChoices = DAY_CHOICES.map((id) => ({ id, name: this.translate.instant('channel-sync.daysOption', { n: id }) }));
    // Đổi điều kiện ⇒ số đã đọc không còn khớp lịch: dựng lại, đang xem số kênh thì đọc lại luôn.
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      const wasRead = this.read;
      this.read = false;
      this.rebuild();
      if (wasRead) this.readChannel();
    });
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      this.state = caseOf(q.get('state'));
      this.boot();
    });
  }

  /** Dựng lại ca đang xem. */
  boot(): void {
    this.dialog.closeAll();
    this.reading = false;
    this.pushing = false;
    this.held.clear();
    this.edited.clear();
    this.outcomes.clear();
    this.pushSummary = null;
    this.log = sampleLog(this.state);
    this.bootedAt = Date.now();
    this.form.reset({ fromDate: toDate(SAMPLE_SYSTEM_DATE), days: DEFAULT_DAYS, roomTypeIds: SAMPLE_ROOMS.map((r) => r.id) }, { emitEvent: false });
    this.read = ['read', 'synced', 'auto-late', 'auto-error', 'push-error', 'test', 'auto-off', 'viewer'].includes(this.state);
    this.readAt = this.read ? '10:45' : '';
    this.pageActions = this.headerActions();
    this.rebuild();
    // Hai ca kết quả hiện sẵn như vừa bấm đẩy.
    if (this.state === 'push-error' || this.state === 'test') this.finishPush(pushTargets(this.rooms));
  }

  private headerActions(): HeaderAction[] {
    if (['off', 'nomap', 'loading', 'error'].includes(this.state)) return [];
    return [{ label: this.translate.instant('channel-sync.history'), icon: 'history', out: true, readSafe: true, click: () => this.openHistory() }];
  }

  today(): void { this.form.controls.fromDate.setValue(toDate(SAMPLE_SYSTEM_DATE)); }

  shift(direction: -1 | 1): void {
    const next = addDaysIso(this.fromIso, direction * SHIFT_DAYS);
    this.form.controls.fromDate.setValue(toDate(next < SAMPLE_SYSTEM_DATE ? SAMPLE_SYSTEM_DATE : next));
  }

  /** Ngày và loại phòng theo điều kiện đang chọn. */
  private selection(): { dates: string[]; rooms: typeof SAMPLE_ROOMS } {
    const { days, roomTypeIds } = this.form.getRawValue();
    if (this.form.controls.fromDate.invalid || !days) return { dates: [], rooms: [] };
    const from = this.fromIso;
    return { dates: datesInRange(from, addDaysIso(from, days - 1)), rooms: SAMPLE_ROOMS.filter((r) => (roomTypeIds ?? []).includes(r.id)) };
  }

  /** Dựng ô nhập cho lịch: số đã sửa tay, không có thì số mặc định theo PMS. */
  private rebuild(): void {
    const { dates, rooms } = this.selection();
    const controls: Record<string, FormControl<number | null>> = {};
    for (const room of rooms) {
      for (const date of dates) {
        const key = cellKey(room.id, date);
        const value = cellValue(this.edited, key, pushValue(room.id, date));
        controls[key] = new FormControl<number | null>(value, [Validators.required, Validators.min(0), Validators.max(room.total), wholeNumber]);
      }
    }
    this.cellForm = new FormGroup(controls);
    this.cellOptions = this.appCommon.getAllControlOptions(this.cellForm, '');
    for (const option of Object.values(this.cellOptions)) option.label = '';
    this.cellChanges?.unsubscribe();
    this.cellChanges = this.cellForm.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.paint());
    if (this.viewer) this.cellForm.disable({ emitEvent: false });
    for (const [key, control] of Object.entries(controls)) if (isLocked(key.split(':')[1], this.pushUntil)) control.disable({ emitEvent: false });
    this.paint();
  }

  /** Vẽ lại lịch từ số đang nằm trong ô và số bên Hotel Link. */
  private paint(): void {
    const { dates, rooms } = this.selection();
    this.boardDays = dates.map((date, i) => {
      const weekday = weekdayOf(date);
      return {
        key: `d${i}`, date, weekday, short: this.short(date), month: Number(date.slice(5, 7)), year: date.slice(0, 4),
        today: date === SAMPLE_SYSTEM_DATE, weekend: weekday === 0 || weekday === 6,
      };
    });
    this.rooms = rooms.map((room) => {
      const cells = dates.map((date): ChannelSyncCell => {
        const key = cellKey(room.id, date);
        const base = pushValue(room.id, date);
        const control = this.cellForm.controls[key];
        const push = control.value;
        // Số sai phải đỏ ngay khi gõ, không đợi rời ô (lõi chỉ tô đỏ ô đã chạm).
        if (control.invalid) control.markAsTouched();
        keepTyped(this.edited, key, push, base);
        const outcome = this.outcomes.get(key);
        if (outcome && outcome.quantity !== push) this.outcomes.delete(key);
        const drift = this.state === 'synced' ? 0 : SAMPLE_DRIFT[`${room.id}:${offsetOf(date)}`] ?? 0;
        // Ô lệch trong dữ liệu mẫu: kênh giữ số khác PMS đúng phần chênh đã khai.
        const held = this.held.get(key)?.value ?? (base + drift >= 0 ? base + drift : base - drift);
        const channel = this.read ? held : null;
        const now = this.outcomes.get(key);
        const locked = isLocked(date, this.pushUntil);
        return {
          locked, date, free: freeRooms(room.id, date), total: room.total, base, push: push as number,
          options: this.cellOptions[key], channel, tone: control.invalid || locked ? null : toneOf(channel ?? base, push as number), failed: now?.state === 'rejected', invalid: control.invalid,
          note: !now ? '' : now.message && now.state !== 'tested' ? now.message : this.translate.instant(`channel-sync.cellState.${now.state}`),
        };
      });
      return { roomTypeId: room.id, roomTypeName: room.name, channelName: room.channelName, total: room.total, reserve: room.reserve, drift: cells.filter(isDrift).length, over: cells.filter((c) => isDrift(c) && c.tone === 'over').length, cells };
    });
    this.failures = failureLines(this.rooms, this.outcomes);
    this.pushSummary = remainingSummary(this.pushSummary, this.outcomes);
    this.cdr.markForCheck();
  }

  dismissSummary(): void { this.pushSummary = null; }

  focusFailed(cell: { roomTypeId: number; date: string }): void { this.board?.focusCell(cell.roomTypeId, cell.date); }

  discard(): void {
    this.edited.clear();
    this.rebuild();
  }

  readChannel(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.reading) return;
    this.reading = true;
    this.cdr.markForCheck();
    setTimeout(() => {
      this.reading = false;
      this.read = true;
      this.readAt = '10:45';
      this.paint();
    }, 900);
  }

  /** Đẩy các ô khác số Hotel Link đang giữ. Hỏi lại vì số trên các kênh bán đổi ngay. */
  push(): void {
    const targets = pushTargets(this.rooms);
    if (!targets.length || this.pushing) return;
    // Còn ô sai (ngoài 0 … số phòng của loại): tô đỏ ở ô và đưa con trỏ tới ô đầu, chưa đẩy gì.
    if (this.cellForm.invalid) {
      this.cellForm.markAllAsTouched();
      this.cdr.markForCheck();
      setTimeout(() => focusFirstInvalid(this.element.nativeElement));
      return;
    }
    const [from, to] = this.rangeOf(targets);
    let message: string = this.translate.instant(this.testMode ? 'channel-sync.confirmTest' : 'channel-sync.confirmPush', {
      n: targets.length, rooms: new Set(targets.map((x) => x.roomTypeId)).size, from, to,
    });
    // Số sửa tay chỉ giữ tạm (A-210): nói ngay lúc đẩy.
    const manual = targets.filter((x) => x.quantity !== x.base).length;
    if (manual && !this.testMode) message += '\n' + this.translate.instant(this.autoPush ? 'channel-sync.confirmManual' : 'channel-sync.confirmManualNoAuto', { n: manual, minutes: SAMPLE_JOB_MINUTES });
    const above = targets.filter((x) => x.quantity > x.base).length;
    if (above) message += '\n' + this.translate.instant('channel-sync.confirmOver', { n: above });
    // Ca «Tự động quá hạn» minh hoạ luôn lần nhận đơn đã cũ (R-16-05-8).
    if (this.state === 'auto-late') message += '\n' + this.translate.instant('channel-sync.confirmPullStale', { time: '10:15 16/12' });
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: { title: this.translate.instant('channel-sync.confirmTitle'), message, variant: 'warn', okLabel: this.translate.instant('channel-sync.confirmOk') },
      panelClass: ['dialog-md', 'dialog-confirmation'],
    });
    ref.afterClosed().subscribe((ok) => { if (ok === true) this.send(targets); });
  }

  private send(targets: PushTarget[]): void {
    this.pushing = true;
    this.cdr.markForCheck();
    setTimeout(() => {
      this.pushing = false;
      this.finishPush(targets);
    }, 900);
  }

  /** «Máy chủ giả»: ca đẩy bị từ chối một phần và ca chạy thử trả đúng ba kết cục như máy chủ thật. */
  private finishPush(targets: PushTarget[]): void {
    if (!targets.length) return;
    const bad = this.state === 'push-error' || this.testMode;
    const refused = bad ? (targets.find((t) => t.roomTypeId === 3) ?? targets[0]).key : '';
    const late = this.state === 'push-error' ? [...targets].reverse().find((t) => t.key !== refused)?.key : '';
    const cells: ChannelSyncPushCellDTO[] = targets.map((t) => {
      const before = this.rooms.find((r) => r.roomTypeId === t.roomTypeId)?.cells.find((c) => c.date === t.date)?.channel ?? null;
      if (t.key === refused) return { roomTypeId: t.roomTypeId, date: t.date, state: 'rejected', channel: before, message: SAMPLE_REFUSED };
      if (t.key === late) return { roomTypeId: t.roomTypeId, date: t.date, state: 'notSent', channel: before, message: SAMPLE_TIMEOUT };
      if (this.testMode) return { roomTypeId: t.roomTypeId, date: t.date, state: 'tested', channel: before, message: SAMPLE_TEST };
      return { roomTypeId: t.roomTypeId, date: t.date, state: 'pushed', channel: t.quantity, message: null };
    });
    const summary = applyPush(cells, targets, { held: this.held, typed: this.edited, outcomes: this.outcomes });
    this.pushSummary = summary.partial || summary.tested ? summary : null;
    const failing = summary.partial;
    this.log = [{
      id: Math.max(0, ...this.log.map((l) => l.id)) + 1, op: SYNC_OP.Push, at: '2026-12-16T10:45:00', user: 'Bạn', range: this.rangeOf(targets).join(' – '),
      cells: targets.length, result: this.testMode ? SYNC_RESULT.Test : failing ? SYNC_RESULT.Failed : SYNC_RESULT.Success, message: failing ? this.translate.instant('channel-sync.partFailed') : '',
    }, ...this.log];
    if (failing) this.snack.error({ title: this.translate.instant('channel-sync.partFailed') });
    else this.snack.success({ title: this.translate.instant(this.testMode ? 'channel-sync.testDone' : 'channel-sync.pushed', { n: targets.length }) });
    this.rebuild();
  }

  /** Ngày đầu và ngày cuối (dd/MM) của các ô sẽ đẩy. */
  private rangeOf(targets: PushTarget[]): [string, string] {
    const dates = targets.map((t) => t.date).sort();
    return [this.short(dates[0]), this.short(dates[dates.length - 1])];
  }

  openHistory(): void {
    this.dialog.open(ChannelSyncHistoryDialogSampleComponent, { data: { log: this.log }, autoFocus: 'dialog', panelClass: ['dialog-2xl'] });
  }

  private short(date: string): string { return `${date.slice(8, 10)}/${date.slice(5, 7)}`; }

  openConfig(): void { void this.router.navigate(['../channel-config'], { relativeTo: this.route }); }

  go(state: SampleCase): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }
}
