// detail/reservation-today-work.ts — NỐI khối «Hôm nay: n việc» (parts/today-work) vào hộp chi tiết đơn (F-06-01 R-06-01-30, dev chốt 2026-12-28): giữ danh sách việc của lượt nạp gần nhất, tính quyền từng việc bằng
// đúng khoá quyền của thao tác, và mở ĐÚNG hộp thao tác đang có (Check-out, Khách không đến, Tiền phòng, Xếp phòng, Khách mới, Check-in, Sửa đơn, Hoàn tác, Folio) hoặc màn Khai báo lưu trú ở tab mới. Không có lệnh ghi riêng: mọi điều kiện do hộp đó và máy chủ kiểm lại.
import { Router } from '@angular/router';
import type { Subscription } from 'rxjs';
import { roleKeyOf } from '@ui/base/object-history';
import { LoadGate } from '../../../shared/stable-load.util';
import { canOpenDeclaration, foreignRoleKey, openDeclarationScreen } from '../../../shared/pms-links';
import { FOLIO_ROLE_ACTIONS, FolioRoomChargePreviewDTO } from '../../folio/folio.model';
import { FolioService } from '../../folio/folio.service';
import { FolioRoomDueDialogComponent } from '../../folio/room-charge/folio-room-due-dialog.component';
import { loadRoomDue } from '../../folio/room-charge/folio-room-due.load';
import { BATCH_OP, BatchOp } from '../reservation.batch.model';
import type { ReservationTodayWorkDTO } from '../reservation.detail.model';
import type { RoomOp } from '../reservation.detail.util';
import type { ReservationRoomDTO } from '../reservation.model';
import { rememberRooms } from '../reservation.ui.util';
import { canCheckOut, canCloseRoom } from '../reservation.edit.util';
import { canAssign, canCheckIn, canManageGuests, mustStop } from '../reservation.util';
import { undoKindOf } from '../reservation.undo.util';
import { TodayWork, TodayWorkItem, TodayWorkKind, TodayWorkRoom, toTodayWork, undoableRooms } from './parts/today-work.util';
import type { ReservationDetailComponent } from './reservation-detail.component';

/** Phần của hộp mà lớp này đọc / ghi (kiểu lấy từ chính component). */
export interface TodayWorkHost {
  batchOpVisible: ReservationDetailComponent['batchOpVisible'];
  autoAssignAllowed: ReservationDetailComponent['autoAssignAllowed'];
  can: ReservationDetailComponent['can'];
  cdr: ReservationDetailComponent['cdr'];
  data: ReservationDetailComponent['data'];
  destroyed: ReservationDetailComponent['destroyed'];
  editing: ReservationDetailComponent['editing'];
  folioRight: ReservationDetailComponent['folioRight'];
  gSnack: ReservationDetailComponent['gSnack'];
  hasRole: ReservationDetailComponent['hasRole'];
  hotelChanged: ReservationDetailComponent['hotelChanged'];
  injector: ReservationDetailComponent['injector'];
  knownRooms: ReservationDetailComponent['knownRooms'];
  openAutoAssign: ReservationDetailComponent['openAutoAssign'];
  openBatchFor: ReservationDetailComponent['openBatchFor'];
  openEdit: ReservationDetailComponent['openEdit'];
  openFolio: ReservationDetailComponent['openFolio'];
  opening: ReservationDetailComponent['opening'];
  openWrite: ReservationDetailComponent['openWrite'];
  readOnly: ReservationDetailComponent['readOnly'];
  reservation: ReservationDetailComponent['reservation'];
  responseAdapter: ReservationDetailComponent['responseAdapter'];
  roleContext: ReservationDetailComponent['roleContext'];
  rooms: ReservationDetailComponent['rooms'];
  roomsFailed: ReservationDetailComponent['roomsFailed'];
  runRoomOp: ReservationDetailComponent['runRoomOp'];
  select: ReservationDetailComponent['select'];
  service: ReservationDetailComponent['service'];
  subscriptions: ReservationDetailComponent['subscriptions'];
  tabIndex: ReservationDetailComponent['tabIndex'];
  translate: ReservationDetailComponent['translate'];
  undoAllowed: ReservationDetailComponent['undoAllowed'];
}

