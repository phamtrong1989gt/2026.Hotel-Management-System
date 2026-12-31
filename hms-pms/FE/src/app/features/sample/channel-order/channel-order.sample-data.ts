// channel-order.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Đơn từ Hotel Link» (decisions A-202), đúng hình dạng DTO của màn thật. Khách, mã đơn, tiền đều là minh hoạ.
import { ACK_STATE, ORDER_MODE, ORDER_STATUS as S, ORDER_TYPE as T, RECEIVED_VIA } from '../../main/channel-order/channel-order.model';
import type { ChannelOrderDetailDTO, ChannelOrderStatusDTO } from '../../main/channel-order/channel-order.model';

export type SampleCase = 'default' | 'need-action' | 'detail' | 'off' | 'unconfigured' | 'test' | 'empty' | 'loading' | 'error' | 'viewer';
export const SAMPLE_CASES: SampleCase[] = ['default', 'need-action', 'detail', 'off', 'unconfigured', 'test', 'empty', 'loading', 'error', 'viewer'];
export const caseOf = (value: string | null): SampleCase => SAMPLE_CASES.find((c) => c === value) ?? 'default';

export const SAMPLE_SOURCES = ['Booking.com', 'Agoda', 'Traveloka', 'Expedia', 'Trip.com'];

export function sampleStatus(state: SampleCase): ChannelOrderStatusDTO {
  return {
    enabled: state !== 'off', configured: state !== 'unconfigured', mode: state === 'test' ? ORDER_MODE.Test : ORDER_MODE.Live,
    lastPullAt: state === 'empty' ? null : '2026-12-16T10:36:00', lastPullOk: true, lastPullMessage: null, pulling: false, sources: SAMPLE_SOURCES,
  };
}

