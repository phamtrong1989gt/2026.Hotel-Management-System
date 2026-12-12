// folio-write.sample-data.ts — DỮ LIỆU GIẢ của vòng 4 (ui-design.md v2.5.8+): màn List chọn đơn, hộp Thêm dịch vụ, hộp Thanh toán / Đặt cọc / Hoàn tiền. CHỈ FE, không API.
// Cùng bộ giao dịch / Folio P.103 của các khung nhìn trước: đơn RV-261204-017 «Khách đoàn A» còn nợ 1.782.000 (= Σ ba giao dịch đã điều chỉnh ở hộp Điều chỉnh: 1.980.000 − 198.000).
// Mỗi ca ghi sẵn trạng thái ban đầu của khung nhìn; trang mẫu đọc `?view=list|post|pay&state=<ca>`. Số tiền do «máy chủ giả» (`fakeAmount`) — màn thật nhận số của máy chủ (DEV CHỐT 5: FE không tính).
import { LIST_TEXT_KEYS, orderMatches } from './parts/folio-write.model';
import type { FolioAmountRow, FolioListRow, FolioMethodOption, FolioServiceOption, FolioServiceType, FolioWriteCtx, ListFind } from './parts/folio-write.model';
import type { SampleTypes } from './folio-sample.nav';

// ───────────────────────────── List ─────────────────────────────
export const LIST_STATES = ['default', 'search', 'empty', 'loading', 'error', 'long'] as const;
export type ListState = (typeof LIST_STATES)[number];

/** Đọc `?state=` của khung nhìn List (lạ ⇒ `default`). */
export function listStateOf(raw: string | null): ListState {
  return (LIST_STATES as readonly string[]).includes(raw ?? '') ? (raw as ListState) : 'default';
}

/** Pha của bảng List: có dữ liệu (rỗng suy ra từ số dòng) · đang nạp lại (giữ dòng cũ, mờ) · lỗi. */
export type ListPhase = 'ready' | 'loading' | 'error';

/** Ca List: đơn của «máy chủ giả» + chip (`shortcut`) và ô tìm ban đầu. `total` = tổng số đơn (phân trang). */
export interface ListCase { phase: ListPhase; all: FolioListRow[]; shortcut: string; find: ListFind; total: number }

/** Chip của List = lối tắt của Đặt phòng: 3 «Đang ở» · 2 «Đi hôm nay» (đề xuất thêm — máy chủ đã đếm sẵn) · 5 «Còn nợ». */
export const LIST_SHORTCUTS = [
  { id: 3, label: 'folio.orderList.chip.inhouse' },
  { id: 2, label: 'folio.orderList.chip.departure' },
  { id: 5, label: 'folio.orderList.chip.owing' },
] as const;

const STATUS = { booked: 1, checkin: 3, checkout: 4 } as const;
/** Ngày hệ thống của khách sạn mẫu là 04/12/2026. `service` = tiền dịch vụ đã ghi, `paid` = tiền đã thu (số dương; sổ lưu âm). */
/** `codes` = phòng đã gán (phân cách dấu phẩy), `stay` = tên khách đã khai (phân cách dấu phẩy); bỏ trống = chưa gán / chưa khai. */
interface Seed { name?: string; orderer: string; phone: string; status: keyof typeof STATUS; from: number; to: number; rooms?: number; guests?: number; codes?: string; stay?: string; service?: number; paid?: number; hidden?: number }
const splitList = (s: string | undefined): string[] => (s ? s.split(', ') : []);
const order = (id: number, ref: string, s: Seed): FolioListRow => {
  const service = s.service ?? 0;
  const paid = s.paid ?? 0;
  const day = (n: number) => `2026-${n > 100 ? '11' : '12'}-${String(n % 100).padStart(2, '0')}`;
  return {
    id, bookingReference: ref, bookingName: s.name ?? s.orderer, ordererFullName: s.orderer, ordererPhone: s.phone, status: STATUS[s.status],
    partnerId: id % 3 === 0 ? 2 : 1, partnerName: id % 3 === 0 ? 'Công ty Hoàng Long' : 'Khách lẻ', rentalType: 0,
    arrival: `${day(s.from)}T14:00:00`, departure: `${day(s.to)}T12:00:00`, roomCount: s.rooms ?? 1, guestCount: s.guests ?? 2,
    roomCodes: splitList(s.codes), guestNames: splitList(s.stay),
    serviceAmount: service, paidAmount: -paid, folioBalance: service - paid,
    isArrivalToday: s.status === 'booked' && s.from === 4, isDepartureToday: s.status === 'checkin' && s.to === 4,
    hiddenOwing: s.hidden ? { count: 1, amount: s.hidden } : null,
    createdDate: `2026-12-0${(id % 4) + 1}T0${(id % 8) + 1}:15:00`, createdUser: 1, createdUserObject: { displayName: 'Thu ngân A' },
  };
};

