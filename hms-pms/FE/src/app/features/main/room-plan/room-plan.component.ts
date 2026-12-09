// room-plan.component.ts — trang «Sơ đồ phòng» (route `room-plan` = RouterLink sso-107; menu «Nghiệp vụ ▸ Lễ tân ▸ Sơ đồ phòng»). MỘT trang, hai chế độ xem (decisions #2): BẢNG PHÒNG (mặc định, M2) và LỊCH PHÒNG (M1,
// nút chuyển hoặc `?view=calendar`; `?scale=hour` · `?days=7|15|31` · `?filter=outOfOrder` ⇒ Bảng phòng chỉ bật ô Hỏng). UI = bản mẫu đã «chốt UI» 2026-12-06 (`parts/`), nối API THẬT của module RoomPlan + Housekeeping (CHỈ GỌI).
// Trang CHỈ LẮP RÁP: form lọc · quyền · mở hộp (đơn · chi tiết phòng M3 · tạo đơn M5 · buồng phòng); việc còn lại ở các lớp phụ cùng thư mục (mỗi trang một thể hiện, `providers`):
//   `room-plan.store.ts` (trạng thái) · `room-plan.loader.ts` (nạp / làm mới / lọc) · `room-plan.picker.ts` (chọn ngày + chọn phòng) · `room-plan.housekeeping.ts` (đổi buồng phòng) — hợp đồng ở `room-plan.host.ts`.
// Theo khách sạn (lessons #25): mọi phản hồi so số lượt + đơn vị của vai trò trước khi dùng; đổi vai trò / khách sạn ⇒ bỏ dữ liệu, bỏ vùng chọn, nạp lại ngữ cảnh.

