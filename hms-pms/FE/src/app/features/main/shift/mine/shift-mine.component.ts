// mine/shift-mine.component.ts — «Ca của tôi» (tab mặc định của trang Ca làm việc; F-10-01 Mở ca · F-10-02 Đóng ca; bản mẫu UI đã duyệt `_contracts/modules/Shift/ui-design.md`). Mở ca và đóng ca NGAY TRÊN TRANG;
// khối «Trong ca» dùng lại hộp và API của module Nộp quỹ / chi (ShiftCashMovement), không đổi nghiệp vụ module đó.
// Đóng ca MỘT bước (dev 2026-12-11 / 12): cột phải LUÔN có bảng «Tiền trong ca» (bấm số của một khoản ⇒ hộp «Chi tiết»); bấm «Đóng ca» mở HỘP nhập số đếm (ShiftCloseFormComponent) — hộp tự đọc phiếu đóng ca
// (`GetCloseSheet`, quyền Close) nên số luôn mới, chênh lệch tính ngay khi gõ. Ghi / huỷ khoản, sửa tiền đầu ca ⇒ nạp lại ca và phiếu.
// Thành phần sống suốt khi chuyển tab (trang chỉ ẩn nó) nên ô đang gõ không mất. Dừng sau mỗi await khi rời trang / khách sạn đổi (lessons #25).
// Kế thừa BaseMainModuleComponent CHỈ để có roleKey / dialog / responseAdapter / hook đổi ngữ cảnh — KHÔNG lưới (isStaticData).
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Injector, OnDestroy, OnInit, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseMainModuleComponent, TableColumnConfig } from '@ui/base/base-main-module.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { SCM_TYPE, ShiftCashMovementItemDTO } from '../../shift-cash-movement/shift-cash-movement.model';
import { ShiftCashMovementService } from '../../shift-cash-movement/shift-cash-movement.service';
import { canVoid, cashRoleKeys } from '../../shift-cash-movement/shift-cash-movement.util';
import { ShiftCashMovementAddFormComponent } from '../../shift-cash-movement/add/shift-cash-movement-add-form.component';
import { ShiftCashMovementDetailComponent } from '../../shift-cash-movement/detail/shift-cash-movement-detail.component';
import { ShiftCashMovementNoteDialogComponent } from '../../shift-cash-movement/note/shift-cash-movement-note-dialog.component';
import {
  SHIFT_ROLE_ACTIONS, SHIFT_STATUS, SHIFT_TEXT_MAX, ShiftCloseSheetDTO, ShiftCurrentDTO, ShiftDTO, ShiftLineKind, ShiftOpenContextDTO, ShiftSaveResultDTO,
} from '../shift.model';
import { ShiftService } from '../shift.service';
import { openShiftCashLines } from '../lines/shift-cash-lines-dialog.component';
import {
  MineActions, buildOpenPayload, cleanText, failClosedRoleKeys, fingerprintOf, isWholeMoney, mineActions, mustStop, openBlocked, openDurationText,
  openingReasonRequired, otherSystemDay, outcomeKind,
} from '../shift.util';
import { dupIsSame, newShiftIntent, sendWithIntent } from '../shift.intent';
import { ShiftActivityBlockComponent } from '../parts/shift-activity-block.component';
import { ShiftMoneyBlockComponent } from '../parts/shift-money-block.component';
import { ShiftOpenBlockComponent } from '../parts/shift-open-block.component';
import { ShiftPendingBlockComponent } from '../parts/shift-pending-block.component';
import { ShiftReportComponent } from '../report/shift-report.component';
import { ShiftCloseFormComponent } from '../close/shift-close-form.component';
import { ShiftEditOpeningFormComponent } from '../edit-opening/shift-edit-opening-form.component';
import { ShiftNoteDialogComponent } from '../note/shift-note-dialog.component';

/** Số khoản tối đa nạp cho khối «Trong ca» (bằng trần cỡ trang của máy chủ). */
const MOVEMENT_PAGE_SIZE = 100;

interface TopNote {
  tone: 'warn' | 'error' | 'info';
  text: string;
}