/** Đơn của khách sạn mẫu. Dòng đầu = đơn P.103 của mọi khung nhìn khác. */
export const ORDERS: FolioListRow[] = [
  order(1, 'RV-261204-017', { name: 'Khách đoàn A', orderer: 'Lê Minh Quân', phone: '0903 112 458', status: 'checkin', from: 2, to: 4, rooms: 4, guests: 8, codes: '103, 104, 105, 106', stay: 'Lê Minh Quân, Nguyễn Thu Hà, Trần Quốc Việt, Phạm Ngọc Bích, Đỗ Anh Tuấn, Vũ Thị Hoa, Bùi Đức Long, Hồ Thanh Mai', service: 4282000, paid: 2500000 }),
  order(2, 'RV-261205-003', { name: 'Gia đình Trần', orderer: 'Trần Văn Bách', phone: '0912 004 771', status: 'checkin', from: 3, to: 6, rooms: 2, guests: 5, codes: '201, 202', stay: 'Trần Văn Bách, Lý Thị Hồng, Trần Gia Bảo, Trần Khánh An, Lý Văn Sơn', service: 3600000, paid: 3600000 }),
  order(3, 'RV-261203-011', { name: 'Công ty Hoàng Long', orderer: 'Phạm Thu Trang', phone: '0988 456 120', status: 'checkin', from: 3, to: 5, codes: '305', stay: 'Hoàng Đình Nam, Cao Thị Yến', service: 4650000 }),
  order(4, 'RV-261206-002', { orderer: 'Đỗ Quang Đức', phone: '0977 301 265', status: 'checkin', from: 1, to: 4, codes: '102', stay: 'Đỗ Quang Đức, Mai Phương Linh', service: 1700000, paid: 2000000 }),
  order(5, 'RV-261201-009', { name: 'Hội thảo ngân hàng', orderer: 'Vũ Hải Yến', phone: '0905 889 014', status: 'checkout', from: 1, to: 3, rooms: 3, guests: 6, codes: '301, 302, 303', stay: 'Vũ Hải Yến, Đinh Công Mạnh, Tạ Thị Loan, Lương Văn Hải, Chu Minh Châu, Phan Đức Thắng', service: 9450000, paid: 9000000 }),
  order(6, 'RV-261205-008', { name: 'Đoàn kỹ sư Hàn Quốc', orderer: 'Park Min Jun', phone: '0934 220 673', status: 'checkin', from: 2, to: 9, rooms: 2, guests: 4, codes: '401, 402', stay: 'Park Min Jun, Kim Seo Yeon, Lee Dong Hyun, Choi Ji Woo', service: 17300000, paid: 5000000 }),
  order(7, 'RV-261206-005', { orderer: 'Nguyễn Thị Mai', phone: '0966 718 204', status: 'booked', from: 4, to: 5, guests: 1 }),
  order(8, 'RV-261130-004', { orderer: 'Hoàng Thị Lan', phone: '0919 553 827', status: 'checkout', from: 130, to: 2, codes: '203', stay: 'Hoàng Thị Lan', service: 1250000, paid: 1250000 }),
  order(9, 'RV-261206-006', { orderer: 'Ngô Mạnh Hùng', phone: '0982 047 336', status: 'booked', from: 6, to: 8, codes: '204', service: 1050000, paid: 2000000, hidden: 50000 }),
  order(10, 'RV-261204-021', { orderer: 'Lâm Văn Tám', phone: '0945 610 982', status: 'checkin', from: 3, to: 4, guests: 1, codes: '205', stay: 'Lâm Văn Tám', service: 590000, paid: 500000 }),
  // Phòng 302 đã cho thuê lại: gõ «302» ra cả đơn đã trả còn nợ lẫn khách đang ở — khách đang ở phải đứng trước.
  order(15, 'RV-261203-040', { orderer: 'Trịnh Văn Khoa', phone: '0936 905 117', status: 'checkin', from: 3, to: 6, guests: 1, codes: '302', stay: 'Trịnh Văn Khoa', service: 800000 }),
];

