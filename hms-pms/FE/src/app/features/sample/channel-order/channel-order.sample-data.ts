// channel-order.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Đơn từ Hotel Link» (decisions A-202). Khách, mã đơn, tiền đều là minh hoạ.

export type SampleCase = 'default' | 'need-action' | 'detail' | 'empty' | 'loading' | 'error' | 'viewer';
export const SAMPLE_CASES: SampleCase[] = ['default', 'need-action', 'detail', 'empty', 'loading', 'error', 'viewer'];
export const caseOf = (value: string | null): SampleCase => SAMPLE_CASES.find((c) => c === value) ?? 'default';

export const ORDER_STATUS = { Applied: 1, NeedAction: 2, Failed: 3, Handled: 4, TestOnly: 5, Ignored: 6 } as const;
export const ORDER_TYPE = { New: 1, Modify: 2, Cancel: 3 } as const;

export const ORDER_STATUS_PILL = {
  [ORDER_STATUS.Applied]: { text: 'Đã vào đặt phòng', textKey: 'channel-order.statuses.1', icon: 'task_alt', color: 'success' as const },
  [ORDER_STATUS.NeedAction]: { text: 'Cần xử lý', textKey: 'channel-order.statuses.2', icon: 'pending_actions', color: 'warn' as const },
  [ORDER_STATUS.Failed]: { text: 'Lỗi', textKey: 'channel-order.statuses.3', icon: 'error', color: 'error' as const },
  [ORDER_STATUS.Handled]: { text: 'Đã xử lý tay', textKey: 'channel-order.statuses.4', icon: 'done_all', color: 'muted' as const },
  [ORDER_STATUS.TestOnly]: { text: 'Chạy thử', textKey: 'channel-order.statuses.5', icon: 'science', color: 'info' as const },
  [ORDER_STATUS.Ignored]: { text: 'Bỏ qua', textKey: 'channel-order.statuses.6', icon: 'block', color: 'muted' as const },
};

export const ORDER_TYPE_PILL = {
  [ORDER_TYPE.New]: { text: 'Mới', textKey: 'channel-order.types.1', icon: 'add_circle', color: 'info' as const },
  [ORDER_TYPE.Modify]: { text: 'Sửa', textKey: 'channel-order.types.2', icon: 'edit', color: 'warn' as const },
  [ORDER_TYPE.Cancel]: { text: 'Huỷ', textKey: 'channel-order.types.3', icon: 'cancel', color: 'muted' as const },
};

export const SAMPLE_SOURCES = ['Booking.com', 'Agoda', 'Traveloka', 'Expedia', 'Trip.com'];

export interface SampleOrderRoom {
  id: number;
  channelRoom: string;
  roomType: string;
  arrival: string;
  departure: string;
  adults: number;
  children: number;
  quantity: number;
  amount: number;
}

export interface SampleOrderNight { id: number; night: string; channelRoom: string; price: number; }
export interface SampleOrderLog { id: number; at: string; action: string; result: string; }

export interface SampleOrderRow {
  id: number;
  code: string;
  source: string;
  guestName: string;
  phone: string;
  email: string;
  nationality: string;
  arrival: string;
  departure: string;
  /** Ngày nhận – ngày trả gộp một cột, năm chỉ ghi ở ngày trả. */
  stayText: string;
  roomsText: string;
  totalAmount: number;
  type: number;
  status: number;
  /** Câu đầy đủ — hiện ở hộp chi tiết và khi rê chuột. */
  reason: string;
  /** Câu ngắn theo mã lý do, đứng cạnh trạng thái ở danh sách (loại phòng đã có cột riêng nên không nhắc lại). */
  reasonShort: string;
  /** Chỉ đơn hết phòng: đêm thiếu và số phòng thiếu. */
  noRoom: { night: string; missing: number } | null;
  reservationCode: string;
  receivedAt: string;
  /** Hotel Link gửi sang hay PMS tự kéo bù. */
  via: string;
  /** Lúc đã báo cho Hotel Link là nhận được; rỗng = còn chờ báo lại. */
  ackedAt: string;
  note: string;
  extras: string[];
  rooms: SampleOrderRoom[];
  nights: SampleOrderNight[];
  log: SampleOrderLog[];
}

