// reservation-sample.nav.ts — khung nhìn (`?view=`) và ca (`?state=`) của BẢN MẪU Đặt phòng (ui-design.md «v3»). Chỉ dùng trong bản mẫu — xoá khi dev «chốt UI» và chuyển `parts/` sang màn thật.

/** Hộp vận hành phòng (đợt 2) — mở được trực tiếp bằng `?view=` hoặc bấm từ bản mẫu Chi tiết đơn. */
export type OpView = 'assign' | 'check-in' | 'check-out' | 'move' | 'cancel' | 'undo' | 'batch' | 'auto-assign' | D3View;
/** Hộp đợt 3: khách trong phòng · nhập khách · sửa đơn · thêm / sửa phòng · đổi đối tác / loại phòng. */
export type D3View = 'guest-pick' | 'guest-new' | 'guest-time' | 'guest-remove' | 'import-guests' | 'edit' | 'add-room' | 'edit-room' | 'change-partner' | 'change-room-type';
export type SampleView = 'list' | 'detail' | 'create' | 'batch-log' | OpView;

export const SAMPLE_VIEWS: readonly { id: SampleView; label: string }[] = [
  { id: 'list', label: 'Danh sách' }, { id: 'detail', label: 'Chi tiết đơn' }, { id: 'create', label: 'Tạo đơn' },
  { id: 'assign', label: 'Đợt 2 · Xếp phòng' }, { id: 'check-in', label: 'Đợt 2 · Check-in' }, { id: 'check-out', label: 'Đợt 2 · Check-out' }, { id: 'move', label: 'Đợt 2 · Đổi phòng' },
  { id: 'cancel', label: 'Đợt 2 · Huỷ / Không đến' }, { id: 'undo', label: 'Đợt 2 · Hoàn tác' }, { id: 'batch', label: 'Đợt 2 · Thao tác lô' }, { id: 'batch-log', label: 'Đợt 2 · Nhật ký lô' }, { id: 'auto-assign', label: 'Đợt 2 · Gợi ý xếp phòng' },
  { id: 'edit', label: 'Đợt 3 · Sửa đơn' }, { id: 'add-room', label: 'Đợt 3 · Thêm phòng' }, { id: 'edit-room', label: 'Đợt 3 · Sửa phòng' }, { id: 'change-partner', label: 'Đợt 3 · Đổi đối tác' }, { id: 'change-room-type', label: 'Đợt 3 · Đổi loại phòng' },
  { id: 'guest-pick', label: 'Đợt 3 · Khách cũ' }, { id: 'guest-new', label: 'Đợt 3 · Khách mới' }, { id: 'guest-time', label: 'Đợt 3 · Sửa giờ khách' }, { id: 'guest-remove', label: 'Đợt 3 · Gỡ khách' }, { id: 'import-guests', label: 'Đợt 3 · Nhập khách từ tệp' },
];

const LOAD = [{ id: 'loading', label: 'Đang tải' }, { id: 'error', label: 'Lỗi tải' }] as const;