/** Ca `long`: nhiều đơn, tên rất dài, đủ trạng thái (bảng cuộn trong khung, phân trang 126 đơn). */
const LONG_ORDERS: FolioListRow[] = [
  ORDERS[0], ORDERS[2], ORDERS[3], ORDERS[4], ORDERS[5], ORDERS[6],
  order(11, 'RV-261203-030', { name: 'Hội nghị khách hàng thường niên của tập đoàn Hoàng Long và các công ty thành viên miền Trung', orderer: 'Nguyễn Thị Thanh Hương Giang', phone: '0903 774 551', status: 'checkin', from: 3, to: 7, rooms: 6, guests: 14, codes: '501, 502, 503, 504, 505, 506', stay: 'Nguyễn Thị Thanh Hương Giang, Trương Công Hoàng Long Vũ, Lê Thị Kim Ngân, Đoàn Văn Khải', service: 58250000, paid: 20000000 }),
  order(12, 'RV-261202-014', { name: 'Đoàn du lịch gia đình dòng họ Nguyễn Văn về dự lễ giỗ tổ', orderer: 'Nguyễn Văn Phước Thịnh', phone: '0913 208 640', status: 'checkin', from: 2, to: 4, rooms: 3, guests: 9, codes: '601, 602, 603', stay: 'Nguyễn Văn Phước Thịnh, Nguyễn Thị Diệu Hiền, Nguyễn Văn Đại', service: 8100000, paid: 6000000 }),
  order(13, 'RV-261206-012', { orderer: 'Đặng Thị Hồng Hạnh', phone: '0971 335 908', status: 'booked', from: 6, to: 7, paid: 500000 }),
  order(14, 'RV-261129-002', { name: 'Đoàn Nhật Bản Tokyo Marine & Nichido Fire Insurance', orderer: 'Takahashi Kenichiro', phone: '+81 90 5512 3340', status: 'checkout', from: 129, to: 2, rooms: 4, guests: 7, codes: '701, 702, 703, 704', stay: 'Takahashi Kenichiro, Watanabe Haruka, Kobayashi Ryuunosuke', service: 41600000, paid: 34000000 }),
];

export const LIST_CASES: Record<ListState, ListCase> = {
  default: { phase: 'ready', all: ORDERS, shortcut: '', find: {}, total: ORDERS.length },
  /** Khách báo «tôi ở phòng 302»: gõ số phòng. */
  search: { phase: 'ready', all: ORDERS, shortcut: '', find: { roomCode: '302' }, total: ORDERS.length },
  /** Đã bật hai chip «Đang ở» + «Còn nợ» mà không đơn nào khớp: câu rỗng-do-lọc + «Xoá bộ lọc». */
  empty: { phase: 'ready', all: [], shortcut: '3,5', find: {}, total: 0 },
  loading: { phase: 'loading', all: ORDERS, shortcut: '', find: {}, total: ORDERS.length },
  error: { phase: 'error', all: [], shortcut: '', find: {}, total: 0 },
  long: { phase: 'ready', all: LONG_ORDERS, shortcut: '', find: {}, total: 126 },
};

/** Có ô tìm CHỮ nào đang gõ (ô chọn / ngày thì lọc CÙNG chip, không bỏ chip). */
export const hasFind = (find: ListFind): boolean => LIST_TEXT_KEYS.some((k) => String(find[k] ?? '').trim() !== '');

/** Đơn khớp bộ lọc: chip («3» Đang ở, «2» Đi hôm nay, «5» Còn nợ; nhiều chip = HOẶC, rỗng = tất cả) + ô tìm theo cột. ĐANG GÕ TÌM thì bỏ qua chip. Máy chủ làm việc này ở màn thật. */
export function listVisible(all: readonly FolioListRow[], shortcut: string, find: ListFind): FolioListRow[] {
  const picked = hasFind(find) ? [] : shortcut.split(',').filter((s) => s !== '');
  const hits = all.filter((o) => orderMatches(o, find) && (picked.length === 0 || (picked.includes('3') && o.status === 3) || (picked.includes('2') && !!o.isDepartureToday) || (picked.includes('5') && (o.folioBalance ?? 0) > 0)));
  return hits.sort((a, b) => stayRank(a) - stayRank(b));
}

/** Thứ tự dòng (ĐỀ XUẤT — máy chủ nay xếp theo đơn tạo mới nhất): Đang ở → Đã đặt → còn lại. */
const stayRank = (o: FolioListRow): number => (o.status === 3 ? 0 : o.status === 1 ? 1 : 2);

// ───────────────────────────── Thêm dịch vụ ─────────────────────────────
/** Số lượng tối đa một dòng của khách sạn mẫu (`MaxQuantity`). */
export const MAX_QUANTITY = 100;

export const POST_STATES = ['room', 'minibar', 'one-product', 'one-simple', 'typed', 'many-services', 'no-product', 'main-one', 'main-many', 'whole', 'long-type', 'error', 'loading'] as const;
export type PostState = (typeof POST_STATES)[number];

/** Đọc `?state=` của khung nhìn Thêm dịch vụ (lạ ⇒ `room`). */
export function postStateOf(raw: string | null): PostState {
  return (POST_STATES as readonly string[]).includes(raw ?? '') ? (raw as PostState) : 'room';
}

