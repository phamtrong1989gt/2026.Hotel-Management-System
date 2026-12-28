// detail/reservation-detail-satellites.ts — MỞ HỘP VỆ TINH của hộp chi tiết đơn: sửa đơn / phòng / nhạy cảm, đổi phòng, xếp phòng, Check-in / Check-out, huỷ, hoàn tác, khách ở phòng,
// khiếu nại, hoá đơn, Folio, nhật ký, thao tác cả đơn (A-238, K3-4). Đơn, phòng đang chọn, quyền và `changed()` đọc qua `host`. Một thể hiện cho mỗi hộp.
import { Observable, of } from 'rxjs';
import { OBJECT_HISTORY_OPENER, openObjectHistory, roleKeyOf } from '@ui/base/object-history';
import { RESERVATION_STATUS, ReservationDetailDTO, ReservationGuestDTO, ReservationRoomDTO } from '../reservation.model';
import { mustStop } from '../reservation.util';
import { orderHasNoGuests } from '../reservation.satellite.util';
import { GUEST_OPEN_NEW, ReservationGuestFormComponent, ReservationGuestMode } from '../guest/reservation-guest-form.component';
import { receiveMarks } from '../time-marks.util';
import { ReservationAssignFormComponent } from '../assign/reservation-assign-form.component';
import { CHECK_IN_OPEN_GUESTS, ReservationCheckInFormComponent } from '../check-in/reservation-check-in-form.component';
import { FolioMainComponent } from '../../folio/main/folio-main.component';
import { PmsLinkHost, openComplaintCreate, openInvoiceCreate } from '../../../shared/pms-links';
import { FOLIO_ROLE_ACTIONS } from '../../folio/folio.model';
import { ReservationEditFormComponent } from '../edit/reservation-edit-form.component';
import { ReservationRoomFormComponent, ReservationRoomMode } from '../room/reservation-room-form.component';
import { ReservationSensitiveFormComponent, ReservationSensitiveMode } from '../sensitive/reservation-sensitive-form.component';
import { ReservationMoveFormComponent } from '../move/reservation-move-form.component';
import { ReservationCheckOutFormComponent } from '../check-out/reservation-check-out-form.component';
import { ReservationCancelFormComponent, ReservationCancelMode } from '../cancel/reservation-cancel-form.component';
import { ReservationUndoFormComponent } from '../undo/reservation-undo-form.component';
import type { ReservationFormContextDTO } from '../reservation.command.model';
import { BATCH_OP, BatchOp } from '../reservation.batch.model';
import { ReservationAllRoomsFormComponent } from '../batch/reservation-all-rooms-form.component';
import type { AllRoomsFix } from '../reservation.all-rooms.util';
import { ordererPrefillAllowed } from '../reservation.ui.util';
import { RoomOp, dayKey } from '../reservation.detail.util';
import { openWhenReady } from '../../../shared/stable-load.util';
import type { ReservationDetailComponent } from './reservation-detail.component';

