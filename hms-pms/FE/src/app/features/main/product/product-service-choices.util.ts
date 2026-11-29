// product-service-choices.util.ts — lựa chọn của ô «Dịch vụ liên kết» TÌM PHÍA MÁY CHỦ (R-02-11-12, UI-02-11-2; dev chốt 2026-11-26). Lớp THUẦN (không Angular / DOM ⇒ nạp được vào `node --test`:
// scripts/tests/product-service-choices.util.test.mjs). Lõi chưa có ô chọn NHIỀU tìm phía máy chủ ⇒ ô «Tìm dịch vụ» (ct-textbox) gọi `SearchServices?key=`, ô chọn nhiều của lõi hiện KẾT QUẢ + MỤC ĐÃ CHỌN.
// LUẬT KHÔNG ĐƯỢC PHÁ: mọi Id đang chọn LUÔN có trong lựa chọn — ô chọn nhiều bỏ giá trị không có mục tương ứng ở lần bấm kế tiếp, tức là Lưu sẽ mất liên kết dịch vụ nằm ngoài trang kết quả.

import { PRODUCT_SERVICE_LOOKUP_LIMIT, ProductServiceOptionDTO } from './product.model';
import { mergeServiceOptions, trimmed } from './product-payload.util';

/** Trạng thái của lượt tìm mới nhất. */
export type ServiceSearchState = 'loading' | 'ready' | 'failed';

/** Bộ tìm + gộp lựa chọn dịch vụ của MỘT hộp: chỉ nhận kết quả của lượt mới nhất, nhớ mọi dịch vụ đã thấy để mục đã chọn giữ được tên. */
export class ServiceChoicePicker {
  /** Trạng thái của lượt tìm mới nhất. */
  state: ServiceSearchState = 'loading';

  /** Đã có ít nhất một lượt tìm trả kết quả. */
  loaded = false;

  /** Khách sạn KHÔNG có dịch vụ nào chọn được (lượt tìm KHÔNG từ khoá trả rỗng) — UI-02-11-2. */
  catalogEmpty = false;

  private key = '';
  private results: ProductServiceOptionDTO[] = [];
  private turn = 0;
  private readonly known = new Map<number, ProductServiceOptionDTO>();
  private readonly fetch: (key: string, done: (list: ProductServiceOptionDTO[] | null) => void) => unknown;
  private readonly changed: () => void;

  /** Tham số: `fetch` gọi API với từ khoá rồi gọi `done` (null = không tải được); `changed` báo bên gọi dựng lại lựa chọn. */
  constructor(fetch: (key: string, done: (list: ProductServiceOptionDTO[] | null) => void) => unknown, changed: () => void) {
    this.fetch = fetch;
    this.changed = changed;
  }

  /** Tìm theo từ khoá Mã / Tên (đã cắt khoảng trắng; rỗng = trang đầu). Kết quả của lượt cũ về muộn bị bỏ; lỗi ⇒ `failed`, GIỮ kết quả trước đó. */
  search(key: unknown): void {
    this.key = trimmed(key);
    const mine = ++this.turn;
    this.state = 'loading';
    this.changed();
    this.fetch(this.key, (list) => {
      if (mine !== this.turn) return;   // phản hồi muộn của từ khoá cũ
      if (list === null) {
        this.state = 'failed';
      } else {
        this.state = 'ready';
        this.loaded = true;
        this.results = list;
        for (const x of list) this.known.set(x.id, x);
        if (this.key === '') this.catalogEmpty = list.length === 0;
        else if (list.length) this.catalogEmpty = false;
      }
      this.changed();
    });
  }

  /** Tìm lại với từ khoá hiện tại (nút «Thử lại»). */
  retry(): void {
    this.search(this.key);
  }

  /** Có từ khoá mà không dịch vụ nào khớp. */
  get noMatch(): boolean {
    return this.state === 'ready' && this.key !== '' && this.results.length === 0;
  }

  /** Lượt tìm chạm trần của máy chủ ⇒ còn dịch vụ chưa hiện, cần gõ từ khoá hẹp hơn. */
  get truncated(): boolean {
    return this.state === 'ready' && this.results.length >= PRODUCT_SERVICE_LOOKUP_LIMIT;
  }

  /**
   * Lựa chọn đang hiện = kết quả lượt tìm gần nhất ∪ dịch vụ đang liên kết của bản ghi ∪ MỌI mục đang chọn (kể cả nằm ngoài trang kết quả). Mục chưa từng thấy tên được giữ bằng nhãn «#Id».
   * Tham số: `selectedIds` Id đang chọn trong form; `linked` `services` của DTO; `inactiveSuffix` hậu tố của dịch vụ đã Ngừng sử dụng.
   */
  options(selectedIds: readonly number[], linked: readonly ProductServiceOptionDTO[] | null | undefined, inactiveSuffix: string): ProductServiceOptionDTO[] {
    const saved = linked ?? [];
    const selected = selectedIds.map((id) => this.known.get(id) ?? saved.find((x) => x.id === id)
      ?? { id, code: '', name: '', displayName: `#${id}`, billType: 1, status: true });
    return mergeServiceOptions(this.results, [...saved, ...selected], inactiveSuffix);
  }
}
