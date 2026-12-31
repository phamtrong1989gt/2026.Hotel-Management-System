// channel-sync.component.ts — «Đồng bộ phòng trống» (screens.yaml ChannelSyncPage; F-16-05, MOD-16). Bố cục và câu chữ theo bản mẫu đã chốt `features/sample/channel-sync`.
// Dải số → thanh ngày → bảng lịch (khối `parts/`, dùng chung với bản mẫu) → thanh đẩy ở đáy. Số PMS từ POST Board (không gọi Hotel Link); số kênh từ POST ReadChannel (lâu: giữ số đang hiện, không khoá màn).
// Chỉ gửi ô khác số Hotel Link đang giữ; kết quả TỪNG ô. Số sửa tay còn chưa đẩy: rời màn, tải lại trang, đổi khoảng ngày đều hỏi. Phản hồi về sau khi rời màn / đổi khách sạn / đổi khoảng ngày thì bỏ.
// Quyền: `ChannelSync/Index` xem · `Push` sửa số và đẩy · `Detail` dữ liệu gửi nhận (hộp nhật ký).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Injector, OnInit, ViewChild, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable, Subscription, catchError, firstValueFrom, map, of } from 'rxjs';
import { SurfacedHttpErrors } from '@core/http/error-notifier';
import type { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { HasUnsavedChanges } from '@ui/dialogs/unsaved-changes/unsaved-changes';
import { confirmDiscard, warnBeforeUnload } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import { LoadGate } from '../../shared/stable-load.util';
import { mustStop } from '../../shared/write-command.util';
import { CHANNEL_MODE } from '../channel-config/channel-config.util';
import { addDaysIso, dateValueToIso, weekdayOf } from '../ticket-price-for-day/ticket-price-for-day.util';
import { CHANNEL_SYNC_ROLE_ACTIONS, FIELD_NOT_READY, NOT_READY, SYNC_RESULT } from './channel-sync.model';
import type { ChannelSyncBoardDTO, ChannelSyncLogDTO, ChannelSyncRoomDTO, ChannelSyncStatusDTO } from './channel-sync.model';
import type { ChannelSyncPushDTO } from './channel-sync.model';
import { ChannelSyncRange, ChannelSyncService } from './channel-sync.service';
import {
  CellOutcome, DAY_CHOICES, DEFAULT_DAYS, FailureLine, HeldCell, PushSummary, PushTarget, SHIFT_DAYS, applyPush, cellKey, cellValue, confirmLines, dayMonth, dropGoneRooms, failureLines,
  heldOf, holdRows, isLocked, keepTyped, minutesSince, paintRooms, pullLineKey, pushCellsOf, pushTargets, remainingSummary,
} from './channel-sync.util';
import { runPush } from './channel-sync.push-flow';
import { ChannelSyncLogComponent } from './history/channel-sync-log.component';
import { ChannelSyncBoardComponent, isDrift } from './parts/channel-sync-board.component';
import type { ChannelSyncCell, ChannelSyncDay, ChannelSyncRoom } from './parts/channel-sync-board.component';
import type { ChannelSyncHoldData } from './parts/channel-sync-holds.component';
import { ChannelSyncResultComponent } from './parts/channel-sync-result.component';
import { serverErrorText } from '../../shared/list-load-error.interceptor';

/** Số phòng là số nguyên — ô số của trình duyệt vẫn cho gõ số lẻ. */
function wholeNumber(control: AbstractControl): ValidationErrors | null {
  const value = control.value;
  return value === null || value === '' || Number.isInteger(Number(value)) ? null : { wholeNumber: { messageKey: 'channel-sync.wholeNumber' } };
}

const toDate = (iso: string): Date => {
  const [year, month, day] = iso.slice(0, 10).split('-').map(Number);
  return new Date(year, month - 1, day);
};

@Component({
  selector: 'app-channel-sync',
  standalone: true,
  imports: [SharedModule, DatePipe, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, ChannelSyncBoardComponent, ChannelSyncResultComponent],
  providers: [ChannelSyncService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-sync.component.html',
  styleUrl: './channel-sync.component.scss',
})
export class ChannelSyncComponent extends BaseMainModuleComponent<ChannelSyncLogDTO, ChannelSyncService> implements OnInit, HasUnsavedChanges {
  override moduleName = 'ChannelSync';   // = id RoleController (Index / Detail / Push)
  override tableColumnSettingKey = 'ChannelSync';
  override modulePrefix = 'channel-sync';
  override isStaticData = true;
  override isAutoHeightTable = false;
  override isChangeUrl = false;
  override isPathToParrams = false;
  override columnConfigs: TableColumnConfig[] = [];

  @ViewChild(ChannelSyncBoardComponent) private boardView?: ChannelSyncBoardComponent;

  private readonly destroyRef = inject(DestroyRef);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly appRouter = inject(Router);
  private readonly surfaced = inject(SurfacedHttpErrors);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly stopUnloadWarning = warnBeforeUnload(this);

  /** Ngày hệ thống của bản đang hiện ('' = chưa nạp). */
  private systemDate = '';
  /** Ngày đầu nhỏ nhất máy chủ cho xem (muộn hơn giữa ngày hệ thống và ngày đồng hồ) = ngày đầu của bản nạp không nêu ngày. */
  private firstDate = '';
  private readonly notPast = (control: AbstractControl): ValidationErrors | null => {
    const iso = dateValueToIso(control.value);
    return iso && this.firstDate && iso < this.firstDate ? { past: { messageKey: 'channel-sync.pastDate' } } : null;
  };

  readonly form = inject(FormBuilder).group({
    fromDate: [null as Date | null, [Validators.required, this.notPast]],
    days: [DEFAULT_DAYS as number, [Validators.required]],
    roomTypeIds: [[] as number[], [Validators.required]],
  });
  readonly options = this.appCommon.getAllControlOptions(this.form, 'channel-sync');
  dayChoices: { id: number; name: string }[] = [];
  roomChoices: { id: number; name: string }[] = [];
  minDate: Date | undefined;

  /** Bản đọc gần nhất; null = chưa nạp được. */
  dto: ChannelSyncBoardDTO | null = null;
  boardDays: ChannelSyncDay[] = [];
  rooms: ChannelSyncRoom[] = [];
  readonly gate = new LoadGate(() => this.cdr.markForCheck());
  loadFailed = false;
  reloading = false;
  reading = false;
  pushing = false;
  /** Đã đọc số bên Hotel Link cho khoảng đang xem. */
  read = false;
  readAt = '';
  readError = '';
  pushSummary: PushSummary | null = null;
  failures: { lines: FailureLine[]; more: number } = { lines: [], more: 0 };

  /** Khoảng người dùng đang chọn; `from` null = ngày hệ thống. */
  private range: ChannelSyncRange = { from: null, days: DEFAULT_DAYS };
  /** Khoảng của lịch đang hiện; null = chưa có lịch. */
  private shown: ChannelSyncRange | null = null;
  /** Khoảng vừa nạp hỏng — để «Thử lại». */
  private failedRange: ChannelSyncRange | null = null;
  private held = new Map<string, HeldCell>();
  /** Số người dùng sửa tay (khác PMS) — giữ lại tới khi đẩy, bỏ sửa hoặc đổi khoảng ngày. */
  private readonly typed = new Map<string, number | null>();
  /** Kết cục từng ô của lượt đẩy gần nhất. */
  private readonly outcomes = new Map<string, CellOutcome>();
  private cellForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  private cellOptions: Record<string, ControlOptions> = {};
  private cellChanges?: Subscription;
  private boardRequest?: Subscription;
  private confirmRef: MatDialogRef<ConfirmationDialogComponent> | null = null;
  private destroyed = false;
  private asking = false;
  private shownHotel = this.roleContext.currentDepartment;
  /** Đổi khách sạn thì tăng: mọi lượt đọc / đẩy của khách sạn cũ mất quyền ghi. */
  private hotelTurn = 0;
  /** Đổi khoảng ngày / khách sạn thì tăng: lượt đọc kênh cũ bị bỏ. */
  private readTurn = 0;
  /** Đọc kênh ngay sau khi lịch của khoảng mới về. */
  private readWanted = false;

  constructor(injector: Injector) {
    super(injector, ChannelSyncService);
  }

  /** FAIL-CLOSED quyền (RD-75): màn đã khai ở danh mục mà hành động chưa có RoleAction ⇒ khoá giả để nút tự ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of CHANNEL_SYNC_ROLE_ACTIONS) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Nối ô chọn, dựng chữ, hẹn nhịp «phút trước» rồi nạp lịch. */
  override ngOnInit() {
    super.ngOnInit();
    const tick = setInterval(() => this.cdr.markForCheck(), 30_000);
    this.destroyRef.onDestroy(() => {
      this.destroyed = true;
      clearInterval(tick);
      this.boardRequest?.unsubscribe();
      this.cellChanges?.unsubscribe();
      this.gate.dispose();
      this.dialog.closeAll();
    });
    this.buildTexts();
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.buildTexts(); this.paint(); });
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onQueryChanged());
    this.load();
  }

  /** Lớp nền gọi sau thao tác chung — với trang này là nạp lại lịch. */
  override searchPage(): void { this.load(); }

  /** Đổi khách sạn: bỏ lịch, số đã sửa và số kênh của khách sạn cũ; vẫn khách sạn đó thì chỉ nạp lại. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    if (sameHotel(this.shownHotel, this.roleContext.currentDepartment)) { this.load(); return; }
    this.shownHotel = this.roleContext.currentDepartment;
    this.hotelTurn++;
    this.dialog.closeAll();
    this.clearRangeData();
    this.pushing = false;
    this.dto = null;
    this.shown = null;
    this.systemDate = '';
    this.firstDate = '';
    this.minDate = undefined;
    this.rooms = [];
    this.boardDays = [];
    this.roomChoices = [];
    this.range = { from: null, days: DEFAULT_DAYS };
    this.form.reset({ fromDate: null, days: DEFAULT_DAYS, roomTypeIds: [] }, { emitEvent: false });
    this.load();
  }

  /** Người dùng được sửa số và đẩy (`ChannelSync/Push`). */
  get canPush(): boolean { return this.hasRole(this.roleKey['Push']); }
  /** Chỉ xem: hiện số, không ô nhập, không nút đẩy. */
  get viewer(): boolean { return !this.canPush; }
  /** Vì sao lịch chưa dùng được (OFF · NO_MAP · NO_SYSTEM_DATE); rỗng = dùng được. */
  get notReady(): string { return this.dto?.notReady ?? ''; }
  /** Hằng cho mẫu HTML so với `notReady`. */
  get notReadyKind() { return NOT_READY; }
  /** Hotel Link đang ở chế độ chạy thử. */
  get testMode(): boolean { return this.dto?.mode === CHANNEL_MODE.Test; }
  /** Dải số của bản đang hiện. */
  get status(): ChannelSyncStatusDTO | null { return this.dto?.status ?? null; }
  /** Tên loại phòng đang bán chưa ghép. */
  get unmapped(): string { return this.dto?.unmapped.join(', ') ?? ''; }
  /** Số loại phòng chưa ghép. */
  get unmappedCount(): number { return this.dto?.unmapped.length ?? 0; }
  /** Lùi tuần được khi ngày đầu sau ngày hệ thống. */
  get canGoBack(): boolean { return !!this.range.from && this.range.from > this.firstDate; }
  /** Mọi ô đang hiện. */
  private get cells(): ChannelSyncCell[] { return this.rooms.flatMap((r) => r.cells); }
  /** Số ô khác Hotel Link. */
  get driftCount(): number { return this.cells.filter(isDrift).length; }
  /** Ô kênh mở nhiều hơn số sẽ đẩy — rủi ro bán trùng, đếm riêng. */
  get overCount(): number { return this.rooms.reduce((sum, r) => sum + r.over, 0); }
  /** Không lấy hiệu của hai số trên: ô nhập sai cũng khác Hotel Link nhưng không có chiều lệch. */
  get underCount(): number { return this.cells.filter((c) => isDrift(c) && c.tone === 'under').length; }
  /** Số ô đẩy số 0. */
  get soldOutCount(): number { return this.cells.filter((c) => c.push === 0 && !c.locked).length; }
  /** Số ô đang hiện đã sửa mà chưa gửi. */
  get editedCount(): number {
    return [...this.typed.keys()].filter((key) => key in this.cellForm.controls).length;
  }
  /** Số ô sửa nằm ở loại phòng đang bỏ chọn. */
  get hiddenEditedCount(): number { return this.typed.size - this.editedCount; }
  /** Đang hỏi hoặc đang đẩy: không đổi khoảng, không đổi loại phòng. */
  get locked(): boolean { return this.asking || this.pushing; }
  /** Lượt đẩy tự động gần nhất bị lỗi. */
  get autoFailed(): boolean { return this.status?.autoOk === false; }
  /** Đẩy tự động quá hạn. */
  get autoLate(): boolean { return this.status?.autoOverdue === true; }
  /** Khoá bản dịch của dòng «đẩy tự động» trên dải số. */
  get autoLabel(): string {
    if (this.autoFailed) return 'channel-sync.kpiAutoFailed';
    if (this.autoLate) return 'channel-sync.kpiAutoLate';
    if (this.status && !this.status.pushEnabled) return 'channel-sync.kpiAutoOff';
    return this.status?.autoAt ? 'channel-sync.kpiAutoOk' : 'channel-sync.kpiAutoNever';
  }
  /** Ô «kết nối»: khoá bị từ chối · chạy thử · đã nối · chưa kiểm tra. */
  get connectionLabel(): string {
    if (this.status?.authOk === false) return 'channel-sync.kpiKeyRejected';
    if (this.testMode) return 'channel-sync.kpiTest';
    return this.status?.authOk ? 'channel-sync.kpiConnected' : 'channel-sync.kpiNotChecked';
  }
  /** Khoá bản dịch của kết quả lần đẩy tay gần nhất. */
  get resultKey(): string { return `channel-sync.results.${this.status?.manual?.result ?? SYNC_RESULT.Success}`; }

  /** Đầu trang: Nhật ký Hotel Link. */
  get pageActions(): HeaderAction[] {
    if (!this.dto || this.notReady === NOT_READY.Off || this.notReady === NOT_READY.NoMap) return [];
    return [{ label: this.translate.instant('channel-sync.history'), icon: 'history', out: true, readSafe: true, click: () => this.openLog() }];
  }

  /** «Vừa xong» · «3 phút trước» · «2 giờ trước». */
  ago(at: string): string {
    const minutes = minutesSince(at, Date.now());
    if (minutes < 1) return this.translate.instant('channel-sync.justNow');
    return minutes < 60 ? this.translate.instant('channel-sync.minutesAgo', { n: minutes }) : this.translate.instant('channel-sync.hoursAgo', { n: Math.floor(minutes / 60) });
  }

  /** Đẩy tự động gần nhất cách đây bao lâu. */
  get autoAgo(): string { return this.status?.autoAt ? this.ago(this.status.autoAt) : '–'; }
  /** Lần nhận được đơn gần nhất cách đây bao lâu. */
  get pullAgo(): string { return this.status?.pullAt ? this.ago(this.status.pullAt) : ''; }
  /** Câu về việc nhận đơn. */
  get pullKey(): string { return pullLineKey(this.status); }

  /** Còn số đã sửa mà chưa gửi (hợp đồng guard rời trang của lõi). */
  hasUnsavedChanges(): boolean {
    return this.canPush && this.typed.size > 0;
  }

  /** Nạp lịch của khoảng đang chọn, bỏ lượt còn đang bay. Đã có lịch thì giữ trên màn trong lúc nạp; khung xương chỉ ở lần đầu. */
  load(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.boardRequest?.unsubscribe();
    this.loadFailed = false;
    this.reloading = true;
    // Đang nạp khoảng khác: khoá ô của khoảng cũ.
    if (this.isNewRange()) this.cellForm.disable({ emitEvent: false });
    if (!this.dto) this.gate.start();
    const hotel = this.hotelTurn;
    this.boardRequest = this.service.board(this.range).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (hotel !== this.hotelTurn) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ChannelSyncBoardDTO>(res) : null;
        // Ngày đang xem không còn hợp lệ (đã đóng ngày khi màn đang mở): báo rồi về ngày hệ thống.
        if (!dto && outcome.field === 'From' && this.range.from) {
          this.backToSystemDate(outcome.message);
          return;
        }
        if (dto) this.apply(dto);
        else this.rejected(outcome.field, outcome.message);
        this.loaded(!!dto);
      },
      error: () => this.loaded(false),
    });
  }

  /** Nạp lại khoảng vừa hỏng (đi qua ô ngày như người dùng chọn), hoặc lịch đang xem. */
  retry(): void {
    const failed = this.failedRange;
    if (failed?.from) this.form.patchValue({ fromDate: toDate(failed.from), days: failed.days });
    else this.load();
  }

  /** Đóng dải kết quả; ô hỏng vẫn tô đỏ. */
  dismissSummary(): void { this.pushSummary = null; }

  /** Tới ô được bấm trong danh sách ô hỏng. */
  focusFailed(cell: { roomTypeId: number; date: string }): void { this.boardView?.focusCell(cell.roomTypeId, cell.date); }

  /** Về ngày đầu nhỏ nhất. */
  today(): void { this.pickDate(this.firstDate); }

  /** Lùi / tới một tuần, không lùi quá ngày đầu nhỏ nhất. */
  shift(direction: -1 | 1): void {
    const current = dateValueToIso(this.form.controls.fromDate.value) ?? this.firstDate;
    const next = addDaysIso(current, direction * SHIFT_DAYS);
    this.pickDate(next < this.firstDate ? this.firstDate : next);
  }

  /** Sang màn Cấu hình Hotel Link. */
  openConfig(): void { void this.appRouter.navigate(['../channel-config'], { relativeTo: this.activatedRoute }); }

  /** Hộp «Nhật ký Hotel Link». */
  openLog(): void {
    this.dialog.open(ChannelSyncLogComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: 'dialog', panelClass: ['dialog-2xl'],
    });
  }

  /** Danh sách phòng đang giữ chỗ cho khung «vì sao còn N phòng». */
  readonly loadHolds = (roomTypeId: number, date: string): Observable<ChannelSyncHoldData | null> => this.service.holds(roomTypeId, date).pipe(
    map((res) => (this.responseAdapter.mutation(res).ok && res.data ? { rows: holdRows(res.data.rows), summary: res.data } : null)),
    catchError(() => of(null)),
  );

  /** Đọc số Hotel Link đang giữ của khoảng đang hiện. Lâu: màn vẫn xem và sửa được, số cũ giữ nguyên. */
  async readChannel(): Promise<void> {
    this.form.markAllAsTouched();
    const board = this.dto;
    if (this.form.invalid || this.locked || this.reading || this.reloading || !board || board.notReady) return;
    const hotel = this.roleContext.currentDepartment;
    const turn = ++this.readTurn;
    const stale = (): boolean => mustStop(this.destroyed, hotel, this.roleContext.currentDepartment) || turn !== this.readTurn;
    this.reading = true;
    this.readError = '';
    this.cdr.markForCheck();
    try {
      const res = await firstValueFrom(this.service.readChannel({ from: board.from.slice(0, 10), days: this.range.days }));
      if (stale()) return;
      const verdict = this.responseAdapter.mutation(res);
      const data = verdict.ok ? res.data : null;
      if (data) {
        this.held = heldOf(data.cells, this.dto?.rooms ?? [], data.warning ?? '');
        // Ô hỏng giữ câu và danh sách; chú giải «đã đẩy» của lượt trước không còn đúng với số vừa đọc.
        for (const [key, outcome] of this.outcomes) if (outcome.state !== 'rejected' && outcome.state !== 'notSent') this.outcomes.delete(key);
        if (!this.pushSummary?.partial) this.pushSummary = null;
        this.read = true;
        this.readAt = data.readAt.slice(11, 16);
        this.readError = data.warning ?? '';
      } else {
        this.readError = verdict.message || this.translate.instant('channel-sync.readFailed');
        if (verdict.field === FIELD_NOT_READY) this.load();
      }
    } catch (err) {
      if (stale()) return;
      if (!this.surfaced.consume(err)) this.readError = this.translate.instant('channel-sync.readFailed');
    }
    this.reading = false;
    this.paint();
  }

  /** Bỏ mọi số sửa tay: mọi ô về số mặc định của PMS. */
  discard(): void {
    this.typed.clear();
    this.rebuild();
  }

  /** Đẩy các ô khác số Hotel Link đang giữ. Đọc lại số PMS mới nhất trước khi hỏi và sau khi bấm OK: số trên các kênh bán đổi ngay. */
  async push(): Promise<void> {
    if (!this.canPush || this.locked || this.reading || this.reloading) return;
    if (!pushTargets(this.rooms).length) return;
    // Còn ô sai (ngoài 0 … quỹ phòng): tô đỏ ở ô và đưa con trỏ tới ô đầu, chưa đẩy gì.
    if (this.cellForm.invalid) { await this.showInvalid(); return; }
    const hotel = this.roleContext.currentDepartment;
    const turn = this.readTurn;
    const stale = (): boolean => mustStop(this.destroyed, hotel, this.roleContext.currentDepartment) || turn !== this.readTurn;
    this.asking = true;
    this.syncLock();
    try {
      await runPush<ChannelSyncBoardDTO>({
        stale,
        shown: () => this.dto,
        read: () => this.readBoard(),
        apply: (board) => this.apply(board),
        targets: () => pushTargets(this.rooms),
        invalid: () => this.cellForm.invalid,
        showInvalid: () => this.showInvalid(),
        confirm: (targets) => this.confirmPush(targets),
        send: (targets) => this.send(targets, stale),
        readFailed: () => this.gSnack.error({ title: this.t('freshFailed') }),
        changed: (what, key) => {
          this.gSnack.warn({ title: this.t(what === 'mode' ? 'modeChanged' : 'numbersChanged') });
          if (key) this.focusKey(key);
        },
      });
    } finally {
      this.asking = false;
      this.syncLock();
    }
  }

  /** Tô đỏ ô sai và đưa con trỏ tới ô đầu. */
  private async showInvalid(): Promise<void> {
    this.cellForm.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.element.nativeElement);
  }

  /** Cuộn tới và đưa con trỏ vào ô có khoá `loại:ngày`, sau khi bảng đã vẽ số mới. */
  private focusKey(key: string): void {
    const [roomTypeId, date] = key.split(':');
    this.cdr.detectChanges();
    this.boardView?.focusCell(Number(roomTypeId), date);
  }

  /** Hộp xác nhận theo bản vừa đọc: chế độ, lần nhận đơn, số ô sửa tay. */
  private async confirmPush(targets: PushTarget[]): Promise<boolean> {
    const status = this.status;
    const lines = confirmLines(targets, {
      test: this.testMode, autoMinutes: status?.pushEnabled ? status.pushIntervalMinutes : null, pullStale: status?.pullStale === true,
      pullAt: status?.pullAt ? `${status.pullAt.slice(11, 16)} ${dayMonth(status.pullAt)}` : '',
    });
    const data: ConfirmationDialogData = {
      title: this.t('confirmTitle'), message: lines.map((line) => this.t(line.key, line.params)).join('\n'), okLabel: this.t('confirmOk'), variant: 'warn',
    };
    this.confirmRef = this.dialog.open(ConfirmationDialogComponent, { data, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return (await firstValueFrom(this.confirmRef.afterClosed())) === true;
  }

  /** Gửi và ghi kết quả TỪNG ô; một phần hỏng thì không báo thành công chung; không nhận được kết quả thì nói là chưa rõ. */
  private async send(targets: PushTarget[], stale: () => boolean): Promise<void> {
    this.pushing = true;
    this.pushSummary = null;
    this.readError = '';
    this.outcomes.clear();
    this.cdr.markForCheck();
    try {
      const res = await firstValueFrom(this.service.push(pushCellsOf(targets)));
      if (stale()) return;
      const verdict = this.responseAdapter.mutation(res);
      const data = verdict.ok ? res.data : null;
      if (data) this.report(data, targets);
      else if (serverErrorText(res)) this.readError = this.t('pushUnknown');
      else {
        this.gSnack.error({ title: verdict.message || this.t('pushFailed') });
        if (verdict.field === FIELD_NOT_READY) this.load();
      }
    } catch (err) {
      if (stale()) return;
      this.surfaced.consume(err);
      this.readError = this.t('pushUnknown');
    } finally {
      this.pushing = false;
      this.paint();
    }
  }

  /** Ghi kết quả vào sổ, đưa ô đã đẩy về số mặc định, báo một câu và nạp lại dải số. */
  private report(data: ChannelSyncPushDTO, targets: PushTarget[]): void {
    const summary = applyPush(data.cells, targets, { held: this.held, typed: this.typed, outcomes: this.outcomes });
    this.pushSummary = summary.partial || summary.tested ? summary : null;
    if (summary.partial) this.gSnack.error({ title: data.warning || this.t(summary.rejected ? 'partFailed' : 'partNotSent') });
    else if (data.test) this.gSnack.success({ title: this.t('testDone', { n: summary.tested }) });
    else if (!summary.pushed) this.gSnack.success({ title: this.t('allMatched', { n: summary.matched }) });
    else this.gSnack.success({ title: this.t('pushed', { n: summary.pushed }) });
    this.rebuild();
    this.load();
  }

  /** Lịch mới nhất của khoảng đang xem; null = không đọc được. Ngày đầu đã bị đóng thì về ngày hệ thống. */
  private async readBoard(): Promise<ChannelSyncBoardDTO | null> {
    const hotel = this.hotelTurn;
    try {
      const res = await firstValueFrom(this.service.board(this.range));
      if (hotel !== this.hotelTurn || this.destroyed) return null;
      const outcome = this.responseAdapter.mutation(res);
      const board = outcome.ok ? res.data ?? null : null;
      if (board) this.loadFailed = false;
      else if (outcome.field === 'From' && this.range.from) this.backToSystemDate(outcome.message);
      return board;
    } catch (err) {
      this.surfaced.consume(err);
      return null;
    }
  }

  /** Ngày đang xem không còn hợp lệ (đã đóng ngày khi màn đang mở): báo, bỏ số của khoảng đó rồi nạp từ ngày hệ thống. */
  private backToSystemDate(message: string | null | undefined): void {
    if (message) this.gSnack.warn({ title: message });
    this.clearRangeData();
    this.range = { from: null, days: this.range.days };
    this.load();
  }

  /** Khoá / mở thanh ngày theo `locked`. */
  private syncLock(): void {
    if (this.locked) this.form.disable({ emitEvent: false });
    else this.form.enable({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Khoảng đang chọn khác khoảng của lịch đang hiện. */
  private isNewRange(): boolean {
    return !!this.shown && (this.range.from !== this.shown.from || this.range.days !== this.shown.days);
  }

  /** Đặt «Từ ngày» (đi qua đường đổi ô như người dùng chọn). */
  private pickDate(iso: string): void {
    if (iso) this.form.controls.fromDate.setValue(toDate(iso));
  }

  /** Đổi ô của thanh ngày: loại phòng chỉ vẽ lại; từ ngày / số ngày thì nạp lại (còn số chưa đẩy ⇒ hỏi trước). */
  private onQueryChanged(): void {
    if (!this.dto) return;
    const from = dateValueToIso(this.form.controls.fromDate.value);
    const days = Number(this.form.controls.days.value);
    const shownFrom = this.range.from ?? this.dto.from.slice(0, 10);
    if (this.form.controls.fromDate.invalid || !from || !days || (from === shownFrom && days === this.range.days)) {
      this.rebuild();
      return;
    }
    if (!this.hasUnsavedChanges()) { this.changeRange(from, days); return; }
    if (this.asking) return;
    this.asking = true;
    const hotel = this.hotelTurn;
    confirmDiscard(this.dialog, this.translate).subscribe((discard) => {
      this.asking = false;
      if (this.destroyed || hotel !== this.hotelTurn) return;
      if (discard) this.changeRange(from, days);
      else this.form.patchValue({ fromDate: toDate(shownFrom), days: this.range.days }, { emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Sang khoảng khác: bỏ số của khoảng cũ (kể cả lượt đọc kênh còn đang bay); đang xem số kênh thì đọc lại sau khi lịch về. */
  private changeRange(from: string, days: number): void {
    const wanted = this.read || this.reading || this.readWanted;
    this.clearRangeData();
    this.readWanted = wanted;
    this.range = { from, days };
    this.load();
  }

  /** Bỏ số kênh, số sửa và kết quả của khoảng cũ; lượt đọc đang bay mất quyền ghi. */
  private clearRangeData(): void {
    this.readTurn++;
    this.reading = false;
    this.read = false;
    this.readWanted = false;
    this.readAt = '';
    this.readError = '';
    this.pushSummary = null;
    this.failedRange = null;
    this.boardView?.closeTip();
    // Ô còn trên màn trong lúc nạp trả về số PMS: không để số đã bỏ quay lại sổ «sửa tay».
    for (const key of this.typed.keys()) this.cellForm.controls[key]?.setValue(this.baseOf(key), { emitEvent: false });
    this.held.clear();
    this.typed.clear();
    this.outcomes.clear();
    this.failures = { lines: [], more: 0 };
  }

  /** Đổ một bản đọc vào màn. */
  private apply(dto: ChannelSyncBoardDTO): void {
    const first = !this.dto;
    // Chưa sẵn sàng thì máy chủ trả bảng rỗng: giữ số đang gõ, bật lại là còn.
    if (!dto.notReady) dropGoneRooms([this.typed, this.outcomes], dto.rooms);
    const allRooms = first || (this.form.controls.roomTypeIds.value ?? []).length === this.roomChoices.length;
    this.dto = dto;
    this.roomChoices = dto.rooms.map((r) => ({ id: r.roomTypeId, name: r.roomTypeName }));
    const selected = this.form.controls.roomTypeIds.value ?? [];
    this.form.controls.roomTypeIds.setValue(allRooms ? this.roomChoices.map((r) => r.id) : selected.filter((id) => this.roomChoices.some((r) => r.id === id)), { emitEvent: false });
    if (!dto.notReady) {
      this.systemDate = dto.systemDate.slice(0, 10);
      // Không nêu ngày thì máy chủ trả từ ngày nhỏ nhất; bản nêu ngày chỉ được đẩy mốc lên theo ngày hệ thống.
      this.firstDate = this.range.from === null ? dto.from.slice(0, 10) : this.firstDate > this.systemDate ? this.firstDate : this.systemDate;
      this.minDate = toDate(this.firstDate);
      this.range = { from: dto.from.slice(0, 10), days: this.range.days };
      this.shown = this.range;
      this.failedRange = null;
      this.form.controls.fromDate.setValue(toDate(dto.from), { emitEvent: false });
    }
    this.rebuild();
  }

  /** Lịch bị từ chối: lỗi của ô về đúng ô trên thanh ngày. */
  private rejected(field: string | null | undefined, message: string | null | undefined): void {
    const control = field === 'From' ? this.form.controls.fromDate : field === 'Days' ? this.form.controls.days : null;
    if (control && message) {
      control.setErrors({ server: { message } });
      control.markAsTouched();
    }
    if (message) this.gSnack.warn({ title: message });
  }

  /** Kết thúc một lượt nạp lịch; đang chờ đọc kênh thì đọc. */
  private loaded(ok: boolean): void {
    this.reloading = false;
    this.loadFailed = !ok;
    // Khoảng mới nạp hỏng: ô ngày quay về khoảng của lịch đang hiện, chọn lại ngày kia sẽ nạp lại.
    if (!ok && this.isNewRange()) {
      this.failedRange = this.range;
      this.range = this.shown!;
      this.readWanted = false;
      this.form.patchValue({ fromDate: toDate(this.range.from!), days: this.range.days }, { emitEvent: false });
      this.rebuild();
    }
    this.gate.stop();
    this.cdr.markForCheck();
    if (ok && this.readWanted) {
      this.readWanted = false;
      void this.readChannel();
    }
  }

  /** Loại phòng đang được chọn. */
  private roomsShown(): ChannelSyncRoomDTO[] {
    const selected = new Set(this.form.controls.roomTypeIds.value ?? []);
    return (this.dto?.rooms ?? []).filter((room) => selected.has(room.roomTypeId));
  }

  /** Số mặc định theo PMS của một ô. */
  private baseOf(key: string): number {
    for (const room of this.dto?.rooms ?? []) {
      const cell = room.cells.find((c) => cellKey(room.roomTypeId, c.date) === key);
      if (cell) return cell.base;
    }
    return 0;
  }

  /** Dựng ô nhập cho lịch: số đã sửa tay, không có thì số đã đẩy hoặc số mặc định theo PMS. Ô còn nguyên khoá thì giữ (không mất con trỏ). */
  private rebuild(): void {
    const locked: string[] = [];
    const previous = this.cellForm.controls;
    const controls: Record<string, FormControl<number | null>> = {};
    for (const room of this.roomsShown()) {
      const max = room.inactive ? 0 : room.total;
      for (const cell of room.cells) {
        const key = cellKey(room.roomTypeId, cell.date);
        // Ngoài «Số ngày đẩy trước» (người khác vừa rút ngắn): số tay không còn đẩy được, bỏ.
        if (isLocked(cell.date, this.dto?.pushUntil)) { locked.push(key); this.typed.delete(key); }
        const value = cellValue(this.typed, key, cell.base);
        const control = previous[key] ?? new FormControl<number | null>(value);
        control.setValidators([Validators.required, Validators.min(0), Validators.max(max), wholeNumber]);
        control.setValue(value, { emitEvent: false });
        controls[key] = control;
      }
    }
    this.cellForm = new FormGroup(controls);
    const fresh = this.appCommon.getAllControlOptions(this.cellForm, '');
    const options: Record<string, ControlOptions> = {};
    for (const key of Object.keys(fresh)) {
      options[key] = previous[key] ? this.cellOptions[key] : fresh[key];
      options[key].label = '';
    }
    this.cellOptions = options;
    this.cellChanges?.unsubscribe();
    this.cellChanges = this.cellForm.valueChanges.subscribe(() => this.paint());
    // Đang nạp khoảng khác (đổi loại phòng giữa chừng cũng dựng lại): ô của khoảng cũ vẫn khoá.
    if (this.viewer || (this.reloading && this.isNewRange())) this.cellForm.disable({ emitEvent: false });
    else this.cellForm.enable({ emitEvent: false });
    for (const key of locked) controls[key].disable({ emitEvent: false });
    this.paint();
  }

  /** Vẽ lại lịch từ số đang nằm trong ô và số bên Hotel Link. */
  private paint(): void {
    const rooms = this.roomsShown();
    const systemDate = this.systemDate;
    this.boardDays = (rooms[0]?.cells ?? []).map((cell, i) => {
      const date = cell.date.slice(0, 10);
      const weekday = weekdayOf(date);
      return { key: `d${i}`, date, weekday, short: dayMonth(date), month: Number(date.slice(5, 7)), year: date.slice(0, 4), today: date === systemDate, weekend: weekday === 0 || weekday === 6 };
    });
    for (const room of rooms) {
      for (const cell of room.cells) {
        const key = cellKey(room.roomTypeId, cell.date);
        const control = this.cellForm.controls[key];
        if (!control) continue;
        // Số sai phải đỏ ngay khi gõ, không đợi rời ô (lõi chỉ tô đỏ ô đã chạm).
        if (control.invalid) control.markAsTouched();
        if (this.viewer) continue;
        keepTyped(this.typed, key, control.value, cell.base);
        // Kết cục của ô chỉ mất khi CHÍNH ô đó mang số khác số đã gửi.
        const outcome = this.outcomes.get(key);
        if (outcome && outcome.quantity !== control.value) this.outcomes.delete(key);
      }
    }
    this.rooms = paintRooms({
      rooms, held: this.held, outcomes: this.outcomes, pushUntil: this.dto?.pushUntil,
      valueOf: (key) => this.cellForm.controls[key]?.value ?? null,
      invalidOf: (key) => this.cellForm.controls[key]?.invalid === true,
      optionsOf: (key) => this.cellOptions[key],
      noteOf: (key) => {
        const outcome = this.outcomes.get(key);
        if (!outcome) return '';
        if (outcome.state === 'rejected') return outcome.message;
        return outcome.state === 'notSent' && outcome.message ? outcome.message : this.t(`cellState.${outcome.state}`);
      },
    });
    this.failures = failureLines(this.rooms, this.outcomes);
    this.pushSummary = remainingSummary(this.pushSummary, this.outcomes);
    this.cdr.markForCheck();
  }

  /** Chữ dựng bằng `instant`: dựng lại khi đổi ngôn ngữ. */
  private buildTexts(): void {
    this.dayChoices = DAY_CHOICES.map((id) => ({ id, name: this.t('daysOption', { n: id }) }));
  }

  /** Dịch một khoá i18n của màn. */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
