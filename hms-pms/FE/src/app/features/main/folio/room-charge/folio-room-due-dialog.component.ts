// room-charge/folio-room-due-dialog.component.ts — hộp «Tiền phòng» của MỘT đơn (form-dialog xl; F-08-06 K14, quyền PostRoomCharge; decisions #104): một nút «Tiền phòng» ⇒ liệt kê sẵn mọi khoản CÒN THIẾU của mọi phòng
// đang ở trong đơn (tiền đêm · tiền giờ · phí Check-in sớm · phí Check-out muộn), tích sẵn khoản ghi được. Tiền giờ / phí Check-out muộn của phòng chưa Check-out chờ «Nhập giờ ra» (R-08-06-10).
// Số tiền LUÔN do máy chủ tính (RoomChargePreview) và tính lại lúc ghi. Ghi = mỗi loại một lô (khoản có giờ ra nhập tay một lô riêng), mã chống lặp theo Ý ĐỊNH của từng lô (lessons #22). Ghi hết ⇒ đóng hộp;
// còn khoản chưa ghi ⇒ nạp lại danh sách: khoản đã ghi biến mất, khoản còn lại hiện số tiền mới — không có bảng kết quả / nút Thử lại riêng. Tính cả khách sạn là hộp khác (folio-room-charge-dialog).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { stampToDate, toStamp } from '../../reservation/reservation.form.util';
import { TimeMarks, liveServerNow, receiveMarks } from '../../reservation/time-marks.util';
import type { CommandOutcome, RequestIntent } from '../../../shared/request-intent.util';
import { ReadyHolder, takeReady } from '../../../shared/stable-load.util';
import { FOLIO_ROW_CODES, FOLIO_TEXT_MAX, FolioBatchResultDTO, FolioRoomChargePreviewDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { fieldKey, fingerprintOf, folioMoney, postPageOf } from '../folio.util';
import { newFolioIntent, sendWithIntent } from '../folio.intent';
import { buildRoomChargePayload, canPickRoomCharge, folioWhereText, roomChargeTimeIssue, roomCodeIndex } from '../folio.dot3.util';
import {
  RoomDueBatch, RoomDueList, RoomDueOutcome, RoomDueRow, dueBatches, dueOutcome, dueSummary, isDuePicked, needsDueTime, roomDueKey, toggleAllDue, toggleDue, withDueTime, withoutDueTime,
} from '../folio.room-due.util';
import { RoomDueLoadError, loadRoomDue } from './folio-room-due.load';

export type FolioRoomDueData = FolioWriteData & ReadyHolder<RoomDueList>;

/** Một lần bấm Ghi: các lô đã có bảng kết quả + lý do dừng giữa chừng (nếu có). */
interface DueSend {
  sent: { batch: RoomDueBatch; result: FolioBatchResultDTO }[];
  last: unknown;
  rejected: { outcome: CommandOutcome; batch: RoomDueBatch } | null;
  /** Câu máy chủ khi ngày hệ thống đổi giữa chừng. */
  dayMessage: string;
  /** Có lô máy chủ trả bảng kết quả CŨ của cùng mã. */
  replayed: boolean;
  lost: boolean;
}

@Component({
  selector: 'app-folio-room-due-dialog',
  templateUrl: './folio-room-due-dialog.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioRoomDueDialogComponent extends FolioWriteBase implements OnInit {
  list: RoomDueList | null = null;
  rows: RoomDueRow[] = [];
  /** Khoản người dùng bỏ tích; khoản ghi được không nằm ở đây thì đang tích. */
  off: ReadonlySet<string> = new Set();
  /** Khoản đang mở ô «Giờ ra»; null = ẩn ô. */
  timeKey: string | null = null;
  /** Câu của máy chủ khi lượt nạp đầu bị từ chối. */
  loadMessage: string | undefined;
  readonly columns: SimpleTableColumn<RoomDueRow>[] = [
    { key: 'pick', label: 'folio.roomDue.col.pick', hideLabel: true, width: '5rem' },
    { key: 'room', label: 'folio.roomDue.col.room', value: (item) => item.row.roomCode ?? '—' },
    { key: 'item', label: 'folio.roomDue.col.item', width: '11rem' },
    { key: 'stay', label: 'folio.roomDue.col.stay', width: '12.5rem' },
    { key: 'total', label: 'folio.roomDue.col.total', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'note', label: 'folio.roomDue.col.note' },
  ];
  readonly trackDue = (_index: number, item: RoomDueRow): string => item.key;
  readonly needsTime = needsDueTime;
  readonly noCheckout = FOLIO_ROW_CODES.NoCheckout;

  /** Mốc giờ máy chủ của lần tính gần nhất (A-233): cận ô «Giờ ra». */
  private marks: TimeMarks | null = null;
  /** Mỗi lô (loại + các phòng) một ý định: mất phản hồi rồi bấm lại đúng các khoản đó ⇒ dùng lại đúng mã; đổi khoản ⇒ mã khác (máy chủ không nhận hai danh sách dòng cho một mã). */
  private readonly intents = new Map<string, RequestIntent>();
  private loadSeq = 0;
  private quoteSeq = 0;
  private listBusy = false;
  private quoteBusy = false;
  private readonly destroy = inject(DestroyRef);

  /** Dựng form: Trang và Ghi chú dùng chung cho mọi khoản của lần ghi (R-08-06-20), ô «Giờ ra» của khoản đang mở. */
  constructor(
    dialogRef: MatDialogRef<FolioRoomDueDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioRoomDueData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `roomdue:${data.reservationId}`);
    this.form = this.fb.group({
      page: [postPageOf(data.page), [Validators.required, rangeWithMessage(1, 99, 'folio.err.page')]],
      note: [null, [Validators.maxLength(FOLIO_TEXT_MAX)]],
      checkoutTime: [null as Date | null, (c: AbstractControl) => this.checkoutIssue(c)],
    });
  }

  /** Lỗi ô «Giờ ra» đặt NGAY trên ô (ẩn ô ⇒ không có lỗi). A-233, R-08-06-10: cận tương lai là GIỜ MÁY CHỦ + thời gian trôi, không cắt ở cuối ngày hệ thống; chưa có mốc ⇒ máy chủ quyết. */
  private checkoutIssue(control: AbstractControl): ValidationErrors | null {
    if (!this.form || this.timeKey === null) return null;
    const item = this.rows.find((r) => r.key === this.timeKey);
    const issue = roomChargeTimeIssue(toStamp(control.value), item?.row.inTime ?? null, liveServerNow(this.marks) ?? '9999-12-31T23:59');
    return issue ? { checkoutTime: { messageKey: `folio.err.checkoutTime.${issue}` } } : null;
  }

  /** Gắn nhãn, nghe ô «Giờ ra» rồi nạp danh sách (dùng kết quả M1 nạp trước nếu có). */
  ngOnInit(): void {
    this.initFormWithDto();
    this.form.get('checkoutTime')!.valueChanges.pipe(takeUntilDestroyed(this.destroy)).subscribe(() => this.onTimeChanged());
    this.load();
  }

  // ───────────────────────────── Danh sách khoản ─────────────────────────────

  /** Đang nạp danh sách hoặc đang tính lại theo giờ ra: khoá nút Ghi. */
  get busy(): boolean { return this.listBusy || this.quoteBusy; }

  /** Nạp các khoản còn thiếu. Lần đầu: khung xương / lỗi + Thử lại; nạp lại sau khi ghi: giữ danh sách và câu báo đang hiện tới khi bản mới về. */
  load(): void {
    const seq = ++this.loadSeq;
    const turn = this.turn;
    if (this.list === null) this.loadState = 'loading';
    this.listBusy = true;
    const read = (res: unknown): FolioRoomChargePreviewDTO | null => (this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null);
    takeReady(this.data, () => loadRoomDue(this.service, this.reservationId, read)).pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next: (list) => {
        if (seq !== this.loadSeq || this.readStopped(turn)) return;
        this.closeTime();
        this.list = list;
        this.rows = list.rows;
        this.loadState = 'ready';
        this.listBusy = false;
        this.cdr.markForCheck();
      },
      error: (err: unknown) => {
        if (seq !== this.loadSeq || this.readStopped(turn)) return;
        this.listBusy = false;
        this.loadMessage = (err instanceof RoomDueLoadError && err.message) || undefined;
        const text = this.loadMessage ?? this.translate.instant('folio.roomDue.loadError');
        if (this.list === null) this.loadState = 'failed';
        else this.topNote = { tone: 'error', text: [this.topNote?.text, text].filter(Boolean).join(' ') };
        this.cdr.markForCheck();
      },
    });
  }

  /** Nơi ghi: một Folio thì nói tên Folio đó, nhiều phòng thì «Folio của từng phòng» (Folio đích của từng dòng do máy chủ chọn — DC-17). */
  get whereText(): string {
    const ids = [...new Set(this.rows.map((r) => r.row.folioReservationRoomId ?? 0))];
    if (ids.length > 1) return this.translate.instant('folio.roomDue.eachRoom');
    return folioWhereText(ids[0], roomCodeIndex({ rows: this.rows.map((r) => r.row), selection: [] }), (key, params) => this.translate.instant(key, params));
  }

  /** Câu khi không còn khoản nào. Có loại chưa gán dịch vụ thì KHÔNG nói «đã ghi đủ»: loại đó chưa hề được tính. */
  get emptyKey(): string {
    if (this.list?.unconfigured.length) return 'folio.roomDue.noneConfigured';
    return this.list?.already ? 'folio.roomDue.allPosted' : 'folio.roomDue.none';
  }

  /** Tên các loại chưa gán dịch vụ (không tính được nên phải nói ra). */
  get unconfiguredText(): string { return (this.list?.unconfigured ?? []).map((b) => this.translate.instant(`folio.roomDue.kind.${b}`)).join(', '); }

  /** Số khoản và tổng tiền đang tích. */
  get summary(): { count: number; total: number } { return dueSummary(this.rows, this.off); }

  /** Khoản ghi được (có số tiền, không chờ giờ ra, không lỗi). */
  canPick(item: RoomDueRow): boolean { return canPickRoomCharge(item.row); }

  /** Khoản đang tích. */
  isPicked(item: RoomDueRow): boolean { return isDuePicked(item, this.off); }

  /** Tích / bỏ tích một khoản. */
  toggle(item: RoomDueRow): void { this.off = toggleDue(this.off, item.key); }

  /** Trạng thái công tắc ở đầu bảng: bật khi mọi khoản ghi được đang chọn. */
  get headState(): { all: boolean; any: boolean } {
    const pickable = this.rows.filter((r) => this.canPick(r)).length;
    return { all: pickable > 0 && this.summary.count === pickable, any: pickable > 0 };
  }

  /** Công tắc ở đầu bảng: chọn hết / bỏ hết. */
  toggleAll(): void { this.off = toggleAllDue(this.rows, this.off); }

  // ───────────────────────────── Giờ ra của một khoản ─────────────────────────────

  /** Khoản đang mở ô «Giờ ra». */
  get timeItem(): RoomDueRow | null { return this.rows.find((r) => r.key === this.timeKey) ?? null; }

  /** «Nhập giờ ra» / «Sửa giờ ra»: mở ô cho khoản này; chưa có giờ thì hỏi máy chủ mốc mặc định rồi tính luôn theo mốc đó. */
  enterTime(item: RoomDueRow): void {
    this.timeKey = item.key;
    this.setTime(item.time);
    if (item.time === null) this.quote(item, null);
  }

  /** Bỏ giờ ra đã nhập: khoản trở lại chỉ xem. */
  dropTime(): void {
    const key = this.timeKey;
    this.closeTime();
    if (key !== null) this.rows = withoutDueTime(this.rows, key);
  }

  /** Đóng ô «Giờ ra» và bỏ lượt tính đang bay. */
  private closeTime(): void {
    this.quoteSeq++;
    this.quoteBusy = false;
    this.timeKey = null;
    this.setTime(null);
  }

  /** Đặt ô «Giờ ra» không phát sự kiện. */
  private setTime(stamp: string | null): void {
    this.form.get('checkoutTime')!.reset(stamp ? stampToDate(stamp) : null, { emitEvent: false });
  }

  /** Người dùng đổi «Giờ ra»: ô còn lỗi ⇒ khoản về chỉ xem (không ghi theo giờ cũ); hợp lệ ⇒ máy chủ tính lại. */
  private onTimeChanged(): void {
    const item = this.timeItem;
    if (!item) return;
    const control = this.form.get('checkoutTime')!;
    if (control.invalid) {
      this.quoteSeq++;
      this.quoteBusy = false;
      this.rows = withoutDueTime(this.rows, item.key);
    } else this.quote(item, toStamp(control.value));
    this.cdr.markForCheck();
  }

  /** Máy chủ tính MỘT khoản theo giờ ra; `time` trống = lấy mốc mặc định của máy chủ (như hộp Check-out) rồi tính theo mốc đó. */
  private quote(item: RoomDueRow, time: string | null): void {
    const seq = ++this.quoteSeq;
    const turn = this.turn;
    this.quoteBusy = true;
    this.service.roomChargePreview({ bindingCode: item.binding, reservationId: this.reservationId, reservationRoomId: item.row.reservationRoomId, checkoutTime: time, pageIndex: 1, pageSize: 1 })
      .pipe(takeUntilDestroyed(this.destroy)).subscribe({
        next: (res) => {
          if (seq !== this.quoteSeq || this.readStopped(turn)) return;
          const outcome = this.responseAdapter.mutation(res);
          const dto = outcome.ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null;
          if (dto) this.applyQuote(item, time, dto);
          else this.quoteFailed(item, outcome.field, outcome.message);
          this.cdr.markForCheck();
        },
        error: () => {
          if (seq !== this.quoteSeq || this.readStopped(turn)) return;
          this.quoteFailed(item, null, '');
          this.cdr.markForCheck();
        },
      });
  }

  /** Nhận kết quả tính một khoản: có giờ ⇒ thay dòng và tích sẵn; lượt hỏi mốc ⇒ đặt mốc vào ô rồi tính tiếp; phòng không còn thiếu giờ ra ⇒ nạp lại cả danh sách. */
  private applyQuote(item: RoomDueRow, time: string | null, dto: FolioRoomChargePreviewDTO): void {
    this.marks = receiveMarks(dto.timeMarks);
    if (time === null) {
      const start = toStamp(dto.defaultCheckoutTime);
      if (!start) { this.closeTime(); this.load(); return; }
      this.setTime(start);
      this.quote(item, toStamp(this.form.get('checkoutTime')!.value));
      return;
    }
    this.quoteBusy = false;
    this.rows = withDueTime(this.rows, item.key, dto, time);
    if (this.off.has(item.key)) this.off = toggleDue(this.off, item.key);
    this.form.get('checkoutTime')!.updateValueAndValidity({ emitEvent: false });
  }

  /** Không tính được theo giờ này: khoản về chỉ xem; lỗi của ô «Giờ ra» đặt lên ô, còn lại hiện ở đầu hộp. */
  private quoteFailed(item: RoomDueRow, field: string | null | undefined, message: string | null | undefined): void {
    this.quoteBusy = false;
    this.rows = withoutDueTime(this.rows, item.key);
    if (!placeServerFieldError(this.form, fieldKey(field ?? ''), message)) this.topNote = { tone: 'error', text: message || this.translate.instant('folio.roomDue.loadError') };
  }

  // ───────────────────────────── Ghi ─────────────────────────────

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking || this.saving || this.busy) return null;
    const date = this.list?.date;
    if (!date || this.summary.count === 0) return this.errorResult(this.translate.instant('folio.roomDue.nothingPicked'));
    if (!this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.commit(date);
  };

  /** Xác nhận MỘT lần cho cả tập đang tích (R-08-06-27) rồi ghi. Ghi hết ⇒ trả kết quả cho chân hộp (báo + đóng); còn khoản chưa ghi ⇒ nói rõ rồi nạp lại danh sách. */
  private async commit(date: string): Promise<any> {
    const turn = this.turn;
    const { page, note } = this.form.getRawValue() as { page: number; note: string | null };
    const { count, total } = this.summary;
    const batches = dueBatches(this.rows, this.off, this.list!.perBatch);
    const path = [this.whereText, this.translate.instant('folio.ctx.page', { n: page })];
    const ok = await this.confirmWrite(this.translate.instant('folio.roomDue.save'), this.translate.instant('folio.roomDue.count', { n: count }), folioMoney(total), path, page);
    if (!ok || this.afterAwaitStopped(turn)) return null;
    const done = await this.sendAll(batches, page, note, date, turn);
    if (this.readStopped(turn)) return null;
    if (done.rejected && done.sent.length === 0 && this.placeRejected(done.rejected)) return null;
    const out = dueOutcome(done.sent);
    this.data.onChanged?.();
    if (!done.rejected && !done.lost && !done.replayed && out.issues.length === 0 && out.duplicate === 0) {
      return { ...(done.last as object), message: this.translate.instant('folio.roomDue.posted', { n: out.posted, total: folioMoney(out.total) }) };
    }
    this.topNote = { tone: done.rejected ? 'error' : 'warn', text: this.leftText(out, done) };
    this.load();
    return null;
  }

  /** Lô đầu bị từ chối vì một ô: đặt lỗi lên ô. Lỗi giờ ra chỉ đặt khi ô «Giờ ra» đang mở cho đúng khoản đó; còn lại nói ở đầu hộp. */
  private placeRejected({ outcome, batch }: NonNullable<DueSend['rejected']>): boolean {
    const field = fieldKey(outcome.field);
    if (field === 'checkoutTime' && roomDueKey(batch.binding, batch.lines[0].reservationRoomId) !== this.timeKey) return false;
    return placeServerFieldError(this.form, field, outcome.message);
  }

  /** Gửi lần lượt từng lô; dừng ở lô bị từ chối, khi ngày hệ thống đổi hoặc mất phản hồi — các lô sau không gửi. */
  private async sendAll(batches: readonly RoomDueBatch[], page: number, note: string | null, date: string, turn: unknown): Promise<DueSend> {
    const done: DueSend = { sent: [], last: null, rejected: null, dayMessage: '', replayed: false, lost: false };
    this.saving = true;
    this.topNote = null;
    try {
      for (const batch of batches) {
        const draft = buildRoomChargePayload(batch.binding, batch.lines, page, note, date, this.reservationId, batch.checkoutTime, null, '');
        const reply = await sendWithIntent(this.intentOf(batch, date), fingerprintOf(draft), (requestId) => this.service.postRoomCharge({ ...draft, requestId }));
        const result = this.responseAdapter.payload<FolioBatchResultDTO>(reply.res);
        if (!reply.outcome.ok || !result) { done.rejected = { outcome: reply.outcome, batch }; break; }
        done.sent.push({ batch, result });
        done.last = reply.res;
        done.replayed ||= reply.outcome.duplicate;
        if (result.resultCode === FOLIO_ROW_CODES.ErrDay) { done.dayMessage = reply.outcome.message; break; }
        if (this.readStopped(turn)) break;
      }
    } catch {
      done.lost = true;   // lỗi mạng: mã của lô được giữ, bấm lại đúng các khoản đó dùng lại đúng mã
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
    return done;
  }

  /** Ý định của một lô, giữ trong suốt lần mở hộp. Có ngày hệ thống trong khoá: sang ngày khác là khoản khác, không nhận lại kết quả của ngày trước. */
  private intentOf(batch: RoomDueBatch, date: string): RequestIntent {
    const key = `${date.slice(0, 10)}:${batch.binding}:${batch.lines.map((l) => l.reservationRoomId).join(',')}`;
    const known = this.intents.get(key);
    if (known) return known;
    const intent = newFolioIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `roomdue:${this.reservationId}:${key}`);
    this.intents.set(key, intent);
    return intent;
  }

  /** Câu ở đầu hộp khi chưa ghi hết: đã ghi được gì, còn khoản nào và vì sao (tên phòng + tên khoản, không mã kỹ thuật). */
  private leftText(out: RoomDueOutcome, done: DueSend): string {
    const t = (key: string, params?: object): string => this.translate.instant(key, params);
    const left = (binding: string, roomId: number, why: string): string => t('folio.roomDue.leftLine', {
      room: this.rows.find((r) => r.key === roomDueKey(binding, roomId))?.row.roomCode ?? '—', item: t(`folio.roomDue.kind.${binding}`), why: why.replace(/[.\s]+$/, ''),   // câu máy chủ có thể đã có dấu chấm
    });
    const parts: string[] = [];
    if (out.posted > 0) parts.push(t('folio.roomDue.posted', { n: out.posted, total: folioMoney(out.total) }) + '.');
    if (out.duplicate > 0) parts.push(t('folio.roomDue.postedElsewhere', { n: out.duplicate }));
    if (out.dayStopped) parts.push(done.dayMessage || t('folio.roomDue.dayChanged'));
    else for (const issue of out.issues) {
      parts.push(left(issue.binding, issue.reservationRoomId, issue.message || (issue.code ? t(`folio.rowCode.${issue.code}`) : t('folio.saveFailed'))));
    }
    if (done.rejected) {
      const { outcome, batch } = done.rejected;
      const why = outcome.message || t('folio.saveFailed');
      parts.push(batch.lines.length === 1 ? left(batch.binding, batch.lines[0].reservationRoomId, why) : why);
    }
    if (done.lost) parts.push(t('folio.roomDue.lost'));
    if (done.replayed) parts.push(t('folio.roomDue.replayed'));
    return parts.join(' ');
  }
}