/**
 * Loại dịch vụ + dịch vụ của khách sạn mẫu. Bốn loại đầu = đúng bốn loại của CSDL dev (tên thật, dài ngắn khác nhau); các loại sau chỉ có ở kịch bản «Nhiều loại» (v2.8, thanh dev).
 * Loại là DANH MỤC CẤU HÌNH được ⇒ số loại và độ dài tên đổi theo khách sạn. Dịch vụ 4 «Đưa đón sân bay» KHÔNG đòi phòng (⇒ «Cả đơn»).
 */
const FOOD = { serviceTypeId: 2, serviceTypeName: 'Ăn uống' };
const UTIL = { serviceTypeId: 3, serviceTypeName: 'Tiện ích và vận chuyển' };
const MINIBAR = { serviceTypeId: 4, serviceTypeName: 'Minibar và đồ uống' };
const FEE = { serviceTypeId: 8, serviceTypeName: 'Phụ phí và đền bù' };
const SPA = { serviceTypeId: 6, serviceTypeName: 'Spa & giải trí' };
const EVENT = { serviceTypeId: 9, serviceTypeName: 'Hội nghị và tiệc' };
const TOUR = { serviceTypeId: 10, serviceTypeName: 'Tour và thuê xe' };
const SOUVENIR = { serviceTypeId: 12, serviceTypeName: 'Quà lưu niệm' };
/** Tên loại RẤT dài (kiểm tràn nhãn nút, tiêu đề hộp, mục menu). */
export const LONG_TYPE_NAME = 'Giặt ủi, là hấp và chăm sóc quần áo cao cấp theo yêu cầu riêng của khách';
const LAUNDRY = { serviceTypeId: 11, serviceTypeName: LONG_TYPE_NAME };
/**
 * v2.8.7 — loại chỉ có MỘT dịch vụ (đúng dữ liệu CSDL dev: «Minibar và đồ uống» và «Phụ phí và đền bù» mỗi loại một dịch vụ). Hộp mở từ nút loại này TỰ CHỌN SẴN dịch vụ đó,
 * BỎ cột dịch vụ ⇒ hộp MỘT cột. Trùng tên với loại 4 / 8 (hai dịch vụ — ca hai cột) có chủ ý: bộ nút `few` dùng mã 13 / 14, bộ `many` và ca `minibar` dùng mã 4 / 8.
 */
const MINIBAR_ONE = { serviceTypeId: 13, serviceTypeName: 'Minibar và đồ uống' };
const FEE_ONE = { serviceTypeId: 14, serviceTypeName: 'Phụ phí và đền bù' };

/** 24 sản phẩm của dịch vụ Minibar (ô tìm sản phẩm + «Đã chọn n» chỉ có ý nghĩa khi danh sách dài). */
const MINIBAR_PRODUCTS: FolioServiceOption['products'] = [
  { productId: 1, name: 'Bia lon 330ml', unitName: 'Lon', price: 100000, stock: 24 },
  { productId: 2, name: 'Snack khoai tây', unitName: 'Gói', price: 100000, stock: 3 },
  { productId: 3, name: 'Nước ngọt lon', unitName: 'Lon', price: 30000, stock: 0 },
  { productId: 4, name: 'Nước suối 500ml', unitName: 'Chai', price: 25000, stock: 48 },
  { productId: 5, name: 'Sô-cô-la thanh', unitName: 'Thanh', price: 60000, stock: 1 },
  { productId: 6, name: 'Mì ly', unitName: 'Ly', price: 35000, stock: null },
  { productId: 7, name: 'Bia chai Hà Nội', unitName: 'Chai', price: 45000, stock: 36 },
  { productId: 8, name: 'Bia lon Sài Gòn', unitName: 'Lon', price: 40000, stock: 20 },
  { productId: 9, name: 'Rượu vang đỏ 375ml', unitName: 'Chai', price: 320000, stock: 4 },
  { productId: 10, name: 'Nước tăng lực', unitName: 'Lon', price: 35000, stock: 15 },
  { productId: 11, name: 'Trà xanh đóng chai', unitName: 'Chai', price: 25000, stock: 30 },
  { productId: 12, name: 'Cà phê lon', unitName: 'Lon', price: 30000, stock: 12 },
  { productId: 13, name: 'Nước dừa hộp', unitName: 'Hộp', price: 30000, stock: 9 },
  { productId: 14, name: 'Sữa tươi hộp', unitName: 'Hộp', price: 20000, stock: 22 },
  { productId: 15, name: 'Hạt điều rang', unitName: 'Gói', price: 80000, stock: 6 },
  { productId: 16, name: 'Đậu phộng da cá', unitName: 'Gói', price: 40000, stock: 11 },
  { productId: 17, name: 'Bánh quy bơ', unitName: 'Hộp', price: 50000, stock: 8 },
  { productId: 18, name: 'Kẹo bạc hà', unitName: 'Gói', price: 15000, stock: 40 },
  { productId: 19, name: 'Khô bò', unitName: 'Gói', price: 90000, stock: 2 },
  { productId: 20, name: 'Xúc xích ăn liền', unitName: 'Cái', price: 25000, stock: 18 },
  { productId: 21, name: 'Cháo ăn liền', unitName: 'Gói', price: 25000, stock: 14 },
  { productId: 22, name: 'Bàn chải du lịch', unitName: 'Cái', price: 20000, stock: null },
  { productId: 23, name: 'Dao cạo râu', unitName: 'Cái', price: 25000, stock: null },
  { productId: 24, name: 'Áo mưa dùng một lần', unitName: 'Cái', price: 15000, stock: null },
];

