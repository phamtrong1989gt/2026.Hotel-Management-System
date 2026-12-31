// detail/reservation-room-panel.ts — BẢNG ĐIỀU KHIỂN phòng đang chọn (2.4.4): thao tác được phép và lý do chặn, mục «Lưu trú», chữ của bảng (A-238, K3-4).
// Đơn, phòng đang chọn và quyền đọc qua `host`. Một thể hiện cho mỗi hộp.
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { formatDateTime } from '@core/utils/date.util';
import { RESERVATION_STATUS, ReservationRoomDTO } from '../reservation.model';
import { canUndo } from '../reservation.undo.util';
import { floorLabel, RoomActionPlan, RoomOp, capacityFacts, CHECK_IN_FIX, checkInBlock, dayKey, dayShort, fitPanelActions, roomActionPlan, RoomOpBlock, guestGhosts, stayTimeLines } from '../reservation.detail.util';
import { balanceToneClass, nothingPosted } from '../../../shared/balance-tone.util';
import type { ReservationDetailComponent } from './reservation-detail.component';

/** Nút theo thao tác phòng (icon + khoá i18n + tông). */
const ROOM_OP_UI: Record<RoomOp, { icon: string; label: string; danger?: boolean }> = {
  assign: { icon: 'meeting_room', label: 'reservation.room.assign' },
  reassign: { icon: 'meeting_room', label: 'reservation.panel.reassign' },
  checkIn: { icon: 'login', label: 'reservation.panel.checkIn' },
  checkOut: { icon: 'logout', label: 'reservation.panel.checkOut' },
  move: { icon: 'swap_horiz', label: 'reservation.act.move' },
  editRoom: { icon: 'edit_calendar', label: 'reservation.panel.editRoom' },
  roomType: { icon: 'category', label: 'reservation.act.roomType' },
  cancel: { icon: 'cancel', label: 'reservation.panel.cancel', danger: true },
  noShow: { icon: 'person_off', label: 'reservation.panel.noShow', danger: true },
  undo: { icon: 'undo', label: 'reservation.act.undo' },
  folio: { icon: 'receipt_long', label: 'reservation.panel.openFolio' },
  guestNew: { icon: 'person_add', label: 'reservation.panel.guestNew' },
};

/** Phần của hộp mà lớp này đọc / ghi (kiểu lấy từ chính component). */
export interface RoomPanelHost {
  assignAllowed: ReservationDetailComponent['assignAllowed'];
  cancelAllowed: ReservationDetailComponent['cancelAllowed'];
  checkInAllowed: ReservationDetailComponent['checkInAllowed'];
  checkOutAllowed: ReservationDetailComponent['checkOutAllowed'];
  editRoomAllowed: ReservationDetailComponent['editRoomAllowed'];
  editing: ReservationDetailComponent['editing'];
  folioAllowed: ReservationDetailComponent['folioAllowed'];
  guestWriteAllowed: ReservationDetailComponent['guestWriteAllowed'];
  guests: ReservationDetailComponent['guests'];
  money: ReservationDetailComponent['money'];
  moveAllowed: ReservationDetailComponent['moveAllowed'];
  noShowAllowed: ReservationDetailComponent['noShowAllowed'];
  openFolio: ReservationDetailComponent['openFolio'];
  opening: ReservationDetailComponent['opening'];
  readOnly: ReservationDetailComponent['readOnly'];
  reservation: ReservationDetailComponent['reservation'];
  roomTypeAllowed: ReservationDetailComponent['roomTypeAllowed'];
  rowViews: ReservationDetailComponent['rowViews'];
  selected: ReservationDetailComponent['selected'];
  systemDate: ReservationDetailComponent['systemDate'];
  translate: ReservationDetailComponent['translate'];
  undoAllowed: ReservationDetailComponent['undoAllowed'];
}

export class ReservationRoomPanel {
  constructor(private readonly host: RoomPanelHost) {}