/** Phần của hộp mà lớp này đọc / ghi (kiểu lấy từ chính component). */
export interface SatellitesHost {
  addRoomAllowed: ReservationDetailComponent['addRoomAllowed'];
  assignAllowed: ReservationDetailComponent['assignAllowed'];
  batchData: ReservationDetailComponent['batchData'];
  cancelAllowed: ReservationDetailComponent['cancelAllowed'];
  cdr: ReservationDetailComponent['cdr'];
  changed: ReservationDetailComponent['changed'];
  checkInAllShown: ReservationDetailComponent['checkInAllShown'];
  checkInAllowed: ReservationDetailComponent['checkInAllowed'];
  checkOutAllShown: ReservationDetailComponent['checkOutAllShown'];
  checkOutAllowed: ReservationDetailComponent['checkOutAllowed'];
  complaintShown: ReservationDetailComponent['complaintShown'];
  counts: ReservationDetailComponent['counts'];
  data: ReservationDetailComponent['data'];
  destroyed: ReservationDetailComponent['destroyed'];
  dialog: ReservationDetailComponent['dialog'];
  editAllowed: ReservationDetailComponent['editAllowed'];
  editRoomAllowed: ReservationDetailComponent['editRoomAllowed'];
  editing: ReservationDetailComponent['editing'];
  folioAllowed: ReservationDetailComponent['folioAllowed'];
  fullLogAllowed: ReservationDetailComponent['fullLogAllowed'];
  grid: ReservationDetailComponent['grid'];
  guestWriteAllowed: ReservationDetailComponent['guestWriteAllowed'];
  guests: ReservationDetailComponent['guests'];
  hasRole: ReservationDetailComponent['hasRole'];
  injector: ReservationDetailComponent['injector'];
  invoiceShown: ReservationDetailComponent['invoiceShown'];
  knownRooms: ReservationDetailComponent['knownRooms'];
  marks: ReservationDetailComponent['marks'];
  moduleName: ReservationDetailComponent['moduleName'];
  modulePrefix: ReservationDetailComponent['modulePrefix'];
  moveAllowed: ReservationDetailComponent['moveAllowed'];
  noShowAllowed: ReservationDetailComponent['noShowAllowed'];
  opening: ReservationDetailComponent['opening'];
  partnerAllowed: ReservationDetailComponent['partnerAllowed'];
  priceGroupAllowed: ReservationDetailComponent['priceGroupAllowed'];
  reservation: ReservationDetailComponent['reservation'];
  responseAdapter: ReservationDetailComponent['responseAdapter'];
  roleContext: ReservationDetailComponent['roleContext'];
  roomOpAllowed: ReservationDetailComponent['roomOpAllowed'];
  roomTypeAllowed: ReservationDetailComponent['roomTypeAllowed'];
  rooms: ReservationDetailComponent['rooms'];
  router: ReservationDetailComponent['router'];
  select: ReservationDetailComponent['select'];
  selected: ReservationDetailComponent['selected'];
  service: ReservationDetailComponent['service'];
  subscriptions: ReservationDetailComponent['subscriptions'];
  systemDate: ReservationDetailComponent['systemDate'];
  tabIndex: ReservationDetailComponent['tabIndex'];
  undoAllowed: ReservationDetailComponent['undoAllowed'];
}

export class ReservationDetailSatellites {
  constructor(private readonly host: SatellitesHost) {}