const addDays = (date: string, days: number): string => {
  const d = new Date(`${date}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
};

/** «24/12 – 26/12/2026»: năm chỉ ghi ở ngày trả, kể cả đơn qua năm. */
const stayOf = (from: string, to: string): string => {
  const [, fromMonth, fromDay] = from.split('-');
  const [toYear, toMonth, toDay] = to.split('-');
  return `${fromDay}/${fromMonth} – ${toDay}/${toMonth}/${toYear}`;
};

interface Seed {
  code: string; source: string; guest: string; nationality: string; room: string; roomType: string; arrival: string; nights: number; qty: number; price: number;
  type: number; status: number; reason?: string; short?: string; noRoom?: { night: string; missing: number }; reservation?: string; received: string; note?: string; extras?: string[];
}

function build(seed: Seed, id: number): SampleOrderRow {
  const departure = addDays(seed.arrival, seed.nights);
  const amount = seed.price * seed.nights * seed.qty;
  const ok = seed.status === ORDER_STATUS.Applied;
  return {
    id,
    code: seed.code,
    source: seed.source,
    guestName: seed.guest,
    phone: `+84 90 000 00${String(id).padStart(2, '0')}`,
    email: `khach${id}@example.com`,
    nationality: seed.nationality,
    arrival: seed.arrival,
    departure,
    stayText: stayOf(seed.arrival, departure),
    roomsText: seed.qty > 1 ? `${seed.roomType} × ${seed.qty}` : seed.roomType,
    totalAmount: amount,
    type: seed.type,
    status: seed.status,
    reason: seed.reason ?? '',
    reasonShort: seed.short ?? seed.reason ?? '',
    noRoom: seed.noRoom ?? null,
    reservationCode: seed.reservation ?? '',
    receivedAt: seed.received,
    via: id % 5 === 0 ? 'PMS kéo bù' : 'Hotel Link gửi sang',
    ackedAt: id === 4 ? '' : seed.received,
    note: seed.note ?? '',
    extras: seed.extras ?? [],
    rooms: [{ id: 1, channelRoom: seed.room, roomType: seed.roomType, arrival: seed.arrival, departure, adults: 2, children: seed.qty > 1 ? 1 : 0, quantity: seed.qty, amount }],
    nights: Array.from({ length: seed.nights }, (_, i) => ({ id: i + 1, night: addDays(seed.arrival, i), channelRoom: seed.room, price: seed.price * seed.qty })),
    log: [
      { id: 1, at: seed.received, action: id % 5 === 0 ? 'Kéo bù từ Hotel Link' : 'Hotel Link gửi đơn sang', result: 'Đã lưu' },
      { id: 2, at: seed.received, action: ok ? 'Tạo đặt phòng' : 'Kiểm tra đơn', result: ok ? (seed.reservation ?? '') : (seed.reason ?? '') },
      ...(ok ? [{ id: 3, at: seed.received, action: 'Xác nhận đã nhận với Hotel Link', result: 'Thành công' }] : []),
    ],
  };
}

export function sampleOrders(): SampleOrderRow[] {
  const S = ORDER_STATUS;
  const T = ORDER_TYPE;
  const seeds: Seed[] = [
    { code: 'BDC-4839201557', source: 'Booking.com', guest: 'Sarah Johnson', nationality: 'Hoa Kỳ', room: 'Deluxe Sea View', roomType: 'Deluxe hướng biển', arrival: '2026-12-24', nights: 2, qty: 1, price: 1850000, type: T.New, status: S.NeedAction, reason: 'Hết phòng Deluxe hướng biển đêm 24/12 (thiếu 1)', short: 'Hết phòng đêm 24/12 (thiếu 1)', noRoom: { night: '24/12', missing: 1 }, received: '2026-12-16T10:36:00', note: 'Late arrival around 23:00.', extras: ['Đón sân bay × 1'] },
    { code: 'AGD-771209348', source: 'Agoda', guest: 'Nguyễn Văn An', nationality: 'Việt Nam', room: 'Superior Twin', roomType: 'Superior', arrival: '2026-12-19', nights: 2, qty: 2, price: 950000, type: T.New, status: S.Applied, reservation: 'BK-2026-00041', received: '2026-12-16T10:31:00' },
    { code: 'TRV-55810042', source: 'Traveloka', guest: 'Trần Thị Bình', nationality: 'Việt Nam', room: 'Standard Double', roomType: 'Standard', arrival: '2026-12-17', nights: 1, qty: 1, price: 650000, type: T.Cancel, status: S.Applied, reservation: 'BK-2026-00033', received: '2026-12-16T09:58:00' },
    { code: 'BDC-4839199001', source: 'Booking.com', guest: 'Kim Min Jun', nationality: 'Hàn Quốc', room: 'Superior Twin', roomType: 'Superior', arrival: '2026-12-16', nights: 3, qty: 1, price: 980000, type: T.Modify, status: S.NeedAction, reason: 'Khách đã nhận phòng, không sửa tự động được', short: 'Đã nhận phòng, cần sửa tay', reservation: 'BK-2026-00029', received: '2026-12-16T09:12:00' },
    { code: 'EXP-903118274', source: 'Expedia', guest: 'Alexandra Katharina von Hohenberg-Steinfeld', nationality: 'Đức', room: 'Presidential Suite', roomType: 'Suite Tổng thống hướng biển có hồ bơi riêng tầng thượng', arrival: '2026-12-30', nights: 4, qty: 1, price: 7200000, type: T.New, status: S.NeedAction, reason: 'Loại phòng này chưa ghép với Hotel Link', short: 'Loại phòng chưa ghép', received: '2026-12-16T08:47:00' },
    { code: 'CTRIP-20261216-88', source: 'Trip.com', guest: 'Li Wei', nationality: 'Trung Quốc', room: 'Family Room', roomType: 'Family', arrival: '2026-12-22', nights: 2, qty: 1, price: 1400000, type: T.New, status: S.Failed, reason: 'Đơn thiếu ngày trả phòng', received: '2026-12-16T08:05:00' },
    { code: 'AGD-771208114', source: 'Agoda', guest: 'Lê Hoàng Cường', nationality: 'Việt Nam', room: 'Deluxe Sea View', roomType: 'Deluxe hướng biển', arrival: '2026-12-20', nights: 1, qty: 1, price: 1750000, type: T.New, status: S.Applied, reservation: 'BK-2026-00040', received: '2026-12-15T22:14:00' },
    { code: 'BDC-4839190877', source: 'Booking.com', guest: 'Emma Dubois', nationality: 'Pháp', room: 'Standard Double', roomType: 'Standard', arrival: '2026-12-18', nights: 2, qty: 1, price: 690000, type: T.Modify, status: S.Applied, reservation: 'BK-2026-00035', received: '2026-12-15T20:40:00' },
    { code: 'TRV-55809771', source: 'Traveloka', guest: 'Phạm Thu Dung', nationality: 'Việt Nam', room: 'Family Room', roomType: 'Family', arrival: '2026-12-27', nights: 3, qty: 1, price: 1350000, type: T.New, status: S.Handled, reason: 'Lễ tân tạo tay', reservation: 'BK-2026-00038', received: '2026-12-15T17:02:00' },
    { code: 'AGD-771207002', source: 'Agoda', guest: 'Tanaka Haruto', nationality: 'Nhật Bản', room: 'Superior Twin', roomType: 'Superior', arrival: '2026-12-25', nights: 2, qty: 1, price: 1100000, type: T.New, status: S.Applied, reservation: 'BK-2026-00037', received: '2026-12-15T15:30:00' },
    { code: 'BDC-4839185520', source: 'Booking.com', guest: 'Olivia Brown', nationality: 'Úc', room: 'Deluxe Sea View', roomType: 'Deluxe hướng biển', arrival: '2026-12-31', nights: 2, qty: 2, price: 2400000, type: T.New, status: S.Applied, reservation: 'BK-2026-00036', received: '2026-12-15T11:19:00' },
  ];
  return seeds.map((seed, i) => build(seed, i + 1));
}

/** Đơn «mới về» khi bấm Kéo ngay. */
export function pulledOrder(id: number): SampleOrderRow {
  return build(
    { code: 'AGD-771210553', source: 'Agoda', guest: 'Võ Minh Khang', nationality: 'Việt Nam', room: 'Standard Double', roomType: 'Standard', arrival: '2026-12-23', nights: 1, qty: 1, price: 700000, type: ORDER_TYPE.New, status: ORDER_STATUS.Applied, reservation: 'BK-2026-00042', received: '2026-12-16T10:41:00' },
    id,
  );
}
