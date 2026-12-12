// post-service/folio-post-body.component.ts — THÂN của M5 «Thêm giao dịch dịch vụ» (dev 2026-12-09: «cột 1 là loại dịch vụ, chọn vào đó có list dịch vụ ở cột 2, cột 3 là nhập số tiền»; mỗi sản phẩm một dòng,
// số lượng dùng bộ «− n +» của đơn đặt phòng). Thân THUẦN: Input / Output, KHÔNG gọi API, KHÔNG tính tiền (khối tiền của máy chủ được CHIẾU vào đáy cột nhập). Trạng thái riêng của thân chỉ là chỗ đang xem:
// loại dịch vụ đang mở và chữ đang tìm. Dịch vụ chọn nằm ở ô `serviceId` của form. Lớp .fo-* (lõi chưa có khung «cột chọn dần, mỗi cột tự cuộn»), chỉ token --g-*.
// [dev 2026-12-10, bản mẫu folio-adjust-preview v2.8 «áp vào thật đi»] Hộp mở từ NÚT LOẠI ở thanh ghi của M1 (`lockedType`): loại đã chốt ở tiêu đề hộp nên BỎ cột «Loại dịch vụ» ⇒ HAI cột (dịch vụ → nhập, `dialog-xl`);
// loại chỉ có MỘT dịch vụ ⇒ form cha chọn sẵn dịch vụ đó, cột dịch vụ VẪN hiện (dev 2026-12-10, dòng 50). Ô tìm của cột dịch vụ LUÔN có (dòng 49). Không khoá loại ⇒ ba cột như cũ.
// Khối nhập theo LƯỚI 4 PHẦN (dev dòng 45): mọi hàng ô là `.g-form-row--4` của lõi (phòng = 2 phần · giá | số lượng = 2+2 · ghi chú cả hàng; dịch vụ theo sản phẩm: phòng | ghi chú = 2+2 rồi ô tìm món | «Đã chọn n» = 3+1; tiêu đề dịch vụ đứng riêng có đường kẻ, dòng 51).
// [dev 2026-12-11, khuôn hộp ghi đợt 1, dòng 56 – 62] Bảng sản phẩm `g-simple-table` (Sản phẩm · ĐVT · Tồn · Đơn giá · Số lượng) · chiết khấu chuẩn chung ghim trên dải tiền · dịch vụ ghi ở chỗ khác hiện mờ (`elsewhere`).
import { ChangeDetectionStrategy, Component, computed, input, linkedSignal, output, signal } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { MatListModule } from '@angular/material/list';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import { matchVi } from '@core/utils/text.util';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { FolioElsewhereServiceDTO, FolioServiceOptionDTO, FolioServiceType } from '../folio.model';
import { ProductRowVm, folioMoney, folioNumber, isProductService, serviceTypesOf } from '../folio.util';
import { FolioDiscountFieldComponent } from '../write-frame/folio-discount-field.component';

/** Mã tab giả của «Gần đây» ở cột 1 (mã loại dịch vụ thật luôn dương). */
const RECENT_TAB = -1;

/** Một dòng của cột 2: dịch vụ + tên sản phẩm khớp chữ tìm (khi khớp theo sản phẩm). */
interface ServiceHit { service: FolioServiceOptionDTO; product: string | null }