export const SERVICES: FolioServiceOption[] = [
  { id: 1, ...FOOD, isNET: true, name: 'Ăn sáng buffet', billType: 0, allowEditPrice: true, requireRoom: true, price: 625000 },
  { id: 8, ...FOOD, isNET: true, name: 'Set trưa', billType: 0, allowEditPrice: true, requireRoom: true, price: 180000 },
  { id: 9, ...FOOD, isNET: false, name: 'Ăn tối tại phòng', billType: 0, allowEditPrice: true, requireRoom: true, price: 320000 },
  { id: 2, ...UTIL, isNET: false, name: 'Giặt ủi', billType: 0, allowEditPrice: true, requireRoom: true, price: 110000 },
  { id: 10, ...UTIL, isNET: false, name: 'Giặt hấp áo vest', billType: 0, allowEditPrice: true, requireRoom: true, price: 150000 },
  { id: 4, ...UTIL, isNET: true, name: 'Đưa đón sân bay', billType: 0, allowEditPrice: false, requireRoom: false, price: 350000 },
  { id: 11, ...UTIL, isNET: true, name: 'Thuê xe máy (ngày)', billType: 0, allowEditPrice: true, requireRoom: true, price: 150000 },
  { id: 3, ...MINIBAR, isNET: true, name: 'Minibar', billType: 1, allowEditPrice: false, requireRoom: true, price: 0, products: MINIBAR_PRODUCTS },
  { id: 21, ...MINIBAR_ONE, isNET: true, name: 'Minibar', billType: 1, allowEditPrice: false, requireRoom: true, price: 0, products: MINIBAR_PRODUCTS },
  { id: 6, ...MINIBAR, isNET: true, name: 'Nước suối', billType: 0, allowEditPrice: false, requireRoom: true, price: 25000 },
  { id: 13, ...FEE, isNET: false, name: 'Phụ thu giường phụ', billType: 0, allowEditPrice: true, requireRoom: true, price: 200000 },
  { id: 14, ...FEE, isNET: false, name: 'Phí vệ sinh phòng', billType: 0, allowEditPrice: true, requireRoom: true, price: 150000 },
  { id: 22, ...FEE_ONE, isNET: false, name: 'Phụ thu thêm người', billType: 0, allowEditPrice: true, requireRoom: true, price: 200000 },
  // «Spa & giải trí» có 7 dịch vụ ⇒ danh sách đủ dài để thử ô tìm và thanh cuộn.
  { id: 5, ...SPA, isNET: false, name: 'Spa — massage đá nóng 90 phút', billType: 0, allowEditPrice: true, requireRoom: true, price: 600000 },
  { id: 12, ...SPA, isNET: false, name: 'Xông hơi', billType: 0, allowEditPrice: true, requireRoom: true, price: 200000 },
  { id: 23, ...SPA, isNET: false, name: 'Massage chân 60 phút', billType: 0, allowEditPrice: true, requireRoom: true, price: 350000 },
  { id: 24, ...SPA, isNET: false, name: 'Chăm sóc da mặt', billType: 0, allowEditPrice: true, requireRoom: true, price: 550000 },
  { id: 25, ...SPA, isNET: true, name: 'Phòng karaoke (giờ)', billType: 0, allowEditPrice: true, requireRoom: false, price: 400000 },
  { id: 26, ...SPA, isNET: true, name: 'Bể bơi — vé người lớn', billType: 0, allowEditPrice: true, requireRoom: false, price: 80000 },
  { id: 27, ...SPA, isNET: true, name: 'Phòng tập gym (ngày)', billType: 0, allowEditPrice: true, requireRoom: false, price: 60000 },
  { id: 15, ...EVENT, isNET: true, name: 'Thuê phòng họp (giờ)', billType: 0, allowEditPrice: true, requireRoom: false, price: 500000 },
  { id: 16, ...EVENT, isNET: true, name: 'Tiệc trà giải lao', billType: 0, allowEditPrice: true, requireRoom: false, price: 90000 },
  { id: 17, ...TOUR, isNET: false, name: 'Tour thành phố nửa ngày', billType: 0, allowEditPrice: true, requireRoom: false, price: 450000 },
  { id: 18, ...TOUR, isNET: false, name: 'Thuê xe 7 chỗ (ngày)', billType: 0, allowEditPrice: true, requireRoom: false, price: 1200000 },
  // Cấu hình «Theo từng sản phẩm» nhưng CHƯA gắn sản phẩm nào ⇒ chưa ghi được (NO_PRODUCT_LINKED).
  { id: 7, ...SOUVENIR, isNET: true, name: 'Đồ lưu niệm', billType: 1, allowEditPrice: false, requireRoom: true, price: 0, products: [] },
  { id: 19, ...LAUNDRY, isNET: false, name: 'Giặt hấp áo dài', billType: 0, allowEditPrice: true, requireRoom: true, price: 180000 },
  { id: 20, ...LAUNDRY, isNET: false, name: 'Là hơi khẩn trong 2 giờ', billType: 0, allowEditPrice: true, requireRoom: true, price: 90000 },
];

