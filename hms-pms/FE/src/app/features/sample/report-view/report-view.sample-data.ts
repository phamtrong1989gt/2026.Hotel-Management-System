// report-view.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Báo cáo» (dùng chung với bản mẫu «Quản lý báo cáo»). Tên, mã, số đều là minh hoạ; hình theo `parts/report.model.ts`.
import type { ReportCategory, ReportDataset, ReportItem, ReportParam, ReportRole } from './parts/report.model';

/** «Hôm nay» cố định để ảnh chụp ổn định. */
export const SAMPLE_TODAY = new Date(2026, 11, 20);

const period: ReportParam = { name: 'period', label: 'Kỳ báo cáo', type: 'date-range', required: true, defaultValue: 'month-to-date' };
const flag = (name: string, label: string, on = false): ReportParam => ({ name, label, type: 'checkbox', required: false, defaultValue: on });

const SOURCE_OPTIONS = [{ id: 1, name: 'Khách lẻ' }, { id: 2, name: 'Khách đoàn' }, { id: 3, name: 'Đại lý trực tuyến' }, { id: 4, name: 'Công ty' }];
const PAY_OPTIONS = [{ id: 1, name: 'Tiền mặt' }, { id: 2, name: 'Chuyển khoản' }, { id: 3, name: 'Thẻ' }, { id: 4, name: 'Công nợ' }];
const ROOM_OPTIONS = [{ id: 1, name: 'Phòng tiêu chuẩn' }, { id: 2, name: 'Phòng cao cấp' }, { id: 3, name: 'Phòng gia đình' }, { id: 4, name: 'Căn hộ' }];
const SHIFT_OPTIONS = [{ id: 1, name: 'Ca sáng' }, { id: 2, name: 'Ca chiều' }, { id: 3, name: 'Ca đêm' }];
const SERVICE_OPTIONS = [{ id: 1, name: 'Ăn uống' }, { id: 2, name: 'Giặt là' }, { id: 3, name: 'Đưa đón' }, { id: 4, name: 'Spa' }];

export const SAMPLE_DATASETS: ReportDataset[] = [
  {
    code: 'revenue-summary',
    name: 'Doanh thu tổng hợp',
    params: [
      period,
      { name: 'closedOn', label: 'Ngày chốt số liệu', type: 'date', required: false, defaultValue: 'today' },
      { name: 'minAmount', label: 'Số tiền từ', type: 'number', required: false },
      { name: 'guest', label: 'Tên khách chứa', type: 'text', required: false },
      { name: 'payment', label: 'Thanh toán', type: 'select', required: false, options: PAY_OPTIONS },
      flag('unpaidOnly', 'Chỉ dòng chưa thanh toán'),
    ],
  },
  {
    code: 'revenue-daily',
    name: 'Doanh thu theo ngày',
    params: [period, { name: 'guestSource', label: 'Nguồn khách', type: 'select', required: false, options: SOURCE_OPTIONS }, flag('withTax', 'Gồm thuế và phí', true)],
  },
  { code: 'revenue-source', name: 'Doanh thu theo nguồn khách', params: [period, flag('withTax', 'Gồm thuế và phí', true)] },
  { code: 'occupancy', name: 'Công suất phòng', params: [period, { name: 'roomType', label: 'Loại phòng', type: 'select', required: false, options: ROOM_OPTIONS }] },
  {
    code: 'receivable',
    name: 'Công nợ khách hàng',
    params: [
      { name: 'asOf', label: 'Tính đến ngày', type: 'date', required: true, defaultValue: 'today' },
      { name: 'customer', label: 'Tên khách hàng chứa', type: 'text', required: false },
      { name: 'minAge', label: 'Quá hạn từ (ngày)', type: 'number', required: false },
    ],
  },
  {
    code: 'cash-day',
    name: 'Thu tiền trong ngày',
    params: [
      { name: 'day', label: 'Ngày thu', type: 'date', required: true, defaultValue: 'today' },
      { name: 'payment', label: 'Thanh toán', type: 'select', required: false, options: PAY_OPTIONS },
      { name: 'shift', label: 'Ca làm việc', type: 'select', required: false, options: SHIFT_OPTIONS },
    ],
  },
  {
    code: 'service-revenue',
    name: 'Doanh thu dịch vụ',
    params: [period, { name: 'service', label: 'Nhóm dịch vụ', type: 'select', required: false, options: SERVICE_OPTIONS }, flag('byItem', 'Tách theo từng món')],
  },
];

export const datasetOf = (code: string): ReportDataset => SAMPLE_DATASETS.find((d) => d.code === code) ?? SAMPLE_DATASETS[0];

export const sampleCategories = (): ReportCategory[] => [
  { id: 1, name: 'Doanh thu', order: 1, active: true },
  { id: 2, name: 'Công suất phòng', order: 2, active: true },
  { id: 3, name: 'Công nợ và thu chi', order: 3, active: true },
  { id: 4, name: 'Dịch vụ', order: 4, active: true },
  { id: 5, name: 'Báo cáo cũ', order: 5, active: false },
];

const system = (id: number, code: string, name: string, categoryId: number, datasetCode: string, order: number, description: string): ReportItem =>
  ({ id, code, name, categoryId, datasetCode, order, description, source: 'system', active: true });

