// auto-assign/reservation-auto-assign-form.component.ts — ĐỢT 4 (A-137) F-06-12 M1 «Gợi ý xếp phòng» (dialog-xl — dev chốt 2026-12-03 #3, decisions #92; review A2): VW-19 (SuggestRooms — chỉ đọc, xác định, KHÔNG
// giữ chỗ) cho phòng-đơn Booked chưa gán phòng; bảng cột cố định (STT, loại phòng — tra từ `rooms` hộp đơn truyền (G6), lưu trú, phòng, ghi chú pill); dòng THIẾU phòng nằm cuối bảng, có «Xếp tay» (mở hộp Xếp phòng
// chồng lên, quay về gợi ý lại); sửa tay MỘT dòng bằng danh sách phòng trống CỦA dòng (GetEmptyRooms — nhãn thông nhau tính lại theo phòng đang chọn, R-06-12-11); chọn trùng phòng hai dòng ⇒ khoá Gán (máy chủ cũng chặn
// ROOM_DUPLICATE). «Gợi ý lại» khi đã sửa tay ⇒ hỏi trước. «Gán n phòng» = BatchRun loại AutoAssign (mỗi dòng gọi AssignRoom đơn lẻ); bước Kết quả + Thử lại cùng phòng cho ERR-ROOM (khung chung ReservationBatchBase).
// RequestId theo ý định (lessons #22). Đợt 2 UI (bản mẫu dev chốt 2026-12-09): ba số tổng ở dải đầu hộp; lưu trú một dòng (thuê ngày chỉ ghi ngày).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { ReservationEmptyRoomsDTO, ReservationRoomDTO } from '../reservation.model';
import { BATCH_OP, BatchResultDTO, SuggestionDTO } from '../reservation.batch.model';
import { assignmentsOf, buildPreview, buildRun, connectedAfterEdit, duplicateRooms, resultMatches } from '../reservation.batch.util';
import { ReservationService } from '../reservation.service';
import { ReservationBatchBase, ReservationBatchData } from '../batch/reservation-batch-base';
import { ReservationBatchResultComponent } from '../batch/reservation-batch-result.component';
import { ReservationAssignFormComponent } from '../assign/reservation-assign-form.component';
import { BandCell, bandCell, stayShortText } from '../reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';

/** Một dòng gợi ý trên màn (phòng có thể đã sửa tay); `missing` = phòng-đơn thuật toán không tìm được phòng (cuối bảng). */
export interface SuggestionLine {
  reservationRoomId: number; roomTypeId: number; checkInTime: string; checkOutTime: string; roomId: number | null; roomCode: string; isConnected: boolean; checked: boolean;
  options: { id: number; name: string; roomId: number; isConnected: boolean }[] | null;
  no: number; typeName: string; stay: string; missing: boolean; edited: boolean;
}

/** Dữ liệu hộp: thêm bảng phòng-đơn của đơn (tra tên loại phòng / ngày cho dòng gợi ý và dòng thiếu phòng — G6). */
export interface ReservationAutoAssignData extends ReservationBatchData {
  rooms?: ReservationRoomDTO[];
  /** Hình thức thuê của ĐƠN (1 = thuê giờ) — dùng cho dòng gợi ý của phòng-đơn không nằm trong `rooms` (lưới mới nạp một phần), để đơn thuê giờ vẫn hiện giờ. */
  rentalType?: number;
}