  /** Gọi hàm `assignAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private assignAllowed(...args: Parameters<RoomPanelHost['assignAllowed']>): ReturnType<RoomPanelHost['assignAllowed']> { return this.host.assignAllowed(...args); }
  /** Gọi hàm `cancelAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private cancelAllowed(...args: Parameters<RoomPanelHost['cancelAllowed']>): ReturnType<RoomPanelHost['cancelAllowed']> { return this.host.cancelAllowed(...args); }
  /** Gọi hàm `checkInAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private checkInAllowed(...args: Parameters<RoomPanelHost['checkInAllowed']>): ReturnType<RoomPanelHost['checkInAllowed']> { return this.host.checkInAllowed(...args); }
  /** Gọi hàm `checkOutAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private checkOutAllowed(...args: Parameters<RoomPanelHost['checkOutAllowed']>): ReturnType<RoomPanelHost['checkOutAllowed']> { return this.host.checkOutAllowed(...args); }
  /** Gọi hàm `editRoomAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private editRoomAllowed(...args: Parameters<RoomPanelHost['editRoomAllowed']>): ReturnType<RoomPanelHost['editRoomAllowed']> { return this.host.editRoomAllowed(...args); }
  /** Đọc / ghi `editing` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get editing(): RoomPanelHost['editing'] { return this.host.editing; }
  /** Đọc / ghi `folioAllowed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get folioAllowed(): RoomPanelHost['folioAllowed'] { return this.host.folioAllowed; }
  /** Gọi hàm `guestWriteAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private guestWriteAllowed(...args: Parameters<RoomPanelHost['guestWriteAllowed']>): ReturnType<RoomPanelHost['guestWriteAllowed']> { return this.host.guestWriteAllowed(...args); }
  /** Đọc / ghi `guests` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get guests(): RoomPanelHost['guests'] { return this.host.guests; }
  /** Gọi hàm `money` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private money(...args: Parameters<RoomPanelHost['money']>): ReturnType<RoomPanelHost['money']> { return this.host.money(...args); }
  /** Gọi hàm `moveAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private moveAllowed(...args: Parameters<RoomPanelHost['moveAllowed']>): ReturnType<RoomPanelHost['moveAllowed']> { return this.host.moveAllowed(...args); }
  /** Gọi hàm `noShowAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private noShowAllowed(...args: Parameters<RoomPanelHost['noShowAllowed']>): ReturnType<RoomPanelHost['noShowAllowed']> { return this.host.noShowAllowed(...args); }
  /** Gọi hàm `openFolio` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private openFolio(...args: Parameters<RoomPanelHost['openFolio']>): ReturnType<RoomPanelHost['openFolio']> { return this.host.openFolio(...args); }
  /** Đọc / ghi `opening` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get opening(): RoomPanelHost['opening'] { return this.host.opening; }
  /** Đọc / ghi `readOnly` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get readOnly(): RoomPanelHost['readOnly'] { return this.host.readOnly; }
  /** Đọc / ghi `reservation` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get reservation(): RoomPanelHost['reservation'] { return this.host.reservation; }
  /** Gọi hàm `roomTypeAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private roomTypeAllowed(...args: Parameters<RoomPanelHost['roomTypeAllowed']>): ReturnType<RoomPanelHost['roomTypeAllowed']> { return this.host.roomTypeAllowed(...args); }
  /** Đọc / ghi `rowViews` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get rowViews(): RoomPanelHost['rowViews'] { return this.host.rowViews; }
  /** Đọc / ghi `selected` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get selected(): RoomPanelHost['selected'] { return this.host.selected; }
  /** Đọc / ghi `systemDate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get systemDate(): RoomPanelHost['systemDate'] { return this.host.systemDate; }
  /** Đọc / ghi `translate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get translate(): RoomPanelHost['translate'] { return this.host.translate; }
  /** Gọi hàm `undoAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private undoAllowed(...args: Parameters<RoomPanelHost['undoAllowed']>): ReturnType<RoomPanelHost['undoAllowed']> { return this.host.undoAllowed(...args); }
  planCache: { key: string; plan: RoomActionPlan } | null = null;

  // ───────────── Bảng điều khiển phòng đang chọn (2.4.4) ─────────────

  /** Dòng phụ bảng điều khiển «loại · Tầng 2» — KHÔNG mã phòng-đơn nội bộ (dev chốt vòng 6); tên tầng đã có chữ «Tầng» thì không ghép thêm (floorLabel). */
  get panelSub(): string {
    const r = this.selected;
    if (!r) return '';
    const floor = floorLabel(r.floorName, this.translate.instant('reservation.panel.floorPrefix'));
    return [r.roomTypeName, floor].filter((x) => !!x).join(' · ');
  }

