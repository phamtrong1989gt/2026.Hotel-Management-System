// post-service/folio-post-body.component.ts — THÂN ba cột của M5 «Thêm giao dịch dịch vụ» (dev 2026-12-09: «cột 1 là loại dịch vụ, chọn vào đó có list dịch vụ ở cột 2, cột 3 là nhập số tiền»; mỗi sản phẩm một dòng,
// số lượng dùng bộ «− n +» của đơn đặt phòng). Thân THUẦN: Input / Output, KHÔNG gọi API, KHÔNG tính tiền (khối tiền của máy chủ được CHIẾU vào đáy cột 3). Trạng thái riêng của thân chỉ là chỗ đang xem:
// loại dịch vụ đang mở và chữ đang tìm. Dịch vụ chọn nằm ở ô `serviceId` của form. Lớp .fo-* (lõi chưa có khung «ba cột chọn dần, mỗi cột tự cuộn»), chỉ token --g-*.
import { ChangeDetectionStrategy, Component, computed, input, linkedSignal, output, signal } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import { matchVi } from '@core/utils/text.util';
import type { FolioServiceOptionDTO } from '../folio.model';
import { ProductRowVm, folioMoney, folioNumber, isProductService } from '../folio.util';

/** Mã tab giả của «Gần đây» ở cột 1 (mã loại dịch vụ thật luôn dương). */
const RECENT_TAB = -1;

interface TypeTab { id: number; name: string; count: number }
/** Một dòng của cột 2: dịch vụ + tên sản phẩm khớp chữ tìm (khi khớp theo sản phẩm). */
interface ServiceHit { service: FolioServiceOptionDTO; product: string | null }