/** Việc trên phòng: quyền của lệnh, thao tác mở cho MỘT phòng, phòng còn ở trạng thái làm được thao tác đó, loại lô mở khi việc có từ hai phòng (vắng ⇒ làm từng phòng). */
const ROOM_WORK: Partial<Record<TodayWorkKind, { role: string; op: RoomOp; ready: (room: ReservationRoomDTO, readOnly: boolean) => boolean; batch?: BatchOp }>> = {
  overdue: { role: 'CheckOut', op: 'checkOut', ready: canCheckOut, batch: BATCH_OP.CheckOut },
  checkOut: { role: 'CheckOut', op: 'checkOut', ready: canCheckOut, batch: BATCH_OP.CheckOut },
  notArrived: { role: 'NoShow', op: 'noShow', ready: canCloseRoom, batch: BATCH_OP.NoShow },
  assign: { role: 'AssignRoom', op: 'assign', ready: canAssign, batch: BATCH_OP.AutoAssign },
  guestArriving: { role: 'ManageGuest', op: 'guestNew', ready: canManageGuests },
  checkIn: { role: 'CheckIn', op: 'checkIn', ready: canCheckIn, batch: BATCH_OP.CheckIn },
  guestStaying: { role: 'ManageGuest', op: 'guestNew', ready: canManageGuests },
};

/** Trần một trang của SearchRooms. */
const ROOMS_MAX = 100;

export class ReservationTodayWork {
  constructor(private readonly host: TodayWorkHost) {}

  /** Gọi hàm `batchOpVisible` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private batchOpVisible(...args: Parameters<TodayWorkHost['batchOpVisible']>): ReturnType<TodayWorkHost['batchOpVisible']> { return this.host.batchOpVisible(...args); }
  /** Gọi hàm `can` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private can(...args: Parameters<TodayWorkHost['can']>): ReturnType<TodayWorkHost['can']> { return this.host.can(...args); }
  /** Gọi hàm `hasRole` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private hasRole(...args: Parameters<TodayWorkHost['hasRole']>): ReturnType<TodayWorkHost['hasRole']> { return this.host.hasRole(...args); }
  /** Gọi hàm `openAutoAssign` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private openAutoAssign(...args: Parameters<TodayWorkHost['openAutoAssign']>): ReturnType<TodayWorkHost['openAutoAssign']> { return this.host.openAutoAssign(...args); }
  /** Gọi hàm `openBatchFor` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private openBatchFor(...args: Parameters<TodayWorkHost['openBatchFor']>): ReturnType<TodayWorkHost['openBatchFor']> { return this.host.openBatchFor(...args); }
  /** Gọi hàm `openEdit` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private openEdit(...args: Parameters<TodayWorkHost['openEdit']>): ReturnType<TodayWorkHost['openEdit']> { return this.host.openEdit(...args); }
  /** Gọi hàm `openFolio` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private openFolio(...args: Parameters<TodayWorkHost['openFolio']>): ReturnType<TodayWorkHost['openFolio']> { return this.host.openFolio(...args); }
  /** Gọi hàm `runRoomOp` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private runRoomOp(...args: Parameters<TodayWorkHost['runRoomOp']>): ReturnType<TodayWorkHost['runRoomOp']> { return this.host.runRoomOp(...args); }
  /** Gọi hàm `select` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private select(...args: Parameters<TodayWorkHost['select']>): ReturnType<TodayWorkHost['select']> { return this.host.select(...args); }
  /** Gọi hàm `undoAllowed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private undoAllowed(...args: Parameters<TodayWorkHost['undoAllowed']>): ReturnType<TodayWorkHost['undoAllowed']> { return this.host.undoAllowed(...args); }
  /** Đọc `cdr` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get cdr(): TodayWorkHost['cdr'] { return this.host.cdr; }
  /** Đọc `responseAdapter` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get responseAdapter(): TodayWorkHost['responseAdapter'] { return this.host.responseAdapter; }
  /** Đọc `service` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get service(): TodayWorkHost['service'] { return this.host.service; }

  /** Việc của lượt nạp gần nhất; `null` ⇒ không vẽ nhãn (đơn không có gì để theo dõi hôm nay). */
  work: TodayWork | null = null;
  state: 'loading' | 'ready' | 'error' = 'ready';
  /** Cổng chống nháy của RIÊNG lượt «tải lại việc hôm nay»; lượt nạp cả hộp dùng khung xương của hộp. */
  readonly gate = new LoadGate(() => this.cdr.markForCheck());
  /** Lượt đọc phòng của việc vừa bấm — KHÔNG nằm trong `subscriptions` của hộp: nạp lại đơn huỷ mọi lượt ở đó, mà lượt này phải chạy tới cuối để mở khoá `opening`. */
  private reading: Subscription | null = null;
  /** Lượt đọc lại ngầm khi quay về tab này. */
  private quiet: Subscription | null = null;
  /** Gỡ tay nghe «quay về tab này»; `null` ⇒ chưa nghe. */
  private stopReturn: (() => void) | null = null;

