// detail/reservation-detail.component.ts — M2 «Hộp thoại đơn» (F-06-01; MỘT hộp cho xem + hành động, chỉ đọc khi đơn không còn Booked / Checkin — R-06-01-12). Bốn khối: I người đặt · II đặt phòng ·
// III danh sách phòng-đơn (lọc / đếm ở máy chủ) · IV lược đồ giá + khách của phòng-đơn đang chọn. Nút Xếp phòng (K04) · Check-in (K05) theo trạng thái từng phòng-đơn; khách trong phòng chỉ XEM ở lượt này (ui-debt.md).
// Nạp lại đơn mới nhất theo Id, KHÔNG nạp lại toàn bộ phòng-đơn; mọi lượt nạp dừng khi hộp đóng / khách sạn đổi (lessons #25). UI/UX HOÃN: control có sẵn, không SCSS riêng.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, from, of, switchMap, throwError } from 'rxjs';
import type { HttpResponse } from '@angular/common/http';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import {
  ReservationDetailDTO, ReservationGuestDTO, ReservationRoomCountsDTO, ReservationRoomDTO, ReservationRoomGuestsDTO, ReservationRoomPriceDTO, ReservationVipGuestDTO,
} from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { canAssign, canCheckIn, canManageGuests, fingerprintOf, mustStop, outcomeKind, statusKey } from '../reservation.util';
import { buildExport, buildToggleNoId, canToggleNoId, exportBlocked, isLastGuest } from '../reservation.form.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';
import { ReservationGuestFormComponent, ReservationGuestMode } from '../guest/reservation-guest-form.component';
import { ReservationAssignFormComponent } from '../assign/reservation-assign-form.component';
import { ReservationCheckInFormComponent } from '../check-in/reservation-check-in-form.component';

export interface ReservationDetailData {
  id: number;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

@Component({
  selector: 'app-reservation-detail',
  templateUrl: './reservation-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationDetailComponent extends BaseDialogModuleComponent<ReservationDetailDTO, never, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  reservation: ReservationDetailDTO | null = null;
  info: CtInfoOption[] = [];
  bookingInfo: CtInfoOption[] = [];
  rooms: ReservationRoomDTO[] = [];
  counts: ReservationRoomCountsDTO | null = null;
  vip: ReservationVipGuestDTO[] = [];
  selected: ReservationRoomDTO | null = null;
  prices: ReservationRoomPriceDTO[] = [];
  guests: ReservationRoomGuestsDTO | null = null;
  private destroyed = false;
  private subscriptions: Subscription[] = [];

  /** Dựng form / bộ giữ mã lệnh theo người dùng + khách sạn + việc và gắn dịch vụ đơn đặt phòng cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationDetailData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Khởi tạo màn: nạp dữ liệu đầu tiên của hộp / danh sách. */
  ngOnInit(): void {
    this.reload();
  }

  /** Đóng hộp ⇒ huỷ mọi lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.subscriptions.forEach((s) => s.unsubscribe());
  }

  /** Đổi khách sạn / tài khoản giữa chừng: dữ liệu cũ không còn đúng ⇒ đóng hộp. */
  protected override onContextChanged(): void {
    this.close();
  }

  /** Tiêu đề hộp dựng từ khoá dịch kèm mã bản ghi đang mở. */
  get titleText(): string {
    return this.translate.instant('reservation.detail.title', { ref: this.reservation?.bookingReference ?? '' });
  }

  /** Đơn chỉ xem khi không còn Booked / Checkin (R-06-01-12); chưa nạp xong thì coi như chỉ xem. */
  get readOnly(): boolean { return this.reservation?.readOnly ?? true; }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống thì hiện dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }
  /** Nhãn trạng thái đã dịch của đơn / phòng-đơn. */
  statusText(status: number): string { return this.translate.instant(`reservation.statusName.${statusKey(status)}`); }
  /** Nhãn hình thức thuê đã dịch (ngày / giờ). */
  rentalText(value: number): string { return this.translate.instant(value === 1 ? 'reservation.rental.hour' : 'reservation.rental.day'); }

  /** Nút Xếp phòng hiện khi phòng-đơn Booked, đơn không chỉ đọc và người dùng có quyền AssignRoom. */
  assignAllowed(room: ReservationRoomDTO): boolean { return canAssign(room, this.readOnly) && this.hasRole(this.data.roleKey.AssignRoom); }
  /** Nút Check-in hiện khi phòng-đơn Booked, đơn không chỉ đọc và người dùng có quyền CheckIn. */
  checkInAllowed(room: ReservationRoomDTO): boolean { return canCheckIn(room, this.readOnly) && this.hasRole(this.data.roleKey.CheckIn); }

  /** Nạp lại đơn mới nhất theo Id (không còn ⇒ «Dữ liệu không tồn tại»), rồi bảng phòng-đơn + đếm + banner. */
  reload(): void {
    this.subscriptions.forEach((s) => s.unsubscribe());
    this.subscriptions = [];
    this.loadState = 'loading';
    const turn = this.roleContext.currentDepartment;
    this.subscriptions.push(this.service.detail(this.data.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ReservationDetailDTO>(res) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = outcome.message ?? '';
        } else {
          this.reservation = dto;
          this.buildInfo(dto);
          this.loadState = 'ready';
          this.loadRooms(turn);
          this.loadBanner(turn);
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    }));
  }

