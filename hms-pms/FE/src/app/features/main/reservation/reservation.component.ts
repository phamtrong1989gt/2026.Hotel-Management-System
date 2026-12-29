// reservation.component.ts — M1 «Danh sách đơn đặt phòng» (list; F-06-01 R-06-01-3…10; dev chốt 2026-12-03 — decisions #94 / #94.1 / #94.2). Route `reservation`.
// CHUẨN DANH SÁCH CỦA LÕI: ô lọc ở cột (Mã · Trạng thái · Người đặt · Đối tác · Lưu trú = khoảng ngày nhận; cột ẩn giữ ô lọc riêng — #119) + «Tra cứu nâng cao» của hàng công cụ lõi (máy chủ trả danh sách trường lọc —
// BE dùng SearchBuilder) + tiêu chí riêng trong ngăn «Bộ lọc» (từ khoá mọi trường, số phòng, khách đang ở, khoảng ngày trả — lõi chưa mô tả được trường của bảng con) + hàng chip LỐI TẮT có số
// (Đến hôm nay · Đi hôm nay · Đang ở · Tạm giữ quá hạn · Còn nợ · Chưa xếp hôm nay — GET Count, theo ngày hệ thống). Nút chính của dòng theo tình huống (Check-in / Thu tiền / Xem), bấm dòng mở hộp chi tiết, xuất Excel theo bộ lọc.
import { ChangeDetectionStrategy, Component, Injector, OnDestroy, TemplateRef, ViewChild } from '@angular/core';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, exportBtn, cellText, cellDate, cellUser, cellPill, cellCreatedDate } from '@ui/base/base-main-module.component';
import { findDateRange, findSelectApi, findText } from '@ui/table/g-cell-find/find.model';
import { roleKeyOf } from '@ui/base/object-history';
import type { ContextChange } from '@core/services/role-context.service';
import { RESERVATION_PAGE_SIZE, RESERVATION_ROLE_ACTIONS, ReservationDTO } from './reservation.model';
import { ReservationService } from './reservation.service';
import { gridContextAction, listQuery, type ReservationPartnerGroupOption } from './reservation.ui.util';
import {
  RESERVATION_SHORTCUTS, RESERVATION_STATUS_PILL, RESERVATION_TODAY_PILL, balanceView, bookingNameLine, collectedText, listTotalView, signedMoneyText, countQuery,keywordState, moneyText, roomsLine, rowPrimary, shortcutOptions, statusOptions, stayParams, todayPillValue,
} from './reservation.list.util';
import { ReservationDetailComponent } from './detail/reservation-detail.component';
import { ReservationCreateFormComponent } from './create/reservation-create-form.component';
import { FolioMainComponent } from '../folio/main/folio-main.component';
import { FOLIO_ROLE_ACTIONS } from '../folio/folio.model';
import { openWhenReady } from '../../shared/stable-load.util';

/** Bản nháp tiêu chí riêng của ngăn «Bộ lọc» (từ khoá, số phòng, khách đang ở, khoảng ngày trả). */
interface OtherDraft { keyword: string; roomCode: string; guestName: string; departureFrom: string | null; departureTo: string | null }

/** Ngày (Date / chuỗi) → `yyyy-MM-dd` (BE DateOnly); trống / sai ⇒ null. */
function isoDay(value: unknown): string | null {
  if (!value) return null;
  if (typeof value === 'string') return /^\d{4}-\d{2}-\d{2}/.test(value) ? value.slice(0, 10) : null;
  if (value instanceof Date && !Number.isNaN(value.getTime())) return `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}`;
  return null;
}

