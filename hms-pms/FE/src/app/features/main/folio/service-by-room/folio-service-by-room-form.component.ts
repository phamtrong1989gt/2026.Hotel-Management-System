// service-by-room/folio-service-by-room-form.component.ts — M7 «Hộp Ghi dịch vụ theo số phòng» (form-dialog xl, MỘT hộp ba trạng thái «1 Nhập › 2 Xem trước › 3 Kết quả», dải chữ — KHÔNG mat-stepper; F-08-02 R-08-02-31…35,
// thao tác con của K13 ⇒ quyền PostService). Mở từ màn Folio của MỘT đơn: ô «Phòng» chọn trong các phòng-đơn ĐANG Ở của đơn. «Xem trước» = PostServiceByRoom(preview) — máy chủ trả Hợp lệ / Chặn kèm mã
// và số tiền (giá niêm yết, không chiết khấu); «Xác nhận và ghi» khoá khi bảng đã đổi sau lần xem trước hoặc còn dòng Chặn (decisions #44). Lô theo Ý ĐỊNH (lessons #22); Thử lại dòng lỗi / Tiếp tục
// = mã MỚI + mã lô gốc + ĐỦ dòng (decisions #41). KHÔNG SCSS riêng.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { FolioAmountQuery, FolioBatchResultDTO, FolioBatchRowDTO, FolioServiceOptionDTO } from '../folio.model';
import { amountQueryFromByRoomRow } from '../folio.amount.util';
import { FolioAmountSummaryComponent } from '../amount-summary/folio-amount-summary.component';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { fingerprintOf, folioMoney, folioTargetName, mustStop, postPageOf } from '../folio.util';
import { trackRowUid } from '../folio.row-uid.util';
import { sendWithIntent } from '../folio.intent';
import {
  BatchView, ServiceByRoomRow, batchRowTone, batchView, buildServiceByRoomPayload, newServiceByRoomRow, rowsSignature, serviceByRoomCanConfirm,
} from '../folio.dot3.util';

export interface FolioServiceByRoomData extends FolioWriteData {}

/** Phòng-đơn đang ở (Checkin) — trạng thái 3 của `EReservationRoomStatus`. */
const CHECKIN = 3;

