// detail/reservation-grid-view.ts — DỰNG LƯỚI phòng-đơn × đêm của hộp chi tiết đơn: cột, dòng, chữ của ô, đo bề rộng và cuộn tới hôm nay, «Xem tất cả lược đồ giá» (A-238, K3-4).
// Dữ liệu đơn, nháp giá và quyền đọc qua `host`. Một thể hiện cho mỗi hộp.
import { of } from 'rxjs';
import type { SimpleTableCellTone, SimpleTableColumn } from '@ui/simple-table';
import { formatDateTime } from '@core/utils/date.util';
import { RESERVATION_KEYWORD_MAX, ReservationRoomDTO } from '../reservation.model';
import { ReservationPriceGridRowDTO } from '../reservation.detail.model';
import { GRID_LEFT_COLS, GRID_NIGHT_WIDTH, GRID_ROOM_WIDTH, GRID_TODAY_WIDTH, todayScrollLeft, cellKey, dayKey, dayShort, footerWith, lockOf, lockText, legendKeys, nightsView, shownNights, typeColumnWidth, folioColumnTone, GRID_END_COLS, roomMoneyColumns, GRID_TIMES_WIDTH, GridTimeCell, gridTimeCell, gridStickyEnd, groupByRoomType, stickyEndWidth } from '../reservation.detail.util';
import { findText } from '@ui/table/g-cell-find/find.model';
import { nothingPosted } from '../../../shared/balance-tone.util';
import type { ReservationDetailComponent, PriceCellView, PriceRowView } from './reservation-detail.component';

/** Hàng đệm cuối thân lưới (một đối tượng dùng chung — ô vẽ rỗng, không bấm được). */
const FILLER_ROW: PriceRowView = {
  id: -1, filler: true, room: null, cells: {}, label: '', statusText: '', statusTone: '', statusIcon: '', hourly: false, hourlyText: '', selected: false,
  typeName: '', subText: '', roomTip: '', noGuest: false, guestsText: '', folioText: '', folioWord: '', folioClass: '',
  serviceText: '', serviceClass: '', paidText: '', paidClass: '', timeIn: { day: '', hour: '', actual: false, tip: '' }, timeOut: { day: '', hour: '', actual: false, tip: '' },
  grid: { reservationRoomId: -1, roomTypeId: 0, status: -1, rentalType: 0, checkInTime: '', checkOutTime: '', isDefaultPrice: true, hasManualNights: false, rowLockReason: 'NONE', editable: false, cells: [], rowTotal: 0 },
};

/** Phần của hộp mà lớp này đọc / ghi (kiểu lấy từ chính component). */
export interface GridViewHost {
  allNights: ReservationDetailComponent['allNights'];
  buildStayInfo: ReservationDetailComponent['buildStayInfo'];
  cdr: ReservationDetailComponent['cdr'];
  counts: ReservationDetailComponent['counts'];
  destroyed: ReservationDetailComponent['destroyed'];
  drafts: ReservationDetailComponent['drafts'];
  editing: ReservationDetailComponent['editing'];
  grid: ReservationDetailComponent['grid'];
  gridColumns: ReservationDetailComponent['gridColumns'];
  gridFindOn: ReservationDetailComponent['gridFindOn'];
  gridFooter: ReservationDetailComponent['gridFooter'];
  gridRows: ReservationDetailComponent['gridRows'];
  gridStickyEnd: ReservationDetailComponent['gridStickyEnd'];
  groupedByType: ReservationDetailComponent['groupedByType'];
  headerCache: ReservationDetailComponent['headerCache'];
  knownRooms: ReservationDetailComponent['knownRooms'];
  legend: ReservationDetailComponent['legend'];
  money: ReservationDetailComponent['money'];
  nightCols: ReservationDetailComponent['nightCols'];
  nightNote: ReservationDetailComponent['nightNote'];
  picked: ReservationDetailComponent['picked'];
  roomCodeText: ReservationDetailComponent['roomCodeText'];
  roomTypeItems: ReservationDetailComponent['roomTypeItems'];
  rooms: ReservationDetailComponent['rooms'];
  roomsTotal: ReservationDetailComponent['roomsTotal'];
  rowViews: ReservationDetailComponent['rowViews'];
  selected: ReservationDetailComponent['selected'];
  shownCols: ReservationDetailComponent['shownCols'];
  statusIcon: ReservationDetailComponent['statusIcon'];
  statusText: ReservationDetailComponent['statusText'];
  statusTone: ReservationDetailComponent['statusTone'];
  stayInfo: ReservationDetailComponent['stayInfo'];
  systemDate: ReservationDetailComponent['systemDate'];
  translate: ReservationDetailComponent['translate'];
  typeFind: ReservationDetailComponent['typeFind'];
  zone: ReservationDetailComponent['zone'];
}

