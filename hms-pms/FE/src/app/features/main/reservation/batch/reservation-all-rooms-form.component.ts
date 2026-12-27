// batch/reservation-all-rooms-form.component.ts — CỬA SỔ «Check-in toàn đơn» / «Check-out toàn đơn» (dev CHỐT 2026-12-11, ui-design v3.12, decisions #141): MỘT bảng các phòng; phòng làm được thì TICK SẴN,
// phòng chưa được thì khoá ô tick và ghi VÌ SAO (kèm nút gỡ). Chỉ chạy cho phòng đang tick. Dùng lại lệnh lô sẵn có: BatchPreview (mức + câu lý do từng phòng) và BatchRun (danh sách phòng) —
// không thêm luật ở giao diện; kết quả, Thử lại, Tiếp tục dùng chung khung lô (ReservationBatchBase). Đơn đông phòng: chỉ bảng cuộn.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { debounceTime, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips';
import { formatDateTime } from '@core/utils/date.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { ReservationRoomDTO } from '../reservation.model';
import { ReservationFormContextDTO } from '../reservation.command.model';
import { DIALOG_DAY, composeActual, timeOfStamp } from '../reservation.dialog.util';
import { TimeMarks, checkInDefaultOf, checkInPastNote, receiveMarks } from '../time-marks.util';
import { systemDayText } from '../reservation.detail.util';
import { BATCH_OP, BATCH_REASON_MAX, BatchOp, BatchPreviewDTO, BatchPreviewPayload, BatchResultDTO } from '../reservation.batch.model';
import { buildPreview, cleanReason, resultMatches, runPayloadOf } from '../reservation.batch.util';
import {
  ALL_ROOMS_NOT_IN, ALL_ROOMS_READY, AllRoomsFix, AllRoomsRow, allRoomsAllOut, allRoomsGroups, allRoomsPreviewIds, allRoomsReadyIds, allRoomsRows, allRoomsRunIds, allRoomsSelection, allRoomsTargets, allRoomsWarned,
} from '../reservation.all-rooms.util';
import { ReservationService } from '../reservation.service';
import { ReservationBatchBase, ReservationBatchData } from './reservation-batch-base';
import { ReservationBatchResultComponent } from './reservation-batch-result.component';

export interface ReservationAllRoomsData extends ReservationBatchData {
  /** Chỉ Check-in hoặc Check-out. */
  op: BatchOp;
  /** Hộp đơn cho phép gỡ vướng này (quyền + trạng thái phòng-đơn) — không thì ẩn nút. */
  canFix: (fix: AllRoomsFix, room: ReservationRoomDTO) => boolean;
  /** Gỡ vướng: cửa sổ đóng, hộp đơn chọn phòng-đơn rồi mở đúng thao tác. */
  onFix: (fix: AllRoomsFix, room: ReservationRoomDTO) => void;
  /** Đơn đã trả phòng hết và người dùng lập được hoá đơn (hộp đơn trả lời theo đơn vừa nạp lại). */
  invoiceShown?: () => boolean;
  onInvoice?: () => void;
}

const FIX_ICON: Record<AllRoomsFix, string> = { guest: 'person_add', doc: 'badge', assign: 'meeting_room', reassign: 'meeting_room', folio: 'receipt_long', date: 'edit_calendar', hold: 'edit_note' };
const ROOMS_PAGE = 100;