/**
 * Mã loại hiện trên thanh nút ghi theo kịch bản của thanh dev (`?types=`), theo thứ tự máy chủ trả (thứ tự xuất hiện trong danh sách dịch vụ).
 * Màn thật KHÔNG có bảng này: nó gom `serviceTypeId` từ `FolioPostContextDTO.services` (đã nạp sẵn cho ô lọc «Dịch vụ» — `loadFilterContext`).
 */
const TYPE_SETS: Record<SampleTypes, readonly number[]> = { few: [2, 3, 13, 14], many: [2, 3, 4, 8, 6, 9, 10, 12, 11] };

/** Loại dịch vụ (kèm số dịch vụ) của một kịch bản; loại không có dịch vụ nào KHÔNG xuất hiện (như màn thật: không dịch vụ để ghi thì không có nút). */
export function serviceTypesOf(set: SampleTypes): FolioServiceType[] {
  return TYPE_SETS[set].flatMap((id) => {
    const list = SERVICES.filter((s) => s.serviceTypeId === id);
    return list.length ? [{ id, name: list[0].serviceTypeName, count: list.length }] : [];
  });
}

/**
 * Dịch vụ của hộp BA CỘT (không khoá loại) theo bộ loại của thanh dev: loại 4 / 8 (hai dịch vụ) chỉ có ở bộ `many`, loại 13 / 14 (một dịch vụ) chỉ có ở bộ `few`.
 * Hai cặp trùng TÊN có chủ ý (xem MINIBAR_ONE) nên KHÔNG để cả hai cùng hiện trong cột «Loại dịch vụ» (sẽ thấy hai dòng «Minibar và đồ uống»).
 */
export function servicesFor(set: SampleTypes): FolioServiceOption[] {
  const drop = set === 'few' ? [4, 8] : [13, 14];
  return SERVICES.filter((s) => !drop.includes(s.serviceTypeId));
}

/** Một loại theo mã (trong mọi dịch vụ mẫu). */
export function serviceTypeById(id: number): FolioServiceType | null {
  const list = SERVICES.filter((s) => s.serviceTypeId === id);
  return list.length ? { id, name: list[0].serviceTypeName, count: list.length } : null;
}

/** Cỡ hộp Thêm dịch vụ mở từ NÚT LOẠI: LUÔN hai cột `dialog-xl` (960 px), kể cả loại một dịch vụ (dev 2026-12-10, dòng 50). Hộp ba cột do nơi gọi mở `dialog-2xl`. */
/** `pms-dialog-tall` (styles.scss) = hộp neo sát đỉnh hơn để thân cao thêm (dev 2026-12-11, dòng 59). */
export const POST_PANEL = ['dialog-xl', 'pms-dialog-tall'];

/** Phòng đang ở của đơn MAIN nhiều phòng (UseReservationRoomId). */
export const MAIN_ROOMS = [{ id: 101, name: 'P.101' }, { id: 103, name: 'P.103' }, { id: 105, name: 'P.105' }];