@Component({
  selector: 'app-folio-post-body',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-post-body.component.html',
  styles: [`
    .fo-pc { display: grid; grid-template-columns: 12rem 17rem minmax(0, 1fr); gap: var(--g-space-3); block-size: clamp(22rem, calc(100vh - 16.5rem), 38rem); }
    .fo-pc__types, .fo-pc__services, .fo-pc__entry { box-sizing: border-box; display: flex; flex-direction: column; min-block-size: 0; min-inline-size: 0; overflow: hidden; border-radius: var(--g-radius-lg); }
    .fo-pc__types, .fo-pc__services { background: var(--g-color-surface-container); }
    .fo-pc__entry { background: var(--g-color-surface); border: 1px solid var(--g-color-outline-variant); box-shadow: var(--g-shadow-md); }
    .fo-pc__scroll { flex: 1 1 auto; display: flex; flex-direction: column; gap: 2px; min-block-size: 0; overflow-y: auto; padding: 0 var(--g-space-2) var(--g-space-2); scrollbar-width: thin; }
    .fo-pc__head { margin: 0; padding: var(--g-space-4) var(--g-space-4) var(--g-space-3); font-size: var(--g-text-xs); font-weight: var(--g-weight-medium); letter-spacing: 0.04em; text-transform: uppercase; color: var(--g-color-on-surface-muted); }
    .fo-pc__type, .fo-pc__svc { box-sizing: border-box; display: flex; flex: 0 0 auto; align-items: center; gap: var(--g-space-2); inline-size: 100%; min-block-size: 2.75rem; margin: 0; padding: var(--g-space-2) var(--g-space-3); font-family: inherit; font-size: var(--g-text-base); color: inherit; text-align: start; background: transparent; border: 0; border-radius: var(--g-radius-md); cursor: pointer; transition: background var(--g-dur-fast) var(--g-ease-out); }
    .fo-pc__typename { flex: 1 1 auto; min-inline-size: 0; }
    .fo-pc__svc { justify-content: space-between; }
    .fo-pc__svcname { display: flex; flex-direction: column; min-inline-size: 0; }
    .fo-pc__svcprice { display: flex; flex: 0 0 auto; flex-direction: column; align-items: flex-end; }
    .fo-pc__typename.is-current::before { content: ''; display: inline-block; inline-size: 0.4rem; block-size: 0.4rem; margin-inline-end: var(--g-space-2); border-radius: 50%; background: var(--g-color-primary); vertical-align: middle; }
    .fo-pc__left { padding: 0 var(--g-space-2); border-radius: var(--g-radius-lg); border: 1px solid currentcolor; color: var(--g-color-warn); }
    .fo-pc__type:hover:not(.is-on), .fo-pc__svc:hover:not(.is-on) { background: color-mix(in srgb, var(--g-color-primary) 6%, transparent); }
    .fo-pc__type.is-on, .fo-pc__svc.is-on { background: var(--g-color-primary-container); color: var(--g-color-primary); font-weight: var(--g-weight-medium); }
    .fo-pc__type:focus-visible, .fo-pc__svc:focus-visible { outline: 2px solid var(--g-color-primary); outline-offset: -2px; }
    .fo-pc__search { flex: 0 0 auto; padding: var(--g-space-3) var(--g-space-2) var(--g-space-1); }
    .fo-pc__missing, .fo-pc__none { margin: 0; padding: var(--g-space-1) var(--g-space-3); }
    .fo-pc__inputs { display: flex; flex: 1 1 auto; flex-direction: column; min-block-size: 0; overflow-y: auto; padding: var(--g-space-3) var(--g-space-5); scrollbar-width: thin; }
    .fo-pc__title { flex: 0 0 auto; display: flex; align-items: flex-start; justify-content: space-between; gap: var(--g-space-4); margin-block-end: var(--g-space-4); }
    .fo-pc__heading { min-inline-size: 0; }
    .fo-pc__room { flex: 0 0 13rem; }
    .fo-pc__name { margin: 0; font-size: var(--g-text-xl); font-weight: var(--g-weight-medium); }
    .fo-pc__form { flex: 1 1 auto; gap: var(--g-space-4); min-block-size: 0; }
    .fo-pc__done { display: flex; align-items: flex-start; gap: var(--g-space-2); margin: 0 0 var(--g-space-3); }
    .fo-pc__pbar { display: flex; flex: 0 0 auto; align-items: center; gap: var(--g-space-3); }
    .fo-pc__psearch { flex: 1 1 auto; min-inline-size: 0; }
    .fo-pc__plist { flex: 1 1 0; min-block-size: 7rem; overflow-y: auto; scrollbar-width: thin; }
    .fo-pc__inputs.is-products { padding-block: var(--g-space-2); }
    .fo-pc__inputs.is-products .fo-pc__title, .fo-pc__inputs.is-products .fo-pc__form { gap: var(--g-space-3); }
    .fo-pc__inputs.is-products .fo-pc__title { margin-block-end: var(--g-space-3); }
    .fo-pc__money { flex: 0 0 auto; margin: var(--g-space-2) var(--g-space-3); }
    .fo-pc__products { display: flex; flex-direction: column; margin: 0; padding: var(--g-space-2) var(--g-space-2) 0 0; list-style: none; }
    .fo-pc__product { display: grid; grid-template-columns: minmax(0, 1fr) 7rem 6rem auto; align-items: center; column-gap: var(--g-space-4); min-block-size: 2.5rem; border-block-end: 1px solid var(--g-color-outline-variant); }
    .fo-pc__product.is-picked .fo-pc__pname { color: var(--g-color-primary); font-weight: var(--g-weight-medium); }
    .fo-pc__pstock, .fo-pc__pprice { text-align: end; }
    @media (max-width: 900px) {
      .fo-pc { grid-template-columns: minmax(0, 1fr); block-size: auto; }
      .fo-pc__types .fo-pc__scroll { flex-direction: row; flex-wrap: wrap; }
      .fo-pc__type { inline-size: auto; }
      .fo-pc__services .fo-pc__scroll { max-block-size: 14rem; }
      .fo-pc__product { grid-template-columns: minmax(0, 1fr) auto; }
    }
  `],
})
export class FolioPostBodyComponent {
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly services = input<FolioServiceOptionDTO[]>([]);
  /** Lựa chọn của ô «Phòng phát sinh» (ô LUÔN hiện đúng giá trị sẽ ghi). */
  readonly roomOptions = input<{ id: number; name: string }[]>([]);
  /** Dịch vụ vừa ghi trong phiên. */
  readonly recent = input<{ id: number }[]>([]);
  readonly selected = input<FolioServiceOptionDTO | null>(null);
  /** Câu «Đã ghi …» sau «Lưu và thêm mới». */
  readonly done = input<string | null>(null);
  readonly products = input<ProductRowVm[]>([]);
  readonly quantityOptions = input<Record<number, ControlOptions>>({});
  /** Ô giá của từng món; trống = dịch vụ không cho sửa giá (chỉ hiện số). */
  readonly priceOptions = input<Record<number, ControlOptions>>({});
  readonly maxQuantity = input(0);
  /** Dịch vụ khác còn nhập dở: mã dịch vụ → số món đã lấy (0 = nhập dở ô khác). */
  readonly pending = input<Record<number, number>>({});
  /** Đã bấm Lưu mà chưa chọn sản phẩm nào. */
  readonly productsMissing = input(false);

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