  /**
   * Thao tác của phòng-đơn đang chọn: MỘT nút chính THEO ĐIỀU KIỆN + nút phụ vừa MỘT hàng + menu ⋮ (vòng 7 — giữ mảng khi không đổi).
   * Check-in bị chặn vì lý do máy khách biết (checkInBlock) ⇒ hiện nhưng khoá, tooltip = lý do (CÙNG câu với dòng cảnh báo); «Khách mới» lên làm chính khi chưa có khách.
   */
  get roomPlan(): RoomActionPlan {
    const room = this.selected;
    if (!room) return { primary: null, secondary: [], menu: [], disabled: {} };
    const can = (op: RoomOp) => this.roomOpAllowed(op, room);
    const stop = this.checkInStop(room);
    const key = [room.id, room.status, room.roomId ?? 0, this.systemDate, this.readOnly, this.editing, stop?.reason ?? '', this.translate.currentLang,
      ...(['assign', 'reassign', 'checkIn', 'checkOut', 'move', 'editRoom', 'roomType', 'cancel', 'noShow', 'undo', 'folio', 'guestNew'] as RoomOp[]).map(can)].join('|');
    if (this.planCache?.key === key) return this.planCache.plan;
    const plan = this.editing ? { primary: null, secondary: [], menu: [], disabled: {} }
      : fitPanelActions(roomActionPlan(room, can, (op) => (op === 'checkIn' ? stop : null), { folioInHeader: this.folioAllowed }), (op) => this.opLabel(op, room));   // S9: đầu hộp đã có nút Folio ⇒ bỏ «Mở Folio phòng» khỏi bảng điều khiển
    this.planCache = { key, plan };
    return plan;
  }

  /** Lý do chặn Check-in máy khách biết (đơn tạm giữ · ngày nhận ≠ ngày hệ thống · chưa có khách · thiếu giấy tờ) + thao tác gỡ; khách lấy từ danh sách đã nạp, chưa nạp ⇒ số khách của dòng. */
  private checkInStop(room: ReservationRoomDTO): RoomOpBlock | null {
    const list = this.guests?.reservationRoomId === room.id ? this.guests : null;
    const present = list ? list.guests.filter((g) => !g.checkOutTime) : null;
    const kind = checkInBlock({
      isHold: !!this.reservation?.isHold, checkInDay: dayKey(room.checkInTime), systemDay: dayKey(this.systemDate),
      // Loại «Không lưu trú» (R-06-05-32): máy chủ không kiểm khách / giấy tờ ⇒ máy khách cũng không khoá nút Check-in vì hai lý do đó
      presentGuests: room.isNonLodging ? null : present ? present.length : (room.guestCount ?? null),
      missingDocs: room.isNonLodging || !present ? null : present.filter((g) => g.documentState === 'Missing').length,
    });
    if (!kind) return null;
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    const reason = kind === 'noGuest' ? this.noGuestText(room)
      : kind === 'missingDoc' ? (list?.hint || t('reservation.panel.block.missingDoc'))
      : kind === 'date' ? t('reservation.panel.block.date', { day: dayShort(dayKey(room.checkInTime) ?? ''), sys: dayShort(dayKey(this.systemDate) ?? '') })
      : t('reservation.panel.block.hold');
    return { reason, fix: CHECK_IN_FIX[kind] };
  }