export const CTX_INFO = { hotel: 'KS Demo', stay: '04/12 14:00 → 07/12 12:00', partner: 'Khách lẻ' };
export const CTX_ROOM: FolioWriteCtx = { folioLabel: 'P.103 · Folio 10', isMain: false, page: 1, roomName: 'P.103', roomMode: 'fixed', info: CTX_INFO };
const CTX_MAIN_ONE: FolioWriteCtx = { folioLabel: 'Sổ quỹ chung', isMain: true, page: 1, roomName: 'P.101', roomMode: 'auto', info: CTX_INFO };
const CTX_MAIN_MANY: FolioWriteCtx = { folioLabel: 'Sổ quỹ chung', isMain: true, page: 1, roomName: null, roomMode: 'pick', info: CTX_INFO };
const CTX_WHOLE: FolioWriteCtx = { ...CTX_ROOM, roomName: null, roomMode: 'whole' };

/** Ca hộp Thêm dịch vụ: pha · ngữ cảnh ghi · dịch vụ / phòng đã chọn · đơn giá đã sửa (null = giá bảng giá) · hàng chip «gần đây» (mã dịch vụ) · khối «Thêm» mở sẵn · phòng của đơn MAIN. */
export interface PostCase {
  phase: 'ready' | 'loading' | 'error';
  /** Loại dịch vụ ĐÃ CHỌN SẴN (hộp mở từ nút loại — v2.8): cột «Loại dịch vụ» bỏ, hộp chỉ còn dịch vụ của loại này. */
  typeId: number;
  ctx: FolioWriteCtx;
  serviceId: number | null;
  roomId: number | null;
  priceEdit: number | null;
  recent: number[];
  rooms: { id: number; name: string }[];
  /** Số lượng điền sẵn theo mã sản phẩm (chỉ ca minh hoạ). */
  quantities?: Record<number, number>;
  /** Số lượng người ghi đã gõ (ca «đã nhập»). */
  typedQuantity?: number;
}

