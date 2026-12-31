// scripts/e2e/story.mjs — một câu chuyện hai ngày của khách sạn thử, gồm năm kịch bản nối nhau (sau dùng dữ liệu của trước). Mọi bước gọi API thật; con số mong đợi viết tay, không lấy từ API.
import { randomUUID } from 'node:crypto';
import { racing } from './race.mjs';

const PRICE = { STD: 800_000, DLX: 1_200_000 };
const LAUNDRY = 200_000;
const OPENING = 500_000;
const DROP = 300_000;
const CANCEL_FEE = 150_000;
const STATUS = { Booked: 1, Cancel: 2, Checkin: 3, Checkout: 4 };

const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
const day = (offset) => { const d = new Date(); d.setDate(d.getDate() + offset); return iso(d); };
const at = (date, time = '00:00') => `${date}T${time}:00`;

/** `api(method, route, body)` phong bì API · `check(tên, đúng, chi tiết)` ghi một dòng kết quả · `screen(route, tên ảnh, chữ phải hiện)` mở màn thật · `press(nhãn nút, tên ảnh, chữ phải hiện, chữ của dòng)` bấm nút rồi đọc hộp vừa mở · `scenario(tên)` mở đầu một kịch bản · `db` giữ khoá và đọc CSDL thử. */
export async function runStory({ api, check, screen, look, click, press, scenario, db }) {
  const D1 = day(-1), D2 = day(0), D3 = day(1), D4 = day(2);

  /** Máy chủ có nhận lệnh không: nhiều lệnh trả `status` đúng kèm `resultCode` báo từ chối hoặc hỏi lại, nên phải xét cả hai. */
  const accepted = (r) => r?.status === true && ['', 'OK'].includes((r.data?.resultCode ?? '').toUpperCase());

  /** Gọi và bắt buộc thành công: các bước sau cần kết quả này nên hỏng là dừng cả câu chuyện. */
  const must = async (label, method, route, body) => {
    const r = await api(method, route, body);
    const ok = accepted(r);
    check(label, ok, ok ? '' : `${r?.data?.resultCode ?? r?.httpStatus ?? ''} ${r?.message ?? ''} ${JSON.stringify(r?.errors ?? r?.data ?? '').slice(0, 400)}`);
    if (!ok) throw new Error(`Dừng ở bước: ${label}`);
    return r.data;
  };
  const get = (label, route) => must(label, 'GET', route);
  const post = (label, route, body) => must(label, 'POST', route, body);
  const equal = (label, actual, expected) => check(label, JSON.stringify(actual) === JSON.stringify(expected), `có ${JSON.stringify(actual)}, mong đợi ${JSON.stringify(expected)}`);
  const cmd = (body) => ({ ...body, requestId: randomUUID() });
  const race = racing({ api, check, accepted, db });

  const bill = async (reservationId, folioId = null) => {
    const list = await get(`đọc bill của đơn ${reservationId}`, `Folio/SearchBills?ReservationId=${reservationId}&PageIndex=1&PageSize=50`);
    return (list.items ?? list).find((b) => (folioId === null ? b.count > 0 : b.folioReservationRoomId === folioId)) ?? { balance: 0, revenueTotal: 0, paymentTotal: 0 };
  };
  const room = (order) => get(`đọc phòng của đơn ${order.id}`, `Reservation/GetRoom/${order.roomId}`);
  /** Việc hôm nay của đơn: `[số của loại việc, tiền]` theo thứ tự hiện (EReservationTodayWork). */
  const today = async (order) => (await get(`việc hôm nay của đơn ${order.id}`, `Reservation/GetTodayWork/${order.id}`)).items.map((x) => [x.kind, x.amount ?? null]);
  /** Khai báo lưu trú xong cho khách của đơn: xuất file rồi xác nhận, tìm hồ sơ bằng mã đơn như nút «Khai báo» của nhãn «Hôm nay». */
  const declare = async (label, order) => {
    const rows = await get(`hồ sơ khai báo của ${label}`, `Declaration/SearchPaged?keyword=${order.reference}&PageIndex=1&PageSize=20`);
    const ids = (rows.items ?? rows).map((x) => x.id);
    equal(`${label} có đúng một hồ sơ khai báo`, ids.length, 1);
    await post(`xuất file khai báo của ${label}`, 'Declaration/Export', cmd({ ids }));
    await post(`xác nhận đã khai báo ${label}`, 'Declaration/Confirm', cmd({ ids }));
  };

  /** Mở màn `route` rồi kiểm có đủ chữ. */
  const shows = async (route, name, texts) => { const seen = await screen(route, name, texts); for (const t of texts) check(`màn ${name} có «${t}»`, seen.includes(t), `chữ trên màn: ${seen.slice(0, 300)}`); };
  /** Bấm rồi kiểm hộp / bảng vừa mở có đủ chữ. */
  const opens = async (label, name, texts, row) => { const seen = await press(label, name, texts, row); for (const t of texts) check(`bấm «${label || `dòng ${row}`}» ⇒ thấy «${t}»`, seen.includes(t), seen ? `chữ trên hộp vừa mở: ${seen.slice(0, 300)}` : 'không thấy nút, hoặc bấm xong không có hộp nào mở'); };

  scenario('0. Khách sạn mới');
  const units = await get('danh sách đơn vị từ SSO', 'Hotel/SearchDepartments');
  const unit = units.find((u) => u.code === 'KS01') ?? units[0];
  await post('tạo khách sạn, tự nạp danh mục chuẩn', 'Hotel/CreateHotel', {
    code: unit.code, name: 'E2E Khách sạn thử', taxCode: '0100109106', settingCheckInTime: '14:00', settingCheckOutTime: '12:00', minutesBlock: 10, initialBusinessDate: at(D1), confirmWarnings: true,
  });
  const zone = await post('khu vực', 'Zone/Create', { code: 'E2E-KV', name: 'Khu chính', type: 0, status: true });
  const floor = await post('tầng', 'Floor/Create', { zoneId: zone.id, code: 'E2E-T1', name: 'Tầng 1', order: 1, status: true });
  const types = {};
  for (const [i, code] of ['STD', 'DLX'].entries()) types[code] = (await post(`loại phòng ${code}`, 'RoomType/Create', { code: `E2E-${code}`, name: `Thử ${code}`, guestNumber: 2, order: 90 + i, status: true })).id;
  const rooms = {};
  for (const [i, [code, type]] of [['E101', 'STD'], ['E201', 'DLX'], ['E202', 'DLX']].entries()) rooms[code] = (await post(`phòng ${code}`, 'Room/Create', { zoneId: zone.id, floorId: floor.id, roomTypeId: types[type], code, order: i + 1, status: true })).id;
  const dates = [D1, D2, D3, D4];
  const form = await get('dữ liệu nền của màn đặt phòng', 'Reservation/GetFormContext');
  await post('bảng giá ngày', 'TicketPriceForDay/Apply', {
    fromDate: at(D1), toDate: at(D4), roomTypeIds: Object.values(types), partnerGroupId: form.defaultPartner.partnerGroupId,
    cells: Object.entries(types).flatMap(([code, roomTypeId]) => dates.map((date) => ({ roomTypeId, date: at(date), oldPrice: null, newPrice: PRICE[code] }))),
  });
  equal('ngày hệ thống là hôm qua', String(form.systemDate).slice(0, 10), D1);
  equal('ngày hệ thống báo trễ 1 ngày', form.lagDays, 1);
  await post('ánh xạ ba mức thuế phổ biến cho hoá đơn', 'EInvoiceTaxRateMap/SeedDefault', cmd({}));
  const services = await get('danh mục dịch vụ', 'Service/SearchPaged?PageIndex=1&PageSize=200');
  const serviceId = (code) => { const s = (services.items ?? services).find((x) => x.code === code); if (!s) throw new Error(`Danh mục chuẩn thiếu dịch vụ ${code}`); return s.id; };

  const { nationalities } = await post('danh mục quốc tịch', '/App/CategoryData?keys=nationalities', {});
  const vn = (nationalities ?? []).find((n) => /^VN/i.test(n.code) || /vi[eệ]t nam/i.test(n.name))?.id;
  check('có quốc tịch Việt Nam', !!vn);

  const order = (label, roomTypeId, from, to, count = 1) => cmd({
    partnerId: form.defaultPartner.id, bookingStatusId: form.bookingStatuses[0].id, paymentId: form.payments[0].id, ordererFullName: label, ordererPhone: '0900000000', isVisitors: false, rentalType: 0,
    checkInTime: at(from, '14:00'), checkOutTime: at(to, '12:00'), lines: [{ roomTypeId, count, adults: 1, checkInTime: at(from, '14:00'), checkOutTime: at(to, '12:00') }],
  });
  const book = async (label, type, from, to) => {
    const r = await post(label, 'Reservation/CreateReservation', order(label, types[type], from, to));
    return { id: r.reservationId, roomId: r.reservationRoomIds[0], reference: r.bookingReference };
  };
  const checkIn = async (order, code, phone, idCard) => {
    await post(`xếp phòng ${code}`, 'Reservation/AssignRoom', cmd({ reservationRoomId: order.roomId, roomId: rooms[code], expectedStatus: STATUS.Booked, expectedRoomId: null }));
    const pre = await get(`kiểm trước khi nhận phòng ${code}`, `Reservation/GetCheckInPrecheck/${order.roomId}`);
    if (!pre.guests.length) await post(`khai khách ở ${code}`, 'Reservation/AddNewGuest', cmd({ reservationRoomId: order.roomId, expectedStatus: STATUS.Booked, fullName: `Khách ${code}`, sex: 1, phone, identificationType: 0, identificationCard: idCard, nationalityId: vn }));
    await post(`nhận phòng ${code}`, 'Reservation/CheckIn', cmd({ reservationRoomId: order.roomId, expectedStatus: STATUS.Booked, expectedRoomId: rooms[code], expectedDate: D1, acknowledgedWarnings: true }));
  };
  const chargeNight = async (order, label, amount) => {
    const p = await get(`xem trước tiền phòng ${label}`, `Folio/RoomChargePreview?BindingCode=ROOM_DAY&ReservationId=${order.id}&SelectAll=true&PageIndex=1&PageSize=50`);
    const rows = p.rows.filter((r) => r.selectable);
    equal(`tiền phòng ${label} đúng giá đã khai`, rows.reduce((s, r) => s + r.total, 0), amount);
    await post(`ghi tiền phòng ${label}`, 'Folio/PostRoomCharge', cmd({ bindingCode: 'ROOM_DAY', reservationId: order.id, page: 1, expectedDate: at(D1), lines: rows.map((r) => ({ reservationRoomId: r.reservationRoomId, expectedTotal: r.total, expectedPriceBasis: r.priceBasis })) }));
  };

  scenario('1. Đặt phòng → nhận phòng → dịch vụ → thu tiền');
  const shift = await race.openShift(() => cmd({ openingCash: OPENING, openingReason: 'Ca đầu tiên của khách sạn thử' }));
  const a = await book('E2E đơn A', 'STD', D1, D2);
  equal('đơn A vừa đặt: việc hôm nay là xếp phòng', await today(a), [[4, null]]);
  await checkIn(a, 'E101', '0900000101', '001090000101');
  const laundry = (o) => cmd({ reservationId: o.id, serviceId: serviceId('GIAT_UI'), useReservationRoomId: o.roomId, folioReservationRoomId: o.roomId, page: 1, quantity: 1, price: LAUNDRY, expectedDate: at(D1) });
  await post('ghi dịch vụ giặt ủi', 'Folio/PostService', laundry(a));
  await chargeNight(a, 'đơn A', PRICE.STD);
  equal('đơn A nợ đúng tiền phòng + dịch vụ', (await bill(a.id, a.roomId)).balance, PRICE.STD + LAUNDRY);
  const pay = (order, amount, kind = 0, service = 'TT_TIEN_MAT') => cmd({ reservationId: order.id, kind, serviceId: serviceId(service), folioReservationRoomId: order.roomId, page: 1, amount, expectedDate: at(D1) });
  await post('thu đủ tiền mặt đơn A', 'Folio/PostPayment', pay(a, PRICE.STD + LAUNDRY));
  const paid = await bill(a.id, a.roomId);
  equal('đơn A hết nợ', [paid.revenueTotal, paid.balance], [PRICE.STD + LAUNDRY, 0]);
  const over = await api('POST', 'Folio/PostPayment', pay(a, 100_000, 2, 'HT_TIEN_MAT'));
  equal('hoàn tiền khi bill không thừa bị từ chối', over?.data?.resultCode, 'REFUND_CAP');

  scenario('2. Đổi phòng và gia hạn');
  const b = await book('E2E đơn B', 'DLX', D1, D3);
  await checkIn(b, 'E201', '0900000201', '001090000201');
  await post('đổi E201 sang E202', 'Reservation/ChangeRoom', cmd({ reservationRoomId: b.roomId, roomId: rooms.E202, expectedStatus: STATUS.Checkin, expectedRoomId: rooms.E201, priceMode: 0, reason: 'Thử đổi phòng' }));
  let rb = await room(b);
  equal('đơn B đang ở E202', rb.roomCode, 'E202');
  await post('gia hạn thêm một đêm', 'Reservation/EditRoom', cmd({
    reservationRoomId: b.roomId, expectedStatus: STATUS.Checkin, expectedUpdatedDate: rb.updatedDate, expectedDate: D1, checkInTime: rb.checkInTime, checkOutTime: at(D4, '12:00'), roomId: rb.roomId, adults: rb.adults, childrens: rb.childrens, babies: rb.babies, isBreakfast: rb.isBreakfast, note: rb.note,
  }));
  rb = await room(b);
  equal('đơn B thành 3 đêm', [rb.nights, String(rb.checkOutTime).slice(0, 10)], [3, D4]);
  const clash = await api('POST', 'Reservation/CreateReservation', order('E2E vượt tồn', types.DLX, D3, D4, 2));
  equal('đặt vượt số phòng còn lại bị từ chối (đêm gia hạn đã chiếm chỗ)', clash?.data?.resultCode, 'HET_PHONG');

  scenario('Hai người cùng lúc');
  const solo = {};
  for (const [i, code] of ['CUOI', 'NGUNG'].entries()) {
    const type = (await post(`loại phòng ${code} chỉ có một phòng`, 'RoomType/Create', { code: `E2E-${code}`, name: `Thử ${code}`, guestNumber: 2, order: 92 + i, status: true })).id;
    solo[code] = { type, room: (await post(`phòng duy nhất của loại ${code}`, 'Room/Create', { zoneId: zone.id, floorId: floor.id, roomTypeId: type, code: `E30${i + 1}`, order: 10 + i, status: true })).id };
  }
  await post('bảng giá của hai loại đó', 'TicketPriceForDay/Apply', {
    fromDate: at(D1), toDate: at(D4), roomTypeIds: Object.values(solo).map((x) => x.type), partnerGroupId: form.defaultPartner.partnerGroupId,
    cells: Object.values(solo).flatMap((x) => dates.map((date) => ({ roomTypeId: x.type, date: at(date), oldPrice: null, newPrice: PRICE.STD }))),
  });
  const blocked = await race.sameRoomBlock(
    cmd({ roomId: solo.NGUNG.room, type: 0, reason: 'Thử gửi lặp', startDate: at(D1), plannedEndDate: at(D2) }),
    (id) => cmd({ id, reason: 'Thử gửi lặp', newPlannedEndDate: at(D3) }),
  );
  await post('mở khoá phòng vừa thử', 'RoomBlock/CloseRoomBlock', { id: blocked });   // đóng ngay trong ngày: khoá không chiếm đêm nào, không ảnh hưởng số liệu các bước sau
  await race.lastRoom(() => order('E2E phòng cuối', solo.CUOI.type, D2, D3), solo.CUOI.type);
  await race.deactivateWhileSelling(solo.NGUNG.room, order('E2E bán lúc ngừng', solo.NGUNG.type, D2, D3), solo.NGUNG.type);
  const booked = await race.orderNumbers([[types.STD, D2, D3], [types.STD, D3, D4], [types.DLX, D2, D3], [types.DLX, D3, D4]].map(([type, from, to], i) => order(`E2E cùng lúc ${i + 1}`, type, from, to)));
  await race.samePayment(pay(b, 100_000, 1, 'DC_CHUYEN_KHOAN'), b.id);
  await race.postTogether('bốn quầy cùng ghi dịch vụ vào một bill', Array.from({ length: 4 }, () => laundry(b)));
  await race.postTogether('bốn quầy cùng ghi dịch vụ vào bốn đơn khác nhau', booked.map(laundry));

  scenario('3. Ca: thu tiền mặt → nộp két → đóng ca');
  const cash = PRICE.STD + LAUNDRY;
  await post('nộp két', 'ShiftCashMovement/Add', cmd({ type: 0, amount: DROP, reason: 'Nộp két giữa ca' }));
  const sheet = await get('tờ đếm tiền', 'Shift/GetCloseSheet');
  equal('tiền phải có trong ngăn kéo', sheet.expectedCash, OPENING + cash - DROP);
  await post('đóng ca khớp tiền', 'Shift/Close', cmd({ countedCash: OPENING + cash - DROP, expectedCashSeen: sheet.expectedCash }));
  const report = await get('báo cáo ca', `Shift/GetById/${shift.shiftId}`);
  equal('khoản nộp két trong báo cáo ca mang ngày hệ thống', report.drops.map((d) => [d.amount, String(d.businessDate).slice(0, 10)]), [[DROP, D1]]);
  equal('không còn ca mở', (await get('ca hiện tại', 'Shift/GetCurrent'))?.hasShift ?? false, false);

  scenario('4. Đóng ngày rồi trả phòng');
  equal('đơn B đang ở: việc hôm nay là ghi tiền đêm, đúng giá', await today(b), [[3, PRICE.DLX]]);
  await chargeNight(b, 'đơn B đêm đầu', PRICE.DLX);
  // Nhận phòng khi đồng hồ đã qua ngày hệ thống thì giờ nhận là 23:59, chưa đủ 15 phút nên chưa nhắc khai báo (cùng luật với NA-31); sang ngày mới mới nhắc.
  equal('ghi tiền đêm xong: đơn B hết việc', await today(b), []);
  const close = await get('xem trước Đóng ngày', 'NightAudit/PreviewClose?PageIndex=1&PageSize=50');
  check('không có mục nào chặn Đóng ngày', close.blockCount === 0, JSON.stringify(close.issues.filter((i) => /block/i.test(i.level)).map((i) => `${i.checkCode}: ${i.message}`)).slice(0, 500));
  const closed = await race.closeWhilePosting(
    cmd({ expectedDate: at(D1), note: 'Đóng ngày của bộ kiểm luồng chính', checkReasons: close.reasonCheckCodes.map((checkCode) => ({ checkCode, reason: 'Bộ kiểm luồng chính chạy trên dữ liệu thử' })) }),
    Array.from({ length: 4 }, () => laundry(b)), D1);
  check('Đóng ngày', accepted(closed), `${closed?.data?.resultCode ?? ''} ${closed?.message ?? ''}`);
  if (!accepted(closed)) throw new Error('Dừng ở bước: Đóng ngày');
  const now = await get('ngày hệ thống sau khi đóng', 'RoomBlock/GetSystemDate');
  equal('ngày hệ thống sang hôm nay, hết trễ', [String(now.date).slice(0, 10), now.lagDays ?? 0], [D2, 0]);
  equal('sang ngày mới: đơn A đến hạn trả, đơn B có đêm mới chưa ghi tiền, cả hai chưa khai báo lưu trú', [await today(a), await today(b)], [[[1, null], [10, null]], [[3, PRICE.DLX], [10, null]]]);
  const declaration = async (order) => { const x = (await get('việc khai báo lưu trú', `Reservation/GetTodayWork/${order.id}`)).items.find((i) => i.kind === 10); return x && [x.required, x.late, x.guestCount, x.needsRefresh, x.rooms.map((r) => r.roomCode)]; };
  equal('nhận phòng không tự lập hồ sơ khai báo: nêu khách cần làm mới, hạn 08:00 hôm nay vì nhận phòng lúc 23:59, không chặn Đóng ngày', await declaration(b), [false, new Date() > new Date(at(D2, '08:00')), 1, true, ['E202']]);
  // NA-31 của Đóng ngày và nút ở đầu màn Khai báo lưu trú đếm cùng một tập, theo từng khách (R-07-04-18).
  const missing = async () => [
    (await get('xem trước Đóng ngày: khách chưa có hồ sơ', 'NightAudit/PreviewClose?PageIndex=1&PageSize=50')).issues.filter((i) => i.issueCode === 'KHAI_BAO_THIEU_HO_SO').map((i) => i.message.split(' chưa có hồ sơ')[0]),
    (await get('số phòng còn thiếu hồ sơ', 'Declaration/GetOverdueCounts')).roomsWithoutRecord,
  ];
  equal('Đóng ngày cảnh báo khách của cả hai đơn chưa có hồ sơ khai báo', await missing(), [['Còn 2 khách của 2 phòng'], 2]);
  await post('làm mới khai báo lưu trú', 'Declaration/Refresh', { arrivalDateFrom: at(D1), arrivalDateTo: at(D1) });
  equal('làm mới xong: hết cảnh báo chưa có hồ sơ', await missing(), [[], 0]);
  equal('làm mới xong: vẫn khách đó, cùng hạn, không cần làm mới nữa', await declaration(b), [false, new Date() > new Date(at(D2, '08:00')), 1, false, ['E202']]);
  // Màn Folio nêu riêng việc về tiền (R-08-01-39). Đơn A chỉ còn phòng này nên nợ ở sổ quỹ chung cũng phải thu xong mới trả phòng được (R-06-07-14).
  const inMain = (body) => ({ ...body, folioReservationRoomId: null, expectedDate: at(D2) });
  await post('ghi giặt ủi của đơn A vào sổ quỹ chung', 'Folio/PostService', inMain(laundry(a)));
  equal('phòng cuối cùng của đơn đến hạn trả: nợ ở sổ quỹ chung là việc hôm nay', await today(a), [[1, LAUNDRY], [10, null]]);
  check('và trả phòng đúng là bị chặn vì khoản đó', (await get('kiểm trả phòng khi sổ quỹ chung còn nợ', `Reservation/GetCheckOutPrecheck/${a.roomId}`)).blocks.length > 0);
  await shows('folio', 'folio-danh-sach', ['E2E đơn A']);
  await opens('', 'folio-don-den-han-tra', ['E2E đơn A', 'Hôm nay: 1 việc'], 'E2E đơn A');
  await opens('Hôm nay: 1 việc', 'folio-viec-ve-tien', ['Việc về tiền hôm nay', 'Đến hạn trả hôm nay', 'Sổ quỹ chung', `còn nợ ${LAUNDRY.toLocaleString('vi-VN')}`, 'Thanh toán'], '');
  await opens('Thanh toán', 'folio-thu-so-quy-chung', ['Sổ quỹ chung', LAUNDRY.toLocaleString('vi-VN')], '');
  await post('thu khoản ở sổ quỹ chung', 'Folio/PostPayment', { ...inMain(pay(a, LAUNDRY, 0, 'TT_CHUYEN_KHOAN')), paymentRef: 'E2E-A', payFor: 'ROOM', payForRoomId: a.roomId });   // ô «Trả cho phòng» hộp chọn sẵn phòng đang mở duy nhất (R-08-03-41)
  equal('thu xong: đơn A chỉ còn việc trả phòng và khai báo', await today(a), [[1, null], [10, null]]);
  // Phí sang Folio phòng mà tiền còn ở sổ quỹ chung: phòng nợ trong khi đơn đang giữ tiền ⇒ nhãn không mời thu (thu hai lần) mà đưa tới nơi đang giữ.
  const moved = (await get('giao dịch ở sổ quỹ chung', `Folio/SearchTransactions?ReservationId=${a.id}&FolioKey=0&PageIndex=1&PageSize=50`)).rows;
  const toRoom = (label, row) => post(label, 'Folio/MoveTransaction', cmd({ reservationId: a.id, transactionIds: [row.id], mode: 'folio', targetPage: 1, targetFolioKey: a.roomId, expectedFolioKey: 0, expectedPage: 1, note: null, expectedDate: at(D2) }));
  await toRoom('chuyển giặt ủi sang Folio phòng', moved.find((x) => x.total > 0));
  const held = (await get('việc hôm nay khi tiền còn ở sổ quỹ chung', `Reservation/GetTodayWork/${a.id}`)).items[0];
  equal('phòng nợ, đơn đang giữ đủ tiền ở sổ quỹ chung', [held.kind, held.amount, held.held, held.heldFolioReservationRoomId ?? null], [1, LAUNDRY, LAUNDRY, null]);
  await shows('folio', 'folio-danh-sach-3', ['E2E đơn A']);
  await opens('', 'folio-don-dang-giu-tien', ['E2E đơn A', 'Hôm nay: 1 việc'], 'E2E đơn A');
  await opens('Hôm nay: 1 việc', 'folio-khong-moi-thu', [`còn nợ ${LAUNDRY.toLocaleString('vi-VN')}`, `đơn đang giữ ${LAUNDRY.toLocaleString('vi-VN')} của khách`, 'Xem Folio'], '');
  await toRoom('chuyển nốt khoản thu sang Folio phòng', moved.find((x) => x.total < 0));
  equal('chuyển xong: hết nợ', await today(a), [[1, null], [10, null]]);
  await shows('folio', 'folio-danh-sach-2', ['E2E đơn A']);
  await opens('', 'folio-het-viec', ['E2E đơn A', 'Ngày HT'], 'E2E đơn A');
  await new Promise((r) => setTimeout(r, 2500));   // nhãn (nếu có) về sau đơn
  check('hết việc về tiền: màn Folio không hiện nhãn «Hôm nay»', !(await look('mat-dialog-container', 'folio-het-viec', ['E2E đơn A'])).includes('Hôm nay:'));
  // Hết nợ mà Folio phòng còn dư tiền khách: Check-out vẫn chặn, nên nhãn mời hoàn đúng nơi còn dư (R-06-01-30, R-08-01-39).
  const OVER = 100_000;
  const byBank = (label, kind, service) => post(label, 'Folio/PostPayment', { ...pay(a, OVER, kind, service), expectedDate: at(D2), paymentRef: `E2E-A${kind}` });
  await byBank('thu thừa của đơn A', 0, 'TT_CHUYEN_KHOAN');
  equal('phòng đến hạn trả hết nợ mà còn dư tiền khách: việc hoàn tiền', await today(a), [[1, -OVER], [10, null]]);
  check('và trả phòng đúng là bị chặn vì tiền dư', (await get('kiểm trả phòng khi còn dư tiền khách', `Reservation/GetCheckOutPrecheck/${a.roomId}`)).blocks.length > 0);
  await shows('folio', 'folio-danh-sach-4', ['E2E đơn A']);
  await opens('', 'folio-don-con-du', ['E2E đơn A', 'Hôm nay: 1 việc'], 'E2E đơn A');
  await opens('Hôm nay: 1 việc', 'folio-viec-hoan-tien', ['Đến hạn trả hôm nay, khách còn thừa tiền', `khách thừa ${OVER.toLocaleString('vi-VN')}`, 'hoàn xong mới trả phòng được', 'Hoàn tiền'], '');
  await opens('Hoàn tiền', 'folio-hop-hoan-tien', ['Hoàn tiền', OVER.toLocaleString('vi-VN')], '');
  await byBank('hoàn tiền dư của đơn A', 2, 'HT_CHUYEN_KHOAN');
  equal('hoàn xong: hết việc về tiền', await today(a), [[1, null], [10, null]]);
  // Khoản thừa ở sổ quỹ chung không của phòng nào: hộp chọn sẵn «Không gắn phòng» (R-08-03-41, dev 2026-12-29); gắn vào phòng đang cân thì phòng thành thiếu.
  const loose = (label, kind, service, paymentRef = `E2E-A-CHUNG${kind}`) => post(label, 'Folio/PostPayment', { ...inMain(pay(a, OVER, kind, service)), paymentRef, payFor: 'NONE' });
  await loose('thu thừa không gắn phòng ở sổ quỹ chung', 0, 'TT_CHUYEN_KHOAN');
  const spare = (await get('việc hôm nay khi sổ quỹ chung còn dư', `Reservation/GetTodayWork/${a.id}`)).items[0];
  equal('phòng cuối đã cân, sổ quỹ chung còn dư: hoàn thẳng được', [spare.kind, spare.amount, spare.sharedFolio, spare.refundable], [1, -OVER, true, true]);
  await shows('folio', 'folio-danh-sach-5', ['E2E đơn A']);
  await opens('', 'folio-don-con-du-so-quy-chung', ['E2E đơn A', 'Hôm nay: 1 việc'], 'E2E đơn A');
  await opens('Hôm nay: 1 việc', 'folio-viec-hoan-so-quy-chung', ['Sổ quỹ chung', `khách thừa ${OVER.toLocaleString('vi-VN')}`, 'Hoàn tiền'], '');
  await opens('Hoàn tiền', 'folio-hop-hoan-so-quy-chung', ['Sổ quỹ chung', 'Không gắn phòng', OVER.toLocaleString('vi-VN')], '');
  await loose('hoàn khoản thừa, không gắn phòng', 2, 'HT_CHUYEN_KHOAN');
  equal('hoàn xong: lại hết việc về tiền', await today(a), [[1, null], [10, null]]);
  // Mọi bill đã về 0 mà tiền TÍNH CHO PHÒNG lệch (thu không gắn phòng, hoàn lại gắn phòng): Check-out vẫn chặn, nên nhãn nêu riêng phòng đó và mở đúng Folio (R-06-01-30, Reservation #148).
  const spareId = (await loose('thu thêm, không gắn phòng', 0, 'TT_CHUYEN_KHOAN', 'E2E-A-PHAI-CHIA')).transactionIds[0];
  await post('hoàn lại nhưng gắn vào phòng', 'Folio/PostPayment', { ...inMain(pay(a, OVER, 2, 'HT_CHUYEN_KHOAN')), paymentRef: 'E2E-A-LECH', payFor: 'ROOM', payForRoomId: a.roomId });
  const offWork = (await get('việc hôm nay khi tiền tính cho phòng lệch', `Reservation/GetTodayWork/${a.id}`)).items;
  equal('bill đã cân mà phòng còn thiếu: thêm một việc ngay sau việc trả phòng', offWork.map((x) => [x.kind, x.amount ?? null]), [[1, null], [11, null], [10, null]]);
  equal('số lệch theo từng phòng, nơi nên mở là sổ quỹ chung', [offWork[1]?.rooms.map((x) => [x.roomCode, x.due]), offWork[1]?.folioReservationRoomId ?? null], [[['E101', OVER]], null]);
  equal('và trả phòng đúng là bị chặn vì khoản đó', (await get('kiểm trả phòng khi tiền tính cho phòng lệch', `Reservation/GetCheckOutPrecheck/${a.roomId}`)).blocks.map((x) => x.split(' (')[0]), [`Phòng còn nợ ${OVER.toLocaleString('vi-VN')}`]);
  const SHORT = `P.E101 còn nợ ${OVER.toLocaleString('vi-VN')}`;
  await shows('folio', 'folio-danh-sach-6', ['E2E đơn A']);
  await opens('', 'folio-don-lech-tien-phong', ['E2E đơn A', 'Hôm nay: 1 việc'], 'E2E đơn A');
  const inFolio = async (label, name, title) => check(`bấm «${label}» ⇒ đang ở «${title}»`, (await click(label)) && (await look('mat-dialog-container', name, [title])).includes(title));
  await inFolio('P.E101 · Folio 1', 'folio-dang-o-phong', 'P.E101 › Folio 1 › Trang 1');   // rời sổ quỹ chung trước, để «Xem Folio» có chỗ mà chuyển
  await opens('Hôm nay: 1 việc', 'folio-viec-lech-tien-phong', ['Phòng phải trả, tiền thu chưa khớp', SHORT, 'chia khoản đã thu cho phòng', 'Xem Folio'], '');
  await inFolio('Xem Folio', 'folio-toi-so-quy-chung', 'Sổ quỹ chung › Trang 1');   // nơi có khoản thu phải chia
  await shows('reservation', 'danh-sach-don-lech', ['E2E đơn A']);
  await opens('', 'don-lech-tien-phong', ['E2E đơn A', 'Hôm nay: 3 việc'], 'E2E đơn A');
  await opens('Hôm nay: 3 việc', 'don-viec-lech-tien-phong', ['Đến hạn trả hôm nay', 'Phòng phải trả, tiền thu chưa khớp', SHORT, 'Mở Folio'], '');
  await post('chia khoản đã thu cho phòng', 'Folio/SplitPayment', cmd({ reservationId: a.id, transactionId: spareId, parts: [{ folioKey: 0, page: 1, amount: OVER, useRoomKey: a.roomId }], expectedFolioKey: 0, expectedPage: 1, expectedDate: at(D2) }));
  equal('chia xong: hết lệch', await today(a), [[1, null], [10, null]]);
  const pre = await get('kiểm trước khi trả phòng đơn A', `Reservation/GetCheckOutPrecheck/${a.roomId}`);
  equal('không có mục nào chặn trả phòng', pre.blocks, []);
  await post('trả phòng đơn A', 'Reservation/CheckOut', cmd({ reservationRoomId: a.roomId, expectedStatus: STATUS.Checkin, expectedRoomId: rooms.E101, expectedDate: D2, actualCheckOutTime: null }));
  equal('đơn A đã trả phòng', (await room(a)).status, STATUS.Checkout);
  equal('trả phòng xong: đơn A vẫn còn khai báo lưu trú', await today(a), [[10, null]]);
  await declare('đơn A', a);
  equal('khai báo xong: đơn A không còn gì để theo dõi', (await get('việc hôm nay của đơn A đã trả', `Reservation/GetTodayWork/${a.id}`)).isRelevant, false);

  // Đơn C lấy từ lượt «cùng lúc»: đến hôm nay, chưa xếp phòng, đã có một lượt giặt ủi ghi hôm qua. Huỷ phòng xong mới huỷ phí huỷ ⇒ sổ đã đóng mà còn dư tiền khách, tới khi hoàn tác.
  const c = booked[0];
  const payC = (amount) => ({ ...pay(c, amount, 0, 'TT_CHUYEN_KHOAN'), expectedDate: at(D2), paymentRef: 'E2E-C' });
  const cancelC = () => cmd({ reservationRoomId: c.roomId, expectedStatus: STATUS.Booked, expectedDate: D2, reason: 'Khách đổi lịch' });
  const fee = await post('ghi phí huỷ đơn C', 'Reservation/ChargeCancelFee', cmd({ reservationRoomId: c.roomId, feeAmount: CANCEL_FEE, folioReservationRoomId: c.roomId, page: 1, expectedDate: at(D2) }));
  equal('chưa thu tiền thì chưa huỷ phòng được', (await api('POST', 'Reservation/Cancel', cancelC()))?.data?.resultCode, 'SO_DU_BILL');
  await post('thu đủ đơn C', 'Folio/PostPayment', payC(LAUNDRY + CANCEL_FEE));
  equal('phòng chưa huỷ: việc của đơn C vẫn là xếp phòng', await today(c), [[4, null]]);
  await post('huỷ phòng đơn C', 'Reservation/Cancel', cancelC());
  equal('huỷ phòng xong, sổ về 0: đơn C không còn gì để theo dõi', (await get('việc hôm nay của đơn C đã huỷ', `Reservation/GetTodayWork/${c.id}`)).isRelevant, false);
  await post('bỏ phí huỷ của đơn C', 'Folio/CancelTransaction', cmd({ reservationId: c.id, transactionIds: fee.transactionIds, reason: 'Khách quay lại', expectedDate: at(D2) }));
  equal('bỏ phí khi phòng đã huỷ: đơn C còn dư đúng khoản phí', await today(c), [[9, -CANCEL_FEE]]);
  const owing = (await get('xem trước Đóng ngày khi đơn C chưa về 0', 'NightAudit/PreviewClose?PageIndex=1&PageSize=50')).issues.filter((i) => ['SO_DU_DON_KHAC_0', 'SO_DU_FOLIO_PHONG_CUOI'].includes(i.issueCode));
  check('Đóng ngày cũng báo đơn đó', owing.length > 0 && owing.every((i) => i.message.includes('150.000')), JSON.stringify(owing).slice(0, 400));
  equal('sổ đã đóng nên không ghi tiền được', (await api('POST', 'Folio/PostPayment', payC(1_000)))?.data?.resultCode, 'ROOM_STATE');

  scenario('5. Hoá đơn nháp từ bill');
  const draft = await post('chuẩn bị hoá đơn từ bill đơn A', 'EInvoice/PrepareDraft', { bills: [{ reservationId: a.id, folioReservationRoomId: a.roomId, page: 1 }], linesMerged: false, roomNightsGrouped: false });
  equal('bill đủ điều kiện, không có mục phải xử lý', [...draft.issues, ...draft.bills.flatMap((x) => x.issues)].map((x) => `${x.code}: ${x.message}`), []);
  equal('tổng hoá đơn bằng tổng bill', draft.totalAmount, PRICE.STD + 2 * LAUNDRY);   // lần giặt ủi thứ hai chuyển sang từ sổ quỹ chung
  equal('tiền trước thuế + thuế = tổng', draft.totalAmountBeforeTax + draft.totalTaxAmount, draft.totalAmount);

  scenario('6. Số giấy tờ của khách');
  const guests = await post('danh sách khách', 'Customer/SearchPaged', { pageIndex: 1, pageSize: 50 });
  const guest = (guests.items ?? guests).find((g) => g.fullName === 'Khách E101');
  equal('danh sách chỉ hiện 4 số cuối', guest?.identificationCard, '••••••••0101');
  equal('hồ sơ mở bằng quyền Xem hồ sơ hiện đủ số', (await get('mở hồ sơ khách', `Customer/GetById/${guest?.id}`)).identificationCard, '001090000101');

  scenario('7. Màn hình thật hiện đúng dữ liệu vừa ghi');
  await shows('reservation', 'dat-phong', ['E2E đơn A', 'E2E đơn B', 'E202']);
  await opens('Xem đơn', 'don-da-tra-phong', ['E2E đơn A', 'Thêm hoá đơn'], 'E2E đơn A');
  await opens('Thêm hoá đơn', 'chon-bill', [a.reference], '');
  await shows('reservation', 'dat-phong-viec-hom-nay', ['E2E đơn B']);
  // Đơn còn nợ: nút cuối dòng là «Thu tiền», mở đơn bằng cách bấm vào dòng.
  await opens('', 'don-viec-hom-nay', ['E2E đơn B', 'Hôm nay: 2 việc'], 'E2E đơn B');
  await opens('Hôm nay: 2 việc', 'viec-hom-nay', ['Chưa ghi tiền đêm', 'P.E202', 'hai báo lưu trú', '08:00', '1 khách', 'Khai báo'], '');
  await opens('Ghi tiền phòng', 'hop-tien-phong', ['Tiền phòng', 'E202'], '');
  await opens('Ghi tiền phòng', 'hoi-lai-ghi-tien-phong', ['Ghi tiền phòng?', '1.200.000'], '');
  check('ghi tiền phòng xong: hộp đơn tự nạp lại, nhãn còn một việc', (await click('Ghi tiền phòng')) && (await look('mat-dialog-container', 'da-ghi-tien-phong', ['E2E đơn B', 'Hôm nay: 1 việc'])).includes('Hôm nay: 1 việc'));
  equal('và máy chủ cũng chỉ còn khai báo lưu trú', await today(b), [[10, null]]);
  await shows(`declaration?keyword=${b.reference}`, 'khai-bao-theo-don', ['Khách E201', 'E202']);
  await declare('đơn B', b);
  await shows('reservation', 'dat-phong-da-khai-bao', ['E2E đơn B']);
  await opens('', 'don-da-xong-viec', ['E2E đơn B', 'Hôm nay: đã xong'], 'E2E đơn B');
  await shows('reservation', 'dat-phong-don-da-huy', ['E2E cùng lúc 1']);
  await opens('', 'don-da-huy-con-du', ['E2E cùng lúc 1', 'Hôm nay: 1 việc'], 'E2E cùng lúc 1');
  await opens('Hôm nay: 1 việc', 'viec-con-du', ['Đã trả hoặc huỷ phòng, khách còn thừa tiền', 'khách thừa 150.000', 'hoàn tác để mở lại sổ'], '');
  await opens('Hoàn tác', 'hoan-tac-huy', ['Hoàn tác Huỷ phòng', 'Lý do hoàn tác'], '');
  await post('hoàn tác huỷ phòng đơn C', 'Reservation/UndoCancel', cmd({ reservationRoomId: c.roomId, expectedStatus: STATUS.Cancel, expectedDate: D2, reason: 'Khách quay lại' }));
  equal('hoàn tác xong: đơn C lại chờ xếp phòng', await today(c), [[4, null]]);
  await shows('folio', 'folio', ['E2E đơn B']);
  // Folio mở sẵn đúng nơi còn nợ (R-08-01-5, A-258): trang 1 của Folio phòng đã cân, khoản nợ nằm ở trang 2.
  const dueRow = (await get('giao dịch Folio phòng của đơn B', `Folio/SearchTransactions?ReservationId=${b.id}&FolioKey=${b.roomId}&PageIndex=1&PageSize=50`)).rows.find((x) => x.total === LAUNDRY);
  await post('chuyển một khoản giặt ủi của đơn B sang trang 2', 'Folio/MoveTransaction', cmd({ reservationId: b.id, transactionIds: [dueRow.id], mode: 'page', targetPage: 2, targetFolioKey: null, expectedFolioKey: b.roomId, expectedPage: 1, note: null, expectedDate: at(D2) }));
  await post('thu hết trang 1 của đơn B', 'Folio/PostPayment', { ...pay(b, (await bill(b.id, b.roomId)).balance, 0, 'TT_CHUYEN_KHOAN'), expectedDate: at(D2), paymentRef: 'E2E-B' });
  await shows('folio', 'folio-danh-sach-7', ['E2E đơn B']);
  await opens('', 'folio-mo-dung-trang-con-no', ['P.E202 › Folio 2 › Trang 2', `Trang 2 · Còn nợ ${LAUNDRY.toLocaleString('vi-VN')}`], 'E2E đơn B');
  await shows('shift', 'ca', ['1.200.000']);
  await shows('night-audit', 'dong-ngay', []);
}
