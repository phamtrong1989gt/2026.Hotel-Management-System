// split/folio-split-form.component.ts — hộp «Chia cho các phòng» (F-08-05 R-08-05-27…36, lệnh `SplitPayment`; dev 2026-12-11): tách MỘT phiếu thu / đặt cọc sang các Folio đang mở để phí và tiền của từng phòng cân nhau.
// Điền sẵn theo số còn nợ; phần không chia ở lại bill cũ. Ngày, ca, hình thức thanh toán giữ nguyên. Một hộp xác nhận rồi gửi theo RequestIntent kèm Folio / trang của phiếu lúc mở.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { FolioPostResultDTO, FolioTransactionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioSplitLine, FolioSplitSummary, buildSplitPayload, splitLineKey, splitLines, splitSummary, trackSplitLine } from '../folio.split.util';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { folioMoney, folioSegments, hash53 } from '../folio.util';

export interface FolioSplitData extends FolioWriteData {
  /** Phiếu đang chọn. */
  row: FolioTransactionDTO;
}

@Component({
  selector: 'app-folio-split-form',
  templateUrl: './folio-split-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioSplitFormComponent extends FolioWriteBase implements OnInit {
  lines: FolioSplitLine[] = [];
  /** Khoá theo dõi dòng của bảng nơi nhận (Folio · trang · phòng tính). */
  readonly trackLine = trackSplitLine;
  summary: FolioSplitSummary = splitSummary([], 0);
  /** Nhãn và số của hàng chân «Ở lại bill cũ». */
  stayLabel = { key: 'folio.split.stay', params: { source: '' } };
  stayFooter = { amount: 0 };

  /** Cột của bảng nơi nhận; ô «Chia vào» là ô nhập (mẫu `gSimpleCell` ở template). */
  readonly columns: readonly SimpleTableColumn<FolioSplitLine>[] = [
    { key: 'name', label: 'folio.split.col.folio', value: (line) => this.lineName(line) },
    { key: 'debt', label: 'folio.split.col.debt', type: 'number', width: '9rem', format: (v) => (Number(v) > 0 ? folioMoney(Number(v)) : null) },
    {
      key: 'amount', label: 'folio.split.col.amount', type: 'number', width: '13rem', format: (v) => folioMoney(Number(v)),
      footerClass: (v) => (Number(v) < 0 ? 'g-text--error g-text--strong' : 'g-text--strong'),
    },
  ];

  /** Dựng bộ giữ mã RequestIntent riêng cho (chia, đơn, phiếu). */
  constructor(
    dialogRef: MatDialogRef<FolioSplitFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioSplitData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `split:${data.reservationId}:${hash53(String(data.row.id))}`);
    this.form = this.fb.group({});
  }

  /** Gắn nhãn rồi nạp ngữ cảnh (ngày hệ thống, Folio của đơn, số dư từng bill). */
  ngOnInit(): void {
    this.initFormWithDto();
    this.load();
  }

  /** Tiêu đề hộp. */
  get titleText(): string { return this.translate.instant('folio.split.title'); }

  /** Phiếu đang chia. */
  get row(): FolioTransactionDTO { return this.data.row; }

  /** Số tiền của phiếu (số dương). */
  get amount(): number { return -this.row.total; }

  /** Tên bill đang giữ phiếu: «Sổ quỹ chung · Trang 1». */
  get sourceName(): string {
    return this.pathOf(this.row.folioReservationRoomId ?? 0, this.row.page).join(' · ');
  }

  /** Tên một nơi nhận: «P.101 · Folio 10», thêm «Trang n» khi không phải trang 1. */
  lineName(line: FolioSplitLine): string {
    if (line.useRoomKey) {
      const room = line.card.roomCode ? this.translate.instant('folio.card.room', { room: line.card.roomCode }) : this.translate.instant('folio.card.noRoom');
      return this.translate.instant('folio.split.stayFor', { source: this.sourceName, room });
    }
    const path = folioSegments(line.card, line.folioKey, (key, params) => this.translate.instant(key, params));
    return (line.page === 1 ? path : [...path, this.translate.instant('folio.ctx.page', { n: line.page })]).join(' · ');
  }

  /** Nạp ngữ cảnh và dựng danh sách nơi nhận. */
  load(): void {
    this.loadContext('service', null, () => this.rebuild(false));
  }

  /** Số dư vừa nạp lại sau một lệnh bị từ chối: dựng lại danh sách, giữ số người dùng đã gõ. */
  protected override onContextReloaded(rejected: boolean): void {
    if (rejected) this.rebuild(true);
  }

  /** Người dùng đổi một ô số tiền. */
  setAmount(line: FolioSplitLine, value: number | null): void {
    line.amount = value;
    this.recount();
    this.form.markAsDirty();   // đóng hộp thì hỏi «bỏ thay đổi»
    this.cdr.markForCheck();
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || this.summary.issue !== null) return this.errorResult(this.translate.instant(this.summary.issue ? `folio.split.issue.${this.summary.issue}` : 'validate.format', { amount: folioMoney(this.amount) }));
    return this.save();
  };

  /** Danh sách nơi nhận theo số dư hiện tại. */
  private rebuild(keepTyped: boolean): void {
    if (!this.context) return;
    const key = splitLineKey;
    const typed = new Map(this.lines.map((l) => [key(l), l.amount]));
    this.lines = splitLines(this.context, { folioKey: this.row.folioReservationRoomId ?? 0, page: this.row.page, attributedTo: this.row.useReservationRoomId }, this.amount);
    if (keepTyped) for (const line of this.lines) line.amount = typed.get(key(line)) ?? null;
    this.stayLabel = { key: 'folio.split.stay', params: { source: this.sourceName } };
    this.recount();
  }

  /** Tính lại số đã chia / còn ở lại. */
  private recount(): void {
    this.summary = splitSummary(this.lines, this.amount);
    this.stayFooter = { amount: this.summary.remain };
  }

  /** Hỏi xác nhận (kê từng nơi nhận) rồi gửi lệnh. */
  private async save(): Promise<any> {
    const parts = this.lines.filter((l) => (l.amount ?? 0) > 0).map((l) => `${this.lineName(l)}: ${folioMoney(l.amount)}`);
    const stay = this.summary.remain > 0 ? [this.translate.instant('folio.split.stayLine', { source: this.sourceName, amount: folioMoney(this.summary.remain) })] : [];
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.split.confirmTitle', { amount: folioMoney(this.amount) }), message: [...parts, ...stay].join('\n'),
      icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('folio.split.ok'), cancelLabel: this.translate.instant('folio.back'), focusOk: true,
    });
    if (!ok || this.destroyed) return null;
    const draft = buildSplitPayload(this.row, this.lines, this.reservationId, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.splitPayment({ ...draft, requestId }), { kind: 'service', paymentKind: null });
  }

  /** Câu thành công: «Đã chia [tiền] cho [n] nơi». */
  protected override successMessage(_result: FolioPostResultDTO | null, repeated: boolean): string {
    return this.translate.instant(repeated ? 'folio.split.doneAgain' : 'folio.split.done', { amount: folioMoney(this.summary.moved), n: this.summary.count });
  }
}