const addDays = (date: string, days: number): string => {
  const d = new Date(`${date}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
};

interface Seed {
  code: string; source: string; guest: string; nationality: string; room: string; roomType: string; arrival: string; nights: number; qty: number; price: number;
  type: number; status: number; reason?: string; short?: string; noRoom?: boolean; reservation?: string; received: string; note?: string; extras?: { name: string; quantity: number | null; amount: number | null }[];
  currency?: string; money?: Pick<ChannelOrderDetailDTO, 'deposit' | 'taxFee' | 'taxFeeOnArrival' | 'paymentFee' | 'discount' | 'payAtHotel'>; otaReference?: string; cleared?: boolean; user?: string;
}

function build(seed: Seed, id: number): ChannelOrderDetailDTO {
  const departure = addDays(seed.arrival, seed.nights);
  const amount = seed.price * seed.nights * seed.qty;
  const ok = seed.status === S.Applied;
  const manual = id % 5 === 0;
  const event = (action: string, actionName: string, note: string | null) => ({ createdDate: seed.received, action, actionName, note, userName: action === 'NEED_ACTION' || action === 'RECEIVED' ? 'Hệ thống' : seed.user ?? null });
  return {
    id,
    code: seed.code,
    source: seed.source,
    guestName: seed.cleared ? null : seed.guest,
    status: seed.status,
    type: seed.type,
    reasonCode: null,
    reasonShort: seed.short ?? seed.reason ?? null,
    reasonMessage: seed.reason ?? null,
    arrivalDate: seed.arrival,
    departureDate: departure,
    roomCount: seed.qty,
    roomsText: seed.qty > 1 ? `${seed.roomType} × ${seed.qty}` : seed.roomType,
    totalAmount: amount,
    currencyCode: seed.currency ?? 'VND',
    otaReference: seed.otaReference ?? null,
    ...seed.money,
    reservationId: null,
    reservationCode: seed.reservation ?? null,
    receivedAt: seed.received,
    canOverbook: !!seed.noRoom,
    receivedVia: manual ? RECEIVED_VIA.Schedule : RECEIVED_VIA.Webhook,
    ackState: id === 4 ? ACK_STATE.Waiting : ACK_STATE.Acked,
    ackedAt: id === 4 ? null : seed.received,
    appliedAt: ok ? seed.received : null,
    phone: seed.cleared ? null : `+84 90 000 00${String(id).padStart(2, '0')}`,
    email: seed.cleared ? null : `khach${id}@example.com`,
    country: seed.nationality,
    note: seed.note ?? null,
    personalDataCleared: !!seed.cleared,
    extras: seed.extras ?? [],
    rooms: [{ channelRoom: seed.room, roomTypeName: seed.roomType, adults: 2, children: seed.qty > 1 ? 1 : 0, babies: 0, quantity: seed.qty, amount }],
    nights: Array.from({ length: seed.nights }, (_, i) => ({ date: addDays(seed.arrival, i), channelRoom: seed.room, price: seed.price * seed.qty })),
    events: [
      event('RECEIVED', 'Nhận đơn', null),
      ok ? event('APPLIED', 'Vào đặt phòng', seed.reservation ?? null) : event('NEED_ACTION', 'Cần xử lý', seed.reason ?? null),
      ...(ok ? [event('ACKED', 'Đã báo kênh nhận đơn', null)] : []),
    ],
  };
}

export function sampleOrders(): ChannelOrderDetailDTO[] {
  const seeds: Seed[] = [
    { code: 'BDC-4839201557', source: 'Booking.com', guest: 'Sarah Johnson', nationality: 'Hoa Kỳ', room: 'Deluxe Sea View', roomType: 'Deluxe hướng biển', arrival: '2026-12-24', nights: 2, qty: 1, price: 1850000, type: T.New, status: S.NeedAction, reason: 'Hết Deluxe hướng biển đêm 24/12/2026, thiếu 1 phòng', short: 'Hết phòng', noRoom: true, received: '2026-12-16T10:36:00', note: 'Late arrival around 23:00.\nHigh floor if possible.', otaReference: '4839201557', extras: [{ name: 'Đón sân bay', quantity: 1, amount: 350000 }, { name: 'Ăn sáng thêm', quantity: null, amount: null }], money: { deposit: 500000, taxFee: 370000, taxFeeOnArrival: 0, paymentFee: 55000, discount: 'Ưu đãi thành viên 10%', payAtHotel: '3.200.000' } },
    { code: 'AGD-771209348', source: 'Agoda', guest: 'Nguyễn Văn An', nationality: 'Việt Nam', room: 'Superior Twin', roomType: 'Superior', arrival: '2026-12-19', nights: 2, qty: 2, price: 950000, type: T.New, status: S.Applied, reservation: 'BK-2026-00041', received: '2026-12-16T10:31:00' },
    { code: 'TRV-55810042', source: 'Traveloka', guest: 'Trần Thị Bình', nationality: 'Việt Nam', room: 'Standard Double', roomType: 'Standard', arrival: '2026-12-17', nights: 1, qty: 1, price: 650000, type: T.Cancel, status: S.Applied, reservation: 'BK-2026-00033', received: '2026-12-16T09:58:00' },
    { code: 'BDC-4839199001', source: 'Booking.com', guest: 'Kim Min Jun', nationality: 'Hàn Quốc', room: 'Superior Twin', roomType: 'Superior', arrival: '2026-12-16', nights: 3, qty: 1, price: 980000, type: T.Modify, status: S.NeedAction, reason: 'Khách đã nhận phòng, không sửa tự động được', short: 'Đã nhận phòng, cần sửa tay', reservation: 'BK-2026-00029', received: '2026-12-16T09:12:00' },
    { code: 'EXP-903118274', source: 'Expedia', guest: 'Alexandra Katharina von Hohenberg-Steinfeld', nationality: 'Đức', room: 'Presidential Suite', roomType: 'Suite Tổng thống hướng biển có hồ bơi riêng tầng thượng', arrival: '2026-12-30', nights: 4, qty: 1, price: 7200000, type: T.New, status: S.NeedAction, reason: 'Loại phòng này chưa ghép với Hotel Link', short: 'Loại phòng chưa ghép', received: '2026-12-16T08:47:00' },
    { code: 'CTRIP-20261216-88', source: 'Trip.com', guest: 'Li Wei', nationality: 'Trung Quốc', room: 'Family Room', roomType: 'Family', arrival: '2026-12-22', nights: 2, qty: 1, price: 1400000, type: T.New, status: S.Failed, reason: 'Đơn thiếu ngày trả phòng', received: '2026-12-16T08:05:00' },
    { code: 'AGD-771208114', source: 'Agoda', guest: 'Lê Hoàng Cường', nationality: 'Việt Nam', room: 'Deluxe Sea View', roomType: 'Deluxe hướng biển', arrival: '2026-12-20', nights: 1, qty: 1, price: 1750000, type: T.New, status: S.Applied, reservation: 'BK-2026-00040', received: '2026-12-15T22:14:00' },
    { code: 'BDC-4839190877', source: 'Booking.com', guest: 'Emma Dubois', nationality: 'Pháp', room: 'Standard Double', roomType: 'Standard', arrival: '2026-12-18', nights: 2, qty: 1, price: 85.5, currency: 'USD', type: T.Modify, status: S.Applied, reservation: 'BK-2026-00035', received: '2026-12-15T20:40:00' },
    { code: 'TRV-55809771', source: 'Traveloka', guest: 'Phạm Thu Dung', user: 'Lễ tân Minh', nationality: 'Việt Nam', room: 'Family Room', roomType: 'Family', arrival: '2026-12-27', nights: 3, qty: 1, price: 1350000, type: T.New, status: S.Handled, reservation: 'BK-2026-00038', received: '2026-12-15T17:02:00' },
    { code: 'AGD-771207002', source: 'Agoda', guest: 'Tanaka Haruto', cleared: true, nationality: 'Nhật Bản', room: 'Superior Twin', roomType: 'Superior', arrival: '2026-12-25', nights: 2, qty: 1, price: 1100000, type: T.New, status: S.Applied, reservation: 'BK-2026-00037', received: '2026-12-15T15:30:00' },
    { code: 'BDC-4839185520', source: 'Booking.com', guest: 'Olivia Brown', nationality: 'Úc', room: 'Deluxe Sea View', roomType: 'Deluxe hướng biển', arrival: '2026-12-31', nights: 2, qty: 2, price: 2400000, type: T.New, status: S.Applied, reservation: 'BK-2026-00036', received: '2026-12-15T11:19:00' },
  ];
  return seeds.map((seed, i) => build(seed, i + 1));
}

/** Đơn «mới về» khi bấm Kéo ngay. */
export function pulledOrder(id: number): ChannelOrderDetailDTO {
  return build(
    { code: 'AGD-771210553', source: 'Agoda', guest: 'Võ Minh Khang', nationality: 'Việt Nam', room: 'Standard Double', roomType: 'Standard', arrival: '2026-12-23', nights: 1, qty: 1, price: 700000, type: T.New, status: S.Applied, reservation: 'BK-2026-00042', received: '2026-12-16T10:41:00' },
    id,
  );
}
