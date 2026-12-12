// detail/reservation-history-tab.component.ts — tab «Lịch sử» của hộp chi tiết đơn (ui-design-detail.md 2.6, DT-6; dev chốt UI-06-01-10 ngoại lệ D1): dòng thời gian GỘP ba nguồn
// (nhật ký đơn adm.Log · giá · đổi phòng RoomMoveHistory · hàng loạt BatchOperation) từ B5 GetHistory — máy chủ tách câu nhật ký và lọc theo quyền (`allowedKinds`), FE KHÔNG phân tích chuỗi.
// v2 (dev CHỐT 2026-12-04, decisions #108 — V2-15…18, UI-06-01-19 BẢNG): lọc loại = ct-choice-group cỡ sm KHÔNG số (chỉ loại máy chủ cho xem; ≤ 1 loại ⇒ không vẽ) · ô «Mọi phòng / P.xxx»
// cỡ sm, bề rộng --rv-w-room · «Nhật ký đầy đủ» phải hàng (hộp Nhật ký hành động của lõi — quyền ActivityLogs/Index) · BẢNG g-simple-table dense «Thời điểm · Phòng · Việc · Người làm»
// (mới nhất trên cùng; cột Việc co giãn, chữ xuống dòng — D1c) · mục HÀNG LOẠT: tiêu đề + dòng số từ i18n SẴN CÓ `reservation.batch.op.*` (V2-17) · thiếu quyền nhật ký ⇒ một dòng
// giải thích (V2-18, GIỮ #90) · «Tải thêm» 50 mục / lượt (con trỏ mờ). Đổi khách sạn ⇒ không nạp lại (`frozen`).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, EventEmitter, Input, OnChanges, OnDestroy, Output, SimpleChanges, inject } from '@angular/core';
import { Subscription } from 'rxjs';
import { LoadGate } from '../../../shared/stable-load.util';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { cellDateTime } from '@ui/base/base-main-module.component';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { RoleContextService } from '@core/services/role-context.service';
import { HISTORY_KINDS, ReservationHistoryItemDTO, ReservationHistoryPageDTO } from '../reservation.detail.model';
import { batchHistoryView, batchOpOfAction, historyHiddenByRole, historyKindOptions, historyKindsParam, mergeHistory, userText } from '../reservation.detail.util';
import { BATCH_OP_KEYS } from '../reservation.batch.model';
import { batchStatusPill } from '../reservation.band.util';
import { mustStop } from '../reservation.util';
import { ReservationService } from '../reservation.service';

/** Số mục mỗi lượt «Tải thêm» (B5 take ≤ 100). */
export const HISTORY_TAKE = 50;

@Component({
  selector: 'app-reservation-history-tab',
  templateUrl: './reservation-history-tab.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  // Hàng lọc (V2-15): .g-cluster của lõi + bề rộng ô Phòng theo biến đầu khối (U11) + khoảng đẩy «Nhật ký đầy đủ» sang phải. Ô Việc: các dòng xếp dọc, chữ xuống dòng (D1c). Chỉ token.
  styles: [`
    :host { --rv-w-room: 220px; }
    /* Nhãn nổi của ô viền (outline) nhô lên trên viền ô — tab cuộn trong .rv-scroll (overflow) nên chừa đệm trên kẻo nhãn «Phòng» bị cắt (ảnh chụp kiểm 2026-12-04). */
    .rv-hfilter { padding-block-start: var(--g-space-2); }
    .rv-hroom { width: var(--rv-w-room); }
    /* Khung bảng tự bọc (bảng [framed]=false): .g-table-wrap của lõi rộng 100% + viền 1px theo content-box ⇒ tràn 2px, hiện thanh cuộn ngang ở .rv-scroll. */
    .rv-hwrap { box-sizing: border-box; }
    .rv-hspacer { flex: 1 1 auto; }
    .rv-hwhat { display: flex; flex-direction: column; gap: 2px; min-width: 0; white-space: normal; }
    .rv-hwhat__title { flex-wrap: nowrap; }
  `],
})
export class ReservationHistoryTabComponent implements OnChanges, OnDestroy {
  @Input({ required: true }) reservationId!: number;
  /** Tăng sau mỗi lần ghi của hộp đơn ⇒ nạp lại từ đầu. */
  @Input() version = 0;
  @Input() frozen = false;
  /** Phòng-đơn của đơn đã biết (ô chọn «Mọi phòng / P.xxx» có danh sách ngay). */
  @Input() roomOptions: { id: number; name: string }[] = [];
  /** Lọc sẵn một phòng-đơn (bảng điều khiển phòng «xem Lịch sử»). */
  @Input() roomId: number | null = null;
  /** Có quyền ActivityLogs/Index ⇒ nút «Nhật ký đầy đủ». */
  @Input() fullLogAllowed = false;
  /** Có quyền BatchLog ⇒ nút «Xem kết quả lô». */
  @Input() batchAllowed = false;
  @Output() openBatch = new EventEmitter<{ batchId: number; op: number }>();
  @Output() openFullLog = new EventEmitter<void>();
  @Output() roomIdChange = new EventEmitter<number | null>();