@Component({
  selector: 'app-reservation',
  templateUrl: './reservation.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationComponent extends BaseMainModuleComponent<ReservationDTO, ReservationService> implements OnDestroy {
  override moduleName = 'Reservation';
  override tableColumnSettingKey = 'Reservation';
  override modulePrefix = 'reservation';

  // Bộ cột MỘT DÒNG (dev chốt 2026-12-10 — decisions #134, thay bộ cột gọn #119): mỗi đơn một dòng, không ô hai dòng. Ghim TRÁI STT · Mã · Người đặt, ghim PHẢI Số dư Folio · tác vụ; các cột giữa cuộn ngang.
  // Cột ít dùng ẨN mặc định, bật ở «Cấu hình cột»; chúng GIỮ ô lọc để «Tra cứu nâng cao» dùng đúng danh sách chọn. Cột ẩn đứng TRƯỚC «Số dư Folio» để khi bật vẫn nằm trong vùng cuộn.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // Mã: codeLength lõi (không «…») + icon Tạm giữ có tooltip (quá hạn tông cảnh báo).
    col('bookingReference', { width: '148px', codeLength: 13, sticky: true, cell: cellText('strong'), find: findText() }),
    // Người đặt: icon khách lẻ / khách đoàn · tên · Tên đặt phòng khi khác tên; ô lọc khớp CẢ tên lẫn SĐT (BE — decisions #94.4).
    col('ordererFullName', { width: '208px', sortable: false, sticky: true, cell: cellText(), find: findText() }),
    col('isVisitors', { label: 'reservation.list.colVisitors', width: '148px', sortable: false, cell: cellText(),
      find: { type: 'select', items: () => this.guestTypeOptions, isNumber: false, param: 'isVisitors' } }),
    // Pill — MỘT bảng với hộp chi tiết; lọc chọn ở cột.
    col('status', { sortable: false, cell: cellPill(RESERVATION_STATUS_PILL), find: { type: 'select', items: () => this.statusFindOptions, isNumber: true, multi: true, param: 'status' } }),
    // Lưu trú = Nhận → Trả (đủ năm) · số đêm (thuê giờ: giờ nhận · số giờ). Ô lọc khoảng ngày NHẬN dạng gọn. Sắp được theo ngày NHẬN (decisions #131).
    col('arrival', { label: 'reservation.list.colStay', width: '248px', cell: cellText(), find: findDateRange({ compact: true }) }),
    // «Hôm nay» (dev 2026-12-10 — cột riêng, thay chữ đứng cạnh trạng thái): đến / đi theo ngày hệ thống; ô lọc 1 Đến · 2 Đi.
    // Đứng SAU «Lưu trú» để ở khổ 1366 ngày lưu trú hiện trọn mà chữ «Đến hôm nay» vẫn thấy.
    col('isArrivalToday', { label: 'reservation.list.colToday', sortable: false, cell: cellPill(RESERVATION_TODAY_PILL),
      find: { type: 'select', items: () => this.todayOptions, isNumber: true, param: 'todayKind' } }),
    col('roomCodes', { label: 'reservation.list.colRooms', width: '200px', sortable: false, cell: cellText(), find: { ...findText({ placeholder: 'reservation.list.roomCode', maxLength: 100 }), param: 'roomCode' } }),
    col('guestCount', { label: 'reservation.list.colGuests', width: '80px', sortable: false, align: 'center', cell: cellText() }),
    col('ordererPhone', { hidden: true, width: '124px', sortable: false, cell: cellText(), find: findText() }),
    col('partnerName', { hidden: true, width: '168px', sortable: false, cell: cellText(), find: { ...findSelectApi('api/main/Reservation/SearchPartners', { value: 'id', label: 'name', param: 'partnerId', multi: true }) } }),
    // dev 2026-12-24 (S7): «Nhóm đối tác» ít nhóm ⇒ NẠP SẴN danh sách (mở ô thấy ngay, nhãn chỉ tên — mẫu cột Nguồn đặt phòng). «Đối tác» nhiều ⇒ GIỮ ô tìm qua API (lõi chưa có `loadInitial` cho findSelectApi — backlog `framework`).
    col('partnerGroupName', { hidden: true, width: '152px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.partnerGroupOptions, isNumber: true, multi: true, param: 'partnerGroupId' } }),
    col('serviceAmount', { label: 'reservation.list.colService', width: '120px', sortable: false, align: 'right', cell: cellText() }),
    col('paidAmount', { label: 'reservation.list.colPaid', width: '120px', sortable: false, align: 'right', cell: cellText() }),
    col('createdDate', { hidden: true, label: 'reservation.list.colCreated', width: '112px', cell: cellCreatedDate() }),
    // ── Cột ẩn mặc định ──
    col('bookingStatusName', { width: '130px', sortable: false, cell: cellText(), hidden: true, find: { type: 'select', items: () => this.bookingStatusOptions, isNumber: true, param: 'bookingStatusId' } }),
    col('rentalType', { width: '110px', sortable: false, cell: cellText(), hidden: true, find: { type: 'select', items: () => this.rentalOptions, isNumber: true, param: 'rentalType' } }),
    col('createdUser', { width: '140px', sortable: false, cell: cellUser('createdUserObject'), hidden: true }),
    col('note', { width: '220px', sortable: false, cell: cellText(), hidden: true }),
    col('updatedDate', { width: '110px', cell: cellDate(), hidden: true }),
    // «Số dư Folio» (MÁY CHỦ tính từ bảng Transaction — decisions #94.6), ghim phải cạnh nút tác vụ.
    col('totalAmount', { label: 'reservation.grid.colFolio', width: '132px', sortable: false, align: 'right', stickyEnd: true, cell: cellText() }),
    colAction(),
  ];

  /** Nhãn của trường «Tra cứu nâng cao» KHÔNG có cột (lõi tra theo tên trường máy chủ trả). */
  override advancedFieldLabels: Record<string, string> = {
    ordererEmail: 'reservation.ordererEmail', onlineCode: 'reservation.onlineCode', isHold: 'reservation.isHold',
  };

  /** Tham số do tiêu chí riêng của ngăn «Bộ lọc» giữ (thẻ điều kiện + «Xóa» của lõi xoá được). */
  override otherSearchKeys = ['keyword', 'roomCode', 'guestName', 'departureFrom', 'departureTo'];
  /** Bản nháp của tiêu chí riêng (chỉ ghi vào tham số khi «Áp dụng»). */
  otherDraft: OtherDraft = { keyword: '', roomCode: '', guestName: '', departureFrom: null, departureTo: null };
  /** Từ khoá nháp 1 ký tự ⇒ gợi ý «Nhập ít nhất 2 ký tự» (R-06-01-5). */
  get keywordHint(): boolean { return keywordState(this.otherDraft.keyword).state === 'hint'; }

  /** Ô nhập tiêu chí riêng — lõi vẽ trong ngăn «Bộ lọc» (hook `otherSearchTemplate`). */
  @ViewChild('otherSearch', { static: true }) set otherTpl(tpl: TemplateRef<unknown>) { this.otherSearchTemplate = tpl; }

  // Hàm thuần dùng ở mẫu (reservation.list.util.ts).
  readonly bookingNameLine = bookingNameLine;
  readonly stayParams = stayParams;
  readonly todayPillValue = todayPillValue;
  readonly moneyText = moneyText;
  readonly balanceView = balanceView;
  /** Cột «Số dư Folio» của danh sách: số âm viết «Dư x» (decisions #130). */
  readonly listTotalView = (value: number | null | undefined, untouched = false) => listTotalView(value, (key, params) => this.translate.instant(key, params), untouched);
  /** Cột «Phòng»: «N chưa xếp» · mã phòng (decisions #130, #134). */
  readonly roomsLineOf = (row: ReservationDTO) => roomsLine(row, (key, params) => this.translate.instant(key, params));
  readonly signedMoneyText = signedMoneyText;
  readonly collectedText = collectedText;

  /** Lỗi ô lọc hiện dưới hàng lọc; khoá nút tìm khi có (R-06-01-7). */
  filterError: string | null = null;
  private destroyed = false;
  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị (A-83). */
  private loadedDepartment = this.roleContext.currentDepartment;
  /** Nguồn đặt phòng cho ô chọn của cột ẩn / «Tra cứu nâng cao» (GetFormContext — quyền Index, nạp MỘT lần). */
  bookingStatusOptions: { id: number; name: string }[] = [];
  /** Nhóm đối tác của khách sạn cho ô lọc cột «Nhóm đối tác» (SearchPartnerGroups, mọi nhóm kể cả đã ngừng — đơn cũ vẫn mang nhóm đó; nạp MỘT lần, S7). */
  partnerGroupOptions: { id: number; name: string }[] = [];
  private statusFindCache: { id: number; name: string }[] | null = null;
  private rentalCache: { id: number; name: string }[] | null = null;

  /** Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip LỐI TẮT của lõi (chưa gọi mạng — số đếm nạp sau lượt tải lưới đầu tiên). */
  constructor(injector: Injector) {
    super(injector, ReservationService);
    // Lõi chỉ có MỘT hàng chip ⇒ hàng chip = lối tắt nghiệp vụ (chọn nhiều = HOẶC; bấm lại là bỏ); trạng thái lọc ở cột (decisions #94.2). Số đếm ở MÁY CHỦ theo CÙNG bộ lọc đã chuẩn hoá.
    this.initStatusChips({ param: 'shortcut', multi: true, highlightMulti: true, order: RESERVATION_SHORTCUTS.map((s) => s.id) },
      () => shortcutOptions((key) => this.translate.instant(key)),
      (p) => this.service.count(this.convertArrayParamsToString(countQuery(p) as any)));
  }

  /** Cỡ trang mặc định 50 (chỉ nhận 20 / 50 / 100 — máy chủ từ chối giá trị khác). */
  protected override get defaultPageSize(): number { return RESERVATION_PAGE_SIZE; }

  /** Nạp khoá quyền; hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn (fail-closed). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    const keys = this.roleKey as Record<string, string | number>;
    if (declared) for (const a of RESERVATION_ROLE_ACTIONS) keys[a] ??= `__no-role-${a}__`;
  }

  /** Khởi tạo màn: nạp dữ liệu đầu tiên + danh sách Nguồn đặt phòng cho ô chọn của «Tra cứu nâng cao». */
  override ngOnInit() {
    super.ngOnInit();
    this.loadBookingStatuses();
    this.loadPartnerGroups();
    this.openFromAddress();
  }

  /** `?reservationId=` trên địa chỉ (lối «Mở chỗ sửa» của Đóng ngày) ⇒ mở thẳng hộp đơn; bỏ tham số khỏi bộ lọc để tải lại không mở lần nữa. */
  private openFromAddress(): void {
    const params = this.params as unknown as Record<string, unknown>;
    const id = Number(params['reservationId']);
    delete params['reservationId'];
    if (Number.isInteger(id) && id > 0) this.openDetail({ id } as ReservationDTO);
  }

  /** Đánh dấu màn đã huỷ và huỷ các lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.cancelOpening?.();
  }

  /** Hộp Tạo đơn đang NẠP TRƯỚC ngữ cảnh (nút «Thêm mới» quay [loading], bấm lặp bị bỏ). */
  openingCreate = false;
  private cancelOpening: (() => void) | null = null;

  /**
   * Kiểm ô lọc TRƯỚC khi gọi (R-06-01-5, -7) trên BẢN SAO tham số (`listQuery`): từ khoá đúng 1 ký tự ⇒ KHÔNG gọi API, giữ lưới; từ khoá quá 100 / khoảng ngày sai ⇒ báo lỗi dưới hàng lọc, không gọi API.
   * Trả false ⇒ lớp nền không gọi `searchPageApi`.
   */
  override initCheckParrams(): boolean {
    const checked = listQuery(this.params as unknown as Record<string, unknown>);
    this.filterError = checked.error;
    return checked.query !== null;
  }

  /** Gọi SearchPaged với tham số ĐÃ KIỂM (bản sao, dựng NGAY lúc gửi để mang `filterMeta` / `filter` của «Tra cứu nâng cao» mà lớp nền vừa gắn). */
  override searchPageApi(): Observable<any> {
    const query = listQuery(this.params as unknown as Record<string, unknown>).query ?? {};
    return this.service.searchPaged(this.convertArrayParamsToString(query as any));
  }

  /**
   * Ngữ cảnh đổi tại chỗ (khuôn booking-status, A-145): danh mục đổi ⇒ bỏ qua; làm mới tài khoản cùng đơn vị ⇒ tải lại GIỮ bộ lọc; khách sạn khác ⇒ bỏ NGAY dòng / tổng / lựa chọn của khách sạn cũ
   * (kể cả khi lượt tải mới lỗi), xoá bộ lọc rồi tải lại (lessons #25). Tham số: `change` sự kiện ngữ cảnh của lõi.
   */
  protected override onContextChanged(change: ContextChange): void {
    const action = gridContextAction(change, this.loadedDepartment, this.roleContext.currentDepartment);
    if (action === 'ignore') return;
    if (action === 'reload') {
      this.search();
      return;
    }
    this.loadedDepartment = this.roleContext.currentDepartment;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.filterError = null;
    this.bookingStatusOptions = [];
    this.partnerGroupOptions = [];
    this.setDefaultFind();
    this.loadBookingStatuses();
    this.loadPartnerGroups();
  }

  readonly runSearch = (): void => this.search();

  // ───────────── Ô chọn của cột ─────────────

  /** Danh sách ô chọn Trạng thái ở tiêu đề cột — GIỮ cùng mảng khi nhãn không đổi (control lõi không dựng lại mỗi vòng — lessons #31). */
  get statusFindOptions(): { id: number; name: string }[] {
    const next = statusOptions((key) => this.translate.instant(key));
    if (!this.statusFindCache || next.some((o, i) => o.name !== this.statusFindCache![i]?.name)) this.statusFindCache = next;
    return this.statusFindCache;
  }

  /** Danh sách ô lọc cột «Hôm nay» (1 Đến hôm nay · 2 Đi hôm nay — khớp TodayKind của BE) — giữ cùng mảng. */
  get todayOptions(): { id: number; name: string }[] {
    const next = [{ id: 1, name: this.translate.instant('reservation.list.badgeArrival') }, { id: 2, name: this.translate.instant('reservation.list.badgeDeparture') }];
    if (!this.todayCache || next.some((o, i) => o.name !== this.todayCache![i].name)) this.todayCache = next;
    return this.todayCache;
  }
  private todayCache: { id: number; name: string }[] | null = null;

  /** Danh sách ô lọc «Loại khách» — ô chọn (không dùng ô đúng / sai của lõi) để thẻ điều kiện ghi «Loại khách: Khách đoàn» thay vì «Có»; id CHUỖI khớp tham số trên địa chỉ. Giữ cùng mảng. */
  get guestTypeOptions(): { id: string; name: string }[] {
    const next = [{ id: 'true', name: this.translate.instant('reservation.list.visitorsTrue') }, { id: 'false', name: this.translate.instant('reservation.list.visitorsFalse') }];
    if (!this.guestTypeCache || next.some((o, i) => o.name !== this.guestTypeCache![i].name)) this.guestTypeCache = next;
    return this.guestTypeCache;
  }
  private guestTypeCache: { id: string; name: string }[] | null = null;

  /** Danh sách Hình thức thuê (cột ẩn / «Tra cứu nâng cao») — giữ cùng mảng. */
  get rentalOptions(): { id: number; name: string }[] {
    const next = [{ id: 0, name: this.translate.instant('reservation.rental.day') }, { id: 1, name: this.translate.instant('reservation.rental.hour') }];
    if (!this.rentalCache || next.some((o, i) => o.name !== this.rentalCache![i].name)) this.rentalCache = next;
    return this.rentalCache;
  }

  /** Nạp MỘT lần danh sách Nguồn đặt phòng (GetFormContext); lỗi ⇒ ô chọn trống, danh sách vẫn dùng được. */
  private loadBookingStatuses(): void {
    const turn = this.roleContext.currentDepartment;
    this.service.formContext().subscribe({
      next: (res) => {
        if (this.destroyed || turn !== this.roleContext.currentDepartment) return;
        const ctx = this.responseAdapter.payload<{ bookingStatuses?: { id: number; name: string }[] }>(res);
        this.bookingStatusOptions = (ctx?.bookingStatuses ?? []).map((x) => ({ id: x.id, name: x.name }));
        this.cdr.markForCheck();
      },
      error: () => { /* thiếu danh mục không chặn danh sách */ },
    });
  }

  /** Nạp MỘT lần danh sách Nhóm đối tác cho ô lọc cột (S7); lỗi ⇒ ô chọn trống, danh sách vẫn dùng được. Nhãn CHỈ tên (không mã). */
  private loadPartnerGroups(): void {
    const turn = this.roleContext.currentDepartment;
    this.service.partnerGroups('', false).subscribe({
      next: (res) => {
        if (this.destroyed || turn !== this.roleContext.currentDepartment) return;
        this.partnerGroupOptions = (this.responseAdapter.payload<ReservationPartnerGroupOption[]>(res) ?? []).map((x) => ({ id: x.id, name: x.name || x.code || '—' }));
        this.cdr.markForCheck();
      },
      error: () => { /* thiếu danh mục không chặn danh sách */ },
    });
  }

  /** Khoá tham số của ô lọc cột (ưu tiên find.param). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }
  /** Ghi giá trị ô lọc vào tham số tìm kiếm. */
  setFindValue(column: any, value: unknown): void { (this.params as any)[this.findKey(column)] = value; }

  /** Nhãn hình thức thuê đã dịch (ngày / giờ). */
  rentalText(row: ReservationDTO): string { return this.translate.instant(row.rentalType === 1 ? 'reservation.rental.hour' : 'reservation.rental.day'); }

  // ───────────── Tiêu chí riêng của ngăn «Bộ lọc» (hook ScreenCriteria của lõi) ─────────────

  /** Mở ngăn / chọn bộ lọc đã lưu: dựng bản nháp từ tham số đang lọc. */
  openOtherSearch(): void {
    const p = this.params as unknown as Record<string, unknown>;
    const text = (key: string) => (typeof p[key] === 'string' ? (p[key] as string) : '');
    this.otherDraft = { keyword: text('keyword'), roomCode: text('roomCode'), guestName: text('guestName'), departureFrom: isoDay(p['departureFrom']), departureTo: isoDay(p['departureTo']) };
  }

  /** «Áp dụng» / «Lưu»: ghi bản nháp vào tham số (chữ đã cắt, trống ⇒ xoá khoá — không gửi chuỗi rỗng). */
  applyOtherSearch(): void {
    const p = this.params as unknown as Record<string, unknown>;
    const put = (key: string, value: string | null) => { if (value) p[key] = value; else delete p[key]; };
    put('keyword', this.otherDraft.keyword.trim() || null);
    put('roomCode', this.otherDraft.roomCode.trim() || null);
    put('guestName', this.otherDraft.guestName.trim() || null);
    put('departureFrom', isoDay(this.otherDraft.departureFrom));
    put('departureTo', isoDay(this.otherDraft.departureTo));
  }

  /** «Xoá hết điều kiện»: bản nháp về trống. */
  resetOtherSearch(): void { this.otherDraft = { keyword: '', roomCode: '', guestName: '', departureFrom: null, departureTo: null }; }

  /** Ghi một ô của bản nháp (ô ngày nhận Date của control lõi). */
  setDraft(key: keyof OtherDraft, value: unknown): void {
    (this.otherDraft as unknown as Record<string, unknown>)[key] = key === 'departureFrom' || key === 'departureTo' ? isoDay(value) : (value ?? '');
  }

  /** Thẻ điều kiện của tiêu chí riêng trên hàng công cụ của lõi (bỏ bằng ×). */
  otherSearchTags(): { text: string; params: string[] }[] {
    const p = this.params as unknown as Record<string, unknown>;
    const tags: { text: string; params: string[] }[] = [];
    // «roomCode» không có thẻ ở đây: cột «Phòng» có ô lọc cùng tham số nên lõi đã vẽ thẻ «Phòng: …» (thêm nữa là hai thẻ cho một điều kiện)
    for (const key of ['keyword', 'guestName']) {
      const v = p[key];
      if (typeof v === 'string' && v.trim()) tags.push({ text: this.translate.instant(`reservation.list.tag.${key}`, { v: v.trim() }), params: [key] });
    }
    const from = isoDay(p['departureFrom']);
    const to = isoDay(p['departureTo']);
    if (from || to) tags.push({ text: this.translate.instant('reservation.list.tag.departure', { from: from ?? '…', to: to ?? '…' }), params: ['departureFrom', 'departureTo'] });
    return tags;
  }

  // ───────────── Đầu trang / dòng ─────────────

  /** Nút đầu trang: Thêm mới (K01, quyền Create) + Xuất Excel theo bộ lọc (⋮, quyền Export — decisions #94.2 mục E) + nút nền. */
  get pageActions() {
    return [
      pageBtn('add', this.translate.instant('reservation.add'), () => this.openCreate(), { role: this.roleKey.Create, primary: true, loading: this.openingCreate }),
      { ...exportBtn(() => this.exportList(), this.roleKey.Export), label: this.translate.instant('reservation.list.export'), out: false },   // menu ⋮ đầu trang (decisions #94.2 mục E)
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Xuất Excel danh sách theo bộ lọc hiện tại (POST /Export { search } — chuẩn xuất của lõi; bộ lọc đã chuẩn hoá như lượt tìm). */
  exportList(): void {
    if (!this.hasRole(this.roleKey.Export)) return;
    const search = { ...(listQuery(this.params as unknown as Record<string, unknown>).query ?? {}) };
    delete search['pageIndex'];
    delete search['pageSize'];
    this.runExport({ search: this.convertArrayParamsToString(search as any) }, 'DanhSachDonDatPhong');
  }

  /** Mở form Tạo đơn (K01, quyền Create); sau khi tạo xong nạp lại danh sách, nút «Đặt phòng & mở đơn» mở luôn hộp đơn vừa tạo (R-06-02-29). */
  openCreate(): void {
    if (!this.hasRole(this.roleKey.Create) || this.openingCreate) return;
    // Chống nháy (dev 2026-12-03): NẠP TRƯỚC ngữ cảnh rồi mới mở — API về trong 400 ms ⇒ hộp 1440 px mở ra đã đủ form.
    this.cancelOpening = openWhenReady(ReservationCreateFormComponent.source(this.service), (ready) => {
      this.cancelOpening = null;
      this.dialog.open(ReservationCreateFormComponent, {
        data: {
          modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, ready,
          onCreated: (id: number, open: boolean) => { this.search(); if (open && id > 0) this.openDetail({ id } as ReservationDTO); },
        },
        autoFocus: false, panelClass: ['dialog-2xl'], disableClose: true,   // 1200 px — ĐỔI 2026-12-04 theo dev «rộng quá, dùng 2xl thôi» (đã thử 3xl 1440 px cùng ngày)
      });
    }, { onBusy: (busy) => { this.openingCreate = busy; this.cdr.markForCheck(); } });
  }

  /** Khoá quyền «Folio/Index» (module KHÁC — đọc từ danh mục quyền; chưa seed ⇒ không có). */
  private get folioKey(): string | number | null { return roleKeyOf(this.roleContext, 'Folio', 'Index') ?? null; }

  /** Nút chính của dòng theo tình huống (decisions #94.2 mục D): Check-in (đến hôm nay + quyền) · Thu tiền (còn nợ + đơn còn mở + quyền Folio) · Xem. */
  primaryOf(row: ReservationDTO): 'checkIn' | 'collect' | 'view' {
    const folio = this.folioKey;
    return rowPrimary(row, { checkIn: this.hasRole(this.roleKey.CheckIn), folio: !!folio && this.hasRole(folio) });
  }

  /**
   * Tác vụ của dòng (khuôn g-row-actions của lõi: MỘT nút ngoài + ⋮): nút ngoài đổi icon / chữ theo {@link primaryOf} (một nút ⇒ cột tác vụ hẹp); ⋮: Xem đơn (khi nút ngoài không phải Xem) · Mở Folio.
   * Check-in mở hộp chi tiết đơn (các nút Check-in theo phòng-đơn nằm ở đó — R-06-01-27).
   */
  get rowActions() {
    // MỘT nút ngoài, KHÔNG ⋮ (decisions #94.4 — bề rộng 1920 cho khối tiền): Xem = bấm dòng; Folio mở từ hộp chi tiết; nút đổi icon / chữ theo {@link primaryOf}.
    const icon: Record<string, string> = { checkIn: 'login', collect: 'payments', view: 'visibility' };
    const label = (el: ReservationDTO) => this.translate.instant(`reservation.list.primary.${this.primaryOf(el)}`);
    return [
      { icon: (el: ReservationDTO) => icon[this.primaryOf(el)], label, tooltip: label, role: this.roleKey.Detail, out: true,
        click: (el: ReservationDTO) => { this.actionAt = Date.now(); if (this.primaryOf(el) === 'collect') this.openFolio(el); else this.openDetail(el); } },
    ];
  }


  /** Lúc bấm nút trên dòng gần nhất — nút của g-row-actions không chặn nổi bọt nên cú bấm đó KHÔNG được mở hộp chi tiết lần nữa qua (rowClick). */
  private actionAt = 0;

  /** Bấm dòng (một lần) mở hộp chi tiết (decisions #94.2 mục D); bỏ qua cú bấm vừa thuộc nút tác vụ của dòng (≤ 400 ms). */
  onRowClick(row: ReservationDTO): void {
    if (Date.now() - this.actionAt < 400) return;
    this.openDetail(row);
  }

  /** Mở màn Folio (hộp toàn màn hình) của đơn — cùng cách hộp chi tiết mở (quyền từng hộp con của Folio theo danh mục quyền, thiếu ⇒ khoá không khớp). */
  openFolio(row: ReservationDTO): void {
    const folio = this.folioKey;
    if (!row || !folio || !this.hasRole(folio)) return;
    const roleKey: Record<string, string> = {};
    for (const action of FOLIO_ROLE_ACTIONS) roleKey[action] = (roleKeyOf(this.roleContext, 'Folio', action) as string | undefined) ?? `__no-role-${action}__`;
    this.dialog.open(FolioMainComponent, {
      data: { reservationId: row.id, modulePrefix: 'folio', moduleName: 'Folio', roleKey, onChanged: () => this.search() }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** Mở hộp thoại đơn (nạp lại đơn mới nhất theo Id ở hộp — R-06-01-11); hộp chi tiết là hub nghiệp vụ toàn màn hình (ui-design-detail.md 2, KHÔNG footer). */
  openDetail(row: ReservationDTO | null): void {
    if (!row || !this.hasRole(this.roleKey.Detail)) return;
    this.dialog.open(ReservationDetailComponent, {
      data: { id: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.search() },
      autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }
}