/** Ca của từng khung nhìn — ca đầu là mặc định. `label` là chữ của thanh dev (bản mẫu), không phải khoá i18n. */
export const SAMPLE_STATES: Readonly<Record<SampleView, readonly { id: string; label: string }[]>> = {
  list: [
    { id: 'default', label: 'Bộ cột gọn' }, { id: 'cot-day-du', label: 'So: đủ cột như màn thật' }, { id: 'nhieu', label: 'Nhiều trang (124 đơn)' }, { id: 'one', label: 'Một đơn' }, { id: 'long', label: 'Chữ rất dài' },
    { id: 'empty', label: 'Rỗng' }, { id: 'loc-rong', label: 'Lọc không thấy' }, { id: 'loading', label: 'Đang tải' },
    { id: 'error', label: 'Lỗi tải' }, { id: 'locked', label: 'Thiếu quyền' },
  ],
  detail: [
    { id: 'default', label: 'Đơn 4 phòng' }, { id: 'dang-doi-phong', label: 'Đang đổi phòng (đang nạp)' }, { id: 'khach-canh-bao', label: 'Phòng vượt sức chứa · thiếu giấy tờ' }, { id: 'khach-da-ra', label: 'Phòng có khách đã ra' },
    { id: 'chon-mot-phan', label: 'Chọn một phần' }, { id: 'chon-het', label: 'Chọn tất cả (đoàn)' }, { id: 'xem-tat-ca', label: 'Xem tất cả lược đồ giá' }, { id: 'group', label: 'Đoàn 34 phòng' },
    { id: 'an-danh', label: 'Người đặt đã ẩn danh' }, { id: 'loi-tien', label: 'Lỗi tải số tiền' },
    { id: 'long', label: 'Ở 35 đêm' }, { id: 'hourly', label: 'Thuê giờ' }, { id: 'debt', label: 'Còn nợ · tạm giữ quá hạn' }, { id: 'locked', label: 'Chỉ xem' },
    { id: 'empty', label: 'Chưa có phòng' }, { id: 'loading', label: 'Đang tải' }, { id: 'error', label: 'Lỗi tải' },
    { id: 'tab-tt', label: 'Tab Thanh toán' }, { id: 'tab-tin', label: 'Tab Thông tin đơn' }, { id: 'tab-ls', label: 'Tab Lịch sử' },
  ],
  create: [
    { id: 'default', label: 'Đang nhập' }, { id: 'moi', label: 'Vừa mở' }, { id: 'chua-nhom', label: 'Không có đối tác mặc định' },{ id: 'theo-gio', label: 'Theo giờ' }, { id: 'canh-bao', label: 'Đủ cảnh báo (giá · tồn · SĐT · cấu hình · trần)' },
    { id: 'loi', label: 'Bấm lưu còn lỗi' }, { id: 'doan', label: 'Đoàn · tạm giữ · hồ sơ · giá tay · 9 loại' }, { id: 'loi-may-chu', label: 'Máy chủ từ chối' }, { id: 'thieu-ngay-ht', label: 'Thiếu ngày hệ thống' }, { id: 'loading', label: 'Đang tải' }, { id: 'error', label: 'Lỗi tải' }, { id: 'locked', label: 'Thiếu quyền' },
  ],
  assign: [
    { id: 'default', label: 'Xếp lần đầu' }, { id: 'doi', label: 'Đổi phòng đã xếp' }, { id: 'vuot-ton', label: 'Vượt tồn của loại' }, { id: 'het-phong', label: 'Hết phòng trống' }, { id: 'loi-may-chu', label: 'Phòng vừa bị giữ' }, ...LOAD,
  ],
  'check-in': [
    { id: 'default', label: 'Bình thường' }, { id: 'canh-bao', label: 'Cảnh báo + khách VIP' }, { id: 'dong-khach', label: 'Nhiều khách' }, { id: 'thieu-giay-to', label: 'Chặn: thiếu giấy tờ' }, { id: 'tam-giu', label: 'Chặn: đơn tạm giữ' }, ...LOAD,
  ],
  'check-out': [
    { id: 'default', label: 'Đúng ngày trả' }, { id: 'con-no', label: 'Còn số dư (chặn)' }, { id: 'roi-som', label: 'Rời sớm' }, { id: 'khong-quyen', label: 'Rời sớm · thiếu quyền' }, { id: 'trong-ngay', label: 'Ra trong ngày (0 đêm)' },
    { id: 'theo-gio', label: 'Thuê giờ' }, { id: 'chan', label: 'Phòng đã đổi trạng thái' }, ...LOAD,
  ],
  move: [
    { id: 'default', label: 'Vừa mở' }, { id: 'cung-loai', label: 'Chọn phòng cùng loại' }, { id: 'khac-loai', label: 'Khác loại · chưa sạch' }, { id: 'het-phong', label: 'Hết phòng' }, { id: 'loi-may-chu', label: 'Máy chủ từ chối' }, ...LOAD,
  ],
  cancel: [
    { id: 'default', label: 'Huỷ · không vướng tiền' }, { id: 'co-coc', label: 'Huỷ · còn cọc' }, { id: 'da-ghi-phi', label: 'Đã ghi phí huỷ' }, { id: 'khong-den', label: 'Khách không đến' }, { id: 'khong-den-som', label: 'Không đến · chưa tới ngày' },
    { id: 'tam-giu', label: 'Đơn tạm giữ' }, { id: 'chua-cau-hinh-phi', label: 'Chưa cấu hình phí huỷ' }, ...LOAD,
  ],
  undo: [
    { id: 'default', label: 'Hoàn tác Check-in' }, { id: 'check-out', label: 'Hoàn tác Check-out' }, { id: 'huy', label: 'Hoàn tác Huỷ' }, { id: 'khong-den', label: 'Hoàn tác Không đến' }, { id: 'canh-bao', label: 'Phòng đã bị đơn khác giữ' },
    { id: 'chan', label: 'Chặn: còn giao dịch' }, ...LOAD,
  ],
  batch: [
    { id: 'default', label: 'Check-in · tham số' }, { id: 'check-out', label: 'Check-out · tham số' }, { id: 'doi-ngay-tra', label: 'Đổi ngày trả' }, { id: 'huy', label: 'Huỷ · tham số' }, { id: 'them-phong', label: 'Thêm nhiều phòng' }, { id: 'dong-phong', label: 'Đoàn 34 phòng' },
    { id: 'xem-truoc', label: 'Xem trước' }, { id: 'xem-truoc-huy', label: 'Xem trước lô Huỷ' }, { id: 'ket-qua', label: 'Kết quả' }, { id: 'ket-qua-loi', label: 'Kết quả có lỗi' }, { id: 'dung-do-doi-ngay', label: 'Dừng do đổi ngày' }, ...LOAD,
  ],
  'batch-log': [{ id: 'default', label: 'Lọc «Hàng loạt»' }, { id: 'tat-ca', label: 'Tất cả mục' }],
  'auto-assign': [
    { id: 'default', label: 'Thiếu 1 phòng' }, { id: 'du-phong', label: 'Đủ phòng' }, { id: 'trung-phong', label: 'Sửa tay bị trùng' }, { id: 'dong-phong', label: 'Đoàn 26 phòng' }, { id: 'het-phong', label: 'Không còn phòng' }, { id: 'ket-qua', label: 'Kết quả' }, ...LOAD,
  ],
  edit: [
    { id: 'default', label: 'Đơn đang ở' }, { id: 'doan', label: 'Khách đoàn (màu lịch)' }, { id: 'tam-giu', label: 'Tạm giữ quá hạn' }, { id: 'co-ho-so', label: 'Có hồ sơ khách trùng' }, { id: 'gan-ho-so', label: 'Đã gắn hồ sơ' }, { id: 'canh-bao', label: 'Thiếu email · ghi chú dài' }, { id: 'bat-buoc', label: 'Bấm lưu còn lỗi' }, { id: 'loi-may-chu', label: 'Đơn vừa bị người khác sửa' }, { id: 'chi-xem', label: 'Chỉ xem' }, ...LOAD,
  ],
  'add-room': [
    { id: 'default', label: 'Đang nhập' }, { id: 'moi', label: 'Chưa chọn loại' }, { id: 'het-phong', label: 'Loại đã hết phòng' }, { id: 'thieu-gia', label: 'Thiếu giá' }, { id: 'gia-tay', label: 'Giá tay' }, { id: 'vuot-suc-chua', label: 'Vượt sức chứa' }, { id: 'theo-gio', label: 'Theo giờ' }, { id: 'bat-buoc', label: 'Bấm lưu còn lỗi' }, { id: 'loi-may-chu', label: 'Máy chủ từ chối' }, ...LOAD,
  ],
  'edit-room': [
    { id: 'default', label: 'Đang ở · chưa đổi ngày' }, { id: 'keo-dai', label: 'Ở thêm đêm' }, { id: 'rut-ngay', label: 'Rút ngày trả' }, { id: 'popup-rut', label: 'Popup rút ngày trả' }, { id: 'da-ghi-tien', label: 'Rút qua đêm đã ghi tiền' }, { id: 'trung-lich', label: 'Trùng lịch phòng đang ở' }, { id: 'dat-truoc', label: 'Đã đặt · trùng lịch' }, { id: 'loi-may-chu', label: 'Phòng vừa bị người khác sửa' }, ...LOAD,
  ],
  'change-partner': [
    { id: 'default', label: 'Vừa mở' }, { id: 'da-chon', label: 'Đổi sang nhóm khác' }, { id: 'cung-nhom', label: 'Cùng nhóm' }, { id: 'bat-buoc', label: 'Thiếu lý do' }, { id: 'khoa-nhom', label: 'Không quyền đổi nhóm' }, { id: 'chan', label: 'Bị chặn' }, ...LOAD,
  ],
  'change-room-type': [
    { id: 'default', label: 'Vừa mở' }, { id: 'giu-gia', label: 'Giữ giá đã bán' }, { id: 'tinh-lai', label: 'Tính lại giá' }, { id: 'thieu-gia', label: 'Thiếu giá' }, { id: 'bat-buoc', label: 'Thiếu lý do' }, { id: 'chan', label: 'Bị chặn' }, ...LOAD,
  ],
  'guest-pick': [{ id: 'default', label: 'Phòng đang ở' }, { id: 'dat-truoc', label: 'Phòng đã đặt' }, { id: 'bat-buoc', label: 'Chưa chọn khách' }, { id: 'loi-may-chu', label: 'Máy chủ từ chối' }],
  'guest-new': [
    { id: 'default', label: 'Vừa mở' }, { id: 'dien-san', label: 'Điền sẵn người đặt' }, { id: 'co-ho-so', label: 'Có hồ sơ giống' }, { id: 'trung', label: 'Bước hồ sơ trùng' }, { id: 'trung-chac', label: 'Trùng giấy tờ, khác tên' }, { id: 'bat-buoc', label: 'Bấm thêm còn lỗi' }, { id: 'loi-may-chu', label: 'Máy chủ từ chối' },
  ],
  'guest-time': [{ id: 'default', label: 'Khách đang ở' }, { id: 'loi-gio', label: 'Giờ rời trước giờ vào' }, { id: 'loi-may-chu', label: 'Vừa bị người khác sửa' }],
  'guest-remove': [{ id: 'default', label: 'Gỡ khách' }, { id: 'khach-cuoi', label: 'Khách cuối của phòng' }, { id: 'loi-may-chu', label: 'Máy chủ từ chối' }],
  'import-guests': [
    { id: 'default', label: 'Chọn tệp' }, { id: 'loi-tep', label: 'Sai loại tệp' }, { id: 'xem-truoc', label: 'Xem trước' }, { id: 'xem-truoc-trung-tep', label: 'Tệp đã nhập một lần' }, { id: 'xem-truoc-het-loi', label: 'Xem trước không lỗi' }, { id: 'ket-qua', label: 'Kết quả' }, { id: 'ket-qua-loi', label: 'Kết quả có lỗi' }, ...LOAD,
  ],
};

export function sampleViewOf(raw: string | null): SampleView { return SAMPLE_VIEWS.some((v) => v.id === raw) ? (raw as SampleView) : 'list'; }

export function sampleStateOf(view: SampleView, raw: string | null): string {
  const states = SAMPLE_STATES[view];
  return states.some((s) => s.id === raw) ? (raw as string) : states[0].id;
}

/** Điều hướng đưa vào thanh dev của mọi khung nhìn. */
export interface SampleNav { view: SampleView; state: string; bar: boolean; go: (view: SampleView, state?: string) => void; reset: () => void }