  /** Đọc / ghi `addRoomAllowed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get addRoomAllowed(): SatellitesHost['addRoomAllowed'] { return this.host.addRoomAllowed; }
  /** Gọi hàm `assignAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private assignAllowed(...args: Parameters<SatellitesHost['assignAllowed']>): ReturnType<SatellitesHost['assignAllowed']> { return this.host.assignAllowed(...args); }
  /** Gọi hàm `batchData` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private batchData(...args: Parameters<SatellitesHost['batchData']>): ReturnType<SatellitesHost['batchData']> { return this.host.batchData(...args); }
  /** Gọi hàm `cancelAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private cancelAllowed(...args: Parameters<SatellitesHost['cancelAllowed']>): ReturnType<SatellitesHost['cancelAllowed']> { return this.host.cancelAllowed(...args); }
  /** Đọc / ghi `cdr` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get cdr(): SatellitesHost['cdr'] { return this.host.cdr; }
  /** Gọi hàm `changed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private changed(...args: Parameters<SatellitesHost['changed']>): ReturnType<SatellitesHost['changed']> { return this.host.changed(...args); }
  /** Đọc / ghi `checkInAllShown` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get checkInAllShown(): SatellitesHost['checkInAllShown'] { return this.host.checkInAllShown; }
  /** Gọi hàm `checkInAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private checkInAllowed(...args: Parameters<SatellitesHost['checkInAllowed']>): ReturnType<SatellitesHost['checkInAllowed']> { return this.host.checkInAllowed(...args); }
  /** Đọc / ghi `checkOutAllShown` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get checkOutAllShown(): SatellitesHost['checkOutAllShown'] { return this.host.checkOutAllShown; }
  /** Gọi hàm `checkOutAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private checkOutAllowed(...args: Parameters<SatellitesHost['checkOutAllowed']>): ReturnType<SatellitesHost['checkOutAllowed']> { return this.host.checkOutAllowed(...args); }
  /** Đọc / ghi `complaintShown` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get complaintShown(): SatellitesHost['complaintShown'] { return this.host.complaintShown; }
  /** Đọc / ghi `counts` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get counts(): SatellitesHost['counts'] { return this.host.counts; }
  /** Đọc / ghi `data` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get data(): SatellitesHost['data'] { return this.host.data; }
  /** Đọc / ghi `destroyed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get destroyed(): SatellitesHost['destroyed'] { return this.host.destroyed; }
  /** Đọc / ghi `dialog` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get dialog(): SatellitesHost['dialog'] { return this.host.dialog; }
  /** Đọc / ghi `editAllowed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get editAllowed(): SatellitesHost['editAllowed'] { return this.host.editAllowed; }
  /** Gọi hàm `editRoomAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private editRoomAllowed(...args: Parameters<SatellitesHost['editRoomAllowed']>): ReturnType<SatellitesHost['editRoomAllowed']> { return this.host.editRoomAllowed(...args); }
  /** Đọc / ghi `editing` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get editing(): SatellitesHost['editing'] { return this.host.editing; }
  /** Đọc / ghi `folioAllowed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get folioAllowed(): SatellitesHost['folioAllowed'] { return this.host.folioAllowed; }
  /** Đọc / ghi `fullLogAllowed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get fullLogAllowed(): SatellitesHost['fullLogAllowed'] { return this.host.fullLogAllowed; }
  /** Đọc / ghi `grid` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get grid(): SatellitesHost['grid'] { return this.host.grid; }
  /** Gọi hàm `guestWriteAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private guestWriteAllowed(...args: Parameters<SatellitesHost['guestWriteAllowed']>): ReturnType<SatellitesHost['guestWriteAllowed']> { return this.host.guestWriteAllowed(...args); }
  /** Đọc / ghi `guests` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get guests(): SatellitesHost['guests'] { return this.host.guests; }
  /** Gọi hàm `hasRole` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private hasRole(...args: Parameters<SatellitesHost['hasRole']>): ReturnType<SatellitesHost['hasRole']> { return this.host.hasRole(...args); }
  /** Đọc / ghi `injector` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get injector(): SatellitesHost['injector'] { return this.host.injector; }
  /** Đọc / ghi `invoiceShown` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get invoiceShown(): SatellitesHost['invoiceShown'] { return this.host.invoiceShown; }
  /** Đọc / ghi `knownRooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get knownRooms(): SatellitesHost['knownRooms'] { return this.host.knownRooms; }
  /** Đọc / ghi `marks` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get marks(): SatellitesHost['marks'] { return this.host.marks; }
  /** Đọc / ghi `marks` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set marks(value: SatellitesHost['marks']) { this.host.marks = value; }
  /** Đọc / ghi `moduleName` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get moduleName(): SatellitesHost['moduleName'] { return this.host.moduleName; }
  /** Đọc / ghi `modulePrefix` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get modulePrefix(): SatellitesHost['modulePrefix'] { return this.host.modulePrefix; }
  /** Gọi hàm `moveAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private moveAllowed(...args: Parameters<SatellitesHost['moveAllowed']>): ReturnType<SatellitesHost['moveAllowed']> { return this.host.moveAllowed(...args); }
  /** Gọi hàm `noShowAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private noShowAllowed(...args: Parameters<SatellitesHost['noShowAllowed']>): ReturnType<SatellitesHost['noShowAllowed']> { return this.host.noShowAllowed(...args); }
  /** Đọc / ghi `opening` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get opening(): SatellitesHost['opening'] { return this.host.opening; }
  /** Đọc / ghi `opening` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set opening(value: SatellitesHost['opening']) { this.host.opening = value; }
  /** Đọc / ghi `partnerAllowed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get partnerAllowed(): SatellitesHost['partnerAllowed'] { return this.host.partnerAllowed; }
  /** Đọc / ghi `priceGroupAllowed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get priceGroupAllowed(): SatellitesHost['priceGroupAllowed'] { return this.host.priceGroupAllowed; }
  /** Đọc / ghi `reservation` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get reservation(): SatellitesHost['reservation'] { return this.host.reservation; }
  /** Đọc / ghi `responseAdapter` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get responseAdapter(): SatellitesHost['responseAdapter'] { return this.host.responseAdapter; }
  /** Đọc / ghi `roleContext` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get roleContext(): SatellitesHost['roleContext'] { return this.host.roleContext; }
  /** Gọi hàm `roomOpAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private roomOpAllowed(...args: Parameters<SatellitesHost['roomOpAllowed']>): ReturnType<SatellitesHost['roomOpAllowed']> { return this.host.roomOpAllowed(...args); }
  /** Gọi hàm `roomTypeAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private roomTypeAllowed(...args: Parameters<SatellitesHost['roomTypeAllowed']>): ReturnType<SatellitesHost['roomTypeAllowed']> { return this.host.roomTypeAllowed(...args); }
  /** Đọc / ghi `rooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get rooms(): SatellitesHost['rooms'] { return this.host.rooms; }
  /** Đọc / ghi `router` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get router(): SatellitesHost['router'] { return this.host.router; }
  /** Gọi hàm `select` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private select(...args: Parameters<SatellitesHost['select']>): ReturnType<SatellitesHost['select']> { return this.host.select(...args); }
  /** Đọc / ghi `selected` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get selected(): SatellitesHost['selected'] { return this.host.selected; }
  /** Đọc / ghi `service` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get service(): SatellitesHost['service'] { return this.host.service; }
  /** Đọc / ghi `subscriptions` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get subscriptions(): SatellitesHost['subscriptions'] { return this.host.subscriptions; }
  /** Đọc / ghi `systemDate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get systemDate(): SatellitesHost['systemDate'] { return this.host.systemDate; }
  /** Đọc / ghi `tabIndex` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get tabIndex(): SatellitesHost['tabIndex'] { return this.host.tabIndex; }
  /** Đọc / ghi `tabIndex` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set tabIndex(value: SatellitesHost['tabIndex']) { this.host.tabIndex = value; }
  /** Gọi hàm `undoAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private undoAllowed(...args: Parameters<SatellitesHost['undoAllowed']>): ReturnType<SatellitesHost['undoAllowed']> { return this.host.undoAllowed(...args); }
  cancelOpening: (() => void) | null = null;

  /** Đang đọc lại mốc trước khi mở hộp khách — chặn bấm đúp. */
  private marksRefreshing = false;