@Component({
  selector: 'app-reservation-auto-assign-form',
  templateUrl: './reservation-auto-assign-form.component.html',
  imports: [SharedModule, GSkeletonComponent, GEmptyStateComponent, ReservationBatchResultComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationAutoAssignFormComponent extends ReservationBatchBase implements OnInit {
  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (`loadGate` của ReservationWriteBase). */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  suggestion: SuggestionDTO | null = null;
  lines: SuggestionLine[] = [];
  step: 'suggest' | 'result' = 'suggest';
  /** Dải đầu hộp «Chưa có phòng N · Gợi ý được M · Thiếu K» (F-06-12 M1). */
  band: BandCell[] = [];
  /** Cột CỐ ĐỊNH (Y4): chọn 48 · STT 56 · Loại phòng (còn lại) · Lưu trú 270 · Phòng 168 · Ghi chú 220. */
  readonly columns: SimpleTableColumn<SuggestionLine>[] = [
    { key: 'checked', label: 'reservation.autoAssign.colPick', hideLabel: true, width: '48px' },
    { key: 'no', label: 'reservation.autoAssign.colNo', width: '56px', align: 'end' },
    { key: 'typeName', label: 'reservation.room.type', ellipsis: true },
    { key: 'stay', label: 'reservation.dlg.fact.stay', width: '270px' },
    { key: 'roomCode', label: 'reservation.room.room', width: '168px' },
    { key: 'note', label: 'reservation.autoAssign.colNote', width: '220px' },
  ];

  /** Dựng hộp (không ô form — bảng dòng). */
  constructor(
    dialogRef: MatDialogRef<ReservationAutoAssignFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationAutoAssignData,
    injector: Injector,
  ) {
    super(injector, dialogRef, data);
    this.form = this.fb.group({});
  }

  /** Khởi tạo: mở lô cũ (tab nhật ký) ⇒ bước Kết quả + Thử lại / Tiếp tục; còn lại nạp gợi ý. */
  ngOnInit(): void {
    this.initFormWithDto();
    if (this.data.batchId) {
      this.step = 'result';
      this.loading = false;
      this.loadBatch(this.data.batchId);
      return;
    }
    this.load();
  }

  /** Tiêu đề kèm mã đặt phòng. */
  get titleText(): string { return this.translate.instant('reservation.autoAssign.title', { ref: this.data.bookingReference ?? '' }); }

  /** Chữ badge «Ngày HT» của đầu hộp: bản gợi ý ⇒ bảng kết quả ⇒ ngày hộp đơn truyền (mở lại lô cũ). */
  get systemDay(): string | null {
    return systemDayText(this.suggestion?.systemDate ?? this.result?.currentSystemDate ?? this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }

  /** Phòng bị chọn trùng giữa các dòng đang chọn. */
  get duplicates(): Set<number> { return duplicateRooms(this.lines.filter((l) => l.checked)); }

  /** Số dòng thiếu phòng (câu giới hạn thuật toán — R-06-12-9). */
  get missingCount(): number { return this.lines.filter((l) => l.missing).length; }

  /** Mọi dòng có phòng đều đang chọn (ô «Chọn tất cả»). */
  get allChecked(): boolean { const rows = this.lines.filter((l) => !!l.roomId); return rows.length > 0 && rows.every((l) => l.checked); }

  /** Khoá Gán: chưa chọn dòng nào có phòng · trùng phòng · đang xử lý · không có quyền (R-06-12-17). */
  get applyBlocked(): boolean {
    return this.busy || this.loading || assignmentsOf(this.lines).length === 0 || this.duplicates.size > 0
      || !this.hasRole(this.data.roleKey?.BatchRun) || !this.hasRole(this.data.roleKey?.AssignRoom);
  }

  /** «Gán n phòng» (C4 — động từ + số lượng). */
  get applyText(): string {
    const n = assignmentsOf(this.lines).length;
    return n > 0 ? this.translate.instant('reservation.autoAssign.applyN', { n }) : this.translate.instant('reservation.autoAssign.apply');
  }

  /** Khoá theo dõi dòng của bảng (phòng-đơn). */
  readonly trackLine = (_: number, row: SuggestionLine): number => row.reservationRoomId;

  /** VW-19: nạp gợi ý (chỉ đọc) — mặc định chọn mọi dòng đã có phòng; dòng thiếu phòng dựng từ `rooms` của hộp đơn, nằm cuối. */
  load(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.loading = true;
    this.topNote = null;
    const turn = this.turn;
    this.service.suggestRooms(this.data.reservationId).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.suggestion = outcome.ok ? this.responseAdapter.payload<SuggestionDTO>(res) : null;
        if (!this.suggestion) this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.autoAssign.loadError') };
        this.buildLines();
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.topNote = { tone: 'error', text: this.translate.instant('reservation.autoAssign.loadError') }; this.cdr.markForCheck(); },
    });
  }

  /** Dòng bảng + dải số tổng từ bản gợi ý và bảng phòng-đơn của đơn. */
  private buildLines(): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const known = new Map((this.data.rooms ?? []).map((r) => [r.id, r] as [number, ReservationRoomDTO]));
    const typeOf = (rrId: number, typeId: number) => known.get(rrId)?.roomTypeName ?? (this.data.rooms ?? []).find((r) => r.roomTypeId === typeId)?.roomTypeName ?? String(typeId);
    const rows: SuggestionLine[] = (this.suggestion?.rows ?? []).map((r) => ({
      ...r, checked: true, options: null, no: 0, typeName: typeOf(r.reservationRoomId, r.roomTypeId), missing: false, edited: false,
      stay: stayShortText({ checkInTime: r.checkInTime, checkOutTime: r.checkOutTime, nights: known.get(r.reservationRoomId)?.nights, rentalType: known.get(r.reservationRoomId)?.rentalType ?? this.data.rentalType }, BAND_FORMAT, t),
    }));
    for (const id of this.suggestion?.missingReservationRoomIds ?? []) {
      const room = known.get(id);
      rows.push({
        reservationRoomId: id, roomTypeId: room?.roomTypeId ?? 0, checkInTime: room?.checkInTime ?? '', checkOutTime: room?.checkOutTime ?? '', roomId: null, roomCode: '', isConnected: false,
        checked: false, options: null, no: 0, typeName: room?.roomTypeName ?? '—', missing: true, edited: false, stay: room ? stayShortText(room, BAND_FORMAT, t) : '—',
      });
    }
    rows.forEach((row, i) => (row.no = i + 1));
    this.lines = rows;
    const missing = this.suggestion?.missingReservationRoomIds.length ?? 0;
    this.band = [
      bandCell(t('reservation.autoAssign.sumUnassigned'), String(rows.length)),
      bandCell(t('reservation.autoAssign.sumSuggested'), String(rows.length - missing)),
      bandCell(t('reservation.autoAssign.sumMissing'), String(missing), { tone: missing > 0 ? 'error' : undefined }),
    ];
  }

  /** «Gợi ý lại»: đã sửa tay ⇒ hỏi «Bỏ n chỉnh tay và gợi ý lại?» trước (không lặng lẽ xoá chỉnh tay — A2-5). */
  async reSuggest(): Promise<void> {
    const edited = this.lines.filter((l) => l.edited).length;
    if (edited > 0) {
      const turn = this.turn;
      const ok = await this.askConfirm({
        title: this.translate.instant('reservation.autoAssign.reSuggestTitle'), message: this.translate.instant('reservation.autoAssign.reSuggestMessage', { n: edited }),
        icon: 'refresh', variant: 'warn', okLabel: this.translate.instant('reservation.autoAssign.reSuggest'), cancelLabel: this.translate.instant('reservation.cancel'),
      });
      if (!ok || this.afterAwaitStopped(turn)) return;
    }
    this.load();
  }

  /** Bước Kết quả ⇒ quay về gợi ý mới (phòng-đơn còn chưa xếp). */
  backToSuggest(): void {
    this.step = 'suggest';
    this.result = null;
    this.load();
  }

  /** Chọn / bỏ chọn một dòng. */
  toggle(line: SuggestionLine, on: boolean): void {
    line.checked = on;
    this.lines = [...this.lines];
  }

  /** Chọn / bỏ chọn mọi dòng có phòng. */
  checkAll(on: boolean): void {
    this.lines = this.lines.map((l) => (l.roomId ? { ...l, checked: on } : l));
  }

  /** Sửa tay một dòng: nạp phòng trống CỦA dòng (cùng loại, khoảng ngày, đệm — hàm gán phòng F-06-03); ô phòng giữ bề rộng cột (không nhảy). */
  editLine(line: SuggestionLine): void {
    const turn = this.turn;
    this.service.emptyRooms(line.reservationRoomId).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const dto = this.responseAdapter.payload<ReservationEmptyRoomsDTO>(res);
        line.options = (dto?.rooms ?? []).map((r) => ({ id: r.roomId, name: r.isConnected ? `${r.code} · ${this.translate.instant('reservation.autoAssign.connected')}` : r.code, roomId: r.roomId, isConnected: r.isConnected }));
        this.lines = [...this.lines];
        this.cdr.markForCheck();
      },
    });
  }

  /** Chọn phòng khác cho dòng ⇒ nhãn «thông nhau» tính lại theo phòng mới. */
  pick(line: SuggestionLine, roomId: number | null): void {
    line.roomId = roomId;
    const chosen = line.options?.find((o) => o.roomId === roomId);
    line.roomCode = chosen ? chosen.name.split(' · ')[0] : '';
    line.isConnected = roomId ? connectedAfterEdit(roomId, line.options ?? []) : false;
    line.edited = true;
    this.lines = [...this.lines];
    this.cdr.markForCheck();
  }

  /** «Xếp tay» dòng thiếu phòng: mở hộp Xếp phòng (F-06-03) chồng lên; gán xong ⇒ gợi ý lại (phòng vừa gán không còn trống). */
  assignManually(line: SuggestionLine): void {
    const room = (this.data.rooms ?? []).find((r) => r.id === line.reservationRoomId);
    if (!room || this.hotelChanged) return;
    const ref = this.dialog.open(ReservationAssignFormComponent, {
      data: { room, bookingReference: this.data.bookingReference, systemDate: this.suggestion?.systemDate ?? this.data.systemDate, modulePrefix: this.data.modulePrefix, moduleName: this.data.moduleName, roleKey: this.data.roleKey, onChanged: () => this.data.onChanged?.() },
      autoFocus: false, panelClass: ['dialog-md'], disableClose: true,
    });
    ref.afterClosed().subscribe((done) => { if (done && !this.destroyed) this.load(); });
  }

  /** Gán: hộp xác nhận nêu SỐ phòng + hậu quả «chưa giữ chỗ» (F-06-12 M2) → BatchRun loại AutoAssign với RequestId của ý định. */
  async apply(): Promise<void> {
    if (this.applyBlocked) return;
    const assignments = assignmentsOf(this.lines);
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('reservation.autoAssign.confirmTitle', { count: assignments.length, ref: this.data.bookingReference ?? '' }),
      message: this.translate.instant('reservation.autoAssign.confirmMessage', { count: assignments.length }),
      icon: 'meeting_room', variant: 'info', okLabel: this.translate.instant('reservation.autoAssign.applyN', { n: assignments.length }), cancelLabel: this.translate.instant('reservation.cancel'),
    });
    if (!ok || this.afterAwaitStopped(turn)) return;
    // KHÔNG tự xác nhận cảnh báo (gợi ý không có khối cảnh báo); máy chủ đòi CONFIRM_REQUIRED ⇒ nạp lại gợi ý và báo (như hộp lô).
    const draft = buildRun(buildPreview(this.data.reservationId, BATCH_OP.AutoAssign, { assignments }), false, '');
    const sent = await this.write<BatchResultDTO>(this.intentOf(`auto-assign:${this.data.reservationId}`), draft, (requestId) => this.service.batchRun({ ...draft, requestId }),
      (saved) => resultMatches(saved, BATCH_OP.AutoAssign, this.data.reservationId), 'reservation.batch.runFailed');
    if (sent.done && sent.saved) {
      this.result = sent.saved;
      this.step = 'result';
      this.data.onChanged?.();
    } else if (sent.saved?.resultCode === 'CONFIRM_REQUIRED' || sent.kind === 'state') {
      this.load();
    }
    this.cdr.markForCheck();
  }
}
