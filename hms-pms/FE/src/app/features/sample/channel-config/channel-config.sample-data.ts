// channel-config.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Cấu hình Hotel Link» (decisions A-202). Tên, mã, khoá đều là minh hoạ; không gọi máy chủ.

export type SampleCase = 'default' | 'new' | 'auth-error' | 'off' | 'loading' | 'error' | 'viewer';
export const SAMPLE_CASES: SampleCase[] = ['default', 'new', 'auth-error', 'off', 'loading', 'error', 'viewer'];
export const caseOf = (value: string | null): SampleCase => SAMPLE_CASES.find((c) => c === value) ?? 'default';

/** Chế độ kết nối: chạy thử (chỉ đọc) · chạy thật (đẩy số phòng, tạo đặt phòng). */
export const SAMPLE_MODE = { Test: 0, Live: 1 } as const;

/** Một dòng ghép: loại phòng của PMS ↔ mã loại phòng trên Hotel Link ('' = không đồng bộ). */
export interface SampleRoomMapRow {
  roomTypeId: number;
  roomTypeName: string;
  roomCount: number;
  channelCode: string;
  reserveRooms: number;
}

export interface SampleConfig {
  propertyId: string;
  authKey: string;
  mode: number;
  sourceId: number | null;
  partnerId: number | null;
  paymentId: number | null;
  pushEnabled: boolean;
  pushMinutes: number;
  pushDays: number;
  pullEnabled: boolean;
  pullMinutes: number;
  pullLookbackDays: number;
}

/** Loại phòng lấy từ Hotel Link. */
export const SAMPLE_CHANNEL_ROOMS = [
  { id: 'HL-10231', name: 'Standard Double (HL-10231)' },
  { id: 'HL-10232', name: 'Superior Twin (HL-10232)' },
  { id: 'HL-10233', name: 'Deluxe Sea View (HL-10233)' },
  { id: 'HL-10234', name: 'Family Room (HL-10234)' },
  { id: 'HL-10235', name: 'Presidential Suite (HL-10235)' },
];

export const SAMPLE_HOOK_URL = 'https://pms.example.com/api/channel/hotel-link/webhook/8f3c2a91d4';

export const SAMPLE_BOOKING_SOURCES = [{ id: 1, name: 'Đại lý trực tuyến (OTA)' }, { id: 2, name: 'Kênh bán Hotel Link' }];
export const SAMPLE_PARTNERS = [{ id: 1, name: 'Khách lẻ qua kênh bán' }, { id: 2, name: 'Công ty du lịch Sông Xanh' }];
export const SAMPLE_PAYMENTS = [{ id: 1, name: 'Chuyển khoản' }, { id: 2, name: 'Thẻ tín dụng' }, { id: 3, name: 'Tiền mặt' }];

export function sampleRoomMap(empty: boolean): SampleRoomMapRow[] {
  const rows: SampleRoomMapRow[] = [
    { roomTypeId: 1, roomTypeName: 'Standard', roomCount: 10, channelCode: 'HL-10231', reserveRooms: 1 },
    { roomTypeId: 2, roomTypeName: 'Superior', roomCount: 8, channelCode: 'HL-10232', reserveRooms: 0 },
    { roomTypeId: 3, roomTypeName: 'Deluxe hướng biển', roomCount: 6, channelCode: 'HL-10233', reserveRooms: 0 },
    { roomTypeId: 4, roomTypeName: 'Family', roomCount: 4, channelCode: 'HL-10234', reserveRooms: 0 },
    { roomTypeId: 5, roomTypeName: 'Suite Tổng thống hướng biển có hồ bơi riêng tầng thượng', roomCount: 1, channelCode: '', reserveRooms: 0 },
  ];
  return empty ? rows.map((r) => ({ ...r, channelCode: '', reserveRooms: 0 })) : rows;
}

export function sampleConfig(isNew: boolean): SampleConfig {
  if (isNew) {
    return { propertyId: '', authKey: '', mode: SAMPLE_MODE.Test, sourceId: null, partnerId: null, paymentId: null, pushEnabled: false, pushMinutes: 5, pushDays: 365, pullEnabled: false, pullMinutes: 30, pullLookbackDays: 3 };
  }
  return { propertyId: '24587', authKey: 'khoa-gia-minh-hoa', mode: SAMPLE_MODE.Live, sourceId: 1, partnerId: 1, paymentId: 1, pushEnabled: true, pushMinutes: 5, pushDays: 365, pullEnabled: true, pullMinutes: 30, pullLookbackDays: 3 };
}

/** Lần chạy gần nhất của hai job (ngày hệ thống minh hoạ 16/12/2026). */
export const SAMPLE_RUNS = {
  push: { at: '16/12 10:42', ok: true, detail: '4 ô đã đẩy' },
  pull: { at: '16/12 10:30', ok: true, detail: 'Không sót đơn' },
  pushFailed: { at: '16/12 10:42', ok: false, detail: 'Hotel Link từ chối khoá xác thực' },
  pullFailed: { at: '16/12 10:43', ok: false, detail: 'Hotel Link từ chối khoá xác thực' },
};