  /** Nơi mở lối tắt sang module khác (`shared/pms-links`). */
  get links(): PmsLinkHost { return { dialog: this.dialog, roleContext: this.roleContext, hasRole: (k) => this.hasRole(k) }; }

  /** Ghi khiếu nại mang đơn và phòng-đơn đang chọn (phòng chưa từng nhận ⇒ «chung của đơn»). */
  logComplaint(): void {
    if (!this.complaintShown) return;
    const room = this.selected;
    const stayed = room && (room.status === RESERVATION_STATUS.Checkin || room.status === RESERVATION_STATUS.Checkout);
    openComplaintCreate(this.links, { reservationId: this.data.id, reservationRoomId: stayed ? room.id : null });
  }

  /** Lập hoá đơn cho đơn đang xem; ghi xong ⇒ nạp lại đơn (giữ nội dung cũ). */
  createInvoice(): void {
    if (!this.invoiceShown) return;
    openInvoiceCreate(this.links, this.injector, this.reservation!.bookingReference, () => { if (!this.destroyed) this.changed(); });
  }

  /** Mở cửa sổ toàn đơn (đang Sửa giá ⇒ không — `openWrite`). */
  openAll(op: BatchOp): void {
    if (op === BATCH_OP.CheckIn ? !this.checkInAllShown : !this.checkOutAllShown) return;
    this.openWrite(ReservationAllRoomsFormComponent, {
      ...this.batchData(), op,
      canFix: (fix: AllRoomsFix, room: ReservationRoomDTO) => this.canFixRoom(fix, room),
      onFix: (fix: AllRoomsFix, room: ReservationRoomDTO) => this.fixRoom(fix, room),
      // A-238: Check-out xong mà đơn đã trả hết (hộp đơn đã nạp lại) ⇒ hộp kết quả có nút «Thêm hoá đơn»
      invoiceShown: () => this.invoiceShown, onInvoice: () => this.createInvoice(),
    }, 'dialog-xl');
  }