@Component({
  selector: 'app-folio-post-body',
  standalone: true,
  imports: [SharedModule, MatListModule, GEmptyStateComponent, FolioDiscountFieldComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-post-body.component.html',
  styles: [`
    /* Bề rộng cột dịch vụ 20rem = 320 px (đo ở 1366, ui-design.md v2.8.7 D12): tên dịch vụ dài chỉ xuống 2 dòng, cột nhập còn đủ chỗ cho tên món và ba ô giảm giá / ghi chú. Dùng chung hộp hai và ba cột. */
    /* Cao theo khung nhìn trừ khoảng neo đỉnh của hộp (--g-dialog-top; hộp mở với lớp pms-dialog-tall) và phần đầu / chân / dải số dư */
    .fo-pc { display: grid; grid-template-columns: 12rem 20rem minmax(0, 1fr); gap: var(--g-space-3); block-size: clamp(20rem, calc(100vh - var(--g-dialog-top, 8vh) - 16.875rem), 44rem); margin-block-end: var(--g-space-3); }
    /* Khoá loại (mở từ nút loại): bỏ cột «Loại dịch vụ» ⇒ dịch vụ → nhập, vừa dialog-xl 960 px */
    .fo-pc--locked { grid-template-columns: 20rem minmax(0, 1fr); }
    .fo-pc__types, .fo-pc__services, .fo-pc__entry { box-sizing: border-box; display: flex; flex-direction: column; min-block-size: 0; min-inline-size: 0; overflow: hidden; border-radius: var(--g-radius-lg); }
    .fo-pc__types { background: var(--g-color-surface-container); }
    /* Cột dịch vụ và cột nhập cùng một kiểu thẻ trắng viền (dev 2026-12-10, dòng 49) */
    .fo-pc__services, .fo-pc__entry { background: var(--g-color-surface); border: 1px solid var(--g-color-outline-variant); }
    .fo-pc__entry { box-shadow: var(--g-shadow-md); }
    .fo-pc__scroll { flex: 1 1 auto; display: flex; flex-direction: column; gap: 2px; min-block-size: 0; overflow-y: auto; padding: 0 var(--g-space-2) var(--g-space-2); scrollbar-width: thin; }
    .fo-pc__head { margin: 0; padding: var(--g-space-4) var(--g-space-4) var(--g-space-3); font-size: var(--g-text-xs); font-weight: var(--g-weight-medium); letter-spacing: 0.04em; text-transform: uppercase; color: var(--g-color-on-surface-muted); }
    .fo-pc__type { box-sizing: border-box; display: flex; flex: 0 0 auto; align-items: center; gap: var(--g-space-2); inline-size: 100%; min-block-size: 2.75rem; margin: 0; padding: var(--g-space-2) var(--g-space-3); font-family: inherit; font-size: var(--g-text-base); color: inherit; text-align: start; background: transparent; border: 0; border-radius: var(--g-radius-md); cursor: pointer; transition: background var(--g-dur-fast) var(--g-ease-out); }
    .fo-pc__typename { flex: 1 1 auto; min-inline-size: 0; }
    .fo-pc__typename.is-current::before { content: ''; display: inline-block; inline-size: 0.4rem; block-size: 0.4rem; margin-inline-end: var(--g-space-2); border-radius: 50%; background: var(--g-color-primary); vertical-align: middle; }
    .fo-pc__left { padding: 0 var(--g-space-2); border-radius: var(--g-radius-lg); border: 1px solid currentcolor; color: var(--g-color-warn); }
    .fo-pc__type:hover:not(.is-on) { background: color-mix(in srgb, var(--g-color-primary) 6%, transparent); }
    .fo-pc__type.is-on { background: var(--g-color-primary-container); color: var(--g-color-primary); font-weight: var(--g-weight-medium); }
    .fo-pc__type:focus-visible { outline: 2px solid var(--g-color-primary); outline-offset: -2px; }
    .fo-pc__search { flex: 0 0 auto; padding: var(--g-space-4) var(--g-space-4) var(--g-space-3); border-block-end: 1px solid var(--g-color-outline-variant); }
    /* Danh sách chạy sát mép thẻ: viền đã là của cột */
    .fo-pc__scroll--list { gap: 0; padding: 0; }
    .fo-pc__svclist { flex: 0 0 auto; padding-block: 0; }
    .fo-pc__svc:last-of-type { border-block-end: 1px solid var(--g-color-outline-variant); }
    /* Vạch trái của mục đang chọn vẽ bằng bóng trong: vạch «.is-active» của lõi dùng ::before, mà Material cũng dùng ::before làm lớp phủ khi rê / giữ con trỏ (độ mờ 0) nên vạch không hiện. TẠM, CHỜ LÕI */
    .fo-pc__svc.is-active { box-shadow: inset 3px 0 0 var(--g-color-primary); }
    .fo-pc__missing, .fo-pc__none { margin: 0; padding: var(--g-space-1) var(--g-space-3); }
    /* Nhịp đệm của thẻ cột phải (dòng 62): 16px bốn phía, dải tiền thẳng mép với các ô, các khối cách nhau 12px */
    .fo-pc__inputs { display: flex; flex: 1 1 auto; flex-direction: column; min-block-size: 0; overflow-y: auto; padding: var(--g-space-4) var(--g-space-4) 0; scrollbar-width: thin; }
    /* Tiêu đề dịch vụ đứng riêng, ngăn với phần nhập bằng một đường kẻ (dev 2026-12-10, dòng 51) */
    .fo-pc__title { flex: 0 0 auto; margin-block-end: var(--g-space-3); padding-block-end: var(--g-space-2); border-block-end: 1px solid var(--g-color-outline-variant); }
    .fo-pc__name { margin: 0; font-size: var(--g-text-xl); font-weight: var(--g-weight-medium); }
    .fo-pc__form { flex: 1 1 auto; gap: var(--g-space-4); min-block-size: 0; }
    /* Hàng «ô tìm sản phẩm | Đã chọn n» = 3+1 trên lưới 4 phần; lõi có '.g-col-2' nhưng CHƯA có span 3 ⇒ '.fo-pc__span-3' bên dưới là lớp TẠM */
    .fo-pc__pbar { flex: 0 0 auto; align-items: center; }
    .fo-pc__psearch { min-inline-size: 0; }
    /* TẠM, CHỜ LÕI (đề xuất lớp 'g-col-3'): cùng luật màn hẹp với '.g-col-2' của lõi (≤ 960px: cả hàng) */
    .fo-pc__span-3 { grid-column: span 3; }
    @media (max-width: 960px) { .fo-pc__span-3 { grid-column: 1 / -1; } }
    /* Bảng sản phẩm gọn (dòng 60): khung bảng tự cuộn dưới đầu cột đứng yên; đệm dọc 2px để dòng thấp bằng nút «− n +»; ca theo sản phẩm siết khoảng trống để danh sách cao nhất */
    .fo-pc__plist { display: flex; flex: 1 1 0; flex-direction: column; min-block-size: 7rem; --g-table-lite-pad-y: 2px; scrollbar-color: var(--g-color-neutral-300) transparent; }
    .fo-pc__picked { color: var(--g-color-primary); font-weight: var(--g-weight-medium); }
    .fo-pc__warn { vertical-align: middle; }
    .fo-pc__inputs.is-products .fo-pc__form { gap: var(--g-space-3); }
    /* Chiết khấu ghim ngay trên dải tiền (dòng 59), thẳng lề với phần nhập */
    .fo-pc__disc { flex: 0 0 auto; padding: var(--g-space-3) var(--g-space-4) 0; }
    .fo-pc__money { flex: 0 0 auto; margin: var(--g-space-3) var(--g-space-4) var(--g-space-4); }
    .fo-pc__elsehead { margin: 0; padding: var(--g-space-3) var(--g-space-4) var(--g-space-1); border-block-start: 1px solid var(--g-color-outline-variant); }
    @media (max-width: 900px) {
      .fo-pc, .fo-pc--locked { grid-template-columns: minmax(0, 1fr); block-size: auto; }
      .fo-pc__types .fo-pc__scroll { flex-direction: row; flex-wrap: wrap; }
      .fo-pc__type { inline-size: auto; }
      .fo-pc__services .fo-pc__scroll { max-block-size: 14rem; }
    }
  `],
})
export class FolioPostBodyComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly services = input<FolioServiceOptionDTO[]>([]);
  /**
   * LOẠI ĐÃ CHỌN SẴN (hộp mở từ nút loại ở thanh ghi của M1, v2.8): cột «Loại dịch vụ» BỎ, cột «Dịch vụ» chỉ có dịch vụ của loại này, ô tìm chỉ tìm trong loại này, không «Gần đây».
   * Vắng (null) = hộp BA CỘT như cũ (tìm xuyên mọi loại).
   */
  readonly lockedType = input<FolioServiceType | null>(null);
  readonly locked = computed(() => this.lockedType() !== null);
  /** Dịch vụ của loại đã khoá (rỗng khi không khoá). */
  readonly typeServices = computed(() => { const type = this.lockedType(); return type ? this.services().filter((s) => s.serviceTypeId === type.id) : []; });
  /** Lựa chọn của ô «Phòng phát sinh» (ô LUÔN hiện đúng giá trị sẽ ghi). */
  readonly roomOptions = input<{ id: number; name: string }[]>([]);
  /** Dịch vụ vừa ghi trong phiên. */
  readonly recent = input<{ id: number }[]>([]);
  readonly selected = input<FolioServiceOptionDTO | null>(null);
  /** Câu «Đã ghi …» sau «Lưu và thêm mới». */
  readonly done = input<string | null>(null);
  readonly products = input<ProductRowVm[]>([]);
  readonly quantityOptions = input<Record<number, ControlOptions>>({});
  readonly maxQuantity = input(0);
  /** Dịch vụ khác còn nhập dở: mã dịch vụ → số món đã lấy (0 = nhập dở ô khác). */
  readonly pending = input<Record<number, number>>({});
  /** Đã bấm Lưu mà chưa chọn sản phẩm nào. */
  readonly productsMissing = input(false);

  /** Đổi số này (vừa «Lưu và thêm mới») ⇒ ô chiết khấu thu lại. */
  readonly round = input(0);
  readonly discountResetKey = computed(() => `${this.selected()?.id ?? ''}|${this.round()}`);
  /** Dịch vụ doanh thu KHÔNG ghi được ở hộp này (mờ, kèm nơi ghi — dev «2b»). */
  readonly elsewhere = input<FolioElsewhereServiceDTO[]>([]);
  /** Nơi ghi mà người dùng mở được (có quyền); nơi khác chỉ để biết. */
  readonly elsewhereRoutes = input<readonly string[]>([]);
  readonly goElsewhere = output<FolioElsewhereServiceDTO>();
  readonly pickService = output<number>();
  /** Enter ở ô tìm sản phẩm: thêm một của món đầu. */
  readonly addOne = output<ProductRowVm>();

  readonly recentTab = RECENT_TAB;
  /** Cấu hình dịch vụ quyết định: «Theo từng sản phẩm» ⇒ danh sách món; «Mặc định» ⇒ ô Giá + Số lượng. */
  readonly byProduct = computed(() => isProductService(this.selected()));
  readonly pickedCount = computed(() => this.products().filter((p) => (p.quantity ?? 0) > 0).length);
  /** Bề rộng ô số của bộ «− n +» theo trần số lượng của khách sạn. */
  readonly quantityDigits = computed(() => Math.min(4, String(Math.max(1, Math.floor(this.maxQuantity()))).length));
  readonly quantityMax = computed(() => Math.floor(this.maxQuantity()));

  /** Chọn một dòng cột 2 do khớp TÊN SẢN PHẨM ⇒ mang chữ đang tìm sang ô tìm sản phẩm của cột 3. */
  private carried = '';
  /** Chữ đang tìm trong danh sách món; đổi dịch vụ thì làm lại từ đầu. */
  readonly productKeyword = linkedSignal<number | null, string>({
    source: () => this.selected()?.id ?? null,
    computation: () => { const text = this.carried; this.carried = ''; return text; },
  });
  /** «Đã chọn»: các món đã lấy LÚC BẬT (giữ nguyên khi sửa số, dòng không nhảy); đổi dịch vụ hoặc ghi xong thì bỏ. */
  private readonly kept = linkedSignal<string, Set<number> | null>({ source: () => `${this.selected()?.id}|${this.done() ?? ''}`, computation: () => null });
  readonly onlyPicked = computed(() => !!this.kept() && this.pickedCount() > 0);

  /** Danh sách món đang hiện: đang tìm ⇒ mọi món khớp tên (không phân biệt dấu); không thì tất cả hoặc chỉ món đã lấy. */
  readonly shownProducts = computed<ProductRowVm[]>(() => {
    const keyword = this.productKeyword().trim();
    if (keyword) return this.products().filter((p) => matchVi(p.name, keyword));
    const kept = this.kept();
    return kept && this.onlyPicked() ? this.products().filter((p) => kept.has(p.productId)) : this.products();
  });

  /** Cột của bảng sản phẩm (dòng 60); cột tên nhận phần còn lại. */
  readonly productCols: SimpleTableColumn<ProductRowVm>[] = [
    { key: 'name', label: 'folio.postCols.colName', ellipsis: true },
    { key: 'unitName', label: 'folio.postCols.colUnit', width: '4rem', muted: true },
    { key: 'stock', label: 'folio.postCols.colStock', width: '5.5rem', align: 'end' },
    { key: 'price', label: 'folio.postCols.colPrice', width: '6.5rem', type: 'number' },
    { key: 'quantity', label: 'folio.postCols.colQty', width: '8rem', align: 'center' },
  ];
  readonly byProductId = (_index: number, row: ProductRowVm): number => row.productId;
  /** Enter trong ô tìm sản phẩm = thêm một món đầu danh sách; bôi đen chữ để gõ món kế tiếp. */
  addFirstProduct(event: unknown): void {
    if (!(event instanceof Event)) return;   // nút ✕ của ô tìm cũng phát (enter), kèm chuỗi rỗng
    event.preventDefault();
    const first = this.productKeyword().trim() ? this.shownProducts()[0] : undefined;
    if (!first) return;
    this.addOne.emit(first);
    (event.target as HTMLInputElement).select();
  }

  /** Bật / tắt «chỉ xem món đã chọn». */
  togglePicked(): void {
    this.productKeyword.set('');
    this.kept.set(this.onlyPicked() ? null : new Set(this.products().filter((p) => (p.quantity ?? 0) > 0).map((p) => p.productId)));
  }

  /** Cột 1: các loại dịch vụ theo thứ tự xuất hiện trong danh sách dịch vụ của khách sạn. */
  readonly types = computed<FolioServiceType[]>(() => serviceTypesOf(this.services()));

  /** Loại có dịch vụ còn nhập dở: mã loại → số món (nhập dở không phải món tính là 1). */
  readonly pendingByType = computed(() => {
    const out: Record<number, number> = {};
    for (const s of this.services()) {
      const n = this.pending()[s.id];
      if (n !== undefined) out[s.serviceTypeId] = (out[s.serviceTypeId] ?? 0) + (n || 1);
    }
    return out;
  });

  readonly recentServices = computed(() => this.recent().flatMap((r) => this.services().filter((s) => s.id === r.id)));

  /** Loại đang mở: theo dịch vụ đã chọn, chưa chọn thì «Gần đây» (nếu có) hoặc loại đầu; người dùng bấm tab khác thì theo người dùng. */
  readonly typeId = linkedSignal<{ type: number | null; recent: number; first: number | null; locked: number | null }, number | null>({
    source: () => ({ type: this.selected()?.serviceTypeId ?? null, recent: this.recentServices().length, first: this.types()[0]?.id ?? null, locked: this.lockedType()?.id ?? null }),
    computation: (src, previous) => {
      if (src.locked !== null) return src.locked;
      if (previous?.value === RECENT_TAB) return RECENT_TAB;
      return src.type ?? previous?.value ?? (src.recent ? RECENT_TAB : src.first);
    },
  });

  /** Chữ đang tìm ở cột dịch vụ (tìm trong MỌI loại; khoá loại thì chỉ trong loại đã khoá — muốn loại khác = đóng hộp, bấm nút loại khác). */
  readonly keyword = signal('');
  readonly searching = computed(() => this.keyword().trim() !== '');

  /** Cột 2: đang tìm ⇒ khớp tên dịch vụ, tên loại hoặc tên sản phẩm (không phân biệt dấu); không thì «Gần đây» / loại đang mở. */
  readonly visible = computed<ServiceHit[]>(() => {
    const keyword = this.keyword().trim();
    const plain = (list: FolioServiceOptionDTO[]): ServiceHit[] => list.map((service) => ({ service, product: null }));
    if (!keyword) return plain(this.typeId() === RECENT_TAB ? this.recentServices() : this.services().filter((s) => s.serviceTypeId === this.typeId()));
    const pool = this.locked() ? this.typeServices() : this.services();
    return pool.flatMap((service): ServiceHit[] => {
      if (matchVi([service.name, service.serviceTypeName], keyword)) return [{ service, product: null }];
      const product = isProductService(service) ? service.products.find((p) => matchVi(p.name, keyword)) : undefined;
      return product ? [{ service, product: product.name }] : [];
    });
  });

  /** Dịch vụ ghi ở chỗ khác đang hiện: của loại đang mở (đang tìm mà không khoá loại ⇒ mọi loại), khớp chữ tìm. */
  readonly shownElsewhere = computed(() => {
    const keyword = this.keyword().trim();
    const pool = keyword && !this.locked() ? this.elsewhere() : this.elsewhere().filter((e) => e.serviceTypeId === this.typeId());
    return keyword ? pool.filter((e) => matchVi([e.name, e.serviceTypeName], keyword)) : pool;
  });

  /** Bấm một loại ở cột 1: bỏ chữ tìm, mở danh sách của loại đó. */
  openType(id: number): void {
    this.keyword.set('');
    this.typeId.set(id);
  }

  /** Bấm một dòng cột 2. */
  pick(hit: ServiceHit): void {
    const text = hit.product ? this.keyword().trim() : '';
    if (this.selected()?.id === hit.service.id) { if (text) this.productKeyword.set(text); return; }
    this.carried = text;
    this.pickService.emit(hit.service.id);
  }

  /** Enter trong ô tìm = chọn dịch vụ đầu danh sách. */
  pickFirst(event: unknown): void {
    if (!(event instanceof Event)) return;   // nút ✕ của ô tìm cũng phát (enter), kèm chuỗi rỗng
    event.preventDefault();
    const first = this.visible()[0];
    if (first) this.pick(first);
  }

  /** Bấm Lưu khi chưa chọn dịch vụ (ô `serviceId` đã bị đánh dấu chạm) ⇒ báo ngay đầu cột 2. */
  get serviceMissing(): boolean {
    const c = this.form().get('serviceId');
    return !!c && c.touched && c.invalid;
  }

  /** Số tiền kiểu «2.000.000». */
  money(value: number | null): string { return folioMoney(value); }
  /** Số tồn kiểu «1.250». */
  quantityText(value: number): string { return folioNumber(value); }

  /** Theo dõi kho (có số tồn) mới hiện tồn; máy chủ cho bán quá tồn nên đây là CẢNH BÁO, không chặn. */
  tracksStock(p: ProductRowVm): boolean { return p.stock !== null && p.stock !== undefined; }
  /** Số đang lấy lớn hơn số tồn. */
  overStock(p: ProductRowVm): boolean { return this.tracksStock(p) && (p.quantity ?? 0) > p.stock!; }
}