export const sampleReports = (): ReportItem[] => [
  system(1, 'tong-hop-doanh-thu', 'Tổng hợp doanh thu', 1, 'revenue-summary', 1, 'Doanh thu phòng và dịch vụ theo kỳ, kèm số đã thu và số còn phải thu.'),
  system(2, 'doanh-thu-theo-ngay', 'Doanh thu theo ngày', 1, 'revenue-daily', 2, 'Doanh thu từng ngày kinh doanh trong kỳ, so với cùng kỳ tháng trước.'),
  system(3, 'doanh-thu-nguon-khach', 'Doanh thu theo nguồn khách', 1, 'revenue-source', 3, 'Tỷ trọng doanh thu của khách lẻ, khách đoàn, đại lý và công ty.'),
  {
    ...system(4, 'doanh-thu-khach-doan', 'Doanh thu khách đoàn', 1, 'revenue-daily', 4, 'Doanh thu theo ngày, đặt sẵn nguồn khách đoàn.'),
    source: 'copy',
    copiedFrom: 'doanh-thu-theo-ngay',
    preset: { guestSource: 2, withTax: true },
  },
  system(5, 'cong-suat-loai-phong', 'Công suất theo loại phòng', 2, 'occupancy', 1, 'Số đêm đã bán trên số đêm sẵn có của từng loại phòng.'),
  system(6, 'cong-no-khach-hang', 'Công nợ khách hàng theo tuổi nợ', 3, 'receivable', 1, 'Số còn phải thu của từng khách hàng, chia theo số ngày quá hạn.'),
  system(7, 'thu-tien-trong-ngay', 'Thu tiền trong ngày', 3, 'cash-day', 2, 'Tiền đã thu theo phương thức thanh toán và ca làm việc.'),
  {
    ...system(8, 'thu-tien-mat-ca-dem', 'Thu tiền mặt ca đêm', 3, 'cash-day', 3, 'Tiền mặt thu trong ca đêm, dùng khi bàn giao quỹ.'),
    source: 'copy',
    copiedFrom: 'thu-tien-trong-ngay',
    preset: { payment: 1, shift: 3 },
  },
  system(9, 'doanh-thu-dich-vu', 'Doanh thu dịch vụ', 4, 'service-revenue', 1, 'Doanh thu ăn uống, giặt là, đưa đón và spa.'),
  {
    ...system(10, 'doanh-thu-le-tet-2025', 'Doanh thu lễ, Tết 2025', 5, 'revenue-daily', 1, 'Bản sao đặt sẵn kỳ nghỉ Tết 2025, không còn dùng.'),
    source: 'copy',
    copiedFrom: 'doanh-thu-theo-ngay',
    preset: { periodFrom: '2025-01-25', periodTo: '2025-02-02' },
    active: false,
  },
];

const LONG_NAMES = [
  'Doanh thu phòng và dịch vụ của khách đoàn đặt qua đại lý du lịch trong kỳ',
  'Công suất phòng theo từng ngày trong tuần, so sánh với cùng kỳ năm trước',
  'Công nợ quá hạn của khách hàng doanh nghiệp đã ký hợp đồng nguyên tắc',
  'Chi tiết hoá đơn đã huỷ, điều chỉnh và lý do do người thực hiện ghi',
  'Tiền đặt cọc đã nhận nhưng chưa trừ vào hoá đơn thanh toán của khách',
];

/** Ca «nhiều»: khoảng 30 báo cáo, tên rất dài. */
export const manyReports = (): ReportItem[] => [
  ...sampleReports().filter((r) => r.active),
  ...Array.from({ length: 22 }, (_, i): ReportItem => {
    const source = i % 3 === 2 ? 'copy' : 'system';
    const categoryId = (i % 4) + 1;
    const datasetCode = ['revenue-daily', 'occupancy', 'receivable', 'service-revenue'][i % 4];
    return {
      id: 100 + i,
      code: `bao-cao-minh-hoa-${String(i + 1).padStart(2, '0')}`,
      name: `${LONG_NAMES[i % LONG_NAMES.length]} (mẫu ${i + 1})`,
      description: 'Báo cáo minh hoạ để xem danh sách dài và tên dài.',
      categoryId,
      datasetCode,
      order: 10 + i,
      source,
      copiedFrom: source === 'copy' ? 'doanh-thu-theo-ngay' : undefined,
      active: true,
    };
  }),
];

export const SAMPLE_ROLES: ReportRole[] = [
  { code: 'QUAN_TRI', name: 'Quản trị hệ thống' },
  { code: 'GIAM_DOC', name: 'Giám đốc khách sạn' },
  { code: 'KE_TOAN', name: 'Kế toán' },
  { code: 'KE_TOAN_TRUONG', name: 'Kế toán trưởng' },
  { code: 'LE_TAN', name: 'Lễ tân' },
  { code: 'TRUONG_LE_TAN', name: 'Trưởng lễ tân' },
  { code: 'BUONG_PHONG', name: 'Buồng phòng' },
  { code: 'KINH_DOANH', name: 'Kinh doanh' },
  { code: 'NHA_HANG', name: 'Quản lý nhà hàng' },
];

/** Quyền xem giả: theo loại và theo từng báo cáo (mã vai trò). */
export const sampleCategoryGrants = (): Record<number, string[]> => ({ 1: ['QUAN_TRI', 'GIAM_DOC', 'KE_TOAN_TRUONG'], 2: ['QUAN_TRI', 'GIAM_DOC', 'TRUONG_LE_TAN'], 3: ['QUAN_TRI', 'KE_TOAN_TRUONG'], 4: ['QUAN_TRI'] });
export const sampleReportGrants = (): Record<string, string[]> => ({ 'thu-tien-mat-ca-dem': ['LE_TAN', 'TRUONG_LE_TAN'], 'doanh-thu-khach-doan': ['KINH_DOANH'], 'thu-tien-trong-ngay': ['KE_TOAN'] });