  /** Quyền + trạng thái cho nút gỡ vướng của cửa sổ toàn đơn — CÙNG điều kiện với thao tác ở bảng phòng / đầu hộp. */
  canFixRoom(fix: AllRoomsFix, room: ReservationRoomDTO): boolean {
    switch (fix) {
      case 'guest': return this.roomOpAllowed('guestNew', room);
      case 'doc': return true;
      case 'assign': return this.roomOpAllowed('assign', room);
      case 'reassign': return this.roomOpAllowed('reassign', room);
      case 'folio': return this.folioAllowed;
      case 'date': return this.roomOpAllowed('editRoom', room);
      case 'hold': return this.editAllowed;
    }
  }

  /** Gỡ vướng: về tab Phòng, chọn đúng phòng-đơn rồi mở thao tác («Xem khách» chỉ chọn phòng — khách ở bảng phòng). */
  fixRoom(fix: AllRoomsFix, room: ReservationRoomDTO): void {
    if (!this.canFixRoom(fix, room)) return;
    const live = room;   // cửa sổ vừa đọc mới — không lấy bản đã nhớ lúc mở hộp (có thể đã được xếp / đổi phòng ở máy khác)
    this.knownRooms.set(live.id, live);
    this.tabIndex = 0;
    this.select(live);
    switch (fix) {
      case 'guest': this.runRoomOp('guestNew', live); break;
      case 'assign': this.runRoomOp('assign', live); break;
      case 'reassign': this.runRoomOp('reassign', live); break;
      case 'folio': this.openFolio(); break;
      case 'date': this.runRoomOp('editRoom', live); break;
      case 'hold': this.openEdit(); break;
    }
    this.cdr.markForCheck();
  }

  /** Chạy một thao tác phòng — gọi ĐÚNG hàm mở hộp cũ (giữ quyền / kích cỡ / disableClose). */
  runRoomOp(op: RoomOp, room: ReservationRoomDTO): void {
    switch (op) {
      case 'assign': case 'reassign': return this.assign(room);
      case 'checkIn': return this.checkIn(room);
      case 'checkOut': return this.openCheckOut(room);
      case 'move': return this.openMove(room);
      case 'editRoom': return this.openRoom('edit', room);
      case 'roomType': return this.openSensitive('roomType', room);
      case 'cancel': return this.openCancel('cancel', room);
      case 'noShow': return this.openCancel('noShow', room);
      case 'undo': return this.openUndo(room);
      case 'folio': return this.openFolio();
      case 'guestNew': return this.guestDialog('new');
    }
  }

  /** Mở hộp hoàn tác (K10 / K11 / K12) cho một phòng-đơn. */
  openUndo(room: ReservationRoomDTO): void {
    if (this.undoAllowed(room)) this.openWrite(ReservationUndoFormComponent, { room, bookingReference: this.reservation?.bookingReference ?? '' }, 'dialog-md', 'undo', (d) => ReservationUndoFormComponent.source(this.service, d));
  }

  /** Dữ liệu chung mở hộp ghi đợt 2 (nạp lại hộp đơn + danh sách sau khi ghi). */
  writeData(): { modulePrefix: string; moduleName: string; roleKey: any; onChanged: () => void } {
    return { modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() };
  }