export class ReservationGridView {
  constructor(private readonly host: GridViewHost) {}

  /** Đọc / ghi `allNights` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get allNights(): GridViewHost['allNights'] { return this.host.allNights; }
  /** Đọc / ghi `allNights` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set allNights(value: GridViewHost['allNights']) { this.host.allNights = value; }
  /** Gọi hàm `buildStayInfo` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private buildStayInfo(...args: Parameters<GridViewHost['buildStayInfo']>): ReturnType<GridViewHost['buildStayInfo']> { return this.host.buildStayInfo(...args); }
  /** Đọc / ghi `cdr` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get cdr(): GridViewHost['cdr'] { return this.host.cdr; }
  /** Đọc / ghi `counts` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get counts(): GridViewHost['counts'] { return this.host.counts; }
  /** Đọc / ghi `destroyed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get destroyed(): GridViewHost['destroyed'] { return this.host.destroyed; }
  /** Đọc / ghi `drafts` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get drafts(): GridViewHost['drafts'] { return this.host.drafts; }
  /** Đọc / ghi `editing` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get editing(): GridViewHost['editing'] { return this.host.editing; }
  /** Đọc / ghi `grid` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get grid(): GridViewHost['grid'] { return this.host.grid; }
  /** Đọc / ghi `gridColumns` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get gridColumns(): GridViewHost['gridColumns'] { return this.host.gridColumns; }
  /** Đọc / ghi `gridColumns` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set gridColumns(value: GridViewHost['gridColumns']) { this.host.gridColumns = value; }
  /** Đọc / ghi `gridFindOn` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get gridFindOn(): GridViewHost['gridFindOn'] { return this.host.gridFindOn; }
  /** Đọc / ghi `gridFooter` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get gridFooter(): GridViewHost['gridFooter'] { return this.host.gridFooter; }
  /** Đọc / ghi `gridFooter` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set gridFooter(value: GridViewHost['gridFooter']) { this.host.gridFooter = value; }
  /** Đọc / ghi `gridRows` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get gridRows(): GridViewHost['gridRows'] { return this.host.gridRows; }
  /** Đọc / ghi `gridRows` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set gridRows(value: GridViewHost['gridRows']) { this.host.gridRows = value; }
  /** Đọc / ghi `gridStickyEnd` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get gridStickyEnd(): GridViewHost['gridStickyEnd'] { return this.host.gridStickyEnd; }
  /** Đọc / ghi `gridStickyEnd` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set gridStickyEnd(value: GridViewHost['gridStickyEnd']) { this.host.gridStickyEnd = value; }
  /** Đọc / ghi `groupedByType` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get groupedByType(): GridViewHost['groupedByType'] { return this.host.groupedByType; }
  /** Đọc / ghi `headerCache` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get headerCache(): GridViewHost['headerCache'] { return this.host.headerCache; }
  /** Đọc / ghi `headerCache` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set headerCache(value: GridViewHost['headerCache']) { this.host.headerCache = value; }
  /** Đọc / ghi `knownRooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get knownRooms(): GridViewHost['knownRooms'] { return this.host.knownRooms; }
  /** Đọc / ghi `legend` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get legend(): GridViewHost['legend'] { return this.host.legend; }
  /** Đọc / ghi `legend` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set legend(value: GridViewHost['legend']) { this.host.legend = value; }
  /** Gọi hàm `money` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private money(...args: Parameters<GridViewHost['money']>): ReturnType<GridViewHost['money']> { return this.host.money(...args); }
  /** Đọc / ghi `nightCols` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get nightCols(): GridViewHost['nightCols'] { return this.host.nightCols; }
  /** Đọc / ghi `nightCols` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set nightCols(value: GridViewHost['nightCols']) { this.host.nightCols = value; }
  /** Đọc / ghi `nightNote` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get nightNote(): GridViewHost['nightNote'] { return this.host.nightNote; }
  /** Đọc / ghi `nightNote` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set nightNote(value: GridViewHost['nightNote']) { this.host.nightNote = value; }
  /** Đọc / ghi `picked` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get picked(): GridViewHost['picked'] { return this.host.picked; }
  /** Gọi hàm `roomCodeText` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private roomCodeText(...args: Parameters<GridViewHost['roomCodeText']>): ReturnType<GridViewHost['roomCodeText']> { return this.host.roomCodeText(...args); }
  /** Đọc / ghi `roomTypeItems` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get roomTypeItems(): GridViewHost['roomTypeItems'] { return this.host.roomTypeItems; }
  /** Đọc / ghi `rooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get rooms(): GridViewHost['rooms'] { return this.host.rooms; }
  /** Đọc / ghi `roomsTotal` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get roomsTotal(): GridViewHost['roomsTotal'] { return this.host.roomsTotal; }
  /** Đọc / ghi `rowViews` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get rowViews(): GridViewHost['rowViews'] { return this.host.rowViews; }
  /** Đọc / ghi `rowViews` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set rowViews(value: GridViewHost['rowViews']) { this.host.rowViews = value; }
  /** Đọc / ghi `selected` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get selected(): GridViewHost['selected'] { return this.host.selected; }
  /** Đọc / ghi `shownCols` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get shownCols(): GridViewHost['shownCols'] { return this.host.shownCols; }
  /** Đọc / ghi `shownCols` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set shownCols(value: GridViewHost['shownCols']) { this.host.shownCols = value; }
  /** Gọi hàm `statusIcon` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private statusIcon(...args: Parameters<GridViewHost['statusIcon']>): ReturnType<GridViewHost['statusIcon']> { return this.host.statusIcon(...args); }
  /** Gọi hàm `statusText` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private statusText(...args: Parameters<GridViewHost['statusText']>): ReturnType<GridViewHost['statusText']> { return this.host.statusText(...args); }
  /** Gọi hàm `statusTone` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private statusTone(...args: Parameters<GridViewHost['statusTone']>): ReturnType<GridViewHost['statusTone']> { return this.host.statusTone(...args); }
  /** Đọc / ghi `stayInfo` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get stayInfo(): GridViewHost['stayInfo'] { return this.host.stayInfo; }
  /** Đọc / ghi `stayInfo` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set stayInfo(value: GridViewHost['stayInfo']) { this.host.stayInfo = value; }
  /** Đọc / ghi `systemDate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get systemDate(): GridViewHost['systemDate'] { return this.host.systemDate; }
  /** Đọc / ghi `translate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get translate(): GridViewHost['translate'] { return this.host.translate; }
  /** Đọc / ghi `typeFind` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get typeFind(): GridViewHost['typeFind'] { return this.host.typeFind; }
  /** Đọc / ghi `zone` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get zone(): GridViewHost['zone'] { return this.host.zone; }
  gridHost: HTMLElement | null = null;

  /** Khung cuộn hai chiều của bảng lõi (null khi lưới chưa vẽ). */
  gridFrame: HTMLElement | null = null;

