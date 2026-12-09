// parts/folio-post-body.component.ts — THÂN hộp «Thêm giao dịch dịch vụ» BA CỘT (dev 2026-12-09: «cột 1 là loại dịch vụ, chọn vào đó có list dịch vụ ở cột 2, cột 3 là nhập số tiền»; «bỏ cột cả đơn để có diện tích»).
// Thân THUẦN: Input / Output, KHÔNG gọi API, KHÔNG tính tiền (số của giao dịch = `amount` do máy chủ trả). Trạng thái riêng của thân chỉ là chỗ đang xem:
// loại dịch vụ đang mở và chữ đang tìm. Dịch vụ chọn nằm ở ô `serviceId` của form (giữ nguyên hợp đồng với hộp thật: serviceId · useReservationRoomId · price · quantity · discountRate · discountPrice · note).
import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import type { FormGroup } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { ControlOptions } from '@core/models/app.model';
import { folioMoney, isProductService } from '../../../main/folio/folio.util';
import { MAX_QUANTITY } from '../folio-write.sample-data';
import { foldText } from './folio-write.model';
import type { FolioAmountRow, FolioProductRow, FolioServiceOption } from './folio-write.model';

/** Mã tab giả của «Gần đây» ở cột 1 (mã loại dịch vụ thật luôn dương). */
const RECENT_TAB = -1;

interface TypeTab { id: number; name: string; count: number }
/** Một dòng của cột 2: dịch vụ + tên sản phẩm khớp chữ tìm (khi khớp theo sản phẩm). */
interface ServiceHit { service: FolioServiceOption; product: string | null }

@Component({
  selector: 'app-folio-post-body',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-post-body.component.html',
  styleUrl: './folio-post-body.component.scss',
})
export class FolioPostBodyComponent {
  private readonly translate = inject(TranslateService);

  /** Pha tải của hộp: sẵn sàng · đang tải dữ liệu hộp (khung xương như hộp thật) · lỗi tải (hộp lỗi + «Thử lại»). */
  readonly phase = input<'ready' | 'loading' | 'error'>('ready');
  /** Form do hộp dựng (cùng tên ô như hộp thật). */
  readonly form = input.required<FormGroup>();
  readonly options = input.required<Record<string, ControlOptions>>();
  readonly services = input<FolioServiceOption[]>([]);
  /** Phòng đang ở của đơn (ô «Phòng phát sinh» — LUÔN hiện đúng giá trị sẽ ghi). */
  readonly rooms = input<{ id: number; name: string }[]>([]);
  /** Dịch vụ dùng gần nhất trong PHIÊN (chỉ FE). */
  readonly recent = input<FolioServiceOption[]>([]);
  readonly selected = input<FolioServiceOption | null>(null);
  /** Tiền của giao dịch sắp ghi (máy chủ tính); null ⇒ chưa đủ dữ liệu. */
  readonly amount = input<FolioAmountRow | null>(null);
  /** Tiền trước giảm giá (chỉ để viết «X − giảm Y»). */
  readonly gross = input(0);
  /** Câu «Đã ghi …» sau «Lưu và thêm mới». */
  readonly done = input<string | null>(null);
  /** Sản phẩm đã gắn với dịch vụ (rỗng khi chưa gắn). */
  readonly products = input<FolioProductRow[]>([]);
  readonly quantityOptions = input<Record<number, ControlOptions>>({});
  /** Dịch vụ khác còn món chưa ghi: mã dịch vụ → số món. */
  readonly pending = input<Record<number, number>>({});
  /** Đã bấm Lưu mà chưa chọn sản phẩm nào. */
  readonly productsMissing = input(false);
  /** «Huỷ và ghi lại»: mã giao dịch cũ sẽ bị huỷ (null = ghi mới). */
  readonly replaceId = input<number | null>(null);

  readonly step = output<{ productId: number; delta: number }>();
  /** Chọn dịch vụ ở cột 2. */
  readonly pickService = output<number>();
  /** «Thử lại» khi tải hộp lỗi. */
  readonly retry = output<void>();

  readonly maxQuantity = MAX_QUANTITY;
  readonly recentTab = RECENT_TAB;
  /** Cấu hình dịch vụ quyết định: «Theo từng sản phẩm» ⇒ bảng sản phẩm; «Mặc định» ⇒ ô Giá + Số lượng. */
  readonly byProduct = computed(() => isProductService(this.selected()));
  /** Số sản phẩm đang có số lượng > 0. */
  readonly pickedCount = computed(() => this.products().filter((p) => p.quantity > 0).length);