  /**
   * Chống nháy (dev 2026-12-03): NẠP TRƯỚC lượt đầu của hộp vệ tinh rồi mới mở (`openWhenReady`) — API về trong 400 ms ⇒ hộp mở ra đã đủ nội dung (không khung xương,
   * không nở / co, không nhảy vì căn giữa); chậm hơn ⇒ vẫn mở, hộp nhận kết quả đang bay. Trong lúc chờ: nút của thao tác quay [loading], bấm lặp bị bỏ.
   * `source` vắng ⇒ mở ngay.
   */
  private openReady(key: string, source: Observable<unknown> | null, open: (ready: Observable<unknown> | null) => void): void {
    if (this.opening !== null) return;
    if (!source) { open(null); return; }
    this.cancelOpening = openWhenReady(source, (ready) => { this.cancelOpening = null; open(ready); }, {
      onBusy: (busy) => { this.opening = busy ? key : null; this.cdr.markForCheck(); },
    });
  }

  /** Mở hộp ghi đợt 2 (không đóng khi bấm nền — hộp có ô nhập), nạp trước lượt đầu khi có `source` (`openReady`). Đang sửa giá ⇒ không mở (thoát chế độ trước). */
  openWrite<D extends object>(component: any, data: D, size: 'dialog-md' | 'dialog-lg' | 'dialog-xl' | 'dialog-2xl', key = '', source?: (full: D & { modulePrefix: string; moduleName: string; roleKey: any; onChanged: () => void }) => Observable<unknown>): void {
    if (this.editing) return;
    const full = { ...this.writeData(), ...data };
    this.openReady(key, source ? source(full) : null, (ready) => {
      const ref = this.dialog.open(component, { data: { ...full, ready }, autoFocus: false, panelClass: [size], disableClose: true });
      ref.afterClosed().subscribe(() => this.cdr.markForCheck());
    });
  }

  /** Sửa thông tin đơn (F-06-04 khối I, II). */
  openEdit(): void { if (this.editAllowed) this.openWrite(ReservationEditFormComponent, { id: this.data.id }, 'dialog-xl', 'edit', (d) => ReservationEditFormComponent.source(this.service, d)); }

  /** Thêm phòng (K03) / cập nhật phòng-đơn (F-06-04 M1 / M2). */
  openRoom(mode: ReservationRoomMode, room?: ReservationRoomDTO): void {
    if (mode === 'add' ? !this.addRoomAllowed : !room || !this.editRoomAllowed(room)) return;
    const read = (res: unknown): ReservationFormContextDTO | null => this.responseAdapter.payload<ReservationFormContextDTO>(res as never);
    this.openWrite(ReservationRoomFormComponent, { mode, reservationId: this.data.id, room }, 'dialog-lg', mode === 'add' ? 'addRoom' : 'editRoom', (d) => ReservationRoomFormComponent.source(this.service, d, read));
  }

  /** Ba hộp nhạy cảm: đổi nhóm nguồn khách / đổi đối tác (đơn) / đổi loại phòng (phòng-đơn Booked). */
  openSensitive(mode: ReservationSensitiveMode, room?: ReservationRoomDTO): void {
    const allowed = mode === 'priceGroup' ? this.priceGroupAllowed : mode === 'partner' ? this.partnerAllowed : !!room && this.roomTypeAllowed(room);
    const readRoom = (res: unknown): ReservationRoomDTO | null => this.responseAdapter.payload<ReservationRoomDTO>(res as never);
    if (allowed) this.openWrite(ReservationSensitiveFormComponent, { mode, reservationId: this.data.id, room }, 'dialog-md', mode, (d) => ReservationSensitiveFormComponent.source(this.service, d, readRoom));
  }

  /** Đổi phòng (K06, F-06-06). */
  openMove(room: ReservationRoomDTO): void {
    if (this.moveAllowed(room)) this.openWrite(ReservationMoveFormComponent, { room, bookingReference: this.reservation?.bookingReference ?? '', systemDate: this.systemDate }, 'dialog-lg', 'move', (d) => ReservationMoveFormComponent.source(this.service, d));
  }