  scrollPending = false;

  private gridObserver: ResizeObserver | null = null;

  private fillerPx = 0;

  private typePx: number = GRID_LEFT_COLS[3].width;

  /** Gắn đo kích thước lên host + khung + bảng (đổi cỡ hộp / số dòng / số đêm ⇒ tính lại hàng đệm + cột Loại phòng) rồi cuộn tới hôm nay nếu đang chờ. */
  bindGrid(): void {
    if (this.destroyed || !this.gridHost) return;
    this.gridFrame = this.gridHost.querySelector<HTMLElement>('.g-simple-table__scroll');
    if (this.gridFrame) this.gridFrame.style.scrollbarWidth = 'thin';
    if (this.gridFrame && typeof ResizeObserver !== 'undefined') {
      this.gridObserver?.disconnect();   // nit #109: ngắt observer cũ trước khi tạo mới (bindGrid chạy lại cho cùng host ⇒ không đo trùng)
      this.gridObserver = new ResizeObserver(() => this.fitGrid());
      this.gridObserver.observe(this.gridHost);
      this.gridObserver.observe(this.gridFrame);
      const table = this.gridFrame.querySelector('table');
      if (table) this.gridObserver.observe(table);
    }
    this.fitGrid();
    if (this.scrollPending) this.scrollToToday();
  }