  /** Chọn một dòng cột 2 do khớp TÊN SẢN PHẨM ⇒ mang chữ đang tìm sang ô tìm sản phẩm của cột 3. */
  private carried = '';
  /** Chữ đang tìm trong bảng sản phẩm; đổi dịch vụ thì làm lại từ đầu. */
  readonly productKeyword = linkedSignal<number | null, string>({
    source: () => this.selected()?.id ?? null,
    computation: () => { const text = this.carried; this.carried = ''; return text; },
  });
  /** «Đã chọn»: các món đã lấy LÚC BẬT (giữ nguyên khi sửa số, dòng không nhảy); đổi dịch vụ hoặc ghi xong thì bỏ. */
  private readonly kept = linkedSignal<string, Set<number> | null>({ source: () => `${this.selected()?.id}|${this.done() ?? ''}`, computation: () => null });
  readonly onlyPicked = computed(() => !!this.kept() && this.pickedCount() > 0);

  /** Bảng sản phẩm đang hiện: đang tìm ⇒ mọi món khớp tên (không phân biệt dấu); không thì tất cả hoặc chỉ món đã lấy. */
  readonly shownProducts = computed<FolioProductRow[]>(() => {
    const k = foldText(this.productKeyword().trim());
    if (k) return this.products().filter((p) => foldText(p.name).includes(k));
    const kept = this.kept();
    return kept && this.onlyPicked() ? this.products().filter((p) => kept.has(p.productId)) : this.products();
  });

  /** Enter trong ô tìm sản phẩm = thêm một món đầu danh sách; giữ chữ đã bôi đen để gõ món kế tiếp. */
  addFirstProduct(event: Event): void {
    event.preventDefault();
    const first = this.productKeyword().trim() ? this.shownProducts()[0] : undefined;
    if (!first) return;
    this.step.emit({ productId: first.productId, delta: 1 });
    (event.target as HTMLInputElement).select();
  }

  togglePicked(): void {
    this.productKeyword.set('');
    this.kept.set(this.onlyPicked() ? null : new Set(this.products().filter((p) => p.quantity > 0).map((p) => p.productId)));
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

  /** Loại có dịch vụ còn món chưa ghi: mã loại → số món. */
  readonly pendingByType = computed(() => {
    const out: Record<number, number> = {};
    for (const s of this.services()) {
      const n = this.pending()[s.id];
      if (n) out[s.serviceTypeId] = (out[s.serviceTypeId] ?? 0) + n;
    }
    return out;
  });

  /** Loại đang mở: theo dịch vụ đã chọn, chưa chọn thì «Gần đây» (nếu có) hoặc loại đầu; người dùng bấm tab khác thì theo người dùng. */
  readonly typeId = linkedSignal<{ type: number | null; recent: number; first: number | null }, number | null>({
    source: () => ({ type: this.selected()?.serviceTypeId ?? null, recent: this.recent().length, first: this.types()[0]?.id ?? null }),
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
    const k = foldText(this.keyword().trim());
    const plain = (list: FolioServiceOption[]): ServiceHit[] => list.map((service) => ({ service, product: null }));
    if (!k) return plain(this.typeId() === RECENT_TAB ? this.recent() : this.services().filter((s) => s.serviceTypeId === this.typeId()));
    return this.services().flatMap((service): ServiceHit[] => {
      if (foldText(service.name).includes(k) || foldText(service.serviceTypeName).includes(k)) return [{ service, product: null }];
      const product = service.billType === 1 ? service.products?.find((p) => foldText(p.name).includes(k)) : undefined;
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
  pickFirst(event: Event): void {
    event.preventDefault();
    const first = this.visible()[0];
    if (first) this.pick(first);
  }

  /** Bấm Lưu khi chưa chọn dịch vụ (ô `serviceId` đã bị đánh dấu chạm) ⇒ báo ngay đầu cột 2. */
  get serviceMissing(): boolean {
    const c = this.form().get('serviceId');
    return !!c && c.touched && c.invalid;
  }

  /** Lựa chọn của ô phòng: dịch vụ không đòi phòng thêm «Cả đơn» (mã 0) lên đầu. */
  readonly roomOptions = computed(() => (this.selected()?.requireRoom === false ? [{ id: 0, name: this.translate.instant('folio.post.service.wholeOrder') }, ...this.rooms()] : this.rooms()));

  money(value: number): string { return folioMoney(value); }

  /** Theo dõi kho (có số tồn) mới hiện dòng tồn; máy chủ cho bán âm (chỉ báo) nên đây là CẢNH BÁO, không chặn. */
  tracksStock(p: FolioProductRow): boolean { return p.stock !== null && p.stock !== undefined; }
  overStock(p: FolioProductRow): boolean { return this.tracksStock(p) && p.quantity > p.stock!; }
}