@Component({
  selector: 'app-folio-service-by-room-form',
  templateUrl: './folio-service-by-room-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, FolioAmountSummaryComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioServiceByRoomFormComponent extends FolioWriteBase implements OnInit {
  step: 'input' | 'preview' | 'result' = 'input';
  rows: ServiceByRoomRow[] = [newServiceByRoomRow()];
  roomOptions: { id: number; name: string }[] = [];
  serviceOptions: { id: number; name: string }[] = [];
  preview: FolioBatchResultDTO | null = null;
  result: FolioBatchResultDTO | null = null;
  view: BatchView = batchView(null);
  readonly noRows: FolioBatchRowDTO[] = [];
  readonly inputColumns: SimpleTableColumn<ServiceByRoomRow>[] = [
    { key: 'room', label: 'folio.byRoom.col.room', width: '12rem' },
    { key: 'service', label: 'folio.byRoom.col.service' },
    { key: 'product', label: 'folio.byRoom.col.product', width: '10rem' },
    { key: 'quantity', label: 'folio.byRoom.col.quantity', type: 'number', width: '6.5rem' },
    { key: 'page', label: 'folio.byRoom.col.page', type: 'number', width: '5.5rem' },
    { key: 'check', label: 'folio.byRoom.col.check', width: '10rem' },
    { key: 'remove', label: 'folio.byRoom.removeRow', hideLabel: true, width: '3.5rem' },
  ];
  readonly resultColumns: SimpleTableColumn<FolioBatchRowDTO>[] = [
    { key: 'inputIndex', label: 'base.order', width: '4rem', value: (row) => row.inputIndex + 1 },
    { key: 'roomCode', label: 'folio.byRoom.col.room', value: (row) => this.roomCodeOf(row.reservationRoomId) },
    { key: 'total', label: 'folio.roomCharge.col.total', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'result', label: 'folio.batch.col.result' },
    { key: 'message', label: 'folio.batch.col.message' },
  ];
  /** Khoá theo dõi dòng nhập (uid theo dòng, không theo chỉ số): xoá dòng giữa không làm ô của dòng này nhận chữ của dòng khác (dev 2026-12-24, S4). */
  readonly trackRow = trackRowUid;
  readonly trackBatchRow = (_index: number, row: FolioBatchRowDTO): string => `${row.batchNo}|${row.itemNo}`;
  private previewSignature: string | null = null;
  private lastRows: ServiceByRoomRow[] = [];

  /** Dựng form (Trang mặc định của các dòng) và bộ giữ mã RequestIntent của lô theo đơn. */
  constructor(
    dialogRef: MatDialogRef<FolioServiceByRoomFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioServiceByRoomData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `byroom:${data.reservationId}`);
    this.form = this.fb.group({ page: [postPageOf(data.page), [Validators.required, rangeWithMessage(1, 99, 'folio.err.page')]] });
  }

  /** Gắn nhãn form rồi nạp dữ liệu đầu của hộp. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.load();
  }

  /** Tiêu đề hộp (đã dịch). */
  get titleText(): string { return this.translate.instant('folio.byRoom.title'); }

  /** Dòng sửa gần nhất — khối tóm tắt tiền (dev 2026-12-03) hiện cho dòng này; dòng đã xoá ⇒ dòng đầu. */
  private activeRow: ServiceByRoomRow | null = null;

  /** Dòng đang hiện ở khối tóm tắt tiền. */
  get amountRow(): ServiceByRoomRow | null { return this.activeRow && this.rows.includes(this.activeRow) ? this.activeRow : (this.rows[0] ?? null); }

  /** Tham số xem trước của dòng đang hiện (giá niêm yết, sản phẩm ⇒ một dòng sản phẩm — cùng cách máy chủ tính dòng lô). */
  get amountQuery(): FolioAmountQuery | null { return amountQueryFromByRoomRow(this.amountRow); }

  /** Nhãn khối tóm tắt: «Tiền dòng n · dịch vụ». */
  get amountLabel(): string {
    const row = this.amountRow;
    const service = this.serviceOptions.find((o) => o.id === row?.serviceId)?.name ?? '—';
    return this.translate.instant('folio.amountBox.rowTitle', { n: row ? this.rows.indexOf(row) + 1 : 1, service });
  }

  /** Nạp ngữ cảnh «service»: phòng-đơn ĐANG Ở của đơn + dịch vụ doanh thu (kèm sản phẩm). */
  load(): void {
    this.loadContext('service', null, (ctx) => {
      this.roomOptions = ctx.rooms.filter((r) => r.folioKey !== 0 && r.roomStatus === CHECKIN).map((r) => ({ id: r.folioKey, name: folioTargetName(r, (key, params) => this.translate.instant(key, params)) }));
      this.serviceOptions = ctx.services.map((s) => ({ id: s.id, name: `${s.serviceTypeName} › ${s.name}` }));
      this.cdr.markForCheck();
    });
  }

  /** Số phòng của một phòng-đơn (cột «Phòng» của bảng kết quả); chưa biết ⇒ «—». Id phòng-đơn không lên chữ chính (dev 2026-12-24, S1a). */
  roomCodeOf(reservationRoomId: number): string {
    return this.context?.rooms.find((r) => r.folioKey === reservationRoomId)?.roomCode ?? '—';
  }

  /** Đơn KHÔNG có phòng-đơn đang ở (H8): hộp chỉ còn câu nhắc + Đóng — không lưới nhập, không «Xem trước» (máy chủ vẫn kiểm lại khi gửi). */
  get noRoom(): boolean { return this.loadState === 'ready' && this.step !== 'result' && this.roomOptions.length === 0; }

  /** Dịch vụ của ngữ cảnh theo mã. */
  serviceOf(id: number | null): FolioServiceOptionDTO | null { return this.context?.services.find((s) => s.id === id) ?? null; }

  /** Sản phẩm chọn được của dịch vụ trên dòng (dịch vụ theo từng sản phẩm). */
  productOptions(row: ServiceByRoomRow): { id: number; name: string }[] {
    return (this.serviceOf(row.serviceId)?.products ?? []).map((p) => ({ id: p.productId, name: p.name }));
  }

  /** Sửa một ô của dòng; đổi dịch vụ ⇒ bỏ sản phẩm cũ. Mọi thay đổi làm bảng xem trước cũ hết hiệu lực. */
  setCell(row: ServiceByRoomRow, key: keyof ServiceByRoomRow, value: unknown): void {
    const n = value === '' || value === null || value === undefined ? null : Number(value);
    (row as unknown as Record<string, number | null>)[key] = n === null || Number.isNaN(n) ? null : n;
    if (key === 'serviceId') row.productId = null;
    this.activeRow = row;
    if (this.step === 'preview') this.step = 'input';
    this.cdr.markForCheck();
  }

  /** Thêm một dòng nhập trống. */
  addRow(): void {
    this.rows = [...this.rows, newServiceByRoomRow()];
    this.step = 'input';
  }

  /** Xoá MỘT dòng nhập (theo chính dòng đó, không theo chỉ số; còn ít nhất một dòng). */
  removeRow(row: ServiceByRoomRow): void {
    this.rows = this.rows.filter((r) => r !== row);
    if (this.rows.length === 0) this.rows = [newServiceByRoomRow()];
    this.step = 'input';
  }

  /** Dấu nội dung đang nhập — so với dấu của lần xem trước để biết bảng xem trước còn đúng không. */
  get signature(): string { return rowsSignature(this.rows, this.form?.get('page')?.value ?? null); }

  /** Nút xác nhận mở được (xem trước khớp nội dung, đủ điều kiện, có ngày hệ thống). */
  get canConfirm(): boolean { return serviceByRoomCanConfirm(this.preview, this.previewSignature, this.signature) && !!this.expectedDate; }

  /** Kết quả xem trước của một dòng nhập (máy chủ ghép theo vị trí nhập; bảng đổi ⇒ quay về bước nhập nên vị trí còn khớp). */
  previewRow(row: ServiceByRoomRow) {
    const index = this.rows.indexOf(row);
    return index < 0 ? null : (this.preview?.rows.find((r) => r.inputIndex === index) ?? null);
  }

  /** Tông màu nhãn kết quả của dòng lô. */
  tone(result: number): string { return batchRowTone(result); }

  /** «Xem trước» (không ghi, không khoá — R-08-02-32). */
  async runPreview(): Promise<void> {
    if (this.saving || !this.form.valid) return;
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const signature = this.signature;
    const payload = buildServiceByRoomPayload(this.rows, this.reservationId, this.form.get('page')!.value, this.expectedDate, true, null, null);
    this.service.postServiceByRoom(payload).subscribe({
      next: (res) => {
        this.saving = false;
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const dto = this.responseAdapter.payload<FolioBatchResultDTO>(res);
        if (this.responseAdapter.mutation(res).ok && dto) {
          this.preview = dto;
          this.previewSignature = signature;
          this.step = 'preview';
        } else {
          this.topNote = { tone: 'error', text: this.responseAdapter.mutation(res).message || this.translate.instant('folio.saveFailed') };
        }
        this.cdr.markForCheck();
      },
      error: () => {
        this.saving = false;
        this.cdr.markForCheck();
      },
    });
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking || this.saving || this.step === 'result') return null;
    if (!this.canConfirm) return this.errorResult(this.translate.instant('folio.byRoom.previewFirst'));
    return this.confirmAndSend(this.rows.map((r) => ({ ...r })), null);
  };

  /** Hỏi xác nhận (tiêu điểm «Tạo») rồi gửi lô theo ý định; Thử lại mang mã lô gốc. */
  private async confirmAndSend(rows: ServiceByRoomRow[], retryOf: string | null): Promise<null> {
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.byRoom.confirmTitle'),
      message: this.translate.instant('folio.byRoom.confirmMessage', { n: rows.length, total: folioMoney(this.preview?.total ?? 0) }),
      icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('folio.post.create'), cancelLabel: this.translate.instant('folio.back'), focusOk: true,
    });
    if (!ok || this.destroyed || !this.expectedDate) return null;
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const draft = buildServiceByRoomPayload(rows, this.reservationId, this.form.get('page')!.value, this.expectedDate, false, '', retryOf);
    try {
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.postServiceByRoom({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return null;
      const dto = this.responseAdapter.payload<FolioBatchResultDTO>(sent.res);
      if (sent.outcome.ok && dto) {
        this.result = dto;
        this.view = batchView(dto);
        this.step = 'result';
        if (!retryOf) this.lastRows = rows;
        if (this.view.dayStopped) this.topNote = { tone: 'warn', text: sent.outcome.message || this.translate.instant('folio.roomCharge.dayStopped') };
        if (this.view.processed > 0) this.data.onChanged?.();
      } else {
        this.topNote = { tone: 'error', text: sent.outcome.message || this.translate.instant('folio.saveFailed') };
        if (sent.outcome.code === 'ERR-DAY' || sent.outcome.code === 'ERR-STATE') this.load();
      }
    } catch {
      // lỗi mạng: GIỮ mã chờ để bấm lại cùng mã
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
    return null;
  }

  /** Thử lại dòng lỗi / «Xác nhận ngày mới và tiếp tục»: nạp lại ngày hệ thống rồi chạy lại CHÍNH lô (R-08-02-33, 34). */
  retry(): void {
    const root = this.result?.batchRequestId;
    if (!root || !this.view.canRetry || this.saving) return;
    this.loadContext('service', null, () => void this.confirmAndSend(this.lastRows, root));
  }

  /** Nhập lô mới (bảng trống). */
  restart(): void {
    this.rows = [newServiceByRoomRow()];
    this.preview = null;
    this.result = null;
    this.previewSignature = null;
    this.step = 'input';
    this.topNote = null;
  }
}