  /**
   * Bỏ đo (đổi lưới / đóng hộp). Số đã ghi lên host CŨ về mặc định (W1 — #109): host MỚI (Tìm ra 0 dòng → Xoá lọc; lỗi tải → Thử lại) chưa có biến CSS ⇒ fitGrid phải ghi lại
   * `--rv-type-w` (giữ typePx cũ thì «type === typePx» bỏ qua ⇒ cột Loại phòng về 116 px, «Tổng» rời mép phải).
   */
  unbindGrid(): void {
    this.gridObserver?.disconnect();
    this.gridObserver = null;
    this.gridFrame = null;
    this.fillerPx = 0;
    this.typePx = GRID_LEFT_COLS[3].width;
  }

  /**
   * Hàng đệm = chiều cao host − thanh cuộn ngang − (bảng − hàng đệm hiện tại); cột «Loại phòng» = typeColumnWidth(bề ngang khung, số đêm). Đặt qua biến CSS lên host
   * (--rv-filler-h · --rv-type-w — không qua lượt kiểm thay đổi). Chỉ ghi khi số đổi ⇒ không vòng lặp đo.
   */
  fitGrid(): void {
    const host = this.gridHost;
    const frame = this.gridFrame;
    const table = frame?.querySelector('table');
    if (!host || !frame || !table) return;
    // #114 mục 6: khung HẸP (không còn ≥ 2 đêm trọn khi dính cả 4 cột tiền) ⇒ chỉ «Tổng» dính; đổi ngưỡng ⇒ dựng lại cột (thứ tự nhóm cuối) trong vùng Angular (ResizeObserver chạy ngoài zone)
    const end = gridStickyEnd(frame.clientWidth, this.timesWidth);
    if (end !== this.gridStickyEnd) this.zone.run(() => { this.gridStickyEnd = end; this.buildGridColumns(); this.cdr.markForCheck(); });
    const type = typeColumnWidth(frame.clientWidth, this.shownCols.length, this.nightWidth, end, this.timesWidth);   // #121: khung hẹp dồn phần lẻ cho «Loại phòng» — không cột tiền nào bị che dở
    if (type !== this.typePx) { this.typePx = type; host.style.setProperty('--rv-type-w', `${type}px`); }
    const bar = frame.offsetHeight - frame.clientHeight;
    const filler = Math.max(0, Math.floor(host.clientHeight - bar - (table.offsetHeight - this.fillerPx)));
    if (filler !== this.fillerPx) { this.fillerPx = filler; host.style.setProperty('--rv-filler-h', `${filler}px`); }
  }

  /**
   * Cuộn ngang để cột HÔM NAY lọt tầm nhìn ngay sau khối dính (todayScrollLeft — khối dính trái = 5 cột thuộc tính với «Loại phòng» đang rộng {@link typePx}; nhóm phải 4 cột tiền — #113).
   * #118: tính trên CỘT ĐANG VẼ ({@link shownCols}) ⇒ chế độ «hôm nay» (một cột) luôn về đầu lưới; chỉ chế độ «tất cả» mới thật sự cuộn tới hôm nay (DT-14).
   */
  scrollToToday(): void {
    this.scrollPending = false;
    const frame = this.gridFrame;
    if (!frame) return;
    const sys = dayKey(this.grid?.systemDate ?? this.systemDate);
    const block = GRID_ROOM_WIDTH - GRID_LEFT_COLS[3].width + this.typePx;
    frame.scrollLeft = todayScrollLeft(this.shownCols.findIndex((n) => n.day === sys), this.shownCols.length, frame.clientWidth, block, stickyEndWidth(this.gridStickyEnd), this.timesWidth);
  }

  // ───────────── Lưới phòng-đơn × đêm (2.4.2) ─────────────