  /** Nạp bảng phòng-đơn và ô đếm của đơn (lọc, phân trang ở máy chủ), dừng khi hộp đóng hoặc khách sạn đổi. */
  private loadRooms(turn: unknown): void {
    const params = { reservationId: this.data.id, pageIndex: 1, pageSize: 100 };
    this.subscriptions.push(this.service.rooms(params).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        this.rooms = this.responseAdapter.payload<ReservationRoomDTO[]>(res) ?? [];
        if (this.selected) this.select(this.rooms.find((r) => r.id === this.selected!.id) ?? null);
        this.cdr.markForCheck();
      },
    }));
    this.subscriptions.push(this.service.roomCounts(params).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        this.counts = this.responseAdapter.payload<ReservationRoomCountsDTO>(res);
        this.cdr.markForCheck();
      },
    }));
  }

  /** Banner khách hạng cao: chỉ nhãn, KHÔNG chặn thao tác (R-06-01-18). */
  private loadBanner(turn: unknown): void {
    this.subscriptions.push(this.service.highlightedGuests(this.data.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        this.vip = this.responseAdapter.payload<ReservationVipGuestDTO[]>(res) ?? [];
        this.cdr.markForCheck();
      },
    }));
  }

  /** Chọn một phòng-đơn ⇒ khối IV nạp lược đồ giá + khách của phòng-đơn đó. */
  select(room: ReservationRoomDTO | null): void {
    this.selected = room;
    this.prices = [];
    this.guests = null;
    if (!room) { this.cdr.markForCheck(); return; }
    const turn = this.roleContext.currentDepartment;
    this.subscriptions.push(this.service.roomPrices(room.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== room.id) return;
        this.prices = this.responseAdapter.payload<ReservationRoomPriceDTO[]>(res) ?? [];
        this.cdr.markForCheck();
      },
    }));
    this.subscriptions.push(this.service.roomGuests(room.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== room.id) return;
        this.guests = this.responseAdapter.payload<ReservationRoomGuestsDTO>(res);
        this.cdr.markForCheck();
      },
    }));
  }

  /** Mở hộp Xếp phòng (K04) cho một phòng-đơn Booked. */
  assign(room: ReservationRoomDTO): void {
    if (!this.assignAllowed(room)) return;
    const ref = this.dialog.open(ReservationAssignFormComponent, {
      data: { room, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() }, autoFocus: false, panelClass: ['dialog-md'],
    });
    ref.afterClosed().subscribe(() => this.cdr.markForCheck());
  }

  /** Mở hộp Check-in (K05): kiểm chặn trước, hộp xác nhận chỉ hiện khi mọi kiểm chặn đạt. */
  checkIn(room: ReservationRoomDTO): void {
    if (!this.checkInAllowed(room)) return;
    this.dialog.open(ReservationCheckInFormComponent, {
      data: { room, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() }, autoFocus: false, panelClass: ['dialog-lg'],
    });
  }


  /** Ghi / sửa khách chỉ ở phòng-đơn Booked hoặc Checkin, đơn không chỉ đọc, có quyền ManageGuest (R-06-09-4, R-06-09-40). */
  guestWriteAllowed(room: ReservationRoomDTO | null): boolean { return !!room && canManageGuests(room, this.readOnly) && this.hasRole(this.data.roleKey.ManageGuest); }

  /** Phòng-đơn Checkin còn đúng một khách chưa rời ⇒ không gỡ được (R-06-09-19). */
  lastGuest(guest: ReservationGuestDTO): boolean { return !!this.selected && isLastGuest(this.guests?.guests ?? [], guest.id, this.selected.status); }

  /** Mở hộp khách: chọn có sẵn (M22) · thêm mới (M23, điền sẵn người đặt khi phòng-đơn chưa có khách — R-06-09-14) · giờ (M25) · gỡ (M27). */
  guestDialog(mode: ReservationGuestMode, guest?: ReservationGuestDTO): void {
    const room = this.selected;
    if (!room || !this.guestWriteAllowed(room)) return;
    const none = (this.guests?.guests.length ?? 0) === 0 && this.reservation?.ordererFullName !== 'ĐÃ ẨN DANH';
    this.dialog.open(ReservationGuestFormComponent, {
      data: {
        mode, room, guest, allGuests: this.guests?.guests ?? [], modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey,
        prefill: mode === 'new' && none ? { fullName: this.reservation?.ordererFullName, phone: this.reservation?.ordererPhone, email: this.reservation?.ordererEmail } : null,
        onChanged: () => this.changed(),
      },
      autoFocus: false, panelClass: [mode === 'new' ? 'dialog-lg' : 'dialog-md'], disableClose: true,
    });
  }

  /** Tick / bỏ tick «Không có giấy tờ» (M06-F09-TOGGLE_NO_ID): bật cho khách ĐÃ Đủ giấy tờ bị khoá; lệnh một ý định theo dòng khách. */
  async toggleNoId(guest: ReservationGuestDTO): Promise<void> {
    const room = this.selected;
    if (!room || !this.guestWriteAllowed(room)) return;
    const turningOn = !guest.noIdDocument;
    if (!canToggleNoId(guest.documentState, turningOn)) return;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildToggleNoId(guest.id, turningOn, null, room.status, '');
      const intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `noid:${guest.id}`);
      const sent = await sendWithIntent(intent, fingerprintOf(draft), (requestId) => this.service.toggleNoId({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind !== 'ok' && kind !== 'dup') this.snackBar.open(sent.outcome.message || this.translate.instant('reservation.guest.failed'), undefined, { duration: 6000 });
      this.select(room);
    } catch {
      // mất phản hồi: giữ mã chờ, bấm lại dùng đúng mã
    }
  }

  /** Nút Xuất khoá khi bảng không có dòng hoặc trả hơn CF-10 dòng (R-06-01-19) hoặc thiếu quyền Export. */
  get exportDisabled(): boolean { return exportBlocked(this.rooms.length, this.exportLimit) || !this.hasRole(this.data.roleKey.Export); }

  /** CF-10 = số phòng-đơn tối đa của một đơn, do máy chủ trả theo khách sạn (Hotel.MaxRoomsPerReservation). */
  get exportLimit(): number { return this.reservation?.exportLimit ?? 100; }

  /** M4 «Xác nhận xuất» (confirm có ghi chú, lý do tuỳ chọn): máy chủ ghi MỘT dòng nhật ký; từ chối (JSON) hiện đúng lý do, thành công tải tệp. */
  exportRooms(): void {
    if (this.exportDisabled) return;
    this.confirmWithNote(
      { title: this.translate.instant('reservation.export.title'), message: this.translate.instant('reservation.export.message', { n: this.rooms.length }), showNote: true, noteRequired: false, confirmLabel: this.translate.instant('reservation.export.confirm') },
      (note) => this.service.exportRooms(buildExport(this.data.id, {}, note ?? null)).pipe(switchMap((resp) => this.readExport(resp))),
    );
  }

  /** Đọc phản hồi xuất: JSON ⇒ lỗi của máy chủ (không tạo file); tệp ⇒ tải về. */
  private readExport(resp: HttpResponse<Blob>): Observable<unknown> {
    const type = resp.headers.get('content-type') ?? '';
    if (type.includes('json')) {
      return from(resp.body!.text()).pipe(switchMap((text) => {
        let message = this.translate.instant('reservation.export.failed');
        try { message = JSON.parse(text)?.message || message; } catch { /* giữ câu mặc định */ }
        return throwError(() => ({ error: { message }, message }));
      }));
    }

    downloadBlob(resp.body!, fileNameFromContentDisposition(resp.headers.get('content-disposition'), 'DanhSachPhongDon.xlsx'));
    return of({ status: true });
  }

  /** Sau lệnh ghi: nạp lại đơn + bảng phòng-đơn và báo danh sách bên ngoài. */
  private changed(): void {
    this.data.onChanged?.();
    this.reload();
  }

  /** Dựng hai khối thông tin chỉ đọc của hộp đơn (người đặt / đối tác và thông tin đặt phòng). */
  private buildInfo(dto: ReservationDetailDTO): void {
    const t = (key: string) => this.translate.instant(key);
    const yes = (v: boolean) => t(v ? 'reservation.yes' : 'reservation.no');
    this.info = [
      { label: t('reservation.bookingReference'), value: dto.bookingReference },
      { label: t('reservation.partnerName'), value: dto.partnerName ?? '—' },
      { label: t('reservation.partnerGroupName'), value: dto.partnerGroupName ?? '—' },
      { label: t('reservation.ordererFullName'), value: dto.ordererFullName },
      { label: t('reservation.ordererPhone'), value: dto.ordererPhone ?? '—' },
      { label: t('reservation.ordererEmail'), value: dto.ordererEmail ?? '—' },
    ] as CtInfoOption[];
    this.bookingInfo = [
      { label: t('reservation.status'), value: this.statusText(dto.status) },
      { label: t('reservation.rentalType'), value: this.rentalText(dto.rentalType) },
      { label: t('reservation.paymentName'), value: dto.paymentName ?? '—' },
      { label: t('reservation.bookingStatusName'), value: dto.bookingStatusName ?? '—' },
      { label: t('reservation.onlineCode'), value: dto.onlineCode ?? '—' },
      { label: t('reservation.isHold'), value: yes(dto.isHold) },
      { label: t('reservation.holdUntil'), value: dto.holdUntil ?? '—' },
      { label: t('reservation.note'), value: dto.note ?? '—' },
    ] as CtInfoOption[];
  }
}
