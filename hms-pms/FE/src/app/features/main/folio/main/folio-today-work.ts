// folio-today-work.ts — NỐI nhãn «Hôm nay: n việc» vào Màn Folio của đơn (F-08-01 R-08-01-39, dev 2026-12-29): đọc «việc hôm nay» của đơn (`Reservation/GetTodayWork`), giữ các việc về tiền (`folio-today-work.util.ts`)
// và mở ĐÚNG hộp thao tác đang có: «Tiền phòng», Thanh toán ở Folio còn nợ, Hoàn tiền ở Folio còn dư, «Thanh toán các bill còn số dư», Hoàn tác phòng. Không có lệnh ghi riêng: hộp đó và máy chủ kiểm lại mọi điều kiện.
import type { Subscription } from 'rxjs';
import { LoadGate } from '../../../shared/stable-load.util';
import { PmsLinkHost, canOpenReservation, openReservationUndo, reservationRoleKey } from '../../../shared/pms-links';
import type { ReservationTodayWorkDTO } from '../../reservation/reservation.detail.model';
import type { ReservationRoomDTO } from '../../reservation/reservation.model';
import type { ReservationService } from '../../reservation/reservation.service';
import { canUndo } from '../../reservation/reservation.undo.util';
import { TodayWork, TodayWorkItem, undoableRooms } from '../../reservation/detail/parts/today-work.util';
import type { FolioPageTabDTO } from '../folio.model';
import { mustStop } from '../folio.util';
import { FolioTodayRights, folioTodayWork, dueFolios, duePage, viewFolio } from './folio-today-work.util';

/** Phần của Màn Folio mà lớp này đọc / gọi. */
export interface FolioTodayHost {
  service: Pick<ReservationService, 'todayWork' | 'room'>;
  links: () => PmsLinkHost;
  roleKey: () => Record<string, string>;
  reservationId: () => number;
  bookingReference: () => string;
  destroyed: () => boolean;
  /** Đang có hộp mở / chờ mở, hoặc bill của Folio vừa đổi chưa về. */
  busy: () => boolean;
  /** Thẻ Trang của Folio đang xem và trang đang xem. */
  pages: () => readonly FolioPageTabDTO[];
  page: () => number;
  /** Dữ liệu của phản hồi OK; phản hồi không OK ⇒ null. */
  read: <T>(res: unknown) => T | null;
  warn: (key: string) => void;
  changed: () => void;
  openRoomDue: () => void;
  openPayAll: () => void;
  /** Chuyển tới một Folio (0 = sổ quỹ chung), đọc lại bill của nó rồi chạy `then`; false = màn không biết Folio đó. */
  showFolio: (folioKey: number, then?: () => void) => boolean;
  /** Mở hộp Thanh toán (`refund`: Hoàn tiền) ở một trang của Folio đang xem; false = trang không ghi được. */
  payBill: (page: number, refund: boolean) => boolean;
  /** Đọc lại danh sách Folio của đơn mà màn đang biết (tên, đã đóng sổ hay chưa). */
  reloadFolios: () => void;
  /** Đã có lệnh ghi ở hộp của module khác ⇒ màn nạp lại và báo nơi mở. */
  written: () => void;
}

export class FolioTodayWork {
  constructor(private readonly host: FolioTodayHost) {}

  /** Các việc của lượt đọc gần nhất; `null` ⇒ không vẽ nhãn. */
  work: TodayWork | null = null;
  /** Lượt đọc đầu và các lượt đọc lại đều NGẦM (giữ nhãn đang có); chỉ «tải lại» sau lỗi mới vẽ khung chờ. */
  state: 'loading' | 'ready' | 'error' = 'ready';
  readonly gate = new LoadGate(() => this.host.changed());
  private reading: Subscription | null = null;
  private roomReading: Subscription | null = null;
  /** Đang đọc phòng của việc hoàn tác. */
  private undoing = false;

  /** Đóng màn ⇒ dừng hẹn giờ và mọi lượt đọc đang bay. */
  dispose(): void { this.gate.dispose(); this.reading?.unsubscribe(); this.roomReading?.unsubscribe(); }

  /** Khoá các nút trong bảng nổi. */
  get locked(): boolean { return this.undoing || this.host.busy(); }