  /** Check-out (K07, F-06-07). */
  openCheckOut(room: ReservationRoomDTO): void {
    if (this.checkOutAllowed(room)) this.openWrite(ReservationCheckOutFormComponent, { room }, 'dialog-lg', 'checkOut', (d) => ReservationCheckOutFormComponent.source(this.service, d));   // dev chốt 2026-12-03 #3: lg
  }

  /** Huỷ (K08) / Khách không đến (K09) MỘT phòng-đơn (F-06-08). */
  openCancel(mode: ReservationCancelMode, room: ReservationRoomDTO): void {
    if (mode === 'cancel' ? this.cancelAllowed(room) : this.noShowAllowed(room)) {
      this.openWrite(ReservationCancelFormComponent, { mode, room, ordererFullName: this.reservation?.ordererFullName, bookingReference: this.reservation?.bookingReference ?? '' }, 'dialog-lg', mode, (d) => ReservationCancelFormComponent.source(this.service, d));
    }
  }

  /** Mở hộp Xếp phòng (K04) cho một phòng-đơn Booked. */
  assign(room: ReservationRoomDTO): void {
    if (!this.assignAllowed(room) || this.editing) return;
    const data = { room, bookingReference: this.reservation?.bookingReference ?? '', ordererFullName: this.reservation?.ordererFullName ?? null, systemDate: this.systemDate, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() };   // G1 (dev 2026-12-03)
    this.openReady('assign', ReservationAssignFormComponent.source(this.service, data), (ready) => {
      const ref = this.dialog.open(ReservationAssignFormComponent, { data: { ...data, ready }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true });
      ref.afterClosed().subscribe(() => this.cdr.markForCheck());
    });
  }

  /** Mở hộp Check-in (K05): kiểm chặn trước, hộp xác nhận chỉ hiện khi mọi kiểm chặn đạt. */
  checkIn(room: ReservationRoomDTO): void {
    if (!this.checkInAllowed(room) || this.editing) return;
    const data = { room, bookingReference: this.reservation?.bookingReference ?? '', ordererFullName: this.reservation?.ordererFullName ?? null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() };   // G1 (dev 2026-12-03)
    this.openReady('checkIn', ReservationCheckInFormComponent.source(this.service, data), (ready) => {
      const ref = this.dialog.open(ReservationCheckInFormComponent, { data: { ...data, ready }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true });   // dev chốt 2026-12-03 #3: md
      ref.afterClosed().subscribe((result) => { if (result === CHECK_IN_OPEN_GUESTS) this.select(room); this.cdr.markForCheck(); });   // G8: «Mở khách trong phòng» ⇒ chọn phòng-đơn, khu khách nạp theo dòng chọn
    });
  }

  /**
   * Mở hộp khách: chọn có sẵn (M22) · thêm mới (M23) · giờ (M25) · gỡ (M27). G-11 (#110 — UI-06-09-13, đúng R-06-09-14): điền sẵn người đặt CHỈ khi CẢ ĐƠN chưa có khách
   * (`orderHasNoGuests` — số đếm của cả đơn + dòng đã nạp + khách phòng đang chọn), không theo phòng. G-6: hộp Khách cũ đóng với GUEST_OPEN_NEW ⇒ mở hộp Khách mới cho CÙNG phòng-đơn.
   */
  guestDialog(mode: ReservationGuestMode, guest?: ReservationGuestDTO): void {
    const room = this.selected;
    if (!room || !this.guestWriteAllowed(room) || this.editing || this.marksRefreshing) return;
    // A-233: người khác vừa Đóng ngày (lưới đã mang ngày HT mới mà mốc của đơn còn ngày cũ) ⇒ nạp lại mốc rồi mới mở hộp.
    if (this.marksOutdated) { this.refreshMarks(room.id, () => this.openGuestDialog(mode, guest)); return; }
    this.openGuestDialog(mode, guest);
  }