  /** Dòng đang vẽ = theo bộ lọc, cộng dòng có giá đang sai: ô lỗi phải luôn thấy được để «Lưu» nhảy tới. */
  get listedProducts(): ProductRowVm[] {
    const shown = this.shownProducts();
    const bad = (p: ProductRowVm): boolean => !!this.priceOptions()[p.productId]?.form.get(String(p.productId))?.invalid;
    return this.products().some((p) => bad(p) && !shown.includes(p)) ? this.products().filter((p) => shown.includes(p) || bad(p)) : shown;
  }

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
  readonly types = computed<TypeTab[]>(() => {
    const map = new Map<number, TypeTab>();
    for (const s of this.services()) {
      const tab = map.get(s.serviceTypeId) ?? { id: s.serviceTypeId, name: s.serviceTypeName, count: 0 };
      map.set(s.serviceTypeId, { ...tab, count: tab.count + 1 });
    }
    return [...map.values()];
  });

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
  readonly typeId = linkedSignal<{ type: number | null; recent: number; first: number | null }, number | null>({
    source: () => ({ type: this.selected()?.serviceTypeId ?? null, recent: this.recentServices().length, first: this.types()[0]?.id ?? null }),
    computation: (src, previous) => {
      if (previous?.value === RECENT_TAB) return RECENT_TAB;
      return src.type ?? previous?.value ?? (src.recent ? RECENT_TAB : src.first);
    },
  });

  /** Chữ đang tìm ở cột 2 (tìm trong MỌI loại). */
  readonly keyword = signal('');
  readonly searching = computed(() => this.keyword().trim() !== '');

  /** Cột 2: đang tìm ⇒ khớp tên dịch vụ, tên loại hoặc tên sản phẩm (không phân biệt dấu); không thì «Gần đây» / loại đang mở. */
  readonly visible = computed<ServiceHit[]>(() => {
    const keyword = this.keyword().trim();
    const plain = (list: FolioServiceOptionDTO[]): ServiceHit[] => list.map((service) => ({ service, product: null }));
    if (!keyword) return plain(this.typeId() === RECENT_TAB ? this.recentServices() : this.services().filter((s) => s.serviceTypeId === this.typeId()));
    return this.services().flatMap((service): ServiceHit[] => {
      if (matchVi([service.name, service.serviceTypeName], keyword)) return [{ service, product: null }];
      const product = isProductService(service) ? service.products.find((p) => matchVi(p.name, keyword)) : undefined;
      return product ? [{ service, product: product.name }] : [];
    });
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
