// ticket-price-for-day.component.ts — M1 «Giá theo ngày» (screens.yaml TicketPriceForDayBoard; F-04-01 mục «Giao diện», decisions #20…#28): hàng lọc → thanh «Áp cho · Áp dụng · Xoá giá» → lưới loại phòng × ngày có ô «Giá mới» cạnh tên loại phòng.
// Trạng thái: NGỮ CẢNH = lần Tìm kiếm gần nhất thành công (R-04-01-19) — đổi một ô chọn ⇒ xoá lưới; gõ giá là lưới hiện ngay giá mới (tính trên màn, không gọi máy chủ — R-04-01-20, 21), «Áp dụng» mới ghi.
// Thanh giá mới + lưới = parts/ (khối hiển thị thuần); mọi phép tính nằm ở ticket-price-for-day.util.ts (có test node).
// Kế thừa BaseMainModuleComponent CHỈ để có g-header / roleKey / «Lịch sử» (isStaticData — không máy bảng).

import { ChangeDetectionStrategy, Component, ElementRef, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { RANGE_MESSAGE_ERROR_KEY, requiredWithMessage } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import {
  DayPriceContextCommand, DayPriceGridDTO, DayPriceGridRowDTO, DayPriceOptionsDTO, DayPriceRoomTypeOptionDTO,
} from './ticket-price-for-day.model';
import { TicketPriceForDayService } from './ticket-price-for-day.service';
import {
  DAY_PRICE_WEEKDAYS, DayPriceRowView, DayPriceStagedCell, buildApplyCommand, buildDeleteCommand, buildRows, countDeletable, deleteBlockKey,
  confirmOutcome, datesInRange, dateValueToIso, dayRangeIssue, displayDate, firstAbnormal, groupChoices, isGridLoaded, isHotelSwitch, isRoomTypeRejection, isValidDayPrice, keepOfferedRoomTypes, priceText, readSearch,
  sameContext, stagePrices, monthRange,
} from './ticket-price-for-day.util';
import { TicketPriceForDayCopyComponent } from './copy/ticket-price-for-day-copy.component';
import { TpfdPriceBarComponent } from './parts/tpfd-price-bar.component';
import { TpfdPriceGridComponent } from './parts/tpfd-price-grid.component';

/** Ô giá: trống được; có chữ thì phải là số nguyên đồng 0..9.999.999.999.999 (R-04-01-8) — sai thì đúng ô đó đỏ kèm câu lỗi (ô trong bảng: viền đỏ + biểu tượng, rê chuột đọc câu). */
const dayPriceValidator = (control: AbstractControl): ValidationErrors | null =>
  control.value === null || control.value === undefined || control.value === '' || isValidDayPrice(control.value)
    ? null
    : { [RANGE_MESSAGE_ERROR_KEY]: { messageKey: 'ticket-price-for-day.err.priceInvalid' } };

@Component({
  selector: 'app-ticket-price-for-day',
  templateUrl: './ticket-price-for-day.component.html',
  styleUrl: './ticket-price-for-day.component.scss',
  imports: [SharedModule, RouterLink, GErrorStateComponent, GSkeletonComponent, TpfdPriceBarComponent, TpfdPriceGridComponent],
  providers: [TicketPriceForDayService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceForDayComponent extends BaseMainModuleComponent<DayPriceGridRowDTO, TicketPriceForDayService> implements OnInit, OnDestroy {
  override moduleName = 'TicketPriceForDay';   // = id adm.RoleController (script sso-083) — quyền + «Lịch sử»
  override modulePrefix = 'ticket-price-for-day';
  override tableColumnSettingKey = 'TicketPriceForDay';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  readonly weekdays = DAY_PRICE_WEEKDAYS;

  filterForm!: FormGroup;
  priceForm!: FormGroup;
  roomPriceForm!: FormGroup;
  filterOptions: Record<string, ControlOptions> = {};
  priceOptions: Record<string, ControlOptions> = {};
  /** Ô «Giá mới» theo loại phòng (`r<roomTypeId>`) — ô của lõi chỉ vẽ được lỗi khi nối qua `[options]`; không đặt nhãn (cột đã có tiêu đề). */
  roomPriceOptions: Record<string, ControlOptions> = {};

  options: DayPriceOptionsDTO | null = null;
  roomChoices: DayPriceRoomTypeOptionDTO[] = [];
  groupSelect: { id: number; name: string }[] = [];

  loadState: 'idle' | 'loading' | 'error' | 'ready' = 'idle';
  errorMessage = '';
  grid: DayPriceGridDTO | null = null;
  context: DayPriceContextCommand | null = null;
  private pendingContext: DayPriceContextCommand | null = null;

  /** Các ô đang đổi theo giá đang gõ (chưa ghi). */
  staged: DayPriceStagedCell[] = [];
  abnormalCount = 0;
  /** Đang bật «chỉ điền ô trống hoặc giá 0» mà giá gõ không đổi được ô nào. */
  noMissing = false;
  /** Khoá bản dịch của lý do không xem trước được (giá sai, chưa chọn thứ…); '' = không có. */
  problem = '';
  /** Khoá bản dịch của lý do khoá «Xoá giá»; '' = bấm được. */
  deleteBlocked = '';
  isWriting = false;
  rows: DayPriceRowView[] = [];
  /** Ngày của đầu bảng: của lưới đã tải; chưa tải thì theo khoảng ngày đang chọn. */
  gridDates: readonly string[] = [];
  /** Khoảng ngày + nhóm của bộ ô «Giá mới» đang dựng. */
  private typedKey = '';
  /** Chờ ô chọn về để chọn sẵn mọi loại phòng (mở màn, đổi khách sạn). */
  private pickAllRooms = true;

  private readonly formBuilder: FormBuilder;
  /** Đơn vị (⇒ khách sạn) của lưới / ô chọn đang hiện (A-145). */
  private loadedDepartment = this.roleContext.currentDepartment;
  /** Lượt khách sạn: tăng mỗi lần đổi khách sạn thật sự — lệnh ghi / hộp xác nhận bắt đầu ở lượt cũ không được gửi hay đụng lưới mới (A-145, khuôn floor). */
  private hotelTurn = 0;
  private gridSubscription?: Subscription;
  private optionsSubscription?: Subscription;
  private readonly subscriptions = new Subscription();
  private roomPriceSubscription?: Subscription;
  /** Phần tử gốc của màn — `focusFirstInvalid` của lõi tìm ô lỗi ĐẦU (hàng lọc) theo DOM trong phần tử này. */
  private readonly host: HTMLElement;

  /** Khởi tạo màn trên lớp nền và lấy bộ dựng form. */
  constructor(injector: Injector) {
    super(injector, TicketPriceForDayService);
    this.formBuilder = injector.get(FormBuilder);
    this.host = injector.get(ElementRef).nativeElement as HTMLElement;
    this.initForms();   // TRƯỚC ngOnInit: lớp nền gọi detectChanges() trong ngOnInit nên mẫu đã đọc [formGroup]
  }

  /** Khoá quyền Index / Edit / Delete khi controller đã khai mà vai trò không có quyền (không mở nhầm nút). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Dựng form, theo dõi đổi ô chọn / đổi ngôn ngữ rồi nạp ô chọn khi có quyền xem. */
  override ngOnInit() {
    super.ngOnInit();
    this.subscriptions.add(this.filterForm.valueChanges.subscribe(() => this.onFilterChanged()));
    this.subscriptions.add(this.priceForm.valueChanges.subscribe(() => this.preview()));
    // Lỗi chéo hai ô: đổi «Từ ngày» ⇒ kiểm lại khoảng ở ô «Đến ngày» (dayRangeIssue).
    this.subscriptions.add(this.filterForm.get('fromDate')!.valueChanges.subscribe(() => this.filterForm.get('toDate')!.updateValueAndValidity({ emitEvent: false })));
    this.subscriptions.add(this.translate.onLangChange.subscribe(() => this.render()));
    this.syncGridDates();
    if (this.hasRole(this.roleKey.Index)) this.loadOptions();
  }

  /** Huỷ lượt tải lưới và mọi đăng ký. */
  ngOnDestroy() {
    this.gridSubscription?.unsubscribe();
    this.optionsSubscription?.unsubscribe();
    this.roomPriceSubscription?.unsubscribe();
    this.subscriptions.unsubscribe();
  }

  /**
   * Sự kiện `account` (A-10, A-145): CÙNG khách sạn (làm mới tài khoản / quyền) ⇒ giữ lưới, giá đã gõ, chỉ nạp lại ô chọn; khách sạn THẬT SỰ đổi ⇒ tăng lượt,
   * bỏ lưới, giá đã gõ, thứ đã tick và ô chọn của khách sạn cũ rồi nạp ô chọn mới. Danh mục dùng chung đổi thì giữ nguyên.
   */
  protected override onContextChanged(change: ContextChange) {
    if (change.kind !== 'account' || !this.filterForm) return;
    const department = this.roleContext.currentDepartment;
    if (!isHotelSwitch(this.loadedDepartment, department)) {
      if (this.hasRole(this.roleKey.Index)) this.loadOptions();
      return;
    }
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.resetFilter();
    this.resetPriceInputs();
    this.optionsSubscription?.unsubscribe();   // lượt nạp ô chọn của khách sạn cũ không được ghi đè
    this.options = null;
    this.render();
    this.filterForm.get('roomTypeIds')!.setValue([]);   // loại phòng của khách sạn cũ
    this.pickAllRooms = true;
    if (this.hasRole(this.roleKey.Index)) this.loadOptions();
  }

  /** Nút đầu trang: Sao chép giá (quyền Sửa) · Lịch sử · Trợ giúp. */
  get pageActions() {
    return [
      pageBtn('content_copy', this.translate.instant('ticket-price-for-day.copyAction'), () => this.openCopy(), { role: this.roleKey.Edit }),
      this.historyPageAction,
      this.baseHelpAction,
    ];
  }

  /** «Lưới đã tải» (R-04-01-18): tải thành công và còn ít nhất một hàng loại phòng. */
  get gridLoaded(): boolean {
    return isGridLoaded(this.grid) && this.loadState === 'ready';
  }

  /**
   * Dựng form hàng lọc (khoảng ngày điền sẵn: đầu tháng → cuối tháng theo giờ Việt Nam), form thanh giá mới (công tắc + bảy thứ), form ô «Giá mới». Luật Tìm kiếm (R-04-01-14, 15 — cùng `readSearch`) = VALIDATOR của ô hàng lọc
   * (câu nghiệp vụ `ticket-price-for-day.err.*` dưới ô — Validate = CHỈ lõi, UL34; không snack khi form sai).
   */
  private initForms() {
    const month = monthRange();
    this.filterForm = this.formBuilder.group({
      fromDate: [month.fromDate, [Validators.required, requiredWithMessage('ticket-price-for-day.err.noDateRange')]],
      toDate: [month.toDate, [Validators.required, requiredWithMessage('ticket-price-for-day.err.noDateRange'), (c: AbstractControl) => dayRangeIssue(c.parent?.get('fromDate')?.value, c.value)]],
      roomTypeIds: [[], [Validators.required, requiredWithMessage('ticket-price-for-day.err.noRoomType')]],
      partnerGroupId: [null, [Validators.required, requiredWithMessage('ticket-price-for-day.err.noGroup')]],
    });
    const weekdayControls = Object.fromEntries(this.weekdays.map((day) => [`d${day}`, this.formBuilder.nonNullable.control(true)]));
    this.priceForm = this.formBuilder.group({ onlyMissing: this.formBuilder.nonNullable.control(false), ...weekdayControls });
    this.roomPriceForm = this.formBuilder.group({});
    this.filterOptions = this.appCommon.getAllControlOptions(this.filterForm, this.modulePrefix);
    this.priceOptions = this.appCommon.getAllControlOptions(this.priceForm, this.modulePrefix);
  }

  /** Đưa phần giá mới về mặc định: bỏ mọi ô «Giá mới», tắt công tắc, tick lại cả bảy thứ. */
  private resetPriceInputs() {
    this.priceForm.reset();   // công tắc và ô thứ khai nonNullable nên reset về tắt / tick
    this.roomPriceForm = this.formBuilder.group({});
    this.roomPriceOptions = {};
    this.typedKey = '';
  }

  /** Nạp ô chọn + cờ «chưa có giá» — lúc mở màn, sau mỗi lần ghi thành công (R-04-01-39a) và khi bị từ chối vì loại phòng đã ngừng (`dropStopped`: bỏ loại đó khỏi ô đã chọn — R-04-01-51). */
  loadOptions(dropStopped = false) {
    this.optionsSubscription?.unsubscribe();   // lượt cũ về sau không được ghi đè lượt mới
    this.optionsSubscription = this.service.options().subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        if (!result.ok) { this.gSnack.warn({ title: result.message ?? '' }); return; }
        this.options = this.responseAdapter.payload<DayPriceOptionsDTO>(res) ?? null;
        this.render();
        if (dropStopped && this.options) this.dropStoppedRooms();
        // Chọn sẵn mọi loại phòng MỘT lần; các lượt nạp lại sau giữ nguyên lựa chọn của người dùng.
        if (this.pickAllRooms && this.options) { this.pickAllRooms = false; this.selectAllRooms(true); }
        this.cdr.markForCheck();
      },
    });
  }

  /** Bỏ khỏi ô Loại phòng những loại không còn đang Sử dụng trong danh sách vừa nạp, để lần Tìm kiếm sau không gửi lại chúng (R-04-01-51). */
  private dropStoppedRooms() {
    const control = this.filterForm.get('roomTypeIds')!;
    const kept = keepOfferedRoomTypes(control.value, this.roomChoices);
    if (kept.length !== (control.value ?? []).length) control.setValue(kept);
  }

  /** Đổi một ô chọn sau Tìm kiếm ⇒ xoá lưới và các ô đang đổi (R-04-01-19, 22); lượt tải đang chạy cũng bỏ. */
  private onFilterChanged() {
    const held = this.context ?? this.pendingContext;
    if (held && !sameContext(held, this.filterForm.getRawValue())) this.clearGrid();
    this.syncGridDates();
  }

  /** Đầu bảng theo lưới đã tải, chưa có thì theo khoảng ngày đang chọn; chỉ đổi mảng khi khác để bảng không dựng lại cột. */
  private syncGridDates() {
    const value = this.filterForm.getRawValue();
    const next = this.grid?.dates ?? datesInRange(dateValueToIso(value.fromDate), dateValueToIso(value.toDate));
    if (next.join() !== this.gridDates.join()) this.gridDates = next;
  }

  /** Bỏ lưới, ngữ cảnh và các ô đang đổi (R-04-01-19, 22). */
  private clearGrid() {
    this.gridSubscription?.unsubscribe();
    this.pendingContext = null;
    this.context = null;
    this.grid = null;
    this.staged = [];
    this.abnormalCount = 0;
    this.noMissing = false;
    this.problem = '';
    this.deleteBlocked = '';
    this.loadState = 'idle';
    this.errorMessage = '';
    this.render();
  }

  /** Chọn tất cả hoặc bỏ tất cả loại phòng ở hàng lọc. */
  selectAllRooms(all: boolean) {
    this.filterForm.get('roomTypeIds')!.setValue(all ? this.roomChoices.map((x) => x.id) : []);
  }

  /** Tìm kiếm: kiểm điều kiện ở giao diện (validator của ô hàng lọc), đủ mới gọi máy chủ (R-04-01-14, 15); còn ô lỗi ⇒ lỗi dưới ô + nhảy tới ô lỗi đầu (lõi), không snack. */
  override search() {
    if (!this.hasRole(this.roleKey.Index) || this.loadState === 'loading') return;
    if (this.filterForm.invalid) { void this.revealFilterErrors(); return; }
    const read = readSearch(this.filterForm.getRawValue());
    if (!read.context) return;   // lưới an toàn — cùng luật đã là validator trên ô
    this.loadGrid(read.context);
  }

  /** Hiện MỌI lỗi của hàng lọc trên ô rồi nhảy tới ô lỗi ĐẦU theo DOM — `focusFirstInvalid` của lõi (vẽ lại trước để ô mang `ng-invalid`). */
  private async revealFilterErrors(): Promise<void> {
    this.filterForm.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host);
  }

  /** Xóa lọc: đưa hàng lọc về mặc định (cả tháng, mọi loại phòng) và bỏ lưới. */
  resetFilter() {
    this.clearGrid();
    this.filterForm.reset({ ...monthRange(), roomTypeIds: this.roomChoices.map((x) => x.id), partnerGroupId: null });
  }

  /** Tải lại lưới sau lỗi tải. */
  retry() {
    const read = readSearch(this.filterForm.getRawValue());
    if (read.context) this.loadGrid(read.context);
  }

  /** Tải lưới của một ngữ cảnh; thành công thì ngữ cảnh đó là đích của Áp dụng / Xoá giá. */
  private loadGrid(context: DayPriceContextCommand) {
    this.clearGrid();
    this.pendingContext = context;
    this.loadState = 'loading';
    this.gridSubscription = this.service.grid(context).subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        const grid = this.responseAdapter.payload<DayPriceGridDTO>(res) ?? null;
        this.pendingContext = null;
        if (!result.ok || !grid) {
          this.loadState = 'error';
          this.errorMessage = result.message ?? '';
        } else {
          this.grid = grid;
          this.context = context;
          this.buildRoomPriceControls(grid, context);
          this.loadState = 'ready';
          this.render();
          this.preview();
        }
        this.cdr.markForCheck();
      },
      error: () => { this.pendingContext = null; this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Mỗi loại phòng đang hiển thị một ô «Giá mới»; chữ đã gõ chỉ được giữ khi vẫn CÙNG khoảng ngày và nhóm — giá gõ cho kỳ / nhóm khác không được đè nhầm. */
  private buildRoomPriceControls(grid: DayPriceGridDTO, context: DayPriceContextCommand) {
    const key = `${context.fromDate}|${context.toDate}|${context.partnerGroupId}`;
    const previous = (key === this.typedKey ? this.roomPriceForm.getRawValue() : {}) as Record<string, number | null>;
    this.typedKey = key;
    this.roomPriceForm = this.formBuilder.group(Object.fromEntries(
      grid.rows.map((row) => [`r${row.roomTypeId}`, new FormControl(previous[`r${row.roomTypeId}`] ?? null, [dayPriceValidator])]),
    ));
    this.roomPriceOptions = Object.fromEntries(Object.keys(this.roomPriceForm.controls).map((name) => [name, new ControlOptions({ form: this.roomPriceForm, key: name })]));
    this.roomPriceSubscription?.unsubscribe();
    this.roomPriceSubscription = this.roomPriceForm.valueChanges.subscribe(() => this.preview());
  }

  /** Dựng lại ô chọn và hàng bảng (tham chiếu mới) — không tính lại các ô đang đổi. */
  private render() {
    this.roomChoices = this.options?.roomTypes ?? [];
    this.groupSelect = groupChoices(this.options?.partnerGroups ?? [], this.translate.instant('ticket-price-for-day.noPriceSuffix'));
    this.rows = buildRows(this.grid, this.staged);
    this.syncGridDates();
  }

  /** Các thứ đang tick (0 = Chủ nhật). */
  private tickedWeekdays(): number[] {
    return this.weekdays.filter((day) => this.priceForm.get(`d${day}`)?.value === true);
  }

  // ── XEM TRƯỚC (chỉ tính trên màn hình, KHÔNG gọi máy chủ) ───────────────────

  /** Tính ngay các ô sẽ đổi theo giá đang gõ, từ giá lúc Tìm kiếm, không cộng dồn (R-04-01-20, 21). Ô giá không hợp lệ ⇒ bỏ mọi ô đang đổi và nêu lý do ở thanh giá mới. */
  private preview() {
    const grid = this.gridLoaded ? this.grid : null;
    const weekdays = this.tickedWeekdays();
    const onlyMissing = this.priceForm.get('onlyMissing')?.value === true;
    const result = stagePrices({
      grid,
      roomPrices: Object.fromEntries((grid?.rows ?? []).map((row) => [row.roomTypeId, this.roomPriceForm.get(`r${row.roomTypeId}`)?.value])),
      weekdays,
      groupSelected: !!this.filterForm.get('partnerGroupId')?.value,
      invalidPrice: this.priceForm.invalid || this.roomPriceForm.invalid,
      onlyMissing,
    });
    this.staged = result.cells ?? [];
    this.abnormalCount = result.cells ? result.abnormalCount : 0;
    this.noMissing = onlyMissing && !!result.cells && !result.cells.length;
    this.problem = grid && result.errorKey && !result.errorKey.endsWith('.err.noPrice') ? result.errorKey : '';
    this.deleteBlocked = onlyMissing ? 'ticket-price-for-day.deleteBlockedMissing' : (grid ? deleteBlockKey(grid, weekdays) ?? '' : '');
    this.rows = buildRows(this.grid, this.staged);
    this.cdr.markForCheck();
  }

  // ── ÁP DỤNG (M3) ────────────────────────────────────────────────────────────

  /** Áp dụng: hộp M3 rồi gửi các ô đang đổi theo ngữ cảnh lần Tìm kiếm. */
  async apply() {
    if (!this.context || this.isWriting) return;
    // Không ô nào đổi: báo ngay, không hộp, không gọi máy chủ (R-04-01-23).
    if (!this.staged.length) { this.gSnack.warn({ title: this.translate.instant('ticket-price-for-day.err.noChange') }); return; }
    const context = this.context;
    const grid = this.grid;
    const cells = this.staged;
    const turn = this.hotelTurn;
    const abnormal = cells.filter((c) => c.abnormal).length;
    const lines = [this.translate.instant('ticket-price-for-day.confirm.apply.message')];
    if (abnormal) {
      lines.push(this.translate.instant('ticket-price-for-day.confirm.apply.abnormal', { n: abnormal }));
      lines.push(...firstAbnormal(cells).map((c) => this.translate.instant('ticket-price-for-day.confirm.apply.line', {
        room: c.roomCode, date: displayDate(c.date), old: priceText(c.oldPrice), new: priceText(c.newPrice),
      })));
    }
    const ok = await this.confirm({
      title: this.translate.instant('ticket-price-for-day.confirm.apply.title', { n: cells.length }),
      message: lines.join('\n'),
      variant: 'primary',
      okLabel: this.translate.instant('ticket-price-for-day.apply'),
      cancelLabel: this.translate.instant('ticket-price-for-day.cancel'),
    });
    // Từ chối, hoặc ngữ cảnh / các ô đang đổi đã khác trong lúc hộp mở ⇒ không ghi; khách sạn đổi trong lúc hộp mở ⇒ không ghi VÀ báo (A-145).
    if (!this.proceedAfterConfirm(ok, turn, this.context === context && this.staged === cells)) return;
    this.send(this.service.apply(buildApplyCommand(context, grid, cells)), context, turn, (data) =>
      this.translate.instant('ticket-price-for-day.applied', { created: data.createdCount, updated: data.updatedCount }));
  }

  // ── XOÁ GIÁ (M4) ────────────────────────────────────────────────────────────

  /** Xoá giá: kiểm ở giao diện, hộp M4 nguy hiểm rồi gọi máy chủ. */
  async deletePrices() {
    if (!this.context || !this.gridLoaded || this.isWriting) return;
    const context = this.context;
    const grid = this.grid;
    const weekdays = this.tickedWeekdays();
    const turn = this.hotelTurn;
    const blocked = deleteBlockKey(this.grid, weekdays);
    if (blocked) { this.gSnack.warn({ title: this.translate.instant(blocked) }); return; }
    const ok = await this.confirm({
      title: this.translate.instant('ticket-price-for-day.confirm.delete.title', { n: countDeletable(this.grid, weekdays) }),
      // Nêu đúng phạm vi sẽ xoá (nhóm · khoảng ngày · thứ · số loại phòng) trước câu hậu quả.
      message: [
        this.translate.instant('ticket-price-for-day.confirm.delete.scope', {
          group: this.options?.partnerGroups.find((g) => g.id === context.partnerGroupId)?.name ?? '',
          from: displayDate(context.fromDate), to: displayDate(context.toDate),
          days: weekdays.map((day) => this.translate.instant(`ticket-price-for-day.weekdayShort.${day}`)).join(', '),
          rooms: grid?.rows.length ?? 0,
        }),
        this.translate.instant('ticket-price-for-day.confirm.delete.message'),
      ].join('\n'),
      variant: 'danger',
      okLabel: this.translate.instant('ticket-price-for-day.delete'),
      cancelLabel: this.translate.instant('ticket-price-for-day.cancel'),
    });
    if (!this.proceedAfterConfirm(ok, turn, this.context === context)) return;
    this.send(this.service.deletePrices(buildDeleteCommand(context, grid, weekdays)), context, turn, (data) =>
      this.translate.instant('ticket-price-for-day.deleted', { n: data.deletedCount }));
  }

  /** Sau hộp M3 / M4: `true` ⇒ gửi; khách sạn đã đổi trong lúc hộp mở ⇒ báo `ticket-price-for-day.hotelChanged` rồi `false` (không bỏ im lặng — A-145). */
  private proceedAfterConfirm(ok: boolean, turn: number, sameState: boolean): boolean {
    const outcome = confirmOutcome({ ok, turnBefore: turn, turnNow: this.hotelTurn, sameState });
    if (outcome === 'hotelChanged') this.gSnack.warn({ title: this.translate.instant('ticket-price-for-day.hotelChanged') });
    return outcome === 'send';
  }

  /**
   * Gửi một lệnh ghi: lỗi ⇒ giữ nguyên lưới + giá đã gõ, riêng từ chối vì loại phòng đã ngừng thì bỏ cả hai và nạp lại ô chọn (R-04-01-51); thành công ⇒ báo, xoá trắng ô «Giá mới», tải lại lưới, tính lại nhãn «(chưa có giá)».
   * Trả lời về sau khi khách sạn đã đổi (lượt `turn` cũ) ⇒ chỉ báo kết quả, không đụng lưới / ô chọn của khách sạn mới (A-145).
   */
  private send(call: ReturnType<TicketPriceForDayService['apply']>, context: DayPriceContextCommand, turn: number, successText: (data: any) => string) {
    this.isWriting = true;
    this.subscriptions.add(call.subscribe({
      next: (res) => {
        this.isWriting = false;
        const result = this.responseAdapter.mutation(res);
        if (turn !== this.hotelTurn) {
          if (result.ok) this.gSnack.success({ title: successText(this.responseAdapter.payload<any>(res) ?? {}) });
          else this.gSnack.warn({ title: result.message ?? '' });
          this.cdr.markForCheck();
          return;
        }
        if (!result.ok) {
          this.gSnack.warn({ title: result.message ?? '' });
          // Lưới và các ô đang đổi còn hàng của loại đã ngừng ⇒ đã cũ: bỏ, người dùng chọn lại rồi Tìm kiếm lại (R-04-01-19, 22, 51).
          if (isRoomTypeRejection(result.field)) {
            if (this.context === context) this.clearGrid();
            this.loadOptions(true);
          }
        } else {
          this.gSnack.success({ title: successText(this.responseAdapter.payload<any>(res) ?? {}) });
          // Ghi xong thì xoá trắng ô «Giá mới» — giá vừa áp không được đè lên lần sau (decisions #28).
          if (this.context === context) this.roomPriceForm.reset();
          if (this.context === context) this.loadGrid(context);
          this.loadOptions();
        }
        this.cdr.markForCheck();
      },
      error: () => { this.isWriting = false; this.cdr.markForCheck(); },
    }));
  }

  /** Mở hộp xác nhận chuẩn của lõi; trả true khi người dùng đồng ý. */
  private async confirm(data: ConfirmationDialogData): Promise<boolean> {
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  // ── SAO CHÉP GIÁ (M2) ───────────────────────────────────────────────────────

  /** Mở hộp Sao chép giá; ghi xong thì tính lại nhãn nhóm và tải lại lưới nếu đang hiện nhóm đích. */
  openCopy() {
    this.openEditDialogAny(TicketPriceForDayCopyComponent, null, 'dialog-xl', (result: { targetPartnerGroupId: number } | null) => {
      if (!result) return;
      this.loadOptions();
      // Tải lại lưới khi lưới đang hiện nhóm đích.
      if (this.context && this.context.partnerGroupId === result.targetPartnerGroupId) this.loadGrid(this.context);
    });
  }
}