  /** Đóng hộp ⇒ dừng hẹn giờ, lượt đọc đang bay và thôi nghe tab. */
  dispose(): void { this.gate.dispose(); this.reading?.unsubscribe(); this.quiet?.unsubscribe(); this.stopReturn?.(); this.stopReturn = null; }

  /** Khoá nút trong danh sách: đang Sửa giá (mọi hộp ghi đều không mở) hoặc một hộp đang chờ mở. */
  get locked(): boolean { return this.host.editing || this.host.opening !== null; }

  /** Đổ kết quả của máy chủ (gọi SAU khi đơn đã đọc — quyền phụ thuộc đơn chỉ xem hay không). `null` / phản hồi không OK ⇒ nhãn «chưa tải được». */
  apply(res: unknown): void {
    this.gate.stop();
    this.quiet?.unsubscribe();   // lượt đọc ngầm đang bay cũ hơn kết quả này
    const ok = res !== null && this.responseAdapter.mutation(res as never).ok;
    this.state = ok ? 'ready' : 'error';
    this.work = ok ? toTodayWork(this.responseAdapter.payload<ReservationTodayWorkDTO>(res as never), (kind, rooms) => this.allowed(kind, rooms)) : null;
  }

  /** Nhãn «chưa tải được»: chỉ nạp lại việc hôm nay. */
  retry(): void {
    if (this.host.hotelChanged || this.state === 'loading') return;
    const turn = this.host.roleContext.currentDepartment;
    this.state = 'loading';
    this.gate.start();
    const done = (res: unknown): void => {
      if (mustStop(this.host.destroyed, turn, this.host.roleContext.currentDepartment, false)) return;
      this.apply(res);
      this.cdr.markForCheck();
    };
    this.host.subscriptions.push(this.service.todayWork(this.host.data.id).subscribe({ next: done, error: () => done(null) }));
  }

  /** Có quyền làm việc này (khoá chưa seed ⇒ false); đơn chỉ xem ⇒ không — TRỪ «còn nợ sau khi trả phòng»: đơn đã trả hết phòng là đơn chỉ xem, mà hoàn tác và mở Folio vẫn làm được; «khai báo lưu trú»: làm ở màn khác, khách đã rời vẫn phải khai; và «tiền thu chưa khớp»: chỉ mở Folio. */
  private allowed(kind: TodayWorkKind, rooms: readonly TodayWorkRoom[]): boolean {
    if (this.host.hotelChanged) return false;
    if (kind === 'unsettled') { const undoable = undoableRooms(rooms); return undoable.length === 0 ? this.host.folioRight : undoable.some((r) => this.can(r.undo!)); }
    if (kind === 'declaration') return canOpenDeclaration(this.host);
    if (kind === 'roomMoney') return this.host.folioRight;
    if (this.host.readOnly) return false;
    if (kind === 'hold') return this.can('Edit');
    if (kind === 'roomCharge') return this.hasRole(roleKeyOf(this.host.roleContext, 'Folio', 'PostRoomCharge') ?? '__no-role-Folio-PostRoomCharge__');
    return this.can(ROOM_WORK[kind]!.role);
  }