export const POST_CASES: Record<PostState, PostCase> = {
  room: { phase: 'ready', typeId: 2, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  minibar: { phase: 'ready', typeId: 4, ctx: CTX_ROOM, serviceId: 3, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS, quantities: { 1: 2, 2: 1 } },
  /** v2.8.7 — loại MỘT dịch vụ, theo sản phẩm (như «Minibar và đồ uống» của CSDL dev): dịch vụ tự chọn sẵn, không có cột dịch vụ, thấy ngay danh sách sản phẩm. */
  'one-product': { phase: 'ready', typeId: 13, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  /** v2.8.7 — loại MỘT dịch vụ, giá × số lượng (như «Phụ phí và đền bù» của CSDL dev). */
  'one-simple': { phase: 'ready', typeId: 14, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  /** Đợt 1: đã gõ số lượng ở «Phụ phí và đền bù» ⇒ thấy tiền + số dư sau ghi; bấm «Đền bù cho khách» thì hộp hỏi trước. */
  typed: { phase: 'ready', typeId: 14, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS, typedQuantity: 2 },
  /** v2.8.7 — loại NHIỀU dịch vụ (7 > ngưỡng 6): cột dịch vụ CÓ ô tìm. */
  'many-services': { phase: 'ready', typeId: 6, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  'no-product': { phase: 'ready', typeId: 12, ctx: CTX_ROOM, serviceId: 7, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  'main-one': { phase: 'ready', typeId: 2, ctx: CTX_MAIN_ONE, serviceId: null, roomId: 101, priceEdit: null, recent: [], rooms: [MAIN_ROOMS[0]] },
  'main-many': { phase: 'ready', typeId: 2, ctx: CTX_MAIN_MANY, serviceId: 1, roomId: null, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  whole: { phase: 'ready', typeId: 3, ctx: CTX_WHOLE, serviceId: 4, roomId: 0, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  /** Tên loại RẤT dài: tiêu đề hộp và ô tìm «Tìm trong …» không vỡ. */
  'long-type': { phase: 'ready', typeId: 11, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: MAIN_ROOMS },
  error: { phase: 'error', typeId: 2, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: [] },
  loading: { phase: 'loading', typeId: 2, ctx: CTX_ROOM, serviceId: null, roomId: 103, priceEdit: null, recent: [], rooms: [] },
};

/** «Máy chủ giả» của `AmountPreview` (DEV CHỐT 5): phí phục vụ 5% trên cơ sở, thuế 10% trên (cơ sở + phí); chiết khấu % hoặc số tiền (chặn trần). Chỉ để số trên màn khớp nhau. */
export function fakeAmount(price: number, quantity: number, rate: number | null, discount: number | null, serviceRate = 5, taxRate = 10, isNET = false): FolioAmountRow {
  const gross = Math.round(price * quantity);
  const cut = rate != null && rate > 0 ? Math.round((gross * rate) / 100) : Math.min(discount ?? 0, gross);
  const net = gross - cut;
  // Giá đã gồm thuế phí ⇒ tách ngược để tổng giữ nguyên; giá chưa gồm ⇒ cộng phí rồi cộng thuế.
  const base = isNET ? Math.round(net / ((1 + serviceRate / 100) * (1 + taxRate / 100))) : net;
  const fee = Math.round((base * serviceRate) / 100);
  const tax = isNET ? net - base - fee : Math.round(((base + fee) * taxRate) / 100);
  return { price, quantity, totalDiscount: cut, totalFirstTax: base, totalService: fee, totalTax: tax, total: base + fee + tax };
}

// ───────────────────────────── Thanh toán / Đặt cọc / Hoàn tiền / Công nợ ─────────────────────────────
export const PAY_STATES = ['owe', 'typed', 'credit', 'deposit', 'one-method', 'receivable', 'receivable-blocked', 'error'] as const;
export type PayState = (typeof PAY_STATES)[number];

/** Đọc `?state=` của khung nhìn Thanh toán (lạ ⇒ `owe`). */
export function payStateOf(raw: string | null): PayState {
  return (PAY_STATES as readonly string[]).includes(raw ?? '') ? (raw as PayState) : 'owe';
}

export const METHODS: FolioMethodOption[] = [{ id: 1, name: 'Tiền mặt' }, { id: 2, name: 'Chuyển khoản' }, { id: 3, name: 'Thẻ POS' }, { id: 4, name: 'Ví điện tử' }];

/** Loại hộp: 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác (khoá `folio.post.payment.title.N` của màn thật). */
export type PayKind = 0 | 1 | 2 | 3;

/** Ca hộp Thanh toán: pha · loại · ngữ cảnh · số dư bill (+ = còn nợ, − = đang thừa) · số tiền điền sẵn · phương thức mặc định (null = chưa có) · danh sách phương thức. */
export interface PayCase {
  phase: 'ready' | 'error';
  kind: PayKind;
  ctx: FolioWriteCtx;
  balance: number;
  amount: number | null;
  methodId: number | null;
  methods: FolioMethodOption[];
  /** Công nợ đối tác: đơn chỉ có đối tác mặc định ⇒ chặn. */
  partnerDefault?: boolean;
  /** Giá trị người ghi đã gõ (ca «đã nhập»). */
  typed?: Record<string, unknown>;
}

/** Phương thức của dịch vụ Công nợ (một phương thức ⇒ hiện chữ). */
export const RECEIVABLE_METHODS: FolioMethodOption[] = [{ id: 5, name: 'Ghi nợ công ty' }];

export const PAY_CASES: Record<PayState, PayCase> = {
  /** Còn nợ 1.830.000 ⇒ số tiền ĐIỀN SẴN = số còn nợ; phương thức chọn sẵn Tiền mặt (đề xuất, chờ dev). */
  owe: { phase: 'ready', kind: 0, ctx: CTX_ROOM, balance: 1830000, amount: 1830000, methodId: 1, methods: METHODS },
  /** Đã gõ số khác số còn nợ + mã tham chiếu ⇒ dải số dư cho thấy số sau khi ghi. */
  typed: { phase: 'ready', kind: 0, ctx: CTX_ROOM, balance: 1830000, amount: 1830000, methodId: 1, methods: METHODS, typed: { amount: 1000000, paymentRef: 'POS-8812' } },
  /** Đang thừa 300.000 ⇒ hộp Hoàn tiền, số tiền điền sẵn = số thừa. */
  credit: { phase: 'ready', kind: 2, ctx: CTX_ROOM, balance: -300000, amount: 300000, methodId: 1, methods: METHODS },
  /** Đặt cọc: số tiền để trống (khách quyết định). */
  deposit: { phase: 'ready', kind: 1, ctx: CTX_ROOM, balance: 1830000, amount: null, methodId: 1, methods: METHODS },
  /** Khách sạn chỉ cấu hình MỘT phương thức ⇒ ô ẩn, hiện chữ. */
  'one-method': { phase: 'ready', kind: 0, ctx: CTX_ROOM, balance: 1830000, amount: 1830000, methodId: 1, methods: [METHODS[0]] },
  /** Đơn có đối tác ghi công nợ được. */
  receivable: { phase: 'ready', kind: 3, ctx: CTX_ROOM, balance: 1830000, amount: null, methodId: 5, methods: RECEIVABLE_METHODS },
  /** Đơn chỉ có đối tác mặc định «Khách lẻ» ⇒ một câu + «Đóng». */
  'receivable-blocked': { phase: 'ready', kind: 3, ctx: CTX_ROOM, balance: 1830000, amount: null, methodId: 5, methods: RECEIVABLE_METHODS, partnerDefault: true },
  error: { phase: 'error', kind: 0, ctx: CTX_ROOM, balance: 1830000, amount: null, methodId: null, methods: METHODS },
};