  /**
   * Cột lưới sinh từ `nights` của trang: 5 cột thuộc tính (khối dính `[stickyStart]=5` của lõi) · mỗi đêm 110 px · nhóm dính PHẢI 4 cột tiền (`[stickyEnd]=4` — #113, dev CHỐT 2026-12-05)
   * «Tổng» 130 → «Tiền DV» 96 → «Đã TT» 96 → «Số dư Folio» 112 (#111 chuyển từ khối trái sang); tiêu đề ngắn + `headerTooltip` giải nghĩa (lõi).
   * V2-7 (UI-06-01-18): «Loại phòng» nhận PHẦN DƯ (biến --rv-type-w do màn đo, tối thiểu 116 px) ⇒ nhóm phải sát đêm cuối và vẫn sát mép phải.
   * V2-8: tiêu đề cột HÔM NAY tô bằng `headerClass` + chú thích `headerTooltip` của lõi (thay gắn lớp lên <th> sau khi vẽ — GAP-5 cũ). #121: nền trung tính, thêm cột «Nhận / Trả» sau «Khách».
   */
  buildGridColumns(): void {
    const sys = dayKey(this.grid?.systemDate ?? this.systemDate);
    const days = (this.grid?.nights ?? []).map((n) => dayKey(n)).filter((d): d is string => !!d);
    const pick = shownNights(days, sys, this.allNights);   // #118: «hôm nay» (mặc định) = MỘT cột đêm của ngày hệ thống · «tất cả» = mọi đêm
    this.nightNote = pick.outside;
    this.nightCols = days.map((day) => {
      const dow = new Date(+day.slice(0, 4), +day.slice(5, 7) - 1, +day.slice(8, 10)).getDay();
      const head = day === sys ? (this.allNights ? 'reservation.grid.nightToday' : 'reservation.grid.todayHead') : 'reservation.grid.night';   // đêm ngoài kỳ ở chế độ «hôm nay» ghi NGÀY THẬT, không «Hôm nay»
      return { key: `n:${day}`, day, today: day === sys, label: { key: head, params: { dow: this.translate.instant(`reservation.grid.dow.${dow}`), day: dayShort(day) } } };
    });
    this.shownCols = this.nightCols.filter((n) => pick.days.includes(n.day));
    // Đơn MỘT phòng-đơn: không hàng lọc trong cột (không có gì để lọc — dev CHỐT 2026-12-11); chưa biết tổng ⇒ giữ
    const single = (this.counts?.total ?? this.roomsTotal) === 1 && !this.gridFindOn;
    const grouped = !!this.groupedByType;
    this.gridColumns = [
      // Vòng 6 (dev): thuộc tính phòng-đơn là CỘT riêng thẳng hàng; V2-8: dính trái thành MỘT khối bằng [stickyStart] của lõi (5 cột — #113 chuyển «Còn thiếu» sang phải) (lõi đo bề rộng lúc chạy)
      { key: 'sel', label: 'reservation.grid.colSelect', hideLabel: true, width: `${GRID_LEFT_COLS[0].width}px`, align: 'center' },
      { key: 'room', label: 'reservation.grid.colRoom', width: grouped ? `calc(${GRID_LEFT_COLS[1].width}px + var(--rv-type-w, ${GRID_LEFT_COLS[3].width}px))` : `${GRID_LEFT_COLS[1].width}px`, find: single ? undefined : { ...findText({ placeholder: 'reservation.grid.findRoom', maxLength: RESERVATION_KEYWORD_MAX }), param: 'roomCode' } },   // #114: lọc trong cột
      { key: 'status', label: 'reservation.grid.colStatus', width: `${GRID_LEFT_COLS[2].width}px` },
      ...(grouped ? [] : [{ key: 'type', label: 'reservation.grid.colType', width: `var(--rv-type-w, ${GRID_LEFT_COLS[3].width}px)`, ellipsis: true, value: (row) => row.typeName || null, find: single ? undefined : this.typeFind } as SimpleTableColumn<PriceRowView>]),   // V2-7: nhận phần dư · #114 ô chọn · #151: đơn nhiều loại ⇒ bỏ, cột «Phòng» nhận phần dư
      { key: 'guests', label: 'reservation.grid.colGuests', width: `${GRID_LEFT_COLS[4].width}px`, align: 'end' },   // số «0/2» ⇒ canh phải · #114b: KHÔNG ô lọc (cột hiện số) — tên khách tìm ở hàng công cụ
      ...(this.editing ? [] : [{ key: 'times', label: 'reservation.grid.colTimes', width: `${GRID_TIMES_WIDTH}px` }]),   // #149: DÍNH cùng khối trái (stickyStart 6) ⇒ vạch mép nằm trước các cột giá · #121c: ẩn khi Sửa giá để nhường chỗ cho các đêm
      ...this.shownCols.map((n): SimpleTableColumn<PriceRowView> => ({
        key: n.key, label: n.label, type: 'number', decimals: 0, width: `${this.nightWidth}px`,
        ...(n.today ? { headerClass: 'g-simple-table__tone--muted', headerTooltip: 'reservation.grid.todayTip' } : {}),
        value: (row) => row.cells[n.day]?.price ?? null,
        // #121: cột HÔM NAY nền trung tính ở chế độ xem (dòng đang chọn để trống cho tông primary của dòng hiện qua; đã ghi / giá tay còn icon); đang Sửa giá giữ tông của ô (khoá / nháp / đã chọn).
        cellTone: (_v, row) => (row.filler ? null : n.today && !this.editing ? (row.selected ? null : 'muted') : row.cells[n.day] ? row.cells[n.day].tone : row.hourly ? null : 'muted'),   // #121c: đêm CÓ ở mà giá bảng ⇒ trắng; xám chỉ cho ngày ngoài lưu trú
      })),
      // Nhóm dính PHẢI «Tiền DV → Tiền thanh toán → Còn thiếu» (#145: bỏ cột «Tổng»); ba cột căn phải, chỉ đọc (cả khi Sửa giá), hàng «Tổng theo đêm» không có khoá ⇒ ô trống (lõi)
      { key: 'service', label: 'reservation.grid.colService', width: `${GRID_END_COLS[0].width}px`, align: 'end', headerTooltip: 'reservation.grid.colServiceTip' },
      { key: 'paid', label: 'reservation.grid.colPaid', width: `${GRID_END_COLS[1].width}px`, align: 'end', headerTooltip: 'reservation.grid.colPaidTip' },
      { key: 'folio', label: 'reservation.grid.colDue', width: `${GRID_END_COLS[2].width}px`, align: 'end', headerTooltip: 'reservation.grid.colDueTip' },   // #111 mục 9 — chuyển từ khối trái
    ];
    this.refreshGrid();
  }

