// parts/folio-detail-box.component.ts — HỘP «CHI TIẾT GIAO DỊCH» (detail-dialog, `dialog-xl`, CHỈ ĐỌC), dữ liệu = FolioTransactionDetailDTO giả.
// Vẽ lại 2026-12-08 (dev: «Chi tiết dịch vụ chưa được UI UX lắm»): theo SRS F-08-01 M2 (tiêu đề «Giao dịch [Id] · [Dịch vụ]»), thay ba bảng ct-info bằng cột «Tiền» đọc như phiếu tính + cột «Phát sinh» / «Liên kết»; ô trống không hiện.
// Mọi số tiền lấy NGUYÊN từ DTO (không tự tính). Folio KHÔNG có điều chỉnh (dev 2026-12-08): ghi sai thì huỷ rồi ghi lại.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GSimpleTableComponent } from '@ui/simple-table';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_CANCELLED_PAGE, FolioItemDTO, FolioTransactionDetailDTO } from '../../../main/folio/folio.model';
import { folioDate, folioDateTime, folioMoney, folioNumber } from '../../../main/folio/folio.util';
import { detailOf, detailRowOf, isNetOf } from '../folio-main.sample-data';
import type { DetailState } from '../folio-main.sample-data';
import type { SampleDialogData } from '../folio-sample.nav';
import { FolioSampleBarComponent } from './folio-sample-bar.component';

export interface FolioDetailBoxData extends SampleDialogData {
  state: DetailState;
  /** Mở từ một dòng của Màn Folio: mã giao dịch (vắng ⇒ theo ca). */
  rowId?: number;
}

/** Một dòng của phiếu tính «Tiền». */
interface DetailLine { label: string; value: string; hint?: string; kind?: 'final' }
/** Một cặp nhãn – giá trị của «Phát sinh» / «Liên kết» (`wide` = chiếm cả hàng). */
interface DetailFact { label: string; value: string | number; hint?: string; wide?: boolean }