  /** MỘT câu «chưa có khách» cho cả dòng cảnh báo khu Khách và tooltip nút Check-in khoá (câu máy chủ trước, không có thì câu màn). */
  noGuestText(room: ReservationRoomDTO): string {
    // V2-10 (decisions #108): phòng-đơn Đã đặt ⇒ MỘT câu ngắn của màn «Phòng chưa có khách. Thêm ít nhất một khách để Check-in.» (không dùng câu dài của máy chủ); trạng thái khác ⇒ câu máy chủ nếu có
    if (room.status === RESERVATION_STATUS.Booked) return this.translate.instant('reservation.panel.noGuestBooked');
    const hint = this.guests?.reservationRoomId === room.id ? this.guests.hint : null;
    return hint || this.translate.instant('reservation.panel.noGuest');
  }

  /** Cảnh báo sức chứa có số thật «2 khách > sức chứa 1 (Standard đơn)» — sức chứa = `capacity` của GetRoomGuests (BE 2026-12-03); không có số ⇒ câu máy chủ. */
  get capacityText(): string {
    const room = this.selected;
    const list = this.guests;
    if (!room || !list?.capacityWarning || list.reservationRoomId !== room.id) return '';
    const facts = capacityFacts(list.capacity, list.guests.filter((g) => !g.checkOutTime).length, room.adults, room.childrens);
    return facts ? this.translate.instant('reservation.panel.capacity', { n: facts.guests, cap: facts.capacity, type: room.roomTypeName ? ` (${room.roomTypeName})` : '' }) : list.capacityWarning;
  }

  /** Thao tác hợp lệ theo trạng thái VÀ có quyền (thiếu quyền ⇒ ẩn) — MỘT chỗ ánh xạ sang hàm *Allowed. */
  roomOpAllowed(op: RoomOp, room: ReservationRoomDTO): boolean {
    switch (op) {
      case 'assign': return !room.roomId && this.assignAllowed(room);
      case 'reassign': return !!room.roomId && this.assignAllowed(room);
      case 'checkIn': return !!room.roomId && this.checkInAllowed(room);
      case 'checkOut': return this.checkOutAllowed(room);
      case 'move': return this.moveAllowed(room);
      case 'editRoom': return this.editRoomAllowed(room);
      case 'roomType': return this.roomTypeAllowed(room);
      case 'cancel': return this.cancelAllowed(room);
      case 'noShow': return this.noShowAllowed(room);
      case 'undo': return this.undoAllowed(room);
      case 'folio': return this.folioAllowed;
      case 'guestNew': return this.guestWriteAllowed(room);
    }
  }

  /** Icon của thao tác phòng. */
  opIcon(op: RoomOp): string { return ROOM_OP_UI[op].icon; }

  /** Nhãn thao tác phòng (Hoàn tác theo loại). */
  opLabel(op: RoomOp, room: ReservationRoomDTO | null): string {
    if (op === 'undo' && room) { const kind = canUndo(room, this.systemDate); if (kind) return this.translate.instant(`reservation.panel.undo.${kind}`); }
    return this.translate.instant(ROOM_OP_UI[op].label);
  }

  /** Thao tác nguy hiểm (Huỷ / NoShow) ⇒ chữ đỏ trong menu. */
  opDanger(op: RoomOp): boolean { return !!ROOM_OP_UI[op].danger; }

  /** Nút thao tác phòng đang chờ nạp trước khi mở hộp (Xếp lại = cùng hộp Xếp phòng). */
  opBusy(op: RoomOp): boolean { return this.opening !== null && (this.opening === op || (op === 'reassign' && this.opening === 'assign')); }