@Component({
  selector: 'app-reservation-all-rooms-form',
  templateUrl: './reservation-all-rooms-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationBatchResultComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationAllRoomsFormComponent extends ReservationBatchBase implements OnInit {
  step: 'select' | 'result' = 'select';
  context: ReservationFormContextDTO | null = null;
  /** Mốc giờ máy chủ của ngữ cảnh đang dùng (A-233). */
  private marks: TimeMarks | null = null;
  /** Bảng: mọi dòng · dòng đang vẽ (theo chip). */
  allRows: AllRoomsRow[] = [];
  rows: AllRoomsRow[] = [];
  chips: StatusChip[] = [];
  private filter = 'all';
  selection = new Set<number>();
  acknowledged = false;
  /** Cảnh báo (phòng + câu) của các phòng đang tick đã hiện ra — có câu MỚI thì phải đánh dấu «đã đọc» lại. */
  private seenWarnings = new Set<string>();
  /** Đang xem trước lại (đổi giờ) / bản xem trước đã cũ ⇒ khoá nút chạy. */
  previewing = false;
  stale = false;
  loadFailed = false;
  private targets: ReservationRoomDTO[] = [];
  private totalRooms = 0;
  private previewPayload: BatchPreviewPayload | null = null;
  private preview: BatchPreviewDTO | null = null;
  private previewSeq = 0;
  private readonly destroyRef: DestroyRef;
  readonly columns: SimpleTableColumn<AllRoomsRow>[] = [
    { key: 'sel', label: 'reservation.grid.colSelect', hideLabel: true, width: '52px', align: 'center' },
    { key: 'room', label: 'reservation.grid.colRoom', width: '184px' },
    { key: 'result', label: 'reservation.allRooms.colResult' },
    { key: 'fix', label: 'reservation.allRooms.colFix', hideLabel: true, width: '148px', align: 'end' },
  ];
  readonly trackRow = (_: number, row: AllRoomsRow): number => row.id;
  readonly isChipActive = (chip: StatusChip): boolean => chip.key === this.filter;

  /** Dựng form: ô giờ thực tế của thao tác đang mở là ô BẮT BUỘC (Check-in ⇒ giờ vào, Check-out ⇒ giờ ra), kèm ô lý do chung (chỉ bắt buộc khi máy chủ đòi — xem `syncReason`). */
  constructor(
    dialogRef: MatDialogRef<ReservationAllRoomsFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationAllRoomsData,
    injector: Injector,
  ) {
    super(injector, dialogRef, data);
    this.destroyRef = injector.get(DestroyRef);
    const isIn = data.op === BATCH_OP.CheckIn;   // ô giờ của thao tác đang mở là ô bắt buộc (trống / gõ sai ⇒ khoá nút chạy)
    this.form = this.fb.group({ actualCheckInTime: [null, isIn ? Validators.required : null], actualCheckOutTime: [null, isIn ? null : Validators.required], reason: [null] });
  }

  /** Khởi động: nạp nhãn các ô, nối ô giờ chung (đổi giờ ⇒ khoá nút chạy ngay, xem trước lại sau 500 ms ngừng gõ) rồi nạp dữ liệu lượt đầu. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['actualCheckInTime', 'actualCheckOutTime', 'reason']) this.relabel(name);
    const time = this.form.get(this.timeKey)!;
    // đổi giờ chung ⇒ mức / lý do từng phòng có thể đổi: khoá nút chạy ngay, xem trước lại khi ngừng gõ
    time.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.stale = true; this.cdr.markForCheck(); });
    time.valueChanges.pipe(debounceTime(500), takeUntilDestroyed(this.destroyRef)).subscribe(() => void this.runPreview());
    void this.load();
  }

  /** Đang mở cửa sổ Check-in (true) hay Check-out (false). */
  get isIn(): boolean { return this.data.op === BATCH_OP.CheckIn; }
  /** Tên ô giờ chung của thao tác đang mở: giờ vào thực tế (Check-in) hoặc giờ ra thực tế (Check-out). */
  get timeKey(): 'actualCheckInTime' | 'actualCheckOutTime' { return this.isIn ? 'actualCheckInTime' : 'actualCheckOutTime'; }
  /** Tiêu đề cửa sổ theo thao tác (Check-in / Check-out toàn đơn), đã dịch. */
  get titleText(): string { return this.translate.instant(`reservation.allRooms.title.${this.data.op}`); }
  /** Chữ badge «Ngày HT» của đầu hộp. */
  get systemDay(): string | null {
    return systemDayText(this.context?.systemDate ?? this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }
  /** Ngày hệ thống dd/MM/yyyy hiện cạnh ô giờ thực tế chung. */
  get actualDayText(): string { return this.marks ? formatDateTime(this.marks.actualDefault, DIALOG_DAY) || '' : ''; }
  /** Có phòng thuê giờ trong lượt ⇒ giờ nhận mặc định không dùng 23:59 (giữ thời lượng — R-06-05-19 (b)). */
  private get hourly(): boolean { return this.targets.some((r) => r.rentalType === 1); }
  /** Câu nhắc đã qua nửa đêm chưa Đóng ngày (chỉ Check-in thuê ngày). */
  get clockPastNote(): boolean { return this.isIn && checkInPastNote(this.marks, this.hourly); }
  /** Đang nạp lượt đầu (cổng chống nháy của lớp nền). */
  get loading(): boolean { return this.loadGate.pending; }

  /** Có bản xem trước (hoặc không phòng nào cần xem trước) ⇒ vẽ chip + bảng; máy chủ từ chối giờ ở lượt đầu ⇒ chỉ vẽ ô giờ để sửa. */
  get listShown(): boolean { return !!this.preview || !this.hasInput; }
  /** Đang tick trả HẾT mà Folio chung còn vướng. */
  get allOutText(): string { return allRoomsAllOut(this.allRows, this.selection); }
  /** Câu cảnh báo «trả HẾT phòng mà Folio chung còn vướng», ghép lý do vào mẫu chữ đã dịch. */
  get allOutNote(): string { return this.translate.instant('reservation.allRooms.allOutNote', { reason: this.allOutText }); }
  /** Có phòng đúng trạng thái đầu vào ⇒ hiện ô giờ chung (kể cả khi giờ đang nhập làm mọi phòng bị chặn — người dùng còn sửa lại được). */
  get hasInput(): boolean { return allRoomsPreviewIds(this.data.op, this.targets).length > 0; }
  /** Số phòng đủ điều kiện chạy (ô tick mở được). */
  get readyCount(): number { return allRoomsReadyIds(this.allRows).length; }
  /** Số phòng đang được tick để chạy. */
  get count(): number { return allRoomsRunIds(this.allRows, this.selection).length; }
  /** Mọi phòng đủ điều kiện đều đang tick — dùng cho ô tick «chọn tất cả». */
  get allSelected(): boolean { return this.readyCount > 0 && this.count === this.readyCount; }
  /** Số phòng đang tick còn câu cảnh báo mà người dùng phải đọc và xác nhận. */
  get warned(): number { return allRoomsWarned(this.allRows, this.selection); }
  /** Trả sớm phải có MỘT lý do chung (máy chủ báo ở xem trước) — chỉ khi phòng đang tick còn cảnh báo. */
  get needsReason(): boolean { return !!this.preview?.reasonRequired && this.warned > 0; }
  /** Nhãn ô «đã đọc cảnh báo», kèm số phòng còn cảnh báo. */
  get ackLabel(): string { return this.translate.instant('reservation.allRooms.ack', { n: this.warned }); }
  /** Chữ trên nút chạy: tên thao tác kèm số phòng đang tick. */
  get runText(): string { return this.translate.instant('reservation.allRooms.run', { op: this.opName, n: this.count }); }
  /** Nút chạy bị khoá khi: đã đổi khách sạn, đang ghi / xem trước, bản xem trước đã cũ, chưa tick phòng nào, còn cảnh báo chưa xác nhận, trả HẾT mà Folio chung còn vướng, hoặc ô giờ chung sai. */
  get runLocked(): boolean {
    return this.hotelChanged || this.busy || this.previewing || this.stale || this.count === 0 || (this.warned > 0 && !this.acknowledged)
      || !!this.allOutText || this.form.get(this.timeKey)!.invalid;
  }
  /** Tên thao tác (Check-in / Check-out) đã dịch, ghép vào chữ nút chạy. */
  private get opName(): string { return this.translate.instant(`reservation.batch.op.${this.isIn ? 'checkIn' : 'checkOut'}`); }

  /** Phòng đã qua bước này (hoặc đã huỷ): không xét, chỉ nói số lượng. */
  get excludedText(): string {
    const n = this.totalRooms - this.targets.length;
    return n > 0 ? this.translate.instant(`reservation.allRooms.excluded.${this.data.op}`, { n }) : '';
  }

  /** Tên phòng của một dòng: «Phòng <mã>», hoặc nhãn «chưa gán phòng» khi phòng-đơn chưa có mã phòng. */
  roomText(row: AllRoomsRow): string {
    return row.room.roomCode ? this.translate.instant('reservation.label.room', { code: row.room.roomCode }) : this.translate.instant('reservation.grid.unassigned');
  }
  /** Dòng phụ dưới tên phòng: hạng phòng và số khách, nối bằng « · » (phần trống bị bỏ). */
  roomInfo(row: AllRoomsRow): string {
    return [row.room.roomTypeName ?? '', this.translate.instant('reservation.allRooms.guests', { n: row.room.guestCount })].filter((x) => !!x).join(' · ');
  }
  /** Tên chip lọc theo nhóm, đã dịch: nhóm «làm được» đặt tên theo thao tác, các nhóm vướng đặt tên theo mã nhóm. */
  groupName(group: string): string {
    return this.translate.instant(group === ALL_ROOMS_READY ? `reservation.allRooms.ready.${this.data.op}` : `reservation.allRooms.group.${group}`);
  }
  /** Câu «vì sao» của dòng: phòng ở nhóm chưa Check-in dùng câu cố định, các dòng khác dùng câu lý do do máy chủ trả về. */
  reasonText(row: AllRoomsRow): string {
    return row.group === ALL_ROOMS_NOT_IN ? this.translate.instant('reservation.allRooms.notCheckedInReason') : row.reason;
  }
  /** Biểu tượng của nút gỡ vướng theo loại vướng (khách, giấy tờ, gán phòng, Folio, ngày, giữ phòng). */
  fixIcon(fix: AllRoomsFix): string { return FIX_ICON[fix]; }
  /** Có hiện nút gỡ vướng không: dòng có cách gỡ, chưa đổi khách sạn và hộp đơn cho phép (quyền + trạng thái phòng-đơn). */
  canFix(row: AllRoomsRow): boolean { return !!row.fix && !this.hotelChanged && this.data.canFix(row.fix, row.room); }
  /** Đóng cửa sổ rồi để hộp đơn mở đúng thao tác gỡ cho phòng này. */
  fix(row: AllRoomsRow): void {
    if (!row.fix || !this.canFix(row)) return;
    this.dialogRef?.close();
    this.data.onFix(row.fix, row.room);
  }

  /** Chọn chip lọc: ghi nhớ nhóm đang xem rồi vẽ lại bảng. */
  pick(chip: StatusChip): void { this.filter = String(chip.key); this.applyFilter(); }

  /** Tick / bỏ tick MỘT phòng; phòng đang bị khoá (chưa làm được) thì bỏ qua. */
  toggle(row: AllRoomsRow, on: boolean): void {
    if (!row.ok) return;
    const next = new Set(this.selection);
    if (on) next.add(row.id); else next.delete(row.id);
    this.setSelection(next);
  }

  /** Tick tất cả phòng làm được, hoặc bỏ tick hết. */
  toggleAll(on: boolean): void { this.setSelection(new Set(on ? allRoomsReadyIds(this.allRows) : [])); }

  /** Nạp: ngày hệ thống → MỌI phòng-đơn của đơn → xem trước. `keepTime` = nạp lại sau lượt chạy bị từ chối, giữ giờ người dùng đã nhập. */
  async load(keepTime = false): Promise<void> {
    if (this.hotelChanged) return;
    this.loadFailed = false;
    // nạp lại: GIỮ bảng đang xem (không khung xương, không nháy), chỉ khoá nút chạy tới khi có bản mới
    if (keepTime) this.stale = true; else this.loadGate.start();
    const turn = this.turn;
    try {
      const context = await firstValueFrom(this.service.formContext());
      if (this.readStopped(turn)) return;
      this.context = this.responseAdapter.payload<ReservationFormContextDTO>(context);
      this.marks = receiveMarks(this.context?.timeMarks);
      const rooms = await this.fetchRooms();
      if (this.readStopped(turn)) return;
      if (!rooms) { this.loadFailed = true; return; }
      this.totalRooms = rooms.length;
      this.targets = allRoomsTargets(this.data.op, rooms);
      if (!keepTime) this.form.get(this.timeKey)!.setValue(timeOfStamp(this.isIn ? checkInDefaultOf(this.marks, this.hourly) : this.marks?.actualDefault), { emitEvent: false });   // giờ chung mặc định = mốc mặc định của máy chủ (decisions #101, A-233)
      await this.runPreview();
      // máy chủ từ chối GIỜ (đồng hồ máy lệch) ⇒ KHÔNG phải lỗi nạp: giữ ô giờ để người dùng thấy câu lỗi và sửa
      if (!this.preview && allRoomsPreviewIds(this.data.op, this.targets).length && !this.form.get(this.timeKey)!.invalid) this.loadFailed = true;
    } catch {
      this.loadFailed = true;
    } finally {
      if (!keepTime) this.loadGate.stop();
      this.cdr.markForCheck();
    }
  }

  /** Lấy MỌI phòng-đơn của đơn, từng trang 100 dòng (tối đa 50 trang); máy chủ từ chối ⇒ null. */
  private async fetchRooms(): Promise<ReservationRoomDTO[] | null> {
    const all: ReservationRoomDTO[] = [];
    for (let page = 1; page <= 50; page++) {
      const res = await firstValueFrom(this.service.rooms({ reservationId: this.data.reservationId, pageIndex: page, pageSize: ROOMS_PAGE }));
      if (!this.responseAdapter.mutation(res as never).ok) return null;
      const paged = this.responseAdapter.paged<ReservationRoomDTO>(res as never);
      all.push(...(paged.rows ?? []));
      if (!paged.rows?.length || all.length >= paged.total) break;
    }
    return all;
  }

  /** Xem trước (không ghi) mọi phòng đúng trạng thái đầu vào với giờ chung đang nhập; chỉ lượt mới nhất được áp. */
  async runPreview(): Promise<void> {
    if (this.hotelChanged) return;
    const ids = allRoomsPreviewIds(this.data.op, this.targets);
    const seq = ++this.previewSeq;
    if (!ids.length) { this.applyPreview(null, null); return; }
    const time = this.form.get(this.timeKey)!.value;
    const actual = composeActual(this.marks?.actualDefault, time);
    const payload = buildPreview(this.data.reservationId, this.data.op, { reservationRoomIds: ids, actualCheckInTime: actual, actualCheckOutTime: actual });
    this.previewing = true;
    const turn = this.turn;
    try {
      const res = await firstValueFrom(this.service.batchPreview(payload));
      if (this.readStopped(turn) || seq !== this.previewSeq) return;
      if (this.form.get(this.timeKey)!.value !== time) return;   // giờ đã đổi trong lúc chờ ⇒ bỏ bản cũ, giữ «stale» tới lượt sau
      const outcome = this.responseAdapter.mutation(res);
      const dto = outcome.ok ? this.responseAdapter.payload<BatchPreviewDTO>(res) : null;
      if (!dto) {
        // lỗi của ô giờ chung ⇒ câu máy chủ TRÊN ô; còn lại ⇒ ghi chú đầu thân. Bản cũ vẫn «stale» ⇒ nút chạy khoá
        if (!(outcome.field && placeServerFieldError(this.form, outcome.field, outcome.message))) this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.batch.previewFailed') };
        return;
      }
      this.topNote = null;
      this.stale = false;
      this.applyPreview(dto, payload);
    } catch {
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      if (seq === this.previewSeq) this.previewing = false;
      this.cdr.markForCheck();
    }
  }

  /** Áp bản xem trước (null = không phòng nào cần xem trước): dựng lại các dòng, giữ lựa chọn cũ nếu còn hợp lệ, dựng chip theo nhóm rồi lọc lại bảng. */
  private applyPreview(preview: BatchPreviewDTO | null, payload: BatchPreviewPayload | null): void {
    const previous = this.allRows.length ? { ready: new Set(allRoomsReadyIds(this.allRows)), selected: this.selection } : null;
    this.preview = preview;
    this.previewPayload = payload;
    this.allRows = allRoomsRows(this.data.op, this.targets, preview);
    this.setSelection(allRoomsSelection(this.allRows, previous));
    this.chips = [
      { key: 'all', id: null, name: this.translate.instant('reservation.allRooms.all'), count: this.allRows.length },
      ...allRoomsGroups(this.allRows).map((g, i): StatusChip => ({ key: g.group, id: i + 1, name: this.groupName(g.group), count: g.count })),
    ];
    if (!this.chips.some((c) => c.key === this.filter)) this.filter = 'all';
    this.applyFilter();
  }

  /** Lọc dòng đang vẽ theo chip: «all» ⇒ mọi dòng, còn lại ⇒ chỉ nhóm đó. */
  private applyFilter(): void { this.rows = this.filter === 'all' ? this.allRows : this.allRows.filter((r) => r.group === this.filter); }

  /** Đổi lựa chọn: có thêm phòng cảnh báo ⇒ phải đánh dấu «đã đọc» lại; ô lý do bắt buộc theo phòng đang tick. */
  private setSelection(next: Set<number>): void {
    this.selection = next;
    const warnings = this.allRows.filter((r) => r.ok && !!r.reason && next.has(r.id)).map((r) => `${r.id}:${r.reason}`);
    if (warnings.some((w) => !this.seenWarnings.has(w))) this.acknowledged = false;
    this.seenWarnings = new Set(warnings);
    this.syncReason();
    this.cdr.markForCheck();
  }

  /** Ô lý do chung bắt buộc đúng khi máy chủ đòi lý do và còn phòng cảnh báo đang tick; đổi trạng thái bắt buộc thì cập nhật kiểm tra, dấu * và nhãn của ô. */
  private syncReason(): void {
    const reason = this.form.get('reason')!;
    const required = this.needsReason;
    if (reason.hasValidator(Validators.required) === required) return;
    reason.setValidators(required ? [Validators.required, Validators.maxLength(BATCH_REASON_MAX)] : []);
    reason.updateValueAndValidity({ emitEvent: false });
    this.updateControlOptionsValueByName('reason');   // dấu * theo Validators vừa đổi ⇒ dựng lại ControlOptions rồi gắn lại nhãn
    this.relabel('reason');
  }

  /** Gắn lại khoá nhãn của ô về nhóm nhãn của hộp lô (sau khi ControlOptions được dựng lại). */
  private relabel(name: string): void {
    const options = this.controlOptions?.[name];
    if (options) options.label = `reservation.batch.form.${name}`;
  }

  /** Chạy CHỈ phòng đang tick; máy chủ từ chối ⇒ nạp lại bảng cho đúng hiện trạng (giữ câu lỗi). */
  async run(): Promise<void> {
    const payload = this.previewPayload;
    if (!payload || this.runLocked) return;
    const reason = this.form.get('reason')!;
    if (this.needsReason && (!cleanReason(reason.value) || reason.invalid)) { reason.markAsTouched(); this.cdr.markForCheck(); return; }
    const draft = runPayloadOf({ ...payload, reservationRoomIds: allRoomsRunIds(this.allRows, this.selection) }, this.needsReason ? reason.value : null, [], this.acknowledged, '');
    const op = this.data.op;
    const sent = await this.write<BatchResultDTO>(this.intentOf(`allrooms:${this.data.reservationId}:${op}`), draft, (requestId) => this.service.batchRun({ ...draft, requestId }),
      (saved) => resultMatches(saved, op, this.data.reservationId), 'reservation.batch.runFailed');
    if (sent.done && sent.saved) {
      this.result = sent.saved;
      this.step = 'result';
      this.data.onChanged?.();
    } else if (sent.kind !== 'lost' && sent.kind !== 'stopped') {
      // đã bị từ chối hẳn (không ghi gì). Mất phản hồi thì KHÔNG nạp lại: giữ đúng lựa chọn để bấm lại gửi cùng mã
      if (sent.saved?.resultCode === 'CONFIRM_REQUIRED') this.acknowledged = false;
      const note = this.topNote;
      await this.load(true);
      if (note) this.topNote = note;
    }
    this.cdr.markForCheck();
  }

  /** Mở lại bảng kết quả mới nhất của lô (đóng hộp không dừng lô — R-06-11-40). */
  refreshResult(): void {
    if (this.hotelChanged) return;
    const id = this.result?.batchIds[0];
    if (id) this.loadBatch(id);
  }
}
