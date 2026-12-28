// detail/reservation-price-edit.ts — PHIÊN «Sửa giá» của hộp chi tiết đơn (2.4.5): nháp giá, ô đang chọn, ô nhập trong lưới, «Áp cho n đêm», «Tra lại bảng giá», huỷ / lưu (A-238, K3-4).
// Trạng thái của phiên nằm ở đây; lưới, đơn và dịch vụ đọc qua `host`. Một thể hiện cho mỗi hộp.
import { AbstractControl, FormControl, FormGroup, ValidationErrors } from '@angular/forms';
import { Subscription, firstValueFrom, of } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import { UNSAVED_CHANGES_DIALOG_ID, confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { mustStop } from '../reservation.util';
import { ReservationRoomPricesResultDTO } from '../reservation.detail.model';
import { PRICE_INLINE_MAX, PRICE_MAX, PickResult, PriceDraft, applyPrice, applyRateChanges, cellKey, cellOf, dayKey, dayShort, draftSummary, editableKeys, lockText, parseCellKey, pickCell, pickColumn, pickRow, priceEditAllowed, priceValid, pruneDrafts, ratePreviewPayload, setCellPrice } from '../reservation.detail.util';
import { ReservationPriceSaveComponent, ReservationPriceSaveResult } from './reservation-price-save.component';
import type { ReservationDetailComponent, PriceRowView } from './reservation-detail.component';

/** Phần của hộp mà lớp này đọc / ghi (kiểu lấy từ chính component). */
export interface PriceEditHost {
  applyGridMode: ReservationDetailComponent['applyGridMode'];
  cdr: ReservationDetailComponent['cdr'];
  changed: ReservationDetailComponent['changed'];
  data: ReservationDetailComponent['data'];
  destroyed: ReservationDetailComponent['destroyed'];
  dialog: ReservationDetailComponent['dialog'];
  dialogRef: ReservationDetailComponent['dialogRef'];
  gSnack: ReservationDetailComponent['gSnack'];
  grid: ReservationDetailComponent['grid'];
  hasRole: ReservationDetailComponent['hasRole'];
  hotelChanged: ReservationDetailComponent['hotelChanged'];
  knownRooms: ReservationDetailComponent['knownRooms'];
  loadMoney: ReservationDetailComponent['loadMoney'];
  loadRooms: ReservationDetailComponent['loadRooms'];
  logVersion: ReservationDetailComponent['logVersion'];
  moduleName: ReservationDetailComponent['moduleName'];
  modulePrefix: ReservationDetailComponent['modulePrefix'];
  money: ReservationDetailComponent['money'];
  nightsToggle: ReservationDetailComponent['nightsToggle'];
  onRowClick: ReservationDetailComponent['onRowClick'];
  readOnly: ReservationDetailComponent['readOnly'];
  refreshGrid: ReservationDetailComponent['refreshGrid'];
  responseAdapter: ReservationDetailComponent['responseAdapter'];
  roleContext: ReservationDetailComponent['roleContext'];
  roomRefText: ReservationDetailComponent['roomRefText'];
  roomsPage: ReservationDetailComponent['roomsPage'];
  service: ReservationDetailComponent['service'];
  systemDate: ReservationDetailComponent['systemDate'];
  translate: ReservationDetailComponent['translate'];
}

export class ReservationPriceEdit {
  constructor(private readonly host: PriceEditHost) {}

  /** Gọi hàm `applyGridMode` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private applyGridMode(...args: Parameters<PriceEditHost['applyGridMode']>): ReturnType<PriceEditHost['applyGridMode']> { return this.host.applyGridMode(...args); }
  /** Đọc / ghi `cdr` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get cdr(): PriceEditHost['cdr'] { return this.host.cdr; }
  /** Gọi hàm `changed` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private changed(...args: Parameters<PriceEditHost['changed']>): ReturnType<PriceEditHost['changed']> { return this.host.changed(...args); }
  /** Đọc / ghi `data` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get data(): PriceEditHost['data'] { return this.host.data; }
  /** Đọc / ghi `destroyed` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get destroyed(): PriceEditHost['destroyed'] { return this.host.destroyed; }
  /** Đọc / ghi `dialog` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get dialog(): PriceEditHost['dialog'] { return this.host.dialog; }
  /** Đọc / ghi `dialogRef` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get dialogRef(): PriceEditHost['dialogRef'] { return this.host.dialogRef; }
  /** Đọc / ghi `gSnack` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get gSnack(): PriceEditHost['gSnack'] { return this.host.gSnack; }
  /** Đọc / ghi `grid` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get grid(): PriceEditHost['grid'] { return this.host.grid; }
  /** Gọi hàm `hasRole` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private hasRole(...args: Parameters<PriceEditHost['hasRole']>): ReturnType<PriceEditHost['hasRole']> { return this.host.hasRole(...args); }
  /** Đọc / ghi `hotelChanged` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get hotelChanged(): PriceEditHost['hotelChanged'] { return this.host.hotelChanged; }
  /** Đọc / ghi `knownRooms` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get knownRooms(): PriceEditHost['knownRooms'] { return this.host.knownRooms; }
  /** Gọi hàm `loadMoney` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private loadMoney(...args: Parameters<PriceEditHost['loadMoney']>): ReturnType<PriceEditHost['loadMoney']> { return this.host.loadMoney(...args); }
  /** Gọi hàm `loadRooms` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private loadRooms(...args: Parameters<PriceEditHost['loadRooms']>): ReturnType<PriceEditHost['loadRooms']> { return this.host.loadRooms(...args); }
  /** Đọc / ghi `logVersion` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get logVersion(): PriceEditHost['logVersion'] { return this.host.logVersion; }
  /** Đọc / ghi `logVersion` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private set logVersion(value: PriceEditHost['logVersion']) { this.host.logVersion = value; }
  /** Đọc / ghi `moduleName` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get moduleName(): PriceEditHost['moduleName'] { return this.host.moduleName; }
  /** Đọc / ghi `modulePrefix` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get modulePrefix(): PriceEditHost['modulePrefix'] { return this.host.modulePrefix; }
  /** Gọi hàm `money` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private money(...args: Parameters<PriceEditHost['money']>): ReturnType<PriceEditHost['money']> { return this.host.money(...args); }
  /** Đọc / ghi `nightsToggle` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get nightsToggle(): PriceEditHost['nightsToggle'] { return this.host.nightsToggle; }
  /** Gọi hàm `onRowClick` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private onRowClick(...args: Parameters<PriceEditHost['onRowClick']>): ReturnType<PriceEditHost['onRowClick']> { return this.host.onRowClick(...args); }
  /** Đọc / ghi `readOnly` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get readOnly(): PriceEditHost['readOnly'] { return this.host.readOnly; }
  /** Gọi hàm `refreshGrid` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private refreshGrid(...args: Parameters<PriceEditHost['refreshGrid']>): ReturnType<PriceEditHost['refreshGrid']> { return this.host.refreshGrid(...args); }
  /** Đọc / ghi `responseAdapter` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get responseAdapter(): PriceEditHost['responseAdapter'] { return this.host.responseAdapter; }
  /** Đọc / ghi `roleContext` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get roleContext(): PriceEditHost['roleContext'] { return this.host.roleContext; }
  /** Gọi hàm `roomRefText` CỦA màn chi tiết đơn (gọi thẳng trên `host`, không lấy hàm ra rồi gọi — mất `this`). */
  private roomRefText(...args: Parameters<PriceEditHost['roomRefText']>): ReturnType<PriceEditHost['roomRefText']> { return this.host.roomRefText(...args); }
  /** Đọc / ghi `roomsPage` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get roomsPage(): PriceEditHost['roomsPage'] { return this.host.roomsPage; }
  /** Đọc / ghi `service` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get service(): PriceEditHost['service'] { return this.host.service; }
  /** Đọc / ghi `systemDate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get systemDate(): PriceEditHost['systemDate'] { return this.host.systemDate; }
  /** Đọc / ghi `translate` trên màn chi tiết đơn — lớp tách không giữ bản sao. */
  private get translate(): PriceEditHost['translate'] { return this.host.translate; }
  // ── Chế độ «Sửa giá» (2.4.5) ──
  editing = false;

  drafts = new Map<string, PriceDraft>();

  picked = new Set<string>();

  /** Đêm khoá người dùng đã chạm (câu đã dịch) — mục «Đêm không sửa được». */
  skippedLines: string[] = [];

  /** Ngày hệ thống lúc bật Sửa giá — `expectedDate` của lệnh (máy chủ từ chối ERR-DAY khi qua ngày). */
  private editDate: string | null = null;

  /** Ô nhập TRONG lưới (mỗi ô sửa được một FormControl — validator tiền của lõi có hiệu lực, không [ngModel]); vượt PRICE_INLINE_MAX ⇒ chỉ chọn ô + nhập ở bảng «Sửa giá». */
  priceForm = new FormGroup<Record<string, FormControl<number | null>>>({});

  priceOptions: Record<string, ControlOptions> = {};

  inlineInputs = false;

  /** Ô nhập trong lưới đang sai (giá không hợp lệ) ⇒ khoá «Lưu giá…», viền đỏ trên đúng ô. */
  badCells = new Set<string>();

  /** Ô «Giá mới / đêm» của bảng «Sửa giá». */
  applyForm = new FormGroup({ price: new FormControl<number | null>(null, [(c: AbstractControl): ValidationErrors | null => (c.value === null || priceValid(c.value) ? null : { priceInvalid: { messageKey: 'reservation.price.invalid' } })]) });

  applyOptions = new ControlOptions({ form: this.applyForm, key: 'price', min: 0, max: PRICE_MAX, label: 'reservation.price.newPrice' });

  rateBusy = false;

  priceSubs = new Subscription();

  /** Nút tên phòng ở ô Phòng-đơn (điểm vào bàn phím): xem ⇒ chọn dòng; sửa giá ⇒ chọn mọi đêm sửa được của dòng (Ctrl / Shift = cộng dồn). */
  onRoomCell(row: PriceRowView, event: MouseEvent | KeyboardEvent): void {
    event.stopPropagation();
    if (!this.editing) { this.onRowClick(row); return; }
    this.takePick(pickRow(this.grid, this.picked, row.id, event.ctrlKey || event.shiftKey || event.metaKey));
  }

  /** Bấm ô đêm khi sửa giá: chọn MỘT ô (Ctrl / Shift = thêm / bớt); ô khoá không chọn được ⇒ lý do vào «Đêm không sửa được». */
  onCellClick(row: PriceRowView, day: string, event: MouseEvent): void {
    if (!this.editing) return;
    event.stopPropagation();
    const additive = event.ctrlKey || event.shiftKey || event.metaKey;
    const key = cellKey(row.id, day);
    if (!additive && this.picked.size === 1 && this.picked.has(key)) return;   // bấm lại ô đang gõ: giữ
    this.takePick(pickCell(this.grid, this.picked, key, additive));
  }

  /** «Chọn cả đêm» (lõi chưa cho bấm tiêu đề cột — GAP-5): mọi dòng sửa được của đêm. */
  pickNight(day: string, event: MouseEvent): void {
    if (!this.editing) return;
    this.takePick(pickColumn(this.grid, this.picked, day, event.ctrlKey || event.shiftKey || event.metaKey));
  }

  /** Bỏ chọn mọi ô. */
  clearPick(): void { this.picked = new Set<string>(); this.refreshGrid(); }

  /** Áp kết quả chọn + ghi đêm khoá đã chạm. */
  private takePick(result: PickResult): void {
    this.picked = result.picked;
    for (const s of result.skipped) {
      const line = this.skipLine(s.key, s.code);
      if (!this.skippedLines.includes(line)) this.skippedLines = [...this.skippedLines, line];
    }
    const prices = [...this.picked].map((k) => this.priceOfKey(k)).filter((p): p is number => p !== null);
    if (prices.length && new Set(prices).size === 1) this.applyForm.controls.price.setValue(prices[0], { emitEvent: false });
    this.refreshGrid();
    this.cdr.markForCheck();
  }

  /** «P.301 07/12 — Đã ghi tiền phòng …» cho danh sách đêm khoá. */
  private skipLine(key: string, code: string): string {
    const [id, day] = key.split('|');
    const row = this.grid?.rows.find((r) => r.reservationRoomId === Number(id));
    const label = this.roomRefText(row?.roomCode, id);
    const lt = lockText(code, day || '', this.systemDate);
    return `${label}${day ? ' ' + dayShort(day) : ''} — ${this.translate.instant(`reservation.price.lock.${lt.code}`, lt.params)}`;
  }

  /** Giá đang hiện của ô theo khoá (nháp thắng). */
  private priceOfKey(key: string): number | null {
    const p = parseCellKey(key);
    const row = p ? this.grid?.rows.find((r) => r.reservationRoomId === p.reservationRoomId) : undefined;
    const cell = row && p ? cellOf(row, p.day) : undefined;
    return cell ? (this.drafts.get(key)?.price ?? cell.price) : null;
  }

  /** «Giá hiện tại» của các ô đang chọn: một giá hoặc «min – max». */
  get pickedPriceText(): string {
    const prices = [...this.picked].map((k) => this.priceOfKey(k)).filter((p): p is number => p !== null);
    if (!prices.length) return '—';
    const min = Math.min(...prices);
    const max = Math.max(...prices);
    return min === max ? this.money(min) : `${this.money(min)} – ${this.money(max)}`;
  }

  /** Danh sách ngắn các ô đang chọn «P.301 07/12, …» (≤ 8). */
  get pickedNames(): string {
    const names = [...this.picked].sort().slice(0, 8).map((k) => {
      const p = parseCellKey(k);
      const row = p ? this.grid?.rows.find((r) => r.reservationRoomId === p.reservationRoomId) : undefined;
      return p ? `${this.roomRefText(row?.roomCode, p.reservationRoomId)} ${dayShort(p.day)}` : k;
    });
    return names.join(', ') + (this.picked.size > 8 ? ', …' : '');
  }

  // ───────────── Chế độ «Sửa giá» (2.4.5 — quyền EditRoomPrice) ─────────────

  /** Có quyền sửa giá theo đêm (M06-F04-EDIT_ROOM_PRICE, sso-121). */
  get priceEditPermitted(): boolean { return this.hasRole(this.data.roleKey.EditRoomPrice); }

  /**
   * Nút «Sửa giá»: có quyền, đơn không chỉ xem, trang có ít nhất một ô sửa được (đêm thuê ngày chưa khoá).
   * #118 (dev CHỐT 2026-12-06): CHỈ khi đang xem MỌI đêm (`nightsToggle.all`) — chế độ «hôm nay» không hiện, và `startEdit` (điểm vào duy nhất) tự chặn theo getter này; lưới chỉ có 1 đêm
   * thì «hôm nay» = «tất cả» ⇒ vẫn sửa được (không ngõ cụt).
   */
  get priceEditVisible(): boolean { return !this.editing && this.nightsToggle.all && priceEditAllowed({ permitted: this.priceEditPermitted, readOnly: this.readOnly, grid: this.grid }); }

  /** Tóm tắt thanh lưu (n đêm · m phòng · chênh lệch · tổng trang mới). */
  get summary(): { nights: number; rooms: number; diff: number; newTotal: number } { return draftSummary(this.grid, this.drafts); }

  /** «Lưu giá…» khoá: khách sạn đổi · chưa có nháp · còn ô nhập sai. */
  get saveOpenBlocked(): boolean { return this.hotelChanged || this.summary.nights === 0 || this.badCells.size > 0; }

  /** Bật Sửa giá: chốt ngày hệ thống, dựng ô nhập trong lưới (≤ PRICE_INLINE_MAX), khoá chọn lô / phân trang / chip. */
  startEdit(): void {
    if (!this.priceEditVisible) return;
    this.editing = true;
    this.editDate = dayKey(this.grid?.systemDate ?? this.systemDate);
    this.drafts = new Map();
    this.picked = new Set();
    this.skippedLines = [];
    this.badCells = new Set();
    this.applyForm.reset({ price: null });
    this.buildPriceControls();
    this.syncCloseGuard();
    this.applyGridMode();
  }

  /** Mỗi ô sửa được một FormControl (validator: nguyên đồng 0..PRICE_MAX); gõ ⇒ nháp giá tay; gõ lại đúng giá cũ ⇒ bỏ nháp. */
  private buildPriceControls(): void {
    this.priceSubs.unsubscribe();
    this.priceSubs = new Subscription();
    const keys = editableKeys(this.grid);
    this.inlineInputs = keys.length > 0 && keys.length <= PRICE_INLINE_MAX;
    const controls: Record<string, FormControl<number | null>> = {};
    if (this.inlineInputs) {
      for (const key of keys) {
        const control = new FormControl<number | null>(this.priceOfKey(key), [(c: AbstractControl): ValidationErrors | null => (c.value === null || priceValid(c.value) ? null : { priceInvalid: { messageKey: 'reservation.price.invalid' } })]);
        controls[key] = control;
        this.priceSubs.add(control.valueChanges.subscribe(() => this.onInlinePrice(key, control)));
      }
    }
    this.priceForm = new FormGroup(controls);
    const options: Record<string, ControlOptions> = {};
    for (const key of Object.keys(controls)) options[key] = new ControlOptions({ form: this.priceForm, key, min: 0, max: PRICE_MAX });
    this.priceOptions = options;
  }

  /** Một lần gõ ô giá trong lưới: sai ⇒ đánh dấu ô (viền đỏ, khoá Lưu), GIỮ nháp trước; trống ⇒ bỏ nháp; đúng ⇒ nháp (bằng giá cũ ⇒ bỏ nháp). */
  private onInlinePrice(key: string, control: AbstractControl): void {
    const errors = control.errors;
    const value = control.value;
    const bad = new Set(this.badCells);
    if (errors && Object.keys(errors).length > 0) {
      bad.add(key);
    } else {
      bad.delete(key);
      if (value === null || value === undefined || value === '') { const next = new Map(this.drafts); next.delete(key); this.drafts = next; } else this.drafts = setCellPrice(this.grid, this.drafts, key, value);
    }
    this.badCells = bad;
    this.syncCloseGuard();
    this.refreshGrid();
    this.cdr.markForCheck();
  }

  /** Đặt lại giá trị ô nhập theo nháp (sau Áp / Tra lại / Huỷ) — không phát sự kiện gõ. */
  private syncInlineValues(): void {
    for (const [key, control] of Object.entries(this.priceForm.controls)) control.setValue(this.priceOfKey(key), { emitEvent: false });
  }

  /** «Áp cho n đêm»: giá tay cho mọi ô đang chọn (ô khoá đã bị loại khi chọn). Giá sai ⇒ lỗi đỏ trên ô «Giá mới». */
  applyToPicked(): void {
    const control = this.applyForm.controls.price;
    control.markAsTouched();
    if (!this.editing || this.picked.size === 0 || control.invalid || !priceValid(control.value)) return;
    this.drafts = applyPrice(this.grid, this.drafts, this.picked, control.value);
    for (const k of this.picked) this.badCells.delete(k);
    this.syncInlineValues();
    this.syncCloseGuard();
    this.refreshGrid();
  }

  /** «Tra lại bảng giá»: xem trước ở máy chủ (price null) cho các ô đang chọn ⇒ nháp = giá bảng giá theo nhóm nguồn khách hiện tại; đêm thiếu giá / bị loại ⇒ liệt kê. */
  async rateToPicked(): Promise<void> {
    if (!this.editing || this.picked.size === 0 || this.rateBusy || this.hotelChanged) return;
    this.rateBusy = true;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.previewRoomPrices(ratePreviewPayload(this.data.id, this.grid, this.picked)));
      if (this.hotelChanged || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID)) || !this.editing) return;
      const outcome = this.responseAdapter.mutation(res);
      const dto = this.responseAdapter.payload<ReservationRoomPricesResultDTO>(res);
      if (outcome.ok && dto) this.drafts = applyRateChanges(this.grid, this.drafts, dto.changes);
      for (const e of [...(dto?.excluded ?? []), ...(dto?.missingRate ?? [])]) {
        const day = dayKey(e.date);
        const line = `${this.roomRefText(e.roomCode, e.reservationRoomId)}${day ? ' ' + dayShort(day) : ''} — ${e.message || e.reason}`;
        if (!this.skippedLines.includes(line)) this.skippedLines = [...this.skippedLines, line];
      }
      if (!outcome.ok) this.gSnack.warn({ title: outcome.message || this.translate.instant('reservation.price.previewFailed'), duration: 6000 });
      this.syncInlineValues();
      this.syncCloseGuard();
      this.refreshGrid();
    } catch {
      this.gSnack.warn({ title: this.translate.instant('reservation.price.previewFailed') });
    } finally {
      this.rateBusy = false;
      this.cdr.markForCheck();
    }
  }

  /** «Huỷ thay đổi»: còn nháp ⇒ hỏi «Bỏ n thay đổi giá chưa lưu?» (confirmDiscard của lõi) rồi thoát chế độ. */
  async cancelEdit(): Promise<void> {
    if (!this.editing) return;
    if (this.drafts.size > 0 && !(await this.confirmDropDrafts())) return;
    this.exitEdit();
  }

  /** Thoát chế độ Sửa giá (bỏ nháp, ô nhập, chọn ô). */
  private exitEdit(): void {
    this.editing = false;
    this.drafts = new Map();
    this.picked = new Set();
    this.skippedLines = [];
    this.badCells = new Set();
    this.priceSubs.unsubscribe();
    this.priceSubs = new Subscription();
    this.priceForm = new FormGroup({});
    this.priceOptions = {};
    this.syncCloseGuard();
    this.applyGridMode();
  }

  /** Hỏi bỏ nháp (một hộp mỗi lúc — UNSAVED_CHANGES_DIALOG_ID). */
  private async confirmDropDrafts(): Promise<boolean> {
    const n = this.drafts.size;
    return !!(await firstValueFrom(confirmDiscard(this.dialog, this.translate, { message: this.translate.instant('reservation.price.discard', { n }) })));
  }

  /** × đầu hộp ([canClose]): còn nháp giá ⇒ hỏi trước khi đóng. */
  readonly canCloseDialog = async (): Promise<boolean> => (this.editing && this.drafts.size > 0 ? this.confirmDropDrafts() : true);

  /** Còn nháp ⇒ Esc / bấm nền KHÔNG đóng hộp (chỉ × — có hỏi). */
  private syncCloseGuard(): void {
    if (this.dialogRef) this.dialogRef.disableClose = this.editing && this.drafts.size > 0;
  }

  /** Nạp lại lưới khi đang sửa (sau ERR-STATE / lưu trùng ở nơi khác): giữ nháp còn hợp lệ, dựng lại ô nhập. */
  resyncEdit(): void {
    this.drafts = pruneDrafts(this.grid, this.drafts);
    const keys = new Set(editableKeys(this.grid));
    this.picked = new Set([...this.picked].filter((k) => keys.has(k)));
    this.buildPriceControls();
    this.syncCloseGuard();
  }

  /** «Lưu giá…» ⇒ hộp «Lưu giá theo đêm» (dialog-md, xem trước + lý do); lưu xong ⇒ thoát chế độ, nạp lại lưới + dải đầu + Lịch sử. */
  openSave(): void {
    if (!this.editing || this.saveOpenBlocked || !this.grid) return;
    const ref = this.dialog.open(ReservationPriceSaveComponent, {
      data: {
        modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.afterPriceWrite(),
        reservationId: this.data.id, grid: this.grid, drafts: new Map(this.drafts), expectedDate: this.editDate, skipped: [...this.skippedLines], roomIds: [...this.knownRooms.keys()],
      },
      autoFocus: false, panelClass: ['dialog-md'], disableClose: true,
    });
    ref.afterClosed().subscribe((result: ReservationPriceSaveResult | undefined) => {
      if (this.destroyed) return;
      if (result?.kind === 'saved') {
        this.exitEdit();
        this.changed();
      } else if (result?.kind === 'stale') {
        this.gSnack.warn({ title: result.message || this.translate.instant('reservation.price.stale'), duration: 6000 });
        this.afterPriceWrite();
      }
      this.cdr.markForCheck();
    });
  }

  /** Sau lệnh giá bị từ chối vì dữ liệu cũ / kết quả cũ: nạp lại trang lưới (giữ nháp còn hợp lệ) + tiền + Lịch sử. */
  private afterPriceWrite(): void {
    if (this.hotelChanged) return;
    const turn = this.roleContext.currentDepartment;
    this.logVersion++;
    this.loadRooms(turn, this.roomsPage, 'write');
    this.loadMoney(turn);
  }
}
