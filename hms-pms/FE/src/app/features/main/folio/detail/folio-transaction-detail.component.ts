// detail/folio-transaction-detail.component.ts — M2 «Hộp chi tiết giao dịch» (detail-dialog, dialog-xl, CHỈ ĐỌC — không Lưu, không Xoá; F-08-01 R-08-01-20).
// [dev 2026-12-08, bản mẫu đã chốt] Cột «Tiền» đọc như phiếu tính (phiếu thu / chi chỉ một dòng) cạnh «Phát sinh» + «Liên kết»; sản phẩm đứng đầu khi dịch vụ theo sản phẩm; ô trống không hiện;
// giao dịch liên kết mở TRONG cùng hộp, có «Quay lại». Số lấy nguyên từ máy chủ. Mọi lượt nạp dừng khi hộp đóng / khách sạn đổi (lessons #25). KHÔNG SCSS riêng.
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_CANCELLED_PAGE, FolioTransactionDetailDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { folioDate, folioDateTime, folioMoney, folioNumber, folioRate, mustStop, referentTypeKey, relatedOpenKey, txRoomText } from '../folio.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

export interface FolioTransactionDetailData {
  id: number;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
}

@Component({
  selector: 'app-folio-transaction-detail',
  templateUrl: './folio-transaction-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioTransactionDetailComponent extends BaseDialogModuleComponent<FolioTransactionDetailDTO, never, FolioService> implements OnInit {
  override moduleName = 'Folio';
  override modulePrefix = 'folio';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  tx: FolioTransactionDetailDTO | null = null;
  readonly itemColumns: SimpleTableColumn[] = [
    { key: 'productName', label: 'folio.product.name' },
    { key: 'warehouseId', label: 'folio.detail.warehouse' },
    { key: 'quantity', label: 'folio.product.quantity', type: 'number', format: (v) => folioNumber(v as number) },
    { key: 'price', label: 'folio.product.price', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'total', label: 'folio.col.total', type: 'number', format: (v) => folioMoney(v as number) },
  ];
  /** Các dòng của phiếu tính trước dòng «Tổng» (phiếu thu / chi: rỗng). */
  moneyLines: { label: string; value: string; hint?: string }[] = [];
  originInfo: CtInfoOption[] = [];
  linkInfo: CtInfoOption[] = [];
  /** Giao dịch đang xem trong hộp (đổi khi mở giao dịch liên kết). */
  currentId: number;
  /** Đang nạp giao dịch khác: giữ nội dung cũ (mờ), không vẽ lại khung xương. */
  busy = false;
  readonly cancelledPage = FOLIO_CANCELLED_PAGE;

  /** Các giao dịch đã xem trước đó (nút «Quay lại» lùi một bước) kèm TÊN dịch vụ để nút nói «Quay lại Minibar» thay vì số Id (dev 2026-12-24, S1d). */
  private readonly trail: { id: number; service: string }[] = [];
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private destroyed = false;
  private subscription?: Subscription;

  /** Gắn dịch vụ Folio cho hộp; hộp chỉ đọc nên form rỗng. */
  constructor(
    dialogRef: MatDialogRef<FolioTransactionDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioTransactionDetailData,
    injector: Injector,
  ) {
    super(injector, FolioService, dialogRef);
    this.currentId = data.id;
    this.form = this.fb.group({});
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.subscription?.unsubscribe(); });
  }

  /** Dựng nhãn ô và nạp dữ liệu đầu tiên của hộp. */
  ngOnInit(): void {
    this.reload();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề hộp: «Giao dịch · Minibar» (tên dịch vụ, KHÔNG số Id — dev 2026-12-24, S1d); đang nạp lần đầu chưa có tên ⇒ «Giao dịch». */
  get titleText(): string {
    return this.tx ? this.translate.instant('folio.detail.titleNamed', { service: this.tx.serviceName }) : this.translate.instant('folio.detail.titleBare');
  }

  /** Giao dịch «Quay lại» sẽ về; null = đang ở giao dịch mở đầu tiên. */
  get backId(): number | null { return this.trail.length ? this.trail[this.trail.length - 1].id : null; }

  /** Chữ nút «Quay lại»: tên dịch vụ của giao dịch sẽ về. */
  get backText(): string { return this.translate.instant('folio.detail.backToNamed', { service: this.trail.length ? this.trail[this.trail.length - 1].service : '' }); }

  /** Chữ nút mở giao dịch liên kết thứ `index`: «Mở dòng đảo · Minibar» / «Mở giao dịch gốc · Minibar» theo loại liên kết; nhiều giao dịch liên kết thì thêm «(1/3)». */
  relatedText(index: number): string {
    const tx = this.tx;
    if (!tx) return '';
    const text = this.translate.instant(relatedOpenKey(tx.referentType), { service: tx.serviceName });
    return tx.relatedIds.length > 1 ? `${text} (${index + 1}/${tx.relatedIds.length})` : text;
  }

  /** Chữ nút mở giao dịch THAY THẾ: «Mở giao dịch thay thế · Minibar». */
  get replacedText(): string { return this.translate.instant('folio.detail.open.replaced', { service: this.tx?.serviceName ?? '' }); }

  /** Dịch vụ theo sản phẩm: bảng sản phẩm là nội dung chính nên đứng đầu. */
  get itemsFirst(): boolean { return this.tx?.billType === 1; }

  /** Nhãn trang: «HỦY» cho trang 100. */
  pageText(page: number): string { return page === FOLIO_CANCELLED_PAGE ? this.translate.instant('folio.pageTab.cancelled') : String(page); }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống thì hiện dấu gạch. */
  money(value: number | null | undefined): string { return folioMoney(value); }

  /** Nạp giao dịch mới nhất theo Id (không có / khách sạn khác ⇒ «Dữ liệu không tồn tại»). */
  reload(): void {
    this.subscription?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    if (!this.tx) this.loadState = 'loading';
    this.busy = true;
    this.subscription = this.service.transaction(this.currentId).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioTransactionDetailDTO>(res) : null;
        this.busy = false;
        if (!dto) {
          this.tx = null;
          this.loadState = 'missing';
          this.errorMessage = outcome.message ?? '';
        } else {
          this.tx = dto;
          this.build(dto);
          this.loadState = 'ready';
          queueMicrotask(() => this.host.nativeElement.querySelector('mat-dialog-content')?.scrollTo({ top: 0 }));
        }
        this.cdr.markForCheck();
      },
      error: () => { this.busy = false; this.tx = null; this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Mở một giao dịch liên kết (đối ứng / thay thế) TRONG chính hộp này. */
  openOther(id: number): void {
    if (id === this.currentId) return;
    this.trail.push({ id: this.currentId, service: this.tx?.serviceName ?? '' });
    this.currentId = id;
    this.reload();
  }

  /** Lùi về giao dịch đã xem trước đó. */
  back(): void {
    const back = this.trail.pop();
    if (back === undefined) return;
    this.currentId = back.id;
    this.reload();
  }

  /** Chế độ ghi bằng CHỮ (H5): 0 «Thường» · 1 «Điều chỉnh» (model.yaml PostMode); trống ⇒ «—», giá trị lạ ⇒ chính số đó. */
  private postModeText(mode: number | null | undefined): string {
    if (mode === null || mode === undefined) return '—';
    return mode === 0 ? this.translate.instant('folio.detail.postModeName.normal') : mode === 1 ? this.translate.instant('folio.detail.postModeName.adjust') : String(mode);
  }

  /**
   * Nội dung chỉ đọc theo R-08-01-20 — «Tiền» như phiếu tính (giá × số lượng → giảm giá → trước thuế phí → phí → thuế → tổng; phiếu thu / chi chỉ dòng tổng), «Phát sinh», «Liên kết»; ô trống bỏ.
   * Ngày hệ thống «dd/MM/yyyy», thời điểm ghi «dd/MM/yyyy HH:mm:ss» (H5). Mã và dịch vụ nằm ở tiêu đề, trang ở nhãn cạnh tiêu đề (và dòng «Trang»).
   */
  private build(d: FolioTransactionDetailDTO): void {
    const t = (key: string, params?: object) => this.translate.instant(key, params);
    const yes = (v: boolean) => t(v ? 'folio.yes' : 'folio.no');
    const row = (label: string, value: string, hint?: string) => ({ label, value, hint });
    const filled = (list: { label: string; value: unknown; hint?: string }[]): CtInfoOption[] =>
      list.filter((o) => o.value !== null && o.value !== undefined && o.value !== '' && o.value !== '—').map((o) => ({ ...o, isTranslate: false }));
    const discountHint = d.discountRate ? folioRate(d.discountRate) : d.discountPrice ? t('folio.detail.calc.how.discountAmount', { value: this.money(d.discountPrice) }) : undefined;
    const lines = [
      // Ghi theo sản phẩm: giá × số lượng đã ở bảng sản phẩm, không lặp.
      ...(d.billType === 1 && d.items.length ? [] : [row(`${t('folio.col.price')} × ${t('folio.col.quantity')}`, `${this.money(d.price)} × ${folioNumber(d.quantity)}`)]),
      row(t('folio.detail.calc.discount'), this.money(d.totalDiscount), discountHint),
      row(t('folio.col.totalFirstTax'), this.money(d.totalFirstTax)),
      row(t('folio.detail.calc.service'), this.money(d.totalService), d.serviceRate ? folioRate(d.serviceRate) : undefined),
      row(t('folio.col.totalTax'), this.money(d.totalTax), d.taxRate ? folioRate(d.taxRate) : undefined),
    ];
    this.moneyLines = d.nature === 1 ? [] : lines;
    this.originInfo = filled([
      { label: t('folio.col.room'), value: txRoomText(d, t('folio.card.noRoom')) }, { label: t('folio.detail.folio'), value: d.folioReservationRoomId ? d.folioName : t('folio.card.main') }, { label: t('folio.col.page'), value: this.pageText(d.page) },
      { label: t('folio.col.dateSystem'), value: folioDate(d.dateSystem) }, { label: t('folio.col.createdUser'), value: d.createdUserName },
      { label: t('folio.detail.createdDate'), value: folioDateTime(d.createdDate) },
    ]);
    this.linkInfo = filled([
      { label: t('folio.detail.referentType'), value: referentTypeKey(d.referentType) ? t(referentTypeKey(d.referentType)!) : null }, { label: t('folio.detail.postMode'), value: this.postModeText(d.postMode) },
      // «Tiền mặt thật» chỉ có nghĩa với phương thức tiền mặt (dòng khác luôn «Không», gây hiểu nhầm).
      ...(d.isCash ? [{ label: t('folio.detail.hasRealCash'), value: yes(d.hasRealCash), hint: t('folio.detail.hasRealCashHint') }] : []),
      { label: t('folio.detail.paymentRef'), value: d.paymentRef }, { label: t('folio.col.note'), value: d.note },
    ]);
  }
}