@Component({
  selector: 'app-folio-detail-box',
  standalone: true,
  imports: [SharedModule, GSimpleTableComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-detail-box.component.html',
  styleUrl: './folio-detail-box.component.scss',
})
export class FolioDetailBoxComponent implements OnInit {
  private readonly translate = inject(TranslateService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly dialogRef = inject<MatDialogRef<FolioDetailBoxComponent>>(MatDialogRef);
  readonly data = inject<FolioDetailBoxData>(MAT_DIALOG_DATA);

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  tx: FolioTransactionDetailDTO | null = null;
  lines: DetailLine[] = [];
  origin: DetailFact[] = [];
  links: DetailFact[] = [];
  /** Giao dịch liên kết (đối ứng). */
  otherIds: number[] = [];
  readonly closeFn = (): void => this.dialogRef.close();
  readonly cancelledPage = FOLIO_CANCELLED_PAGE;
  /** Cột bảng sản phẩm đúng SRS F-08-01 M2: Sản phẩm · Kho · SL · Giá · Thành tiền (số lấy nguyên từ máy chủ). */
  readonly itemColumns: SimpleTableColumn<FolioItemDTO>[] = [
    { key: 'productName', label: 'folio.product.name' },
    { key: 'warehouseId', label: 'folio.detail.warehouse', format: (v) => String(v ?? '—') },
    { key: 'quantity', label: 'folio.product.quantity', type: 'number', format: (v) => folioNumber(Number(v)) },
    { key: 'price', label: 'folio.product.price', type: 'number', format: (v) => folioMoney(Number(v)) },
    { key: 'total', label: 'folio.col.total', type: 'number', format: (v) => folioMoney(Number(v)) },
  ];

  ngOnInit(): void { this.reload(); }

  /** Lối đi qua giao dịch liên kết: các mã đã xem trước đó (nút «‹ Quay lại giao dịch #…» lùi một bước) — MỘT hộp duy nhất, không mở hộp thứ hai chồng lên. */
  trail: number[] = [];
  /** Tiêu đề đúng SRS F-08-01 M2: «Giao dịch #3101 · Ăn sáng buffet». */
  get titleText(): string {
    const id = '#' + (this.tx?.id ?? this.rowId);
    return this.tx ? this.translate.instant('folio.detail.title', { id, service: this.tx.serviceName }) : this.translate.instant('folio.detail.titleBare', { id });
  }
  private get rowId(): number { return this.data.rowId ?? detailRowOf(this.data.state); }
  money(value: number | null | undefined): string { return folioMoney(value); }
  pageText(page: number): string { return page === FOLIO_CANCELLED_PAGE ? this.translate.instant('folio.pageTab.cancelled') : String(page); }

  /** Nạp giao dịch: ca `loading` / `error` đứng yên; «Thử lại» nạp lại ca `pct`. */
  reload(): void {
    if (!this.data.rowId && (this.data.state === 'loading' || this.data.state === 'error')) { this.loadState = this.data.state; return; }
    const dto = detailOf(this.rowId);
    if (!dto) { this.loadState = 'missing'; return; }
    this.tx = dto;
    this.build(dto);
    this.loadState = 'ready';
  }

  retry(): void {
    this.loadState = 'loading';
    setTimeout(() => { const dto = detailOf(3101); if (dto) { this.tx = dto; this.build(dto); this.loadState = 'ready'; } }, 500);
  }

  /** Mở chính hộp này cho một giao dịch liên kết (đối ứng / thay thế). */
  openOther(id: number): void {
    const next = detailOf(id);
    if (!next) return;
    if (this.tx) this.trail.push(this.tx.id);
    this.tx = next;
    this.build(next);
    this.toTop();
  }
  /** Lùi một bước trong lối đi (thay nội dung TRONG cùng hộp). */
  back(): void {
    const id = this.trail.pop();
    const prev = id === undefined ? null : detailOf(id);
    if (!prev) return;
    this.tx = prev;
    this.build(prev);
    this.toTop();
  }
  /** Đổi giao dịch TRONG cùng hộp ⇒ cuộn thân hộp về đầu để thấy tiêu đề mới + nút «Quay lại» (không để người dùng ở giữa nội dung giao dịch cũ). */
  private toTop(): void { queueMicrotask(() => this.host.nativeElement.querySelector('mat-dialog-content')?.scrollTo({ top: 0 })); }
  get backId(): number | null { return this.trail.length ? this.trail[this.trail.length - 1] : null; }

  /** Dựng nội dung hộp từ DTO: phiếu tính «Tiền» (giá → chiết khấu → trước thuế phí → phí → thuế → tổng), rồi «Phát sinh», «Liên kết». Mã + dịch vụ đã ở tiêu đề; «Chế độ ghi» bỏ vì Folio không có điều chỉnh. */
  private build(d: FolioTransactionDetailDTO): void {
    const t = (key: string, p?: Record<string, unknown>) => this.translate.instant(key, p);
    const yes = (v: boolean) => t(v ? 'folio.yes' : 'folio.no');
    const rate = (v: number | null | undefined) => (v === null || v === undefined ? '' : `${folioNumber(v)} %`);
    const discountHint = d.discountRate ? rate(d.discountRate)
      : d.discountPrice ? t('folio.detail.calc.how.discountAmount', { value: this.money(d.discountPrice) }) : undefined;
    const netText = t('folio.detail.isNet') + ': ' + yes(isNetOf(d.id));
    const byProduct = d.billType === 1;
    const lines: DetailLine[] = [
      // Giao dịch ghi theo sản phẩm (billType 1): giá × số lượng đã ở bảng sản phẩm phía trên, không lặp.
      ...(byProduct ? [] : [{ label: t('folio.col.price') + ' × ' + t('folio.col.quantity'), hint: netText, value: this.money(d.price) + ' × ' + folioNumber(d.quantity) }]),
      { label: t('folio.detail.calc.discount'), hint: discountHint, value: d.totalDiscount > 0 ? '−' + this.money(d.totalDiscount) : this.money(d.totalDiscount) },
      { label: t('folio.col.totalFirstTax'), hint: byProduct ? netText : undefined, value: this.money(d.totalFirstTax) },
      { label: t('folio.detail.calc.service'), hint: d.serviceRate ? rate(d.serviceRate) : undefined, value: this.money(d.totalService) },
      { label: t('folio.col.totalTax'), hint: d.taxRate ? rate(d.taxRate) : undefined, value: this.money(d.totalTax) },
      { label: t('folio.col.total'), kind: 'final', value: this.money(d.total) },
    ];
    // Phiếu thu / chi (nature 1) không có giá, giảm giá, phí, thuế: chỉ một dòng số tiền.
    this.lines = d.nature === 1 ? lines.filter((line) => line.kind === 'final') : lines;
    this.otherIds = d.relatedIds;

    this.origin = [
      { label: t('folio.col.room'), value: d.roomCode ?? '—' }, { label: t('folio.detail.folio'), value: d.folioName },
      { label: t('folio.col.page'), value: this.pageText(d.page) }, { label: t('folio.col.dateSystem'), value: folioDate(d.dateSystem) },
      { label: t('folio.detail.shift'), value: d.shiftId ?? '—' }, { label: t('folio.col.createdUser'), value: d.createdUserName ?? '—' },
      { label: t('folio.detail.createdDate'), value: folioDateTime(d.createdDate), wide: true },
    ];
    const links: DetailFact[] = [{ label: t('folio.detail.hasRealCash'), value: yes(d.hasRealCash), hint: t('folio.detail.hasRealCashHint') }];
    if (d.referentType !== null && d.referentType !== undefined) links.push({ label: t('folio.detail.referentType'), value: d.referentType });
    if (d.paymentRef) links.push({ label: t('folio.detail.paymentRef'), value: d.paymentRef });
    if (d.note) links.push({ label: t('folio.col.note'), value: d.note, wide: true });
    this.links = links;
  }
}