  /** #121: chữ sau tiêu đề «Lưu trú» — «n đêm» (thuê giờ «n giờ»). */
  get staySpanText(): string {
    const r = this.selected;
    if (!r) return '';
    return r.rentalType === 1
      ? this.translate.instant('reservation.band.hours', { n: Math.max(0, Math.round((Date.parse(r.checkOutTime) - Date.parse(r.checkInTime)) / 3_600_000)) })
      : this.translate.instant('reservation.band.nights', { n: r.nights });
  }

  /** Số «Folio phòng» của bảng phải — CÙNG nguồn với {@link buildStayInfo} (lưới giá trước, phòng-đơn sau); nút «Mở Folio» đứng riêng cạnh số. */
  get panelFolioText(): string {
    const r = this.selected;
    return r ? this.folioWords(this.rowViews.find((x) => x.id === r.id)?.grid.folioBalance ?? r.folioBalance ?? null) : '';
  }

  /** Số dư của Folio phòng viết sau nhãn «Folio phòng»: «còn nợ 500.000» · «thừa 200.000» · «đã cân»; không có số ⇒ «—». */
  private folioWords(balance: number | null): string {
    if (typeof balance !== 'number') return this.money(null);
    if (balance === 0) return this.translate.instant('reservation.panel.folioEven');
    return this.translate.instant(balance > 0 ? 'reservation.panel.folioDue' : 'reservation.panel.folioCredit', { v: this.money(Math.abs(balance)) });
  }

  /** #121: thẻ khung xương phần Khách — đúng số khách của phòng-đơn đang chọn (không vẽ khách của phòng cũ). */
  ghostsOf(room: ReservationRoomDTO): number[] { return guestGhosts(room.guestCount); }

  /**
   * #121 (thay V2-10): (1)(2) «Nhận» / «Trả» đủ năm, giờ thực in đậm + dòng phụ (stayTimeLines); (3) «4 người lớn · không ăn sáng»;
   * (4) «Folio phòng» = số dư Folio của phòng-đơn (tông theo balanceTone). Template tự vẽ trục Nhận → Trả + hai dòng + nút «Mở Folio» (theo quyền), số lấy ở {@link panelFolioText};
   * `value` / `click` của dòng Folio không còn được vẽ (dev CHỐT 2026-12-11).
   * Bỏ «Tiền phòng» (= cột Tổng cùng dòng của lưới — B-6).
   */
  buildStayInfo(): CtInfoOption[] {
    const r = this.selected;
    if (!r) return [];
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    const view = this.rowViews.find((x) => x.id === r.id);
    const people = [t('reservation.panel.adultsLong', { n: r.adults }), r.childrens ? t('reservation.panel.childrensLong', { n: r.childrens }) : '',
      t(r.isBreakfast ? 'reservation.panel.breakfast' : 'reservation.panel.noBreakfast')].filter((x) => x).join(' · ');
    const balance = view?.grid.folioBalance ?? r.folioBalance ?? null;
    const tone = balanceToneClass(balance, nothingPosted(view?.grid.folioCharges ?? r.folioCharges, view?.grid.folioPaid ?? r.folioPaid));
    const folio: CtInfoOption = { label: t('reservation.panel.folioRow'), isTranslate: false, value: this.folioWords(balance), valueClass: tone };
    if (this.folioAllowed) {
      folio.value = t('reservation.panel.folioOpen', { v: this.folioWords(balance) });
      folio.click = () => this.openFolio();
    }
    const times = stayTimeLines(r, { t, stamp: (value) => formatDateTime(value, 'dd/MM/yyyy HH:mm') });
    return [
      ...times.map((x): CtInfoOption => ({ label: x.label, isTranslate: false, value: x.value, hint: x.hint, ...(x.actual ? { valueClass: 'g-text--strong' } : {}) })),
      { label: t('reservation.panel.people'), isTranslate: false, value: people },
      folio,
    ];
  }
}