  /** Dựng lại các dòng lưới (mảng MỚI ⇒ bảng OnPush của lõi vẽ lại tông ô / dòng) + hàng tổng theo nháp. Gọi sau mọi đổi dữ liệu / chọn / nháp. */
  refreshGrid(): void {
    const grid = this.grid;
    if (!grid) { this.rowViews = []; this.gridRows = []; this.gridFooter = null; this.legend = []; this.stayInfo = this.buildStayInfo(); return; }
    const sys = dayKey(grid.systemDate ?? this.systemDate);
    const byId = new Map(this.rooms.map((r) => [r.id, r] as const));
    this.rowViews = grid.rows.map((row) => this.rowView(row, byId.get(row.reservationRoomId) ?? this.knownRooms.get(row.reservationRoomId) ?? null, sys));
    const typeIds = this.groupedByType ? this.roomTypeItems.map((x) => x.id) : [];
    const shown = groupByRoomType(this.rowViews, typeIds, (typeId, members): PriceRowView => {
      const type = members[0].typeName || '—';
      return { ...FILLER_ROW, id: -1000 - typeId, group: { type, title: this.translate.instant('reservation.grid.groupTitle', { type, n: members.length }), rooms: members.map((x) => x.room) } };
    });
    this.gridRows = shown.length ? [...shown, FILLER_ROW] : [];
    const foot = footerWith(grid, this.drafts);
    const footer: Record<string, number | null> = {};
    for (const n of this.shownCols) footer[n.key] = foot.byDay[n.day] ?? 0;   // #118: hàng «Tổng theo đêm» chỉ còn ô của cột ĐANG VẼ
    this.gridFooter = grid.rows.length ? footer : null;
    const shownDays = this.shownCols.map((n) => n.day);
    this.legend = legendKeys(grid.rows, shownDays, this.allNights ? undefined : shownDays);   // #118: «hôm nay» ⇒ chú giải chỉ nói về cột đang vẽ
    this.headerCache = null;
    this.stayInfo = this.buildStayInfo();
  }