  /** Đọc việc hôm nay (mở màn, Làm mới, sau mỗi lệnh ghi). Thiếu quyền `Reservation/Detail` ⇒ không gọi. Lỗi ⇒ nhãn «chưa tải được», không giữ danh sách có thể đã cũ. */
  load(): void {
    const links = this.host.links();
    if (!canOpenReservation(links)) return;
    const turn = links.roleContext.currentDepartment;
    this.reading?.unsubscribe();
    const done = (res: unknown): void => {
      if (mustStop(this.host.destroyed(), turn, links.roleContext.currentDepartment, false)) return;
      this.gate.stop();
      const dto = res === null ? null : this.host.read<ReservationTodayWorkDTO>(res);
      this.state = dto ? 'ready' : 'error';
      this.work = folioTodayWork(dto, this.rights());
      this.host.changed();
    };
    this.reading = this.host.service.todayWork(this.host.reservationId()).subscribe({ next: done, error: () => done(null) });
  }

  /** Nhãn «chưa tải được»: chỉ đọc lại phần này. */
  retry(): void {
    if (this.state === 'loading') return;
    this.state = 'loading';
    this.gate.start();
    this.load();
  }

  /** Quyền của người đang dùng cho từng loại nút (khoá chưa có ⇒ không). */
  private rights(): FolioTodayRights {
    const links = this.host.links();
    const role = this.host.roleKey();
    const reservation = reservationRoleKey(links.roleContext);
    return { postRoom: links.hasRole(role['PostRoomCharge']), pay: links.hasRole(role['PostPayment']), payAll: links.hasRole(role['PostPaymentAllBills']), undo: (kind) => links.hasRole(reservation[kind]) };
  }

  /** Bấm nút của một việc ⇒ mở đúng hộp thao tác. */
  act(item: TodayWorkItem): void {
    if (this.locked || !item.allowed) return;
    switch (item.button?.op ?? item.kind) {
      case 'roomCharge': return this.host.openRoomDue();
      case 'payAll': return this.host.openPayAll();
      case 'pay': return this.show(dueFolios(item)[0], () => this.settle(false));
      case 'refund': return this.show(dueFolios(item)[0], () => this.settle(true));
      case 'view': return this.show(viewFolio(item));
      case 'unsettled': return this.undo(item);
    }
  }

  /** Chuyển tới Folio của việc; màn không biết Folio đó ⇒ báo. */
  private show(folioKey: number, then?: () => void): void { if (!this.host.showFolio(folioKey, then)) this.stale(); }

  /** Bill của Folio cần thu / cần hoàn đã về ⇒ mở hộp Thanh toán / Hoàn tiền ở đúng trang; không còn trang nào phải làm hoặc sổ vừa đóng ⇒ báo, không mở hộp 0 đồng. */
  private settle(refund: boolean): void {
    const page = duePage(this.host.pages(), this.host.page(), refund);
    if (page === null || !this.host.payBill(page, refund)) this.stale();
  }

  /** Hoàn tác phòng để sổ mở lại: đọc lại phòng trước (người khác vừa hoàn tác thì phòng đã về đang ở, mở theo bản cũ sẽ thành «Hoàn tác Check-in»). */
  private undo(item: TodayWorkItem): void {
    const rights = this.rights();
    const room = undoableRooms(item.rooms).find((r) => rights.undo(r.undo!));
    const systemDate = this.work?.date ?? null;
    if (!room) return;
    const links = this.host.links();
    const turn = links.roleContext.currentDepartment;
    const done = (res: unknown): void => {
      this.undoing = false;
      if (mustStop(this.host.destroyed(), turn, links.roleContext.currentDepartment, false)) return;
      const fresh = res === null ? null : this.host.read<ReservationRoomDTO>(res);
      const order = { bookingReference: this.host.bookingReference(), systemDate };
      if (!fresh || canUndo(fresh, systemDate) !== room.undo || !openReservationUndo(links, fresh, order, () => this.reopened())) this.stale();
      this.host.changed();
    };
    this.undoing = true;
    this.roomReading = this.host.service.room(room.reservationRoomId).subscribe({ next: done, error: () => done(null) });
  }

  /** Đã hoàn tác: sổ của phòng mở lại, nên màn phải biết lại Folio nào còn đóng. */
  private reopened(): void {
    this.host.reloadFolios();
    this.host.written();
  }

  /** Việc không còn như danh sách đang hiện (người khác vừa làm xong, hoặc đọc lỗi) ⇒ báo và đọc lại danh sách, cả các Folio màn đang biết (sổ có thể vừa mở lại ở máy khác) để bấm lại thì đúng. */
  private stale(): void {
    this.host.warn('folio.today.stale');
    this.host.reloadFolios();
    this.load();
  }
}