  /** Bấm nút của một việc ⇒ mở hộp thao tác. Phòng của việc không nằm trong trang lưới đang xem ⇒ đọc mới trước: `knownRooms` còn giữ cả trang đã xem từ trước, trạng thái ở đó có thể đã cũ. */
  act(item: TodayWorkItem): void {
    if (this.host.hotelChanged || this.locked || !item.allowed) return;
    if (item.kind === 'hold') return this.openEdit();
    if (item.kind === 'roomCharge') return this.openRoomDue();
    if (item.kind === 'unsettled') return this.reopen(item.rooms);
    if (item.kind === 'declaration') return this.openDeclaration();
    if (item.kind === 'roomMoney') return this.openFolio(item.folio ?? 0);
    const ids = item.rooms.map((r) => r.reservationRoomId);
    const onPage = new Set(this.host.roomsFailed ? [] : this.host.rooms.map((r) => r.id));
    if (ids.every((id) => onPage.has(id))) return this.openRooms(item.kind, ids);
    this.readRooms(ids, () => this.openRooms(item.kind, ids));
  }

  /** Một phòng ⇒ hộp của phòng đó; nhiều phòng ⇒ hộp hàng loạt khi có quyền lô, không thì phòng đầu tiên (làm xong danh sách nạp lại, còn phòng nào hiện phòng đó). */
  private openRooms(kind: TodayWorkKind, ids: number[]): void {
    const { op, batch, ready } = ROOM_WORK[kind]!;
    const rooms = ids.map((id) => this.host.knownRooms.get(id)).filter((r): r is ReservationRoomDTO => !!r && ready(r, this.host.readOnly));
    if (rooms.length === 0) return this.failed();
    if (rooms.length > 1 && batch === BATCH_OP.AutoAssign && this.host.autoAssignAllowed) return this.openAutoAssign();
    if (rooms.length > 1 && batch !== undefined && batch !== BATCH_OP.AutoAssign && this.batchOpVisible(batch)) return this.openBatchFor(batch, rooms.map((r) => r.id));
    this.openRoom(op, rooms[0]);
  }

  /** Về tab Phòng, chọn phòng rồi mở hộp thao tác của nó. */
  private openRoom(op: RoomOp, room: ReservationRoomDTO): void {
    this.host.tabIndex = 0;
    this.select(room);
    this.runRoomOp(op, room);
    this.cdr.markForCheck();
  }

  /**
   * «Còn nợ sau khi trả phòng»: sổ của phòng đã trả / huỷ không nhận tiền nữa ⇒ hoàn tác phòng để sổ mở lại. Không phòng nào hoàn tác được (đóng từ hôm trước, hoặc không rõ phòng) ⇒ mở Folio.
   * LUÔN đọc lại phòng, kể cả phòng trên trang lưới: người khác vừa hoàn tác thì phòng đã về đang ở, mở theo bản cũ sẽ thành «Hoàn tác Check-in».
   */
  private reopen(work: readonly TodayWorkRoom[]): void {
    const ids = undoableRooms(work).map((r) => r.reservationRoomId);
    if (ids.length === 0) return this.openFolio(work[0]?.reservationRoomId ?? 0);
    this.readRooms(ids, () => {
      const room = ids.map((id) => this.host.knownRooms.get(id)).find((r) => !!r && undoKindOf(r.status) !== 'UndoCheckIn' && this.undoAllowed(r));
      if (room) this.openRoom('undo', room); else this.failed();
    });
  }

