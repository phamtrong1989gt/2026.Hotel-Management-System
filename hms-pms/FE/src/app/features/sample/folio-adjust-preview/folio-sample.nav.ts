// folio-sample.nav.ts — ĐIỀU HƯỚNG CỦA TRANG MẪU: sáu khung nhìn (?view=) và các ca (?state=) của từng khung. CHỈ trang mẫu dùng (thanh dev «Bản mẫu»); xoá cùng thư mục khi dev «chốt UI».
// Thanh dev nằm TRONG từng hộp (hộp toàn màn hình phủ kín trang, nên thanh không thể đứng sau hộp) — mọi hộp nhận `nav` qua dữ liệu hộp (`MAT_DIALOG_DATA`).
import { MAIN_STATES, DETAIL_STATES } from './folio-main.sample-data';
import { COMP_STATES, DISCOUNT_STATES, ONBEHALF_STATES } from './folio-box.sample-data';
import { LIST_STATES, PAY_STATES, POST_STATES } from './folio-write.sample-data';

/** Khung nhìn theo thứ tự thanh chọn: List chọn đơn → Màn Folio → Chi tiết → các hộp ghi (Thêm dịch vụ · Thanh toán · Đền bù · Giảm giá · Thu thay). */
export const SAMPLE_VIEWS = ['list', 'folio', 'detail', 'post', 'pay', 'compensation', 'discount', 'onbehalf'] as const;
export type SampleView = (typeof SAMPLE_VIEWS)[number];

/** Đọc `?view=`; lạ ⇒ `list`. */
export function sampleViewOf(raw: string | null): SampleView {
  return (SAMPLE_VIEWS as readonly string[]).includes(raw ?? '') ? (raw as SampleView) : 'list';
}

/** Khung «Màn Folio»: `tabs` = cột TAB DỌC liền khối với panel (phương án chính, dev vẽ tay 2026-12-06) · `cards` = dãy thẻ rời hiện có (để so). `?layout=`. */
export const SAMPLE_LAYOUTS = ['tabs', 'cards'] as const;
export type SampleLayout = (typeof SAMPLE_LAYOUTS)[number];

/** Đọc `?layout=`; lạ ⇒ `tabs`. */
export function sampleLayoutOf(raw: string | null): SampleLayout {
  return (SAMPLE_LAYOUTS as readonly string[]).includes(raw ?? '') ? (raw as SampleLayout) : 'tabs';
}

/** Hàng tab «Trang» (T2) của khung tab dọc: `always` = luôn hiện (MÀN THẬT từ 2026-12-08, dev: «1 trang giao diện cũng giống nhiều trang để tránh nhảy form») · `auto` = chỉ hiện khi Folio có ≥ 2 trang hoặc có trang HỦY (phương án cũ, chỉ để so). `?pages=`. */
export const SAMPLE_PAGES = ['always', 'auto'] as const;
export type SamplePages = (typeof SAMPLE_PAGES)[number];

/** Đọc `?pages=`; lạ ⇒ `always` (như màn thật). */
export function samplePagesOf(raw: string | null): SamplePages {
  return (SAMPLE_PAGES as readonly string[]).includes(raw ?? '') ? (raw as SamplePages) : 'always';
}

/** Bộ LOẠI DỊCH VỤ trên thanh nút ghi (v2.8): `few` = 4 loại như CSDL dev (Ăn uống · Tiện ích và vận chuyển · Minibar và đồ uống · Phụ phí và đền bù) · `many` = 9 loại, có tên rất dài (kiểm tràn ⇒ «Khác ▾»). `?types=`. */
export const SAMPLE_TYPES = ['few', 'many'] as const;
export type SampleTypes = (typeof SAMPLE_TYPES)[number];

/** Đọc `?types=`; lạ ⇒ `few`. */
export function sampleTypesOf(raw: string | null): SampleTypes {
  return (SAMPLE_TYPES as readonly string[]).includes(raw ?? '') ? (raw as SampleTypes) : 'few';
}

/** Các ca của một khung nhìn. */
export function statesOf(view: SampleView): readonly string[] {
  switch (view) {
    case 'list': return LIST_STATES;
    case 'folio': return MAIN_STATES;
    case 'detail': return DETAIL_STATES;
    case 'post': return POST_STATES;
    case 'compensation': return COMP_STATES;
    case 'discount': return DISCOUNT_STATES;
    case 'onbehalf': return ONBEHALF_STATES;
    default: return PAY_STATES;
  }
}

/** Trạng thái điều hướng đưa vào mọi hộp / màn của trang mẫu. */
export interface SampleNav {
  view: SampleView;
  state: string;
  /** Khung danh sách Folio của «Màn Folio» (tab dọc | thẻ rời). */
  layout: SampleLayout;
  /** Đổi khung danh sách Folio (giữ khung nhìn + ca). */
  setLayout(layout: SampleLayout): void;
  /** Hàng tab «Trang» (T2): luôn hiện (như màn thật) hay tự thu gọn khi một bill (phương án cũ). */
  pages: SamplePages;
  setPages(pages: SamplePages): void;
  /** Bộ loại dịch vụ trên thanh nút ghi: 4 loại (như CSDL dev) hay nhiều loại (9, tên dài). */
  types: SampleTypes;
  setTypes(types: SampleTypes): void;
  /** Đổi khung nhìn / ca bằng đường dẫn (trang mẫu dựng lại cả chồng hộp). */
  go(view: SampleView, state: string): void;
  /** «Đặt lại ca»: dựng lại đúng khung nhìn / ca đang xem. */
  reset(): void;
}

/** Dữ liệu chung của mọi hộp mẫu. */
export interface SampleDialogData {
  nav: SampleNav;
  /** Hộp mở từ nút của Màn Folio: thanh dev đã nằm ở Màn Folio, hộp KHÔNG thêm thanh thứ hai (luôn MỘT thanh). */
  fromMain?: boolean;
}