import { ChangeDetectionStrategy, Component, HostListener, Injector, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { FormBuilder, FormGroup } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { appSessionStorage } from '@core/storage/ns-storage';
import { Subscription, debounceTime, merge } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import type { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { HousekeepingService } from '../housekeeping/housekeeping.service';
import { ROOM_PLAN_DEFAULT_DAYS, ROOM_PLAN_DISPLAY_KEYS, ROOM_PLAN_ROLE_ACTIONS } from './room-plan.model';
import type { RoomPlanBarDTO, RoomPlanRoomDTO } from './room-plan.model';
import { RoomPlanService } from './room-plan.service';
import { bookingRefError, displayDate, displayTone } from './room-plan.util';
import type { TileKey } from './room-plan.util';
import { bookingNoMatch } from './room-plan-data.util';
import type { RoomPlanHost } from './room-plan.host';
import { RoomPlanStore } from './room-plan.store';
import { RoomPlanLoader } from './room-plan.loader';
import type { RoomPlanEntry } from './room-plan.loader';
import { RoomPlanPicker } from './room-plan.picker';
import { RoomPlanSearch } from './room-plan.search';
import { RoomPlanHousekeeping } from './room-plan.housekeeping';
import { RoomPlanBoardComponent } from './parts/room-plan-board.component';
import { RoomPlanCalendarComponent } from './parts/room-plan-calendar.component';
import { GROUP_TONES, displayPalette } from './parts/room-plan-tones';
import { parseStatuses } from './parts/room-plan-status-filter.util';
import { RoomPlanRoomDetailComponent } from './detail/room-plan-room-detail.component';
import type { HkRowResult } from './parts/room-plan-hk.util';
import { RoomPlanCreateComponent } from './create/room-plan-create.component';
import type { RoomPlanCreateData } from './create/room-plan-create.component';
import { RoomPlanLinkHost, canOpenReservation, housekeepingRoleKey, openReservation, openReservationCreate, reservationRoleKey } from './room-plan.links';

@Component({
  selector: 'app-room-plan',
  templateUrl: './room-plan.component.html',
  styleUrl: './room-plan.component.scss',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, RoomPlanCalendarComponent, RoomPlanBoardComponent],
  providers: [RoomPlanService, HousekeepingService, RoomPlanStore, RoomPlanPicker, RoomPlanLoader, RoomPlanHousekeeping, RoomPlanSearch],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomPlanComponent extends BaseMainModuleComponent<RoomPlanRoomDTO, RoomPlanService> implements OnInit, OnDestroy {
  override moduleName = 'RoomPlan';
  override modulePrefix = 'room-plan';
  override tableColumnSettingKey = 'RoomPlan';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  /** Trạng thái · nạp · chọn · buồng phòng (xem đầu tệp). */
  readonly st: RoomPlanStore;
  readonly loader: RoomPlanLoader;
  readonly picker: RoomPlanPicker;
  readonly hk: RoomPlanHousekeeping;
  readonly finder: RoomPlanSearch;

  filterForm!: FormGroup;
  filterOptions: Record<string, ControlOptions> = {};
  viewOptions: { id: string; name: string }[] = [];
  dayOptions: { id: number; name: string }[] = [];
  scaleOptions: { id: string; name: string }[] = [];
  colorOptions: { id: string; name: string }[] = [];
  /** Màn rộng ≥ 1600px: «Chọn tất cả · Chế độ gọn · Chú giải» của Bảng phòng ở HÀNG A (hàng B đủ chỗ cho chip). */
  wide = false;
  /** Chín trạng thái hiển thị cho chú giải — CÙNG lớp tông với ô Bảng phòng / icon trạng thái của Lịch (icon + chữ). */
  readonly legendStatuses = Object.keys(ROOM_PLAN_DISPLAY_KEYS).map((k) => ({
    key: `room-plan.display.${ROOM_PLAN_DISPLAY_KEYS[Number(k)]}`, tone: `rp-tone--${displayPalette(Number(k))}`, icon: displayTone(Number(k)).icon,
  }));
  /** Ví dụ sắc thanh đơn chế độ «Theo đoàn» (bốn sắc đầu của vòng xoay). */
  readonly legendGroups = GROUP_TONES.slice(0, 4).map((tone, i) => ({ n: i + 1, tone: `rp-tone--${tone}` }));
  /** Ngữ cảnh mở hộp của module khác (quyền theo `hasRole` của trang). */
  readonly links: RoomPlanLinkHost;
  /** Chip đang sáng (hàm mũi tên — `g-status-chips` gọi như hàm rời). */
  readonly isChipActive = (chip: StatusChip): boolean => !!this.st.tiles[chip.key as TileKey];

  /** Có quyền `Housekeeping/Update` — tính lại khi mở trang / đổi vai trò (không tính mỗi lượt vẽ). */
  hkAllowed = false;
  /** Khách sạn (đơn vị) mà dữ liệu đang hiện thuộc về — để phân biệt «làm mới tài khoản» với «đổi khách sạn». */
  private loadedDepartment: unknown = null;
  @ViewChild(RoomPlanCalendarComponent) private calRef?: RoomPlanCalendarComponent;
  private readonly formBuilder: FormBuilder;
  private readonly subs = new Subscription();
  private destroyed = false;
  private actionsKey = '';
  private actionsCache: HeaderAction[] = [];
  private titleKey = '';
  private titleCache = '';
  private removeWide: (() => void) | null = null;

  /** Dựng trang: gắn service vào lớp nền, dựng các lớp phụ + hợp đồng `RoomPlanHost`. */
  constructor(injector: Injector) {
    super(injector, RoomPlanService);
    this.formBuilder = injector.get(FormBuilder);
    this.st = injector.get(RoomPlanStore);
    this.loader = injector.get(RoomPlanLoader);
    this.picker = injector.get(RoomPlanPicker);
    this.hk = injector.get(RoomPlanHousekeeping);
    this.finder = injector.get(RoomPlanSearch);
    this.links = { dialog: this.dialog, roleContext: this.roleContext, hasRole: (k) => this.hasRole(k) };
    const self = this;
    const housekeeping = injector.get(HousekeepingService);
    const host: RoomPlanHost = {
      service: this.service, housekeeping, translate: this.translate, gSnack: this.gSnack, dialog: this.dialog, roleContext: this.roleContext, adapter: this.responseAdapter,
      get form() { return self.filterForm; },
      get destroyed() { return self.destroyed; },
      get hkAllowed() { return self.hkAllowed; },
      get canCreate() { return self.canCreate; },
      notify: () => this.cdr.markForCheck(),
    };
    this.st.bind(host);
    this.loader.entry = this.entryOf(injector.get(ActivatedRoute).snapshot.queryParamMap);
    this.loader.calendarRef = () => this.calRef;
    // Form dựng NGAY ở constructor: `super.ngOnInit()` của lớp nền có thể vẽ mẫu đồng bộ (cdr.detectChanges) trước khi dòng sau của ngOnInit chạy — mẫu đọc `filterForm` ngay.
    this.initForms();
  }

  /** FAIL-CLOSED quyền (RD-75): hành động khai mà DB chưa có RoleAction ⇒ khoá giả, nút ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    const keys = this.roleKey as Record<string, string | number>;
    if (declared) for (const a of ROOM_PLAN_ROLE_ACTIONS) keys[a] ??= `__no-role-${a}__`;
  }

  /** Tính quyền + theo dõi khung rộng; rồi — CHỈ khi có quyền Index — nạp ngữ cảnh (kéo theo nạp lần đầu). Form lọc đã dựng ở constructor. */
  override ngOnInit() {
    super.ngOnInit();
    this.loadedDepartment = this.roleContext.currentDepartment;
    this.refreshRights();
    this.watchWide();
    if (this.hasRole(this.roleKey.Index)) this.loader.loadContext();
  }

  /** Rời trang: dừng tự nạp, bỏ lượt đang bay. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loader.dispose();
    this.hk.dispose();
    this.subs.unsubscribe();
    this.removeWide?.();
  }

  /**
   * Ngữ cảnh đổi tại chỗ (A-83 / A-97): CHỈ xử lý `account` (danh mục đổi không liên quan — không được đặt lại bộ lọc của người dùng). Cùng khách sạn (làm mới tài khoản / quyền) ⇒ tính lại quyền
   * rồi nạp NGẦM, GIỮ bộ lọc + lựa chọn. Khách sạn khác ⇒ dữ liệu cũ thuộc nơi khác: xoá, bỏ lựa chọn, nạp lại ngữ cảnh. Tác dụng phụ: đổi trạng thái trang; có thể gọi API.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    this.refreshRights();
    this.actionsKey = '';
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      if (this.hasRole(this.roleKey.Index)) { if (this.st.context) this.loader.refreshSilently(); else this.loader.loadContext(); }
      this.cdr.markForCheck();
      return;
    }
    this.loadedDepartment = department;
    this.loader.reset();
    if (this.hasRole(this.roleKey.Index)) this.loader.loadContext();
    this.cdr.markForCheck();
  }

  /** Cách mở trang từ đường dẫn: `?view=calendar` · `?scale=hour` · `?days=7|15|31` · `?filter=outOfOrder` (Bảng phòng + chỉ ô Hỏng) · `?statuses=2,5` (lọc trạng thái mở sẵn ở Lịch). */
  private entryOf(query: { get(name: string): string | null }): RoomPlanEntry {
    const outOfOrder = query.get('filter') === 'outOfOrder';
    const days = Number(query.get('days'));
    return {
      view: !outOfOrder && query.get('view') === 'calendar' ? 'calendar' : 'board',
      scale: query.get('scale') === 'hour' ? 'hour' : 'day',
      days: [7, 15, 31].includes(days) ? days : ROOM_PLAN_DEFAULT_DAYS,
      outOfOrder,
      statuses: parseStatuses(query.get('statuses')),
    };
  }

  /** Đọc lại quyền của trang (Tạo đơn · Housekeeping/Update). */
  private refreshRights(): void {
    this.hkAllowed = this.hasRole(housekeepingRoleKey(this.roleContext)['Update']);
  }

  // ── Form ───────────────────────────────────────────────────────────────────

  /**
   * Hàm làm gì: form lọc (tên control THẬT của module; nhãn `room-plan.filter.<tên>`), nguồn của các ô chọn, lọc TỰ ÁP khi đổi ô (2.4): đổi chế độ / ngày / khoảng xem / loại·khu·tầng (trễ 300 ms) /
   * Mã đặt phòng (gõ xong 500 ms, Enter áp ngay) ; chế độ gọn nhớ tầng đã chọn trong phiên. Tác dụng phụ: đăng ký theo dõi form (huỷ khi rời trang).
   */
  private initForms(): void {
    this.filterForm = this.formBuilder.group({
      view: ['board'], fromDate: [null], days: [ROOM_PLAN_DEFAULT_DAYS], colorMode: ['group'], roomTypeIds: [[]], zoneIds: [[]], floorIds: [[]],
      bookingReference: [''], keyword: [''], compact: [false], scale: ['day'],
    });
    // Mã đặt phòng 2–20 ký tự: validator của ô (câu lỗi do lõi hiện, không tự dựng); rỗng = không lọc.
    this.filterForm.get('bookingReference')!.setValidators((c) => { const e = bookingRefError(c.value); return e ? { bookingRef: { messageKey: `room-plan.err.${e}` } } : null; });
    this.filterOptions = this.appCommon.getAllControlOptions(this.filterForm, this.modulePrefix);
    for (const name of Object.keys(this.filterForm.controls)) if (this.filterOptions[name]) this.filterOptions[name].label = `room-plan.filter.${name}`;
    const t = (k: string, p?: Record<string, unknown>) => this.translate.instant(k, p);
    this.viewOptions = [{ id: 'calendar', name: t('room-plan.view.calendar') }, { id: 'board', name: t('room-plan.view.board') }];
    this.dayOptions = [7, 15, 31].map((d) => ({ id: d, name: t('room-plan.daysShort', { n: d }) }));
    this.scaleOptions = [{ id: 'day', name: t('room-plan.scale.day') }, { id: 'hour', name: t('room-plan.scale.hour') }];
    this.colorOptions = [{ id: 'group', name: t('room-plan.color.group') }, { id: 'status', name: t('room-plan.color.status') }];

    const ctl = (name: string) => this.filterForm.get(name)!.valueChanges;
    this.subs.add(ctl('view').subscribe(() => this.loader.onViewChanged()));
    this.subs.add(ctl('fromDate').subscribe(() => this.loader.onDateChanged()));
    this.subs.add(ctl('days').subscribe(() => this.loader.reload(false)));
    this.subs.add(ctl('scale').subscribe(() => { this.picker.onScaleChanged(); this.cdr.markForCheck(); }));
    this.subs.add(merge(ctl('roomTypeIds'), ctl('zoneIds'), ctl('floorIds')).pipe(debounceTime(300)).subscribe(() => {
      this.st.floorChoices = this.loader.floorsOf(this.filterForm.get('zoneIds')?.value);
      const keep = ((this.filterForm.get('floorIds')?.value ?? []) as number[]).filter((id) => this.st.floorChoices.some((f) => f.id === id));
      this.filterForm.get('floorIds')?.setValue(keep, { emitEvent: false });
      this.loader.reload(true);
    }));
    this.subs.add(ctl('bookingReference').pipe(debounceTime(500)).subscribe(() => this.loader.applyBookingRef()));
    // Chế độ gọn: nhớ tầng đã chọn lần cuối TRONG PHIÊN (sessionStorage); bật gọn mà chưa chọn khu / tầng ⇒ dùng lại tầng đó (decisions Q5).
    this.subs.add(ctl('floorIds').subscribe((v) => { if (Array.isArray(v) && v.length) this.rememberFloors(v); }));
    this.subs.add(ctl('compact').subscribe((on) => {
      const v = this.filterForm.value;
      if (on && !(v.zoneIds?.length) && !(v.floorIds?.length)) {
        const last = this.recallFloors();
        if (last.length) this.filterForm.patchValue({ floorIds: last });
        else this.picker.dropRooms();   // danh sách gọn chưa hiện phòng nào ⇒ không giữ phòng đã tích (lô chỉ gồm phòng đang hiển thị)
      }
      this.cdr.markForCheck();
    }));
    this.subs.add(ctl('keyword').subscribe((v) => {
      if (!String(v ?? '').trim()) { this.st.clearSearch(); this.cdr.markForCheck(); }
    }));
  }

  /** Nhớ tầng đã chọn (phiên trình duyệt; lỗi quyền lưu trữ ⇒ bỏ qua). */
  private rememberFloors(ids: number[]): void {
    try { appSessionStorage.setItem('rp.lastFloors', JSON.stringify(ids)); } catch { /* không lưu được: bỏ qua */ }
  }

  /** Tầng đã nhớ (chỉ giữ tầng còn trong ngữ cảnh). */
  private recallFloors(): number[] {
    try {
      const raw = JSON.parse(appSessionStorage.getItem('rp.lastFloors') ?? '[]') as unknown;
      const known = new Set((this.st.context?.floors ?? []).map((f) => f.id));
      return Array.isArray(raw) ? raw.map(Number).filter((n) => known.has(n)) : [];
    } catch { return []; }
  }

  /** Theo dõi màn RỘNG (≥ 1600px, ui-review R-22): rộng ⇒ «Chọn tất cả · Chế độ gọn · Chú giải» ở HÀNG A; hẹp ⇒ hàng B. Tác dụng phụ: đăng ký `matchMedia` (gỡ khi huỷ trang). */
  private watchWide(): void {
    if (typeof matchMedia !== 'function') return;
    const mq = matchMedia('(min-width: 1600px)');
    this.wide = mq.matches;
    const on = () => { this.wide = mq.matches; this.cdr.markForCheck(); };
    mq.addEventListener('change', on);
    this.removeWide = () => mq.removeEventListener('change', on);
  }

  /** Esc ở trang (không hộp nào mở) ⇒ đang kéo ở Lịch thì huỷ lượt kéo; không thì bỏ chọn phòng của Bảng phòng, hoặc bỏ chọn ngày của Lịch. */
  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.dialog.openDialogs.length) return;
    if (this.calRef?.cancelDrag()) return;
    if (this.st.selected.size && !this.st.batch) { this.picker.clearHkSelection(); return; }
    if (this.st.selection || this.st.hourPick || this.st.selectionNote) this.picker.clearSelection();
  }

  // ── Hiển thị ───────────────────────────────────────────────────────────────

  /** Quyền tạo đơn kéo thả (K02). */
  get canCreate(): boolean { return this.hasRole(this.roleKey.CreateReservation); }

  /** Hộp tạo đơn đọc ngữ cảnh form, giá tham khảo và tra cứu bằng endpoint đọc của MOD-06 ⇒ cần thêm Reservation/Index (R-05-04-41). */
  get canReadReservation(): boolean { return this.hasRole(reservationRoleKey(this.roleContext)['Index']); }

  /** Mở được hộp đơn của MOD-06. */
  get canOpenBar(): boolean { return canOpenReservation(this.links); }

  /** Nạp lại (đã có dữ liệu): giữ nội dung cũ, mờ nhẹ + vạch tiến trình — chỉ khi cổng đã hiện. */
  get refreshing(): boolean { return this.st.gate.shown && !this.st.firstShell; }

  /** Thân đang vẽ KHUNG XƯƠNG: chưa có dữ liệu, hoặc đã có nhưng đang giữ khung xương cho đủ thời gian tối thiểu của cổng (không chớp). */
  get skeletonOn(): boolean { return this.st.firstShell && (this.st.firstLoading || this.st.gate.pending); }

  /** Câu của thân Bảng phòng khi không có phòng: lọc Mã đặt phòng không khớp đơn nào ⇒ «Không có đơn khớp». */
  get emptyKey(): string { return bookingNoMatch(this.st.summary?.bookingResultCode) ? 'room-plan.bookingNoMatch' : 'room-plan.noRoomMatch'; }

  /** Tiêu đề «Sơ đồ phòng · Ngày hệ thống dd/MM/yyyy» (ghi nhớ theo ngày — không dựng lại mỗi lượt vẽ). */
  get pageTitle(): string {
    const d = this.st.systemDate;
    const key = d ?? '';
    if (key !== this.titleKey || !this.titleCache) {
      this.titleKey = key;
      this.titleCache = d ? `${this.translate.instant('room-plan.title')} · ${this.translate.instant('room-plan.systemDateTitle', { date: displayDate(d) })}` : this.translate.instant('room-plan.title');
    }
    return this.titleCache;
  }

  /** Nút đầu trang: Thêm mới (chỉ Lịch; form tạo đơn theo hạng phòng của MOD-06) · Làm mới · Trợ giúp. KHÔNG Lịch sử / Xuất (UI-05-01-9). Dựng lại chỉ khi đổi chế độ / ngày hệ thống. */
  get pageActions(): HeaderAction[] {
    const key = `${this.st.isCalendar}|${this.st.systemDate ?? ''}`;
    if (key !== this.actionsKey) {
      this.actionsKey = key;
      const out: HeaderAction[] = [];
      if (this.st.isCalendar) {
        out.push(pageBtn('add', this.translate.instant('room-plan.addReservation'), () => this.openAdd(), { role: reservationRoleKey(this.roleContext)['Create'], out: true, primary: true, disabled: !this.st.systemDate }));
      }
      out.push(pageBtn('refresh', this.translate.instant('room-plan.refresh'), () => this.loader.refresh(), { role: this.roleKey.Index, out: true, readSafe: true }));
      out.push(this.baseHelpAction);
      this.actionsCache = out;
    }
    return this.actionsCache;
  }

  // ── Mở hộp ─────────────────────────────────────────────────────────────────

  /** Bấm thanh đơn ⇒ hộp đơn của MOD-06 (đóng ⇒ nạp lại). @param bar thanh đơn. */
  onOpenBar(bar: RoomPlanBarDTO): void {
    openReservation(this.links, bar.reservationId, () => this.loader.refreshSilently());
  }

  /** Bấm phòng ⇒ bảng chi tiết phòng M3 (dialog-xl, footer chỉ Đóng). @param room phòng. */
  onOpenRoom(room: RoomPlanRoomDTO): void {
    this.dialog.open(RoomPlanRoomDetailComponent, {
      data: { id: room.id, code: room.code, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey,
        onChanged: () => this.loader.refreshSilently(), onWritten: (row: HkRowResult) => this.hk.applyDialogRow(row) },
      autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** «Thêm mới» ⇒ form tạo đơn theo hạng phòng của MOD-06 (F-05-01 M4). Không có quyền Reservation/Create ⇒ báo. */
  openAdd(): void {
    if (!openReservationCreate(this.links, () => this.loader.refreshSilently())) this.gSnack.error({ title: this.translate.instant('room-plan.noReservationRole') });
  }

  /**
   * Hàm làm gì: «Tạo đơn» ⇒ hộp M5 (F-05-04) với các phòng đã tích + khoảng ngày CHUNG (nhận = ngày đầu, trả = ngày SAU ngày cuối). Phòng khác khoảng ngày ⇒ bị chặn ở dải chọn (R-05-04-7).
   * Tác dụng phụ: mở hộp; tạo xong ⇒ bỏ chọn + nạp lại (+ mở đơn nếu chọn «Lưu và mở đơn»).
   */
  openCreate(): void {
    const plan = this.picker.createPlan();
    const systemDate = this.st.systemDate;
    if (!plan || !this.canCreate || !this.canReadReservation || !systemDate) return;
    const data: RoomPlanCreateData = {
      rooms: plan.rooms.map((r) => ({ id: r.id, code: r.code, roomTypeName: r.roomTypeName ?? '' })),
      firstDay: plan.firstDay, lastDay: plan.lastDay, stay: plan.stay, systemDate,
      modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey,
      onCreated: (reservationId, bookingReference, open, warnings) => {
        this.picker.dropPicks(false);
        // MỘT thông báo: hai toast liền nhau thì toast sau đè mất cảnh báo (vd số điện thoại không gửi được SMS).
        const title = this.translate.instant('room-plan.create.done', { ref: bookingReference });
        if (warnings.length) this.gSnack.warn({ title, description: warnings.join(' · '), duration: 8000 });
        else this.gSnack.success({ title });
        this.loader.refreshSilently();
        if (open) openReservation(this.links, reservationId, () => this.loader.refreshSilently());
      },
      onRoomConflict: () => this.loader.refreshSilently(),
    };
    this.dialog.open(RoomPlanCreateComponent, { data, autoFocus: false, disableClose: true, panelClass: ['dialog-2xl'] });
  }
}