  /**
   * Đọc các phòng-đơn của việc (một phòng: GetRoom; nhiều phòng: SearchRooms của đơn, đọc tiếp trang sau tới khi đủ — một đơn có thể tới 500 phòng), nhớ vào hộp rồi chạy tiếp.
   * Đóng hộp / đổi khách sạn trong lúc chờ ⇒ thôi; lỗi ⇒ báo, không im lặng.
   */
  private readRooms(ids: number[], then: () => void): void {
    const turn = this.host.roleContext.currentDepartment;
    this.host.opening = 'today';
    const done = (rows: readonly ReservationRoomDTO[]): void => {
      this.host.opening = null;
      this.cdr.markForCheck();
      if (this.host.hotelChanged || mustStop(this.host.destroyed, turn, this.host.roleContext.currentDepartment, false)) return;
      this.host.knownRooms = rememberRooms(this.host.knownRooms, rows);
      then();
    };
    // Lỗi ⇒ quên bản cũ của các phòng này để bước sau báo, không mở hộp theo trạng thái đã cũ.
    const failed = (): void => { this.host.knownRooms = new Map([...this.host.knownRooms].filter(([id]) => !ids.includes(id))); done([]); };
    if (ids.length === 1) {
      this.reading = this.service.room(ids[0]).subscribe({
        next: (res) => {
          const room = this.responseAdapter.mutation(res as never).ok ? this.responseAdapter.payload<ReservationRoomDTO>(res as never) : null;
          if (room) done([room]); else failed();
        },
        error: failed,
      });
      return;
    }
    const got = new Map<number, ReservationRoomDTO>();
    const readPage = (pageIndex: number): void => {
      this.reading = this.service.rooms({ reservationId: this.host.data.id, pageIndex, pageSize: ROOMS_MAX }).subscribe({
        next: (res) => {
          if (!this.responseAdapter.mutation(res as never).ok) return failed();
          const rows = this.responseAdapter.paged<ReservationRoomDTO>(res as never).rows ?? [];
          rows.forEach((r) => got.set(r.id, r));
          if (rows.length === ROOMS_MAX && !ids.every((id) => got.has(id))) return readPage(pageIndex + 1);
          done([...got.values()]);
        },
        error: failed,
      });
    };
    readPage(1);
  }

  /** «Khai báo lưu trú»: màn Khai báo ở TAB MỚI, lọc sẵn theo mã đơn (xuất file, xác nhận đều làm ở đó); từ đó mỗi lần quay về tab này thì đọc lại việc hôm nay. */
  private openDeclaration(): void {
    const reference = this.host.reservation?.bookingReference;
    if (!reference || !openDeclarationScreen(this.host, this.host.injector.get(Router), reference) || this.stopReturn) return;
    const onReturn = (): void => { if (document.visibilityState === 'visible') this.reload(); };
    document.addEventListener('visibilitychange', onReturn);
    this.stopReturn = () => document.removeEventListener('visibilitychange', onReturn);
  }

  /** Đọc lại việc hôm nay NGẦM: giữ nhãn đang có cho tới khi có kết quả; lỗi ⇒ giữ nguyên bản cũ, không báo. */
  private reload(): void {
    if (this.host.hotelChanged || this.state === 'loading') return;
    const turn = this.host.roleContext.currentDepartment;
    this.quiet?.unsubscribe();
    this.quiet = this.service.todayWork(this.host.data.id).subscribe({
      next: (res) => {
        if (mustStop(this.host.destroyed, turn, this.host.roleContext.currentDepartment, false) || !this.responseAdapter.mutation(res as never).ok) return;
        this.apply(res);
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Không còn phòng nào của việc mở được: lỗi mạng, phòng đã bị gỡ khỏi đơn, hoặc người khác vừa làm xong. */
  private failed(): void { this.host.gSnack.warn({ title: this.host.translate.instant('reservation.today.openFailed') }); }

  /** «Ghi tiền phòng»: hộp «Tiền phòng» của Folio cho cả đơn (F-08-06 — tự liệt kê mọi khoản còn thiếu, máy chủ tính tiền), nạp trước rồi mở. */
  private openRoomDue(): void {
    const folio = this.host.injector.get(FolioService);
    const read = (res: unknown): FolioRoomChargePreviewDTO | null => (this.responseAdapter.mutation(res as never).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res as never) : null);
    this.host.openWrite(FolioRoomDueDialogComponent, {
      reservationId: this.host.data.id, bookingReference: this.host.reservation?.bookingReference ?? '', folioKey: null, page: null, modulePrefix: 'folio', moduleName: 'Folio',
      roleKey: foreignRoleKey(this.host.roleContext, 'Folio', FOLIO_ROLE_ACTIONS),
    }, 'dialog-xl', 'today', () => loadRoomDue(folio, this.host.data.id, read));
  }
}