  /** Một dòng lưới đã dựng. */
  private rowView(row: ReservationPriceGridRowDTO, room: ReservationRoomDTO | null, sys: string | null): PriceRowView {
    const cells: Record<string, PriceCellView> = {};
    for (const cell of row.cells) {
      const day = dayKey(cell.date);
      if (!day) continue;
      const key = cellKey(row.reservationRoomId, day);
      const lock = lockOf(row, cell);
      const draft = lock === null ? (this.drafts.get(key) ?? null) : null;
      const picked = this.editing && this.picked.has(key);
      const editable = lock === null && this.editing;
      const manual = draft ? draft.manual : cell.isManual;
      const past = !!sys && day < sys && !cell.isPosted;
      let tone: SimpleTableCellTone | null = cell.isPosted ? 'success' : manual ? 'primary' : null;
      let icon: string | null = cell.isPosted ? 'check_circle' : manual ? 'edit' : null;
      const tipParts: string[] = [this.translate.instant(cell.isPosted ? 'reservation.price.tip.posted' : cell.isManual ? 'reservation.price.tip.manual' : 'reservation.price.tip.rate')];
      if (this.editing && lock !== null) {
        tone = 'muted';
        icon = 'lock';
        const lt = lockText(lock, day, sys);
        tipParts.unshift(this.translate.instant(`reservation.price.lock.${lt.code}`, lt.params));
      } else if (draft) {
        tone = picked ? 'info' : 'warn';
        icon = 'edit_note';
        tipParts.unshift(this.translate.instant(draft.manual ? 'reservation.price.tip.draftManual' : 'reservation.price.tip.draftRate', { old: this.money(cell.price), now: this.money(draft.price) }));
      } else if (picked) {
        tone = 'info';
      }
      const sr = [picked ? this.translate.instant('reservation.price.sr.picked') : '', draft ? this.translate.instant('reservation.price.sr.draft') : '',
        this.editing && lock !== null ? this.translate.instant('reservation.price.sr.locked') : '', cell.isPosted ? this.translate.instant('reservation.price.sr.posted') : '',
        manual && !cell.isPosted ? this.translate.instant('reservation.price.sr.manual') : ''].filter((x) => x).join(', ');
      cells[day] = {
        key, day, price: draft ? draft.price : cell.price, savedPrice: cell.price, tone, icon, tip: tipParts.join(' · '), srText: sr,
        editable, lockCode: lock, draft, picked, past,
      };
    }
    const hourly = row.rentalType === 1;
    // #113 mục 3: «Tiền DV» / «Tiền thanh toán» — thứ tự nguồn: lưới giá trước, phòng-đơn sau; số 0 / không số mờ; chỉ đọc, bấm số không mở gì (bấm dòng vẫn chọn phòng-đơn như mọi ô)
    const money = roomMoneyColumns(row, room, { money: (v) => this.money(v) });
    // #147: cột «Còn nợ» = DV − đã trả THEO PHÒNG (phòng đính vào dịch vụ và khoản trả); dòng «Folio» của bảng điều khiển phải vẫn là số dư Folio thật
    const folio = money.balance;
    const folioTone = folioColumnTone(folio, nothingPosted(row.folioCharges ?? room?.folioCharges, row.folioPaid ?? room?.folioPaid));
    const hours = Math.max(0, Math.round((Date.parse(row.checkOutTime) - Date.parse(row.checkInTime)) / 3_600_000));
    return {
      id: row.reservationRoomId, grid: row, room, cells,
      label: row.roomCode ? this.roomCodeText(row.roomCode) : this.translate.instant('reservation.room.unassigned'), statusText: this.statusText(row.status), statusTone: this.statusTone(row.status),
      statusIcon: this.statusIcon(row.status), hourly, hourlyText: hourly ? this.translate.instant('reservation.grid.hourly', { n: hours }) : '', selected: !this.editing && this.selected?.id === row.reservationRoomId,
      typeName: row.roomTypeName ?? room?.roomTypeName ?? '',
      // Số luôn dương; khách thừa tiền ⇒ chữ «Thừa» đứng trước (dev 2026-12-31 — không để người đọc nhớ quy ước dấu âm)
      folioText: this.money(typeof folio === 'number' ? Math.abs(folio) : folio), folioWord: (folio ?? 0) < 0 ? this.translate.instant('reservation.grid.credit') : '', folioClass: folioTone ? `g-text--${folioTone}` : 'g-text--muted',
      serviceText: money.service.text, serviceClass: money.service.cls, paidText: money.paid.text, paidClass: money.paid.cls,
      timeIn: this.timeCell('In', room?.checkInTime ?? row.checkInTime, room?.actualCheckInTime),
      timeOut: this.timeCell('Out', room?.checkOutTime ?? row.checkOutTime, room?.actualCheckOutTime),
      ...this.roomTexts(row, room, hourly ? this.translate.instant('reservation.grid.hourly', { n: hours }) : ''),
    };
  }

