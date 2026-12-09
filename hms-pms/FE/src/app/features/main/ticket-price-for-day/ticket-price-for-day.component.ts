// ticket-price-for-day.component.ts — M1 «Giá theo ngày» (screens.yaml TicketPriceForDayBoard, khuôn analytics-dashboard tĩnh; F-04-01 mục «Giao diện», UI-04-01-1…10): hàng lọc → khối «Giá mới» → lưới loại phòng × ngày.
// Trạng thái: NGỮ CẢNH = lần Tìm kiếm gần nhất thành công (R-04-01-19) — đổi một ô chọn ⇒ xoá lưới + Lưu tạm; Lưu tạm chỉ tính trên màn (R-04-01-20, 21); Áp dụng mở khoá sau Lưu tạm (R-04-01-22).
// Lưới = g-simple-table với cột sinh lúc chạy (DEV CHỐT 1); mọi phép tính nằm ở ticket-price-for-day.util.ts (có test node).
// Kế thừa BaseMainModuleComponent CHỈ để có g-header / roleKey / «Lịch sử» (isStaticData — không máy bảng).

import { ChangeDetectionStrategy, Component, ElementRef, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import { firstValueFrom, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { RANGE_MESSAGE_ERROR_KEY, requiredWithMessage } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import {
  DayPriceContextCommand, DayPriceGridDTO, DayPriceGridRowDTO, DayPriceOptionsDTO, DayPriceRoomTypeOptionDTO,
} from './ticket-price-for-day.model';
import { TicketPriceForDayService } from './ticket-price-for-day.service';
import {
  DAY_PRICE_WEEKDAYS, DayPriceRowView, DayPriceStagedCell, buildApplyCommand, buildDeleteCommand, buildRows, countDeletable, deleteBlockKey,
  confirmOutcome, dayRangeIssue, displayDate, firstAbnormal, groupChoices, isGridLoaded, isHotelSwitch, isRoomTypeRejection, isValidDayPrice, keepOfferedRoomTypes, priceText, readSearch,
  sameContext, shortDate, stagePrices, todayVn, weekdayOf,
} from './ticket-price-for-day.util';
import { TicketPriceForDayCopyComponent } from './copy/ticket-price-for-day-copy.component';

/** Ô giá: trống được; có chữ thì phải là số nguyên đồng 0..9.999.999.999.999 (R-04-01-8) — câu lỗi hiện dưới đúng ô. */
const dayPriceValidator = (control: AbstractControl): ValidationErrors | null =>
  control.value === null || control.value === undefined || control.value === '' || isValidDayPrice(control.value)
    ? null
    : { [RANGE_MESSAGE_ERROR_KEY]: { messageKey: 'ticket-price-for-day.err.priceInvalid' } };

@Component({
  selector: 'app-ticket-price-for-day',
  templateUrl: './ticket-price-for-day.component.html',
  imports: [SharedModule, NgTemplateOutlet, RouterLink, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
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
  roomPriceOptions: Record<string, ControlOptions> = {};

  options: DayPriceOptionsDTO | null = null;
  roomChoices: DayPriceRoomTypeOptionDTO[] = [];
  groupSelect: { id: number; name: string }[] = [];

  loadState: 'idle' | 'loading' | 'error' | 'ready' = 'idle';
  errorMessage = '';
  grid: DayPriceGridDTO | null = null;
  context: DayPriceContextCommand | null = null;
  private pendingContext: DayPriceContextCommand | null = null;

  /** Các ô đánh dấu đổi của lần Lưu tạm gần nhất. */
  staged: DayPriceStagedCell[] = [];
  /** Đã Lưu tạm thành công (kể cả 0 ô đổi) ⇒ Áp dụng mở khoá. */
  isStaged = false;
  isWriting = false;

  columns: SimpleTableColumn<DayPriceRowView>[] = [];
  dayKeys: string[] = [];
  rows: DayPriceRowView[] = [];
  readonly trackRow = (_: number, row: DayPriceRowView) => row.roomTypeId;

  private readonly formBuilder: FormBuilder;
  /** Đơn vị (⇒ khách sạn) của lưới / ô chọn đang hiện (A-145). */
  private loadedDepartment = this.roleContext.currentDepartment;
  /** Lượt khách sạn: tăng mỗi lần đổi khách sạn thật sự — lệnh ghi / hộp xác nhận bắt đầu ở lượt cũ không được gửi hay đụng lưới mới (A-145, khuôn floor). */
  private hotelTurn = 0;
  private gridSubscription?: Subscription;
  private optionsSubscription?: Subscription;
  private readonly subscriptions = new Subscription();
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
    // Lỗi chéo hai ô: đổi «Từ ngày» ⇒ kiểm lại khoảng ở ô «Đến ngày» (dayRangeIssue).
    this.subscriptions.add(this.filterForm.get('fromDate')!.valueChanges.subscribe(() => this.filterForm.get('toDate')!.updateValueAndValidity({ emitEvent: false })));
    this.subscriptions.add(this.translate.onLangChange.subscribe(() => this.render()));
    if (this.hasRole(this.roleKey.Index)) this.loadOptions();
  }

  /** Huỷ lượt tải lưới và mọi đăng ký. */
  ngOnDestroy() {
    this.gridSubscription?.unsubscribe();
    this.optionsSubscription?.unsubscribe();
    this.subscriptions.unsubscribe();
  }

  /**
   * Sự kiện `account` (A-10, A-145): CÙNG khách sạn (làm mới tài khoản / quyền) ⇒ giữ lưới, Lưu tạm, giá đã gõ, chỉ nạp lại ô chọn; khách sạn THẬT SỰ đổi ⇒ tăng lượt,
   * bỏ lưới, Lưu tạm, giá đã gõ, thứ đã tick và ô chọn của khách sạn cũ rồi nạp ô chọn mới. Danh mục dùng chung đổi thì giữ nguyên.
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
   * Dựng form hàng lọc (ngày điền sẵn hôm nay UTC+7), form giá chung + bảy thứ, form giá riêng. Luật Tìm kiếm (R-04-01-14, 15 — cùng `readSearch`) = VALIDATOR của ô hàng lọc
   * (câu nghiệp vụ `ticket-price-for-day.err.*` dưới ô — Validate = CHỈ lõi, UL34; không snack khi form sai).
   */
  private initForms() {
    const today = todayVn();
    this.filterForm = this.formBuilder.group({
      fromDate: [today, [Validators.required, requiredWithMessage('ticket-price-for-day.err.noDateRange')]],
      toDate: [today, [Validators.required, requiredWithMessage('ticket-price-for-day.err.noDateRange'), (c: AbstractControl) => dayRangeIssue(c.parent?.get('fromDate')?.value, c.value)]],
      roomTypeIds: [[], [Validators.required, requiredWithMessage('ticket-price-for-day.err.noRoomType')]],
      partnerGroupId: [null, [Validators.required, requiredWithMessage('ticket-price-for-day.err.noGroup')]],
    });
    const weekdayControls = Object.fromEntries(this.weekdays.map((day) => [`d${day}`, this.formBuilder.nonNullable.control(true)]));
    this.priceForm = this.formBuilder.group({ commonPrice: [null, [dayPriceValidator]], ...weekdayControls });
    this.roomPriceForm = this.formBuilder.group({});
    this.filterOptions = this.appCommon.getAllControlOptions(this.filterForm, this.modulePrefix);
    this.priceOptions = this.appCommon.getAllControlOptions(this.priceForm, this.modulePrefix);
  }

  /** Đưa khối «Giá mới» về mặc định: trống giá chung, bỏ mọi ô giá riêng, tick lại cả bảy thứ. */
  private resetPriceInputs() {
    this.priceForm.reset();   // ô thứ khai nonNullable nên reset về true; giá chung về null
    this.roomPriceForm = this.formBuilder.group({});
    this.roomPriceOptions = {};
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

  /** Đổi một ô chọn sau Tìm kiếm ⇒ xoá lưới và Lưu tạm, khoá ba nút (R-04-01-19, 22); lượt tải đang chạy cũng bỏ. */
  private onFilterChanged() {
    const held = this.context ?? this.pendingContext;
    if (held && !sameContext(held, this.filterForm.getRawValue())) this.clearGrid();
  }

  /** Bỏ lưới, ngữ cảnh, bản Lưu tạm và khoá Áp dụng (R-04-01-19, 22). */
  private clearGrid() {
    this.gridSubscription?.unsubscribe();
    this.pendingContext = null;
    this.context = null;
    this.grid = null;
    this.staged = [];
    this.isStaged = false;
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

  /** Xóa lọc: đưa hàng lọc về mặc định và bỏ lưới. */
  resetFilter() {
    this.clearGrid();
    const today = todayVn();
    this.filterForm.reset({ fromDate: today, toDate: today, roomTypeIds: [], partnerGroupId: null });
  }

  /** Tải lại lưới sau lỗi tải. */
  retry() {
    const read = readSearch(this.filterForm.getRawValue());
    if (read.context) this.loadGrid(read.context);
  }

  /** Tải lưới của một ngữ cảnh; thành công thì ngữ cảnh đó khoá ba nút. */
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
          this.buildRoomPriceControls(grid);
          this.loadState = 'ready';
          this.render();
        }
        this.cdr.markForCheck();
      },
      error: () => { this.pendingContext = null; this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Mỗi loại phòng đang hiển thị một ô «Giá riêng» (UI-04-01-2); chữ đã gõ của loại còn hiển thị được giữ. */
  private buildRoomPriceControls(grid: DayPriceGridDTO) {
    const previous = this.roomPriceForm.getRawValue() as Record<string, number | null>;
    this.roomPriceForm = this.formBuilder.group(Object.fromEntries(
      grid.rows.map((row) => [`r${row.roomTypeId}`, new FormControl(previous[`r${row.roomTypeId}`] ?? null, [dayPriceValidator])]),
    ));
    this.roomPriceOptions = this.appCommon.getAllControlOptions(this.roomPriceForm, this.modulePrefix);
  }

  /** Dựng lại ô chọn, cột ngày sinh lúc chạy và hàng bảng (tham chiếu mới). */
  private render() {
    this.roomChoices = this.options?.roomTypes ?? [];
    this.groupSelect = groupChoices(this.options?.partnerGroups ?? [], this.translate.instant('ticket-price-for-day.noPriceSuffix'));
    const dates = this.grid?.dates ?? [];
    this.dayKeys = dates.map((_, i) => `d${i}`);
    this.columns = [
      { key: 'room', label: 'ticket-price-for-day.roomType' },
      ...dates.map((date, i): SimpleTableColumn<DayPriceRowView> => ({
        key: `d${i}`,
        label: { key: 'ticket-price-for-day.dayHead', params: { weekday: this.translate.instant(`ticket-price-for-day.weekdayShort.${weekdayOf(date)}`), date: shortDate(date) } },
        align: 'end',
        value: (row) => row.cells[i],
      })),
    ];
    this.rows = buildRows(this.grid, this.staged);
  }

  /** Các thứ đang tick (0 = Chủ nhật). */
  private tickedWeekdays(): number[] {
    return this.weekdays.filter((day) => this.priceForm.get(`d${day}`)?.value === true);
  }

  // ── LƯU TẠM (chỉ tính trên màn hình, KHÔNG gọi máy chủ) ─────────────────────

  /** Lưu tạm trên màn hình, báo số ô đổi / bất thường / giá 0. Có ô giá không hợp lệ ⇒ không tính, bỏ bản Lưu tạm cũ (khoá Áp dụng). */
  stage() {
    const roomPrices = Object.fromEntries((this.grid?.rows ?? []).map((row) => [row.roomTypeId, this.roomPriceForm.get(`r${row.roomTypeId}`)?.value]));
    const result = stagePrices({
      grid: this.gridLoaded ? this.grid : null,
      commonPrice: this.priceForm.get('commonPrice')?.value,
      roomPrices,
      weekdays: this.tickedWeekdays(),
      groupSelected: !!this.filterForm.get('partnerGroupId')?.value,
      invalidPrice: this.priceForm.invalid || this.roomPriceForm.invalid,
    });
    if (!result.cells) {
      if (result.discardStaged) this.discardStaged();
      // Ô giá sai ⇒ lỗi đã là validator của ô (lõi hiện dưới ô) ⇒ chỉ hiện lỗi + nhảy tới ô đầu, KHÔNG thông báo nổi (UL34 — kinds/form-dialog.md «Validate = CHỈ lõi»).
      if (this.priceForm.invalid || this.roomPriceForm.invalid) { void this.revealPriceErrors(); return; }
      // Còn lại là ĐIỀU KIỆN THAO TÁC, không thuộc một ô (chưa nhập giá nào · chưa chọn nhóm / thứ · chưa có lưới) ⇒ thông báo nhanh.
      this.gSnack.warn({ title: this.translate.instant(result.errorKey!) });
      return;
    }
    this.staged = result.cells;
    this.isStaged = true;
    this.render();
    const zero = result.cells.filter((c) => c.newPrice === 0).length;
    const text = this.translate.instant('ticket-price-for-day.stageSummary', { changed: result.cells.length, abnormal: result.abnormalCount });
    const title = zero ? `${text} ${this.translate.instant('ticket-price-for-day.stageZero', { n: zero })}` : text;
    if (result.abnormalCount || zero) this.gSnack.warn({ title });
    else this.gSnack.success({ title });
  }

  /** Hiện lỗi của MỌI ô giá (giá chung + giá theo loại phòng) rồi nhảy tới ô lỗi ĐẦU theo DOM — `focusFirstInvalid` của lõi (vẽ lại trước để ô mang `ng-invalid`). */
  private async revealPriceErrors(): Promise<void> {
    this.priceForm.markAllAsTouched();
    this.roomPriceForm.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host);
  }

  /** Bỏ bản Lưu tạm đang hiện trên lưới và khoá Áp dụng (R-04-01-22). */
  private discardStaged() {
    this.staged = [];
    this.isStaged = false;
    this.render();
  }

  // ── ÁP DỤNG (M3) ────────────────────────────────────────────────────────────

  /** Áp dụng: hộp M3 rồi gửi các ô đã đánh dấu theo ngữ cảnh lần Tìm kiếm. */
  async apply() {
    if (!this.context || !this.isStaged || this.isWriting) return;
    // Không ô nào đánh dấu: báo ngay, không hộp, không gọi máy chủ (R-04-01-23).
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
    // Từ chối, hoặc ngữ cảnh / bản Lưu tạm đã đổi trong lúc hộp mở ⇒ không ghi; khách sạn đổi trong lúc hộp mở ⇒ không ghi VÀ báo (A-145).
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
      message: this.translate.instant('ticket-price-for-day.confirm.delete.message'),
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
   * Gửi một lệnh ghi: lỗi ⇒ giữ nguyên lưới + bản Lưu tạm, riêng từ chối vì loại phòng đã ngừng thì bỏ cả hai và nạp lại ô chọn (R-04-01-51); thành công ⇒ báo, tải lại lưới, tính lại nhãn «(chưa có giá)».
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
          // Lưới và bản Lưu tạm còn hàng của loại đã ngừng ⇒ đã cũ: bỏ, người dùng chọn lại rồi Tìm kiếm lại (R-04-01-19, 22, 51).
          if (isRoomTypeRejection(result.field)) {
            if (this.context === context) this.clearGrid();
            this.loadOptions(true);
          }
        } else {
          this.gSnack.success({ title: successText(this.responseAdapter.payload<any>(res) ?? {}) });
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