  /** Ngày hệ thống hộp đơn đang hiện khác ngày của mốc giờ đã nạp. */
  private get marksOutdated(): boolean {
    const day = dayKey(this.grid?.systemDate ?? this.systemDate);
    return !!day && day !== dayKey(this.marks?.systemDate);
  }

  /** Đọc lại đơn CHỈ để lấy mốc giờ; đọc hỏng ⇒ bỏ mốc cũ (giao diện không chặn, máy chủ quyết). Đổi phòng-đơn / khách sạn / đóng hộp trong lúc chờ ⇒ thôi. */
  private refreshMarks(roomId: number, then: () => void): void {
    this.marksRefreshing = true;
    const turn = this.roleContext.currentDepartment;
    const done = (dto: ReservationDetailDTO | null): void => {
      this.marksRefreshing = false;
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== roomId) return;
      this.marks = receiveMarks(dto?.timeMarks);
      then();
    };
    this.subscriptions.push(this.service.detail(this.data.id).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res as never).ok ? this.responseAdapter.payload<ReservationDetailDTO>(res as never) : null),
      error: () => done(null),
    }));
  }

  /** Mở hộp khách theo `mode` cho phòng-đơn đang chọn, truyền mốc giờ máy chủ đã nạp. */
  private openGuestDialog(mode: ReservationGuestMode, guest?: ReservationGuestDTO): void {
    const room = this.selected;
    if (!room || !this.guestWriteAllowed(room) || this.editing) return;
    const none = orderHasNoGuests(this.counts, this.rooms, this.guests?.guests) && ordererPrefillAllowed(this.reservation);
    const ref = this.dialog.open(ReservationGuestFormComponent, {
      data: {
        mode, room, guest, allGuests: this.guests?.guests ?? [], modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey,
        systemDate: this.grid?.systemDate ?? this.systemDate,   // badge «Ngày HT» của đầu hộp
        marks: this.marks,   // giờ vào / rời mặc định + cận «không sau hiện tại» theo mốc MÁY CHỦ (A-233)
        prefill: mode === 'new' && none ? { fullName: this.reservation?.ordererFullName, phone: this.reservation?.ordererPhone, email: this.reservation?.ordererEmail } : null,
        onChanged: () => this.changed(),
      },
      autoFocus: false, panelClass: [mode === 'new' || mode === 'time' ? 'dialog-lg' : 'dialog-md'], disableClose: true,   // nhóm B dev 2026-12-03 D6: Sửa giờ lg (cặp từ–đến một hàng)
    });
    if (mode === 'pick') ref.afterClosed().subscribe((result) => { if (result === GUEST_OPEN_NEW && this.selected?.id === room.id) this.guestDialog('new'); });
  }

  /** Mở màn Folio (hộp toàn màn hình) của ĐÚNG đơn đang xem, ở đúng Folio khi có `folioKey` (0 = sổ quỹ chung); quyền từng hộp con của Folio lấy theo danh mục quyền, thiếu ⇒ khoá không khớp (fail-closed). */
  openFolio(folioKey: number | null = null): void {
    if (!this.folioAllowed) return;
    const roleKey: Record<string, string> = {};
    for (const action of FOLIO_ROLE_ACTIONS) roleKey[action] = roleKeyOf(this.roleContext, 'Folio', action) ?? `__no-role-${action}__`;
    this.dialog.open(FolioMainComponent, {
      data: { reservationId: this.data.id, folioKey, modulePrefix: 'folio', moduleName: 'Folio', roleKey, onChanged: () => this.changed() }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** «Nhật ký đầy đủ»: hộp Nhật ký hành động của lõi lọc theo đơn (đủ cột IP / kết quả) — mở CHỒNG, không đóng hộp đơn. */
  openFullLog(): void {
    if (!this.fullLogAllowed) return;
    openObjectHistory(this.router, this.roleContext, 'Reservation', this.data.id, this.injector.get(OBJECT_HISTORY_OPENER, null), this.reservation?.bookingReference);
  }
}