  /** #121: một dòng cột «Nhận / Trả» (giờ thực của SearchRooms; thiếu phòng-đơn thì giờ của dòng lưới). */
  private timeCell(kind: 'In' | 'Out', planned: string, actual: string | null | undefined): GridTimeCell {
    return gridTimeCell(kind, planned, actual, { t: (key, params) => this.translate.instant(key, params), stamp: (value, pattern) => formatDateTime(value, pattern) });
  }

  /** Chữ MỘT dòng của ô Phòng-đơn: loại · khách/sức chứa (· thuê giờ) — KHÔNG mã phòng-đơn nội bộ (dev chốt vòng 4); tooltip = mã phòng · trạng thái · chữ đủ (+ «chưa có khách»). */
  private roomTexts(row: ReservationPriceGridRowDTO, room: ReservationRoomDTO | null, hourlyText: string): { subText: string; roomTip: string; noGuest: boolean; guestsText: string } {
    const guests = room ? `${room.guestCount}/${room.adults + room.childrens}` : '';
    const noGuest = !!room && !room.isNonLodging && room.guestCount === 0;   // hội trường không bắt có khách (R-06-05-32)
    const subText = [row.roomTypeName ?? room?.roomTypeName ?? '', hourlyText].filter((x) => !!x).join(' · ');
    const label = row.roomCode ? this.roomCodeText(row.roomCode) : this.translate.instant('reservation.grid.unassigned');
    const roomTip = [label, this.statusText(row.status), subText, guests, noGuest ? this.translate.instant('reservation.grid.noGuestTip') : ''].filter((x) => !!x).join(' · ');
    return { subText, roomTip, noGuest, guestsText: guests };
  }

  /** #118: bề rộng cột đêm theo chế độ — «hôm nay» (một cột, nhãn dài «Hôm nay · T3 01/12») rộng hơn {@link GRID_NIGHT_WIDTH}; dùng cho cột + phần dư của «Loại phòng». */
  get nightWidth(): number { return this.allNights ? GRID_NIGHT_WIDTH : GRID_TODAY_WIDTH; }

  /** #121c: bề rộng cột «Nhận / Trả» đang vẽ — đang Sửa giá thì ẩn cột (0). */
  get timesWidth(): number { return this.editing ? 0 : GRID_TIMES_WIDTH; }

  /** #118: chế độ lưới theo số đêm — `all` (đang thấy mọi đêm) và `canToggle` (có nút «Xem tất cả lược đồ giá» / «Chỉ xem hôm nay»; lưới ≤ 1 đêm không có). */
  get nightsToggle(): { all: boolean; canToggle: boolean } { return nightsView(this.nightCols.length, this.allNights); }

  /**
   * #118: «Xem tất cả lược đồ giá» ⇄ «Chỉ xem hôm nay». Đang Sửa giá ⇒ KHÓA (không thu gọn khi đang sửa dở; nút còn nằm trong hàng công cụ mà dải hướng dẫn đang thay chỗ). Dựng lại cột rồi đo
   * lại + cuộn: «tất cả» ⇒ tới hôm nay (DT-14), «hôm nay» ⇒ đầu lưới. Chỉ đổi cách NHÌN — không gọi API, không đổi dữ liệu / nháp.
   */
  toggleNights(): void {
    if (this.editing || !this.nightsToggle.canToggle) return;
    this.allNights = !this.allNights;
    this.buildGridColumns();
    this.scrollPending = true;
    if (this.gridFrame) setTimeout(() => { this.fitGrid(); this.scrollToToday(); }, 0);
    this.cdr.markForCheck();
  }

  /** Vào / ra Sửa giá đổi bộ cột (cột «Nhận / Trả») ⇒ dựng lại cột (gồm cả dòng), đo lại bề rộng và bù chỗ cuộn ngang để các đêm đang xem đứng yên. */
  applyGridMode(): void {
    const frame = this.gridFrame;
    const left = frame?.scrollLeft ?? 0;
    const shift = this.editing ? -GRID_TIMES_WIDTH : GRID_TIMES_WIDTH;
    this.buildGridColumns();
    if (frame) setTimeout(() => { this.fitGrid(); frame.scrollLeft = left > 0 ? Math.max(0, left + shift) : 0; }, 0);
    this.cdr.markForCheck();
  }
}