  private readonly service = inject(ReservationService);
  private readonly adapter = inject(RESPONSE_ADAPTER);
  private readonly roleContext = inject(RoleContextService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private sub: Subscription | null = null;
  private destroyed = false;

  /** Trạng thái nạp. Gán 'loading' ⇒ bật `loadGate` (khung xương có trễ — chống nháy khi mở tab, features/shared/stable-load.util.ts). */
  get loadState(): 'loading' | 'ready' | 'error' { return this.loadStateValue; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: trạng thái mới. Trả về: không. */
  set loadState(value: 'loading' | 'ready' | 'error') { this.loadStateValue = value; this.loadGate.set(value === 'loading'); }
  private loadStateValue: 'loading' | 'ready' | 'error' = 'loading';
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  loadingMore = false;
  items: ReservationHistoryItemDTO[] = [];
  hasMore = false;
  private nextCursor: string | null = null;
  /** Phòng lọc của lượt nạp gần nhất (tránh nạp hai lần khi hộp đơn đẩy lại đúng giá trị ô chọn vừa phát). */
  private loadedRoomId: number | null = null;
  allowedKinds: string[] = [...HISTORY_KINDS];
  /** Đã có `allowedKinds` của MÁY CHỦ (nit #109): trước phản hồi đầu KHÔNG vẽ nhóm nút loại / dòng giải thích — hết nháy 5 nút rồi co lại. */
  private kindsKnown = false;
  /** Loại đang lọc; null = mọi loại được xem. */
  kind: string | null = null;
  /** Nút phân đoạn loại (V2-15): «Tất cả» + loại được xem; ≤ 1 loại ⇒ rỗng (không vẽ). Dựng khi đổi `allowedKinds` (mảng giữ nguyên giữa các vòng kiểm). */
  kindOptions: { id: string; name: string }[] = [];
  /** Máy chủ bỏ LOG / PRICE vì vai trò thiếu quyền Nhật ký hành động (#90) ⇒ dòng giải thích V2-18. */
  hiddenByRole = false;
  readonly trackItem = (_: number, item: ReservationHistoryItemDTO): string => item.key;
  /** Cột bảng (V2-16): Thời điểm (không xuống dòng) · Phòng («—» khi mục cấp đơn) · Việc (co giãn) · Người làm · nút kết quả lô (không khai bề rộng — L10). */
  readonly columns: SimpleTableColumn<ReservationHistoryItemDTO>[] = [
    { key: 'at', label: 'reservation.history.col.at', width: '160px', cell: cellDateTime() },
    { key: 'roomLabel', label: 'reservation.history.col.room', width: '96px', value: (r) => r.roomLabel || '—' },
    { key: 'what', label: 'reservation.history.col.what' },
    { key: 'user', label: 'reservation.history.col.user', width: '168px', value: (r) => userText(r.createdUserObject, r.createdUser, (k, p) => this.translate.instant(k, p)) ?? '—' },   // nit #109: hết «#id» cứng
    { key: 'act', label: 'reservation.history.col.act', hideLabel: true, align: 'end' },
  ];

  /** Nạp lại từ đầu khi đổi đơn / phiên bản / phòng lọc sẵn (phòng do chính ô chọn của tab vừa đổi — đã nạp — thì không nạp lần hai). */
  ngOnChanges(changes: SimpleChanges): void {
    const roomOnly = !!changes['roomId'] && !changes['reservationId'] && !changes['version'];
    // #110 C4: đổi đơn ⇒ đặt lại kindsKnown TRƯỚC load(false) — phản hồi về đồng bộ (bộ nhớ đệm) không bị ghi đè «chưa biết» sau khi đã biết
    if (changes['reservationId']) { this.kindsKnown = false; this.buildKinds(); }
    if (changes['reservationId'] || changes['version'] || (roomOnly && this.roomId !== this.loadedRoomId)) this.load(false);
    if (changes['roomOptions'] || !this.roomChoices.length) this.buildRoomChoices();
  }

  /** Ô Phòng (V2-15): mục đầu «Mọi phòng» = id 0 NẰM TRONG danh sách — `ct-select-for-storage plain` không vẽ `placeholderOptionSelect` (danh sách = dataSource). */
  roomChoices: { id: number; name: string }[] = [];
  /** Dựng danh sách ô Phòng: «Mọi phòng» (0) rồi các phòng-đơn hộp đơn truyền vào. */
  private buildRoomChoices(): void {
    this.roomChoices = [{ id: 0, name: this.translate.instant('reservation.history.allRooms') }, ...this.roomOptions];
  }

  /** Huỷ lượt nạp đang bay. */
  ngOnDestroy(): void { this.destroyed = true; this.sub?.unsubscribe(); this.loadGate.dispose(); }

  /** Nạp một lượt: `more` = nối tiếp con trỏ («Tải thêm»), ngược lại từ đầu. */
  load(more: boolean): void {
    if (this.frozen) return;
    this.sub?.unsubscribe();
    if (more) this.loadingMore = true; else { this.loadState = 'loading'; this.nextCursor = null; this.loadedRoomId = this.roomId; }
    const turn = this.roleContext.currentDepartment;
    const params: Record<string, unknown> = { reservationId: this.reservationId, take: HISTORY_TAKE };
    const kinds = historyKindsParam(this.kind, this.allowedKinds);
    if (kinds) params['kinds'] = kinds;
    if (this.roomId) params['reservationRoomId'] = this.roomId;
    if (more && this.nextCursor) params['cursor'] = this.nextCursor;
    this.sub = this.service.history(params).subscribe({
      next: (res) => {
        if (this.frozen || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const ok = this.adapter.mutation(res).ok;
        const page = ok ? this.adapter.payload<ReservationHistoryPageDTO>(res) : null;
        this.loadingMore = false;
        if (!page) { if (!more) this.loadState = 'error'; this.cdr.markForCheck(); return; }
        this.items = more ? mergeHistory(this.items, page.items) : page.items;
        this.hasMore = page.hasMore && !!page.nextCursor;
        this.nextCursor = page.nextCursor ?? null;
        if (!more || page.allowedKinds) { if (page.allowedKinds) this.allowedKinds = page.allowedKinds; this.kindsKnown = true; this.buildKinds(); }
        this.loadState = 'ready';
        this.cdr.markForCheck();
      },
      error: () => { this.loadingMore = false; if (!more) this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /**
   * Nút phân đoạn loại (V2-15 — KHÔNG số: máy chủ không đếm theo loại, hết dấu «–» của chip; phiếu lõi P-2) + cờ dòng giải thích V2-18. Chưa có phản hồi đầu (`kindsKnown`) ⇒ rỗng
   * (nit #109: không vẽ 5 nút mặc định rồi co lại khi máy chủ trả `allowedKinds` hẹp hơn).
   */
  private buildKinds(): void {
    const kinds = this.kindsKnown ? historyKindOptions(this.allowedKinds, HISTORY_KINDS) : [];
    this.kindOptions = kinds.map((k) => ({ id: k, name: this.translate.instant(`reservation.history.kind.${k}`) }));
    this.hiddenByRole = this.kindsKnown && historyHiddenByRole(this.allowedKinds);
  }

  /** Chọn loại («all» = mọi loại được xem). */
  selectKind(value: unknown): void {
    if (this.frozen) return;
    const next = typeof value === 'string' && value !== 'all' ? value : null;
    if (next === this.kind) return;
    this.kind = next;
    this.load(false);
  }

  /** Ô chọn phòng: 0 = Mọi phòng. */
  setRoom(value: unknown): void {
    if (this.frozen) return;
    const id = typeof value === 'number' && value > 0 ? value : null;
    if (id === this.roomId) return;
    this.roomId = id;
    this.roomIdChange.emit(id);
    this.load(false);
  }

  /** Tiêu đề mục: HÀNG LOẠT ⇒ «Đổi ngày trả (hàng loạt)» từ khoá i18n SẴN CÓ `reservation.batch.op.*` (V2-17 — hết tên enum thô); loại lạ / mục khác ⇒ chữ máy chủ. */
  titleOf(item: ReservationHistoryItemDTO): string {
    const view = batchHistoryView(item);
    const key = view ? BATCH_OP_KEYS[view.op] : undefined;
    return key ? this.translate.instant('reservation.history.batchTitle', { op: this.translate.instant(`reservation.batch.op.${key}`) }) : item.title;
  }
  /** Dòng số của mục HÀNG LOẠT «4 phòng · xong 4 · lỗi 0» (batchTotal / batchProcessed / batchErrors của DTO); mục khác ⇒ rỗng. */
  batchLine(item: ReservationHistoryItemDTO): string {
    const view = batchHistoryView(item);
    return view ? this.translate.instant('reservation.history.batchLine', { total: view.total, ok: view.ok, errors: view.errors }) : '';
  }
  /** Pill trạng thái lô cạnh tiêu đề mục HÀNG LOẠT (`batchStatus` của DTO); mục khác / không có trạng thái ⇒ null. */
  batchBadge(item: ReservationHistoryItemDTO): ReturnType<typeof batchStatusPill> { return item.kind === 'BATCH' ? batchStatusPill(item.batchStatus) : null; }
  /** Icon theo loại (màu theo loại, luôn kèm chữ tiêu đề). */
  iconOf(kind: string): string { return ({ LOG: 'edit_note', MONEY: 'payments', PRICE: 'price_change', MOVE: 'swap_horiz', BATCH: 'auto_awesome' } as Record<string, string>)[kind] ?? 'history'; }
  /** Màu icon theo loại (luôn kèm chữ tiêu đề + tên loại cho trình đọc màn hình). */
  toneOf(kind: string): string { return ({ LOG: 'g-text--primary', MONEY: 'g-text--success', PRICE: 'g-text--warn', MOVE: 'g-text--info', BATCH: 'g-text--warn' } as Record<string, string>)[kind] ?? 'g-text--muted'; }
  /** Mục hàng loạt mở được kết quả lô (có quyền + biết loại lô). */
  batchOp(item: ReservationHistoryItemDTO): number | null { return this.batchAllowed && item.kind === 'BATCH' && item.batchId ? batchOpOfAction(item.action) : null; }
  /** Mở hộp kết quả lô hiện có. */
  openBatchOf(item: ReservationHistoryItemDTO): void {
    const op = this.batchOp(item);
    if (op !== null && item.batchId) this.openBatch.emit({ batchId: item.batchId, op });
  }
}