@Component({
  selector: 'app-shift-mine',
  templateUrl: './shift-mine.component.html',
  styleUrl: './shift-mine.component.scss',
  imports: [
    SharedModule, DatePipe, GErrorStateComponent, GSkeletonComponent, ShiftActivityBlockComponent, ShiftMoneyBlockComponent, ShiftOpenBlockComponent, ShiftPendingBlockComponent,
  ],
  providers: [ShiftService, ShiftCashMovementService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftMineComponent extends BaseMainModuleComponent<ShiftDTO, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';
  override tableColumnSettingKey = 'Shift';
  override columnConfigs: TableColumnConfig[] = [];
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;

  /** Số yêu cầu chờ duyệt hoặc số khoản chi chờ xác nhận có thể đã đổi (đóng vượt ngưỡng, rút yêu cầu, ghi / huỷ khoản). */
  readonly changed = output<void>();
  /** Ngày hệ thống + giờ trong ngày của giờ mở ca (decisions #43). */
  readonly otherSystemDay = otherSystemDay;
  /** «Xem ca chưa đóng» khi việc mở ca bị chặn. */
  readonly viewUnclosed = output<void>();
  /** Mỗi lần nạp xong ca hiện tại (hoặc nạp lỗi): id ca của chính người dùng, `null` = không có ca / lỗi. Trang cha dùng để quyết liên kết `?shiftId=` (D7). */
  readonly currentChecked = output<number | null>();

  state: 'loading' | 'ready' | 'failed' = 'loading';
  reloading = false;
  busy = false;
  topNote: TopNote | null = null;
  current: ShiftCurrentDTO | null = null;
  context: ShiftOpenContextDTO | null = null;
  /** Phiếu đóng ca đọc cho bảng «Tiền trong ca» (null = đang nạp lần đầu / nạp lỗi / không được đọc): số tiền phải có trong két chỉ đến từ đây (hộp Đóng ca tự đọc phiếu của nó). */
  sheet: ShiftCloseSheetDTO | null = null;
  sheetFailed = false;
  /** Ca vừa đóng thành công (chủ ca thấy đủ số vì ca Closed — R-10-02-41). */
  closed: ShiftSaveResultDTO | null = null;
  movements: ShiftCashMovementItemDTO[] = [];
  movementTotal = 0;
  movementsFailed = false;
  openNoteOpen = false;
  /** Khoá quyền của module Nộp quỹ / chi (Index · Detail · Add · Void) — fail-closed. */
  cashRole: Record<string, string | number> = {};

  readonly openForm: FormGroup;
  openOptions: Record<string, ControlOptions> = {};

  private openIntent!: RequestIntent;
  private loadSubscription?: Subscription;
  private movementSubscription?: Subscription;
  private sheetSubscription?: Subscription;
  private openingLines = false;
  private cancelLines?: () => void;
  private destroyed = false;
  private hotel = this.roleContext.currentDepartment;
  private readonly cashService: ShiftCashMovementService;
  private readonly host: ElementRef<HTMLElement>;

  /** Dựng form Mở ca và bộ giữ mã RequestIntent (Mở). */
  constructor(injector: Injector) {
    super(injector, ShiftService);
    this.cashService = injector.get(ShiftCashMovementService);
    this.host = injector.get<ElementRef<HTMLElement>>(ElementRef);
    const fb = injector.get(FormBuilder);
    this.openForm = fb.group({
      openingCash: [null, [Validators.required, (c: AbstractControl) => this.wholeMoneyRule(c, 'shift.err.openingCash')]],
      openingReason: [null, [(c: AbstractControl) => this.openingReasonRule(c), Validators.maxLength(SHIFT_TEXT_MAX)]],
      shiftDefinitionId: [null],
      openNote: [null, [Validators.maxLength(SHIFT_TEXT_MAX)]],
    });
    this.openForm.get('openingCash')!.valueChanges.pipe(takeUntilDestroyed(injector.get(DestroyRef))).subscribe(() => this.openForm.get('openingReason')!.updateValueAndValidity({ emitEvent: false }));
    this.newIntents();
  }

  /** Nạp khoá quyền của Ca và của Nộp quỹ / chi, áp FAIL-CLOSED cho hành động chưa đăng ký ở SSO (nút ẩn). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const controllers: { id: string; roleActions?: { actionName?: string; hashRole?: string }[] }[] = this.categoryData?.roleControllers ?? [];
    failClosedRoleKeys(this.roleKey, controllers.some((m) => m.id === this.moduleName), SHIFT_ROLE_ACTIONS);
    this.cashRole = cashRoleKeys(controllers);
  }

  /** Gắn nhãn dịch cho các ô, chạy vòng đời lớp nền rồi nạp ca của tôi. */
  override ngOnInit() {
    this.openOptions = this.appCommon.getAllControlOptions(this.openForm, 'shift.form');
    super.ngOnInit();
    this.load();
  }

  /** Đánh dấu đã rời trang và huỷ các lượt nạp đang chờ để lệnh đang bay không ghi đè. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
    this.movementSubscription?.unsubscribe();
    this.sheetSubscription?.unsubscribe();
    this.cancelLines?.();
  }

  /** Đổi khách sạn ⇒ bỏ mọi thứ của khách sạn cũ rồi nạp lại; làm mới tài khoản CÙNG khách sạn thì giữ nguyên phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.hotel, this.roleContext.currentDepartment)) return;
    this.hotel = this.roleContext.currentDepartment;
    this.cancelLines?.();   // hộp «Chi tiết» đang chờ nạp của khách sạn cũ thì không mở nữa
    this.openingLines = false;
    this.current = null;
    this.context = null;
    this.closed = null;
    this.topNote = null;
    this.movements = [];
    this.resetClose();
    this.openForm.reset();
    this.openNoteOpen = false;
    this.newIntents();
    this.load();
  }

  // ── Đọc ──

  /** Người dùng bấm «Làm mới» (hoặc đổi tham số ca): bỏ cảnh báo của lần thao tác trước rồi nạp lại. */
  refresh(): void {
    this.topNote = null;
    this.load();
  }

  /** Nạp ca của tôi (nạp lại giữ nội dung cũ trên màn); có ca thì nạp tiếp các khoản, chưa có thì nạp ngữ cảnh Mở ca. */
  load(): void {
    this.loadSubscription?.unsubscribe();
    if (this.current) this.reloading = true;
    else this.state = 'loading';
    this.loadSubscription = this.service.current().subscribe({
      next: (res) => {
        const current = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftCurrentDTO>(res) : null;
        if (!current) {
          this.loadFailed();
          return;
        }
        if (this.current && (this.current.shiftId !== current.shiftId || this.current.status !== current.status)) this.resetClose();
        this.current = current;
        this.currentChecked.emit(current.hasShift ? current.shiftId : null);
        if (current.hasShift) {
          this.context = null;
          this.loadMovements();
          if (current.status === SHIFT_STATUS.Open) this.loadSheet();
          this.settle();
        } else {
          this.movements = [];
          this.loadContext();
        }
      },
      error: () => this.loadFailed(),
    });
  }

  /** Nạp ngữ cảnh Mở ca: số bàn giao, ca chọn sẵn, danh sách ca và lý do chặn. Ô người dùng đã sửa thì giữ. */
  private loadContext(): void {
    this.loadSubscription = this.service.openContext().subscribe({
      next: (res) => {
        const context = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftOpenContextDTO>(res) : null;
        if (!context) {
          this.loadFailed();
          return;
        }
        this.context = context;
        if (this.openForm.pristine) this.openForm.patchValue({ openingCash: context.suggestedOpeningCash, shiftDefinitionId: context.preselectedDefinitionId }, { emitEvent: false });
        this.openForm.get('openingReason')!.updateValueAndValidity({ emitEvent: false });
        this.settle();
      },
      error: () => this.loadFailed(),
    });
  }

  /** Nạp các khoản nộp quỹ / chi của ca đang mở (mới nhất trước) — chỉ khi có quyền xem của module đó. */
  loadMovements(): void {
    this.movementSubscription?.unsubscribe();
    this.movementsFailed = false;
    if (!this.hasRole(this.cashRole['Index'])) {
      this.movements = [];
      return;
    }
    this.movementSubscription = this.cashService.searchPaged({ pageIndex: 1, pageSize: MOVEMENT_PAGE_SIZE }).subscribe({
      next: (res) => {
        if (!this.responseAdapter.mutation(res).ok) {
          this.movementsFailed = true;
        } else {
          const paged = this.responseAdapter.paged<ShiftCashMovementItemDTO>(res);
          this.movements = paged.rows;
          this.movementTotal = paged.total;
        }
        this.cdr.markForCheck();
      },
      error: () => { this.movementsFailed = true; this.cdr.markForCheck(); },
    });
  }

  /** Nạp phiếu đóng ca (quyền Close) cho bảng «Tiền trong ca»; đang nạp lại thì giữ số cũ trên màn, lỗi thì bỏ số cũ. */
  private loadSheet(): void {
    this.sheetSubscription?.unsubscribe();
    if (!this.hasRole(this.roleKey.Close)) return;
    this.sheetFailed = false;
    this.sheetSubscription = this.service.closeSheet().subscribe({
      next: (res) => {
        const sheet = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<ShiftCloseSheetDTO>(res) : null;
        this.setSheet(sheet, !sheet);
      },
      error: () => this.setSheet(null, true),
    });
  }

  /** Nhận kết quả lượt nạp phiếu. */
  private setSheet(sheet: ShiftCloseSheetDTO | null, failed: boolean): void {
    this.sheet = sheet;
    this.sheetFailed = failed;
    this.cdr.markForCheck();
  }

  /** Kết thúc một lượt nạp: hiện nội dung, tắt cờ đang nạp lại. */
  private settle(): void {
    this.state = 'ready';
    this.reloading = false;
    this.cdr.markForCheck();
  }

  /** Lỗi nạp: lần đầu hiện màn lỗi; đã có nội dung thì giữ nội dung cũ và báo ở đầu. */
  private loadFailed(): void {
    this.reloading = false;
    this.currentChecked.emit(this.current?.hasShift ? this.current.shiftId : null);
    if (this.sheet) this.setSheet(null, true);   // không nạp được ca ⇒ bỏ số cũ và hiện «Thử lại», không để khung chờ mãi
    if (this.current && this.state === 'ready') this.topNote = { tone: 'warn', text: this.translate.instant('shift.mineLoadError') };
    else this.state = 'failed';
    this.cdr.markForCheck();
  }

  // ── Giá trị suy ra ──

  /** Trạng thái các nút theo ca hiện tại và việc Mở ca có bị chặn không. */
  get actions(): MineActions { return mineActions(this.current, openBlocked(this.context?.blockedCode)); }

  /** Thời gian đã mở của ca dạng «Hh Mm». */
  get durationText(): string { return openDurationText(this.current?.openMinutes ?? 0); }

  /** Ca đang chờ duyệt đóng. */
  get isPending(): boolean { return this.current?.hasShift === true && this.current.status === SHIFT_STATUS.PendingClose; }

  /** Ghi được khoản mới: có quyền Add của Nộp quỹ / chi và ca đang mở. */
  get canAddMovement(): boolean { return !this.isPending && this.hasRole(this.cashRole['Add']); }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  // ── Luật ô nhập ──

  /** Số tiền nguyên đồng từ 0, tối đa 13 chữ số (trống do `required` lo). */
  private wholeMoneyRule(control: AbstractControl, messageKey: string): { [key: string]: unknown } | null {
    const value = control.value;
    if (value === null || value === undefined || value === '') return null;
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey } };
  }

  /** Lý do mở ca bắt buộc khi tiền nhập khác số bàn giao (R-10-01-12). */
  private openingReasonRule(control: AbstractControl): { [key: string]: unknown } | null {
    const opening = control.parent?.get('openingCash')?.value;
    return openingReasonRequired(opening, this.context?.suggestedOpeningCash) && cleanText(control.value) === null ? { required: true } : null;
  }

  /** Nút «Dùng số bàn giao» điền lại số bàn giao. */
  useSuggested(): void {
    this.openForm.get('openingCash')!.setValue(this.context?.suggestedOpeningCash ?? null);
    this.openForm.markAsDirty();
  }

  /** Nhảy tới ô lỗi đầu tiên sau khi bấm nút chính của một form trên trang. */
  private async jumpToInvalid(): Promise<void> {
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }

  // ── Trạng thái đóng ca ──

  /** Làm trống số liệu đóng ca đang giữ (ca khác, vừa đóng xong, đổi khách sạn). */
  private resetClose(): void {
    this.sheetSubscription?.unsubscribe();
    this.sheet = null;
    this.sheetFailed = false;
  }

  /** Tạo bộ ý định ghi (RequestIntent) theo tài khoản và khách sạn đang chọn. */
  private newIntents(): void {
    const account = this.roleContext.accountInfo?.id;
    const department = this.roleContext.currentDepartment;
    this.openIntent = newShiftIntent(account, department, 'open');
  }

  // ── Lệnh ghi ──

  /** Mở ca tại chỗ: OK / ERR-DUP cùng nội dung ⇒ báo xong rồi nạp ca; từ chối ⇒ giữ mọi giá trị, thông điệp ở đầu hoặc ngay trên ô. */
  async openShift(): Promise<void> {
    if (this.busy || !this.actions.canOpen || !this.hasRole(this.roleKey.Open)) return;
    this.openForm.markAllAsTouched();
    if (this.openForm.invalid) {
      await this.jumpToInvalid();
      return;
    }
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildOpenPayload(this.openForm.getRawValue(), '');
      const sent = await sendWithIntent(this.openIntent, fingerprintOf(draft), (requestId) => this.service.open({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind === 'dup' && !dupIsSame(sent)) {
        this.topNote = { tone: 'warn', text: this.translate.instant('shift.duplicateCheck') };
        this.load();
        return;
      }
      if (kind === 'ok' || kind === 'dup') {
        this.gSnack.success({ title: this.translate.instant(kind === 'dup' ? 'shift.openDuplicate' : 'shift.opened') });
        this.openForm.reset();
        this.openNoteOpen = false;
        this.resetClose();
        this.load();
        return;
      }
      const field = kind === 'field' ? sent.outcome.field.charAt(0).toLowerCase() + sent.outcome.field.slice(1) : '';
      // Số bàn giao đã đổi sau lúc nạp trang: máy chủ đòi lý do nhưng ô lý do đang ẩn ⇒ báo ở đầu trang và nạp lại số bàn giao, không gắn lỗi vào ô không vẽ.
      if (field === 'openingReason' && !openingReasonRequired(this.openForm.get('openingCash')!.value, this.context?.suggestedOpeningCash)) {
        this.topNote = { tone: 'warn', text: sent.outcome.message || this.translate.instant('shift.saveFailed') };
        this.loadContext();
        return;
      }
      if (field && this.openForm.get(field)?.enabled) {
        if (field === 'openNote') this.openNoteOpen = true;
        placeServerFieldError(this.openForm, field, sent.outcome.message);
        await this.jumpToInvalid();
        return;
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('shift.saveFailed') };
      if (kind === 'blocked' && openBlocked(sent.outcome.code) && this.context) this.context = { ...this.context, blockedCode: sent.outcome.code, blockedMessage: sent.outcome.message };
    } catch {
      // lỗi mạng: interceptor đã báo; giữ giá trị + mã chờ để bấm lại
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Mở hộp Đóng ca (hộp tự đọc phiếu mới và có sẵn cảnh báo khoản chi chờ); máy chủ nhận lệnh ⇒ `afterClose`. */
  closeShift(): void {
    if (this.isPending || !this.hasRole(this.roleKey.Close)) return;
    this.dialog.open(ShiftCloseFormComponent, {
      data: {
        dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, pendingPayoutCount: this.current?.pendingPayoutCount ?? 0,
        onClosed: (result: ShiftSaveResultDTO | null) => this.afterClose(result), onStale: () => this.load(),
      },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Máy chủ đã nhận lệnh đóng ca: báo các tab khác, hiện tóm tắt «Vừa đóng» (hoặc cảnh báo chờ duyệt ở đầu trang) rồi nạp lại. */
  private afterClose(result: ShiftSaveResultDTO | null): void {
    this.changed.emit();
    if (result?.needsApproval) this.topNote = { tone: 'warn', text: result.message ?? this.translate.instant('shift.needsApproval') };
    else this.closed = result;
    this.resetClose();
    this.load();
  }

  /** Mở hộp «Chi tiết tiền mặt trong ca» đúng thẻ của khoản vừa bấm (chỉ đọc; cần quyền Đóng như phiếu). Đang chờ trang đầu thì bỏ lượt bấm thêm. */
  showLines(kind: ShiftLineKind): void {
    if (this.isPending || !this.hasRole(this.roleKey.Close) || this.openingLines) return;
    this.cancelLines = openShiftCashLines(this.dialog, this.service, {
      dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, kind, sheet: this.sheet,
      // Có dòng mới ghi trong lúc hộp mở ⇒ số của «Tiền trong ca» đã cũ: nạp lại ca và phiếu.
      onStale: () => this.load(),
    }, (busy) => { this.openingLines = busy; });
  }

  // ── Hộp ──

  /** Mở hộp Sửa tiền đầu ca; lưu xong (hoặc máy chủ báo dữ liệu cũ) thì nạp lại ca và phiếu. */
  editOpening(): void {
    if (!this.current || !this.hasRole(this.roleKey.Open)) return;
    const refresh = (): void => this.load();
    this.dialog.open(ShiftEditOpeningFormComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, currentOpeningCash: this.current.openingCash, onStale: refresh },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    }).afterClosed().subscribe((saved) => { if (saved) refresh(); });
  }

  /** Mở hộp Rút yêu cầu đóng ca (lý do bắt buộc). */
  withdraw(): void {
    if (!this.hasRole(this.roleKey.WithdrawClose)) return;
    this.dialog.open(ShiftNoteDialogComponent, {
      data: {
        dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, kind: 'withdraw',
        onChanged: () => { this.resetClose(); this.changed.emit(); this.load(); },
      },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Mở hộp ghi Nộp quỹ / Chi tiền mặt; người đọc được phiếu đóng ca thì hộp hiện «Trong két phải có». */
  addMovement(kind: 'drop' | 'payout'): void {
    if (!this.canAddMovement) return;
    this.dialog.open(ShiftCashMovementAddFormComponent, {
      data: {
        dto: null, modulePrefix: 'shift-cash-movement', moduleName: 'ShiftCashMovement', roleKey: this.cashRole, type: kind === 'drop' ? SCM_TYPE.NopKet : SCM_TYPE.ChiTienMat,
        showDrawer: this.hasRole(this.roleKey.Close), onChanged: () => this.afterMovement(),
      },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Mở hộp xem một khoản (chỉ đọc). */
  viewMovement(row: ShiftCashMovementItemDTO): void {
    if (!this.hasRole(this.cashRole['Detail'])) return;
    this.dialog.open(ShiftCashMovementDetailComponent, {
      data: { dto: row, modulePrefix: 'shift-cash-movement', moduleName: 'ShiftCashMovement', roleKey: this.cashRole }, autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** Mở hộp Huỷ khoản của module Nộp quỹ / chi. */
  voidMovement(row: ShiftCashMovementItemDTO): void {
    if (!this.hasRole(this.cashRole['Void']) || !canVoid(row)) return;
    this.dialog.open(ShiftCashMovementNoteDialogComponent, {
      data: { dto: row, modulePrefix: 'shift-cash-movement', moduleName: 'ShiftCashMovement', roleKey: this.cashRole, kind: 'void', onChanged: () => this.afterMovement() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Khoản đổi ⇒ tiền phải có trong két đổi: nạp lại ca (số khoản chi chờ), bảng khoản và phiếu; báo trang đếm lại khoản chờ. */
  private afterMovement(): void {
    this.load();
    this.changed.emit();
  }

  /** Mở báo cáo bàn giao của ca vừa đóng (quyền Detail). */
  openReport(): void {
    if (!this.closed || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ShiftReportComponent, {
      data: { dto: { id: this.closed.shiftId } as ShiftDTO, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** «Mở ca mới» sau khi vừa đóng. */
  openAnother(): void {
    this.closed = null;
    this.topNote = null;
    this.openForm.reset();
    this.load();
  }
}
