// hotel.sample-data.ts — dữ liệu GIẢ + các ca của trang mẫu «Khách sạn» (`/sample/hotel?state=<ca>`). Không có tên, số điện thoại, mã số thuế thật.
import { HOTEL_DEFAULTS, HotelDTO, HotelDepartmentOptionDTO, HotelRateSelectItem } from '../../main/hotel/hotel.model';

/** Chữ của thanh chọn ca (chỉ có ở bản mẫu nên không vào tệp dịch). */
export const SAMPLE_BAR = { title: 'Bản mẫu', state: 'Ca', reset: 'Đặt lại ca', done: 'Bản mẫu: chưa ghi gì vào hệ thống' };

export const SAMPLE_CASES = [
  { id: 'one', name: 'Một khách sạn' },
  { id: 'many', name: 'Nhiều khách sạn' },
  { id: 'custom', name: 'Đã chỉnh nhiều tham số' },
  { id: 'off', name: 'Đang xem khách sạn ngừng sử dụng' },
  { id: 'viewer', name: 'Chỉ có quyền xem' },
  { id: 'empty', name: 'Chưa có khách sạn' },
  { id: 'loading', name: 'Đang tải' },
  { id: 'fail', name: 'Lỗi tải' },
  { id: 'add', name: 'Hộp Thêm' },
  { id: 'edit', name: 'Hộp Sửa' },
  { id: 'bad', name: 'Hộp Sửa có ô sai ở nhóm khác' },
] as const;
export type SampleCase = (typeof SAMPLE_CASES)[number]['id'];

export function caseOf(value: string | null): SampleCase {
  return SAMPLE_CASES.find((c) => c.id === value)?.id ?? 'one';
}

/** Logo giả: hình ngọn núi (SVG nhúng) — ảnh thật là PNG / JPG. */
const LOGO = 'data:image/svg+xml;base64,' + btoa('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64"><rect width="64" height="64" rx="10" fill="#0f766e"/><path d="M8 46 24 22l9 13 7-9 16 20z" fill="#fff"/></svg>');

const BASE = {
  ...HOTEL_DEFAULTS, departmentMappingId: 1, settingCheckInTime: '14:00', settingCheckOutTime: '12:00', bookingTerms: null,
  channelSyncEnabled: false, defaultServiceCharge: 5, defaultTaxRate: 10, status: true, createdDate: new Date(2026, 10, 2), createdUser: 1,
};

/** Khách sạn mới tạo: gần như mọi thứ còn mặc định, nhiều ô chưa nhập. */
const FIRST: HotelDTO = {
  ...BASE, id: 1, code: 'KS01', name: 'Khách sạn Suối Mơ', taxCode: '0100000001', phone: '024 0000 0001', email: 'lienhe@suoimo.example', fax: null,
  address: 'Số 1 đường Mẫu, phường Ví Dụ, thành phố Mẫu', companyName: 'Công ty TNHH Du lịch Suối Mơ',
};

/** Đã chỉnh nhiều tham số, có logo, tên và địa chỉ dài. */
const TUNED: HotelDTO = {
  ...BASE, id: 2, code: 'KS02', name: 'Khu nghỉ dưỡng Đồi Thông và Trung tâm Hội nghị Quốc tế Mẫu', taxCode: '0100000002-001', phone: '0258 0000 002', fax: '0258 0000 003', email: 'dat-phong@doithong.example',
  address: 'Khu du lịch Đồi Thông, đường ven biển số 999 kéo dài, tổ 12, phường Ví Dụ Dài, thành phố Mẫu, tỉnh Ví Dụ', companyName: 'Công ty Cổ phần Đầu tư Thương mại và Dịch vụ Du lịch Đồi Thông Mẫu',
  companyReportTitle1: 'KHU NGHỈ DƯỠNG ĐỒI THÔNG', companyReportTitle2: 'Trung tâm Hội nghị Quốc tế Mẫu', logoImage: LOGO, settingCheckInTime: '15:00', settingCheckOutTime: '11:30', minutesBlock: 30,
  maxRoomsPerReservation: 200, checkInUndoWithinMinutes: 60, bookingTerms: 'Huỷ trước 3 ngày: miễn phí.\nHuỷ trong 3 ngày: thu một đêm tiền phòng.', cleaningBufferMinutes: 45,
  compensationRequiresComplaint: true, reopenDayWithinHours: 24, gateRunTimeoutSeconds: 120, channelSyncEnabled: true, defaultTaxRate: 8,
};

const THIRD: HotelDTO = { ...BASE, id: 3, code: 'KS03', name: 'Khách sạn Phố Cổ', taxCode: '0100000003', phone: '0235 0000 004', email: 'phoco@vidu.example', address: 'Số 3 phố Mẫu', cleaningBufferMinutes: 20 };
const CLOSED: HotelDTO = { ...BASE, id: 4, code: 'KS04', name: 'Nhà nghỉ Bến Sông', taxCode: '0100000004', phone: null, email: null, address: null, status: false };

export function sampleHotels(state: SampleCase): HotelDTO[] {
  const list = state === 'empty' ? [] : state === 'many' || state === 'off' ? [FIRST, TUNED, THIRD, CLOSED] : state === 'custom' || state === 'edit' || state === 'bad' ? [TUNED] : [FIRST];
  return list.map((h) => ({ ...h }));
}

export const SAMPLE_DEPARTMENTS: HotelDepartmentOptionDTO[] = [
  { code: 'KS05', name: 'Khách sạn Hoa Sen Mẫu', departmentId: 5 },
  { code: 'KS06', name: 'Khách sạn Bình Minh Mẫu', departmentId: 6 },
];

const rate = (value: number): HotelRateSelectItem => ({ value, name: `${value}%` });
export const SAMPLE_CHARGES: HotelRateSelectItem[] = [rate(0), rate(5)];
export const SAMPLE_TAXES: HotelRateSelectItem[] = [rate(0), rate(5), rate(8), rate(10)];
