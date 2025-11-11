/**
 * Google Apps Script cho Trang Vân Tay Plumeria.
 * Bao gồm: setupPlumeria, refreshRoomChoicesFromApple, doPost, onSubmit.
 */

const CONFIG = {
  houseName: 'Plumeria',
  appleSheet: 'apple',
  appointmentsSheet: 'QLTN_Fingerprint_Appointments',
  adminEmail: 'admin@example.com', // cập nhật email admin nhận thông báo
  n8nWebhook: '' // thêm URL webhook nếu muốn đẩy sang n8n
};

const SCRIPT_PROP = PropertiesService.getScriptProperties();
const FORM_ID_KEY = 'PLUMERIA_FINGERPRINT_FORM_ID';

const FIELD_TITLES = {
  fullName: 'Họ và tên',
  email: 'Email',
  phone: 'Số điện thoại',
  room: 'Phòng',
  date: 'Ngày hẹn',
  slot: 'Khung giờ',
  note: 'Ghi chú'
};

const SLOT_METADATA = [
  { label: 'Sáng (06:00–09:00)', start: '06:00', end: '09:00' },
  { label: 'Sáng muộn (09:00–12:00)', start: '09:00', end: '12:00' },
  { label: 'Trưa/Chiều sớm (12:00–15:00)', start: '12:00', end: '15:00' },
  { label: 'Chiều (15:00–18:00)', start: '15:00', end: '18:00' }
];

function setupPlumeria() {
  const ss = SpreadsheetApp.getActiveSpreadsheet();
  ensureAppointmentsSheet(ss);

  let formId = SCRIPT_PROP.getProperty(FORM_ID_KEY);
  let form;

  if (!formId) {
    form = FormApp.create('Đăng ký lấy vân tay - Plumeria');
    formId = form.getId();
    SCRIPT_PROP.setProperty(FORM_ID_KEY, formId);
  } else {
    form = FormApp.openById(formId);
  }

  form.setIsQuiz(false);

  const items = form.getItems();
  const existingTitles = items.map(item => item.getTitle());

  if (existingTitles.indexOf(FIELD_TITLES.fullName) === -1) {
    form.addTextItem().setTitle(FIELD_TITLES.fullName).setRequired(true);
  }
  if (existingTitles.indexOf(FIELD_TITLES.email) === -1) {
    form.addTextItem().setTitle(FIELD_TITLES.email).setRequired(true).setValidation(
      FormApp.createTextValidation()
        .requireTextIsEmail()
        .build()
    );
  }
  if (existingTitles.indexOf(FIELD_TITLES.phone) === -1) {
    form.addTextItem().setTitle(FIELD_TITLES.phone).setRequired(true);
  }
  if (existingTitles.indexOf(FIELD_TITLES.room) === -1) {
    form.addListItem().setTitle(FIELD_TITLES.room).setRequired(true);
  }
  if (existingTitles.indexOf(FIELD_TITLES.date) === -1) {
    form.addDateItem().setTitle(FIELD_TITLES.date).setRequired(true);
  }
  if (existingTitles.indexOf(FIELD_TITLES.slot) === -1) {
    const slotItem = form.addMultipleChoiceItem().setTitle(FIELD_TITLES.slot).setRequired(true);
    slotItem.setChoiceValues(SLOT_METADATA.map(slot => slot.label));
  }
  if (existingTitles.indexOf(FIELD_TITLES.note) === -1) {
    form.addParagraphTextItem().setTitle(FIELD_TITLES.note);
  }

  form.setDestination(FormApp.DestinationType.SPREADSHEET, ss.getId());

  refreshRoomChoicesFromApple();
}

function refreshRoomChoicesFromApple() {
  const ss = SpreadsheetApp.getActiveSpreadsheet();
  const appleSheet = ss.getSheetByName(CONFIG.appleSheet);
  if (!appleSheet) {
    throw new Error('Không tìm thấy tab apple trong Spreadsheet.');
  }

  const range = appleSheet.getDataRange().getValues();
  const rooms = [];
  range.slice(1).forEach(row => {
    const room = (row[0] || '').toString().trim();
    if (room && rooms.indexOf(room) === -1) {
      rooms.push(room);
    }
  });

  rooms.sort();

  const form = getFingerprintForm();
  const roomItem = getItemByTitle(form, FIELD_TITLES.room).asListItem();
  const choices = rooms.length > 0 ? rooms : ['(Chưa có dữ liệu phòng)'];
  roomItem.setChoiceValues(choices);
}

function doPost(e) {
  try {
    const payload = JSON.parse(e.postData.contents || '{}');
    validatePayload(payload);

    const form = getFingerprintForm();
    const response = form.createResponse();

    response.withItemResponse(
      getItemByTitle(form, FIELD_TITLES.fullName)
        .asTextItem()
        .createResponse(payload.fullName)
    );
    response.withItemResponse(
      getItemByTitle(form, FIELD_TITLES.email)
        .asTextItem()
        .createResponse(payload.email)
    );
    response.withItemResponse(
      getItemByTitle(form, FIELD_TITLES.phone)
        .asTextItem()
        .createResponse(payload.phone || '')
    );
    response.withItemResponse(
      getItemByTitle(form, FIELD_TITLES.room)
        .asListItem()
        .createResponse(payload.room)
    );

    const prefillUrl = response.toPrefilledUrl();
    sendInviteEmail(payload, prefillUrl);

    return ContentService
      .createTextOutput(JSON.stringify({ ok: true, prefillUrl: prefillUrl }))
      .setMimeType(ContentService.MimeType.JSON);
  } catch (error) {
    return ContentService
      .createTextOutput(JSON.stringify({ ok: false, error: error.message }))
      .setMimeType(ContentService.MimeType.JSON);
  }
}

function onSubmit(e) {
  const values = e.namedValues || {};
  const room = getFirstValue(values[FIELD_TITLES.room]);
  const slotLabel = getFirstValue(values[FIELD_TITLES.slot]);
  const dateRaw = getFirstValue(values[FIELD_TITLES.date]);
  const fullName = getFirstValue(values[FIELD_TITLES.fullName]);
  const email = getFirstValue(values[FIELD_TITLES.email]);
  const phone = getFirstValue(values[FIELD_TITLES.phone]);
  const note = getFirstValue(values[FIELD_TITLES.note]);

  const slotMeta = SLOT_METADATA.find(slot => slot.label === slotLabel) || { start: '', end: '' };
  const appointmentDate = dateRaw ? new Date(dateRaw) : null;

  const sheet = getAppointmentsSheet();
  const timestamp = new Date();

  const hasConflict = detectConflict(sheet, room, appointmentDate, slotLabel);
  const status = hasConflict ? 'CONFLICT' : 'Pending';

  sheet.appendRow([
    timestamp,
    CONFIG.houseName,
    room,
    slotLabel,
    slotMeta.start,
    slotMeta.end,
    appointmentDate,
    fullName,
    email,
    phone,
    note,
    status,
    '',
    hasConflict ? 'Trùng lịch' : ''
  ]);

  sendConfirmationEmail({
    fullName: fullName,
    email: email,
    room: room,
    slot: slotLabel,
    date: appointmentDate,
    status: status
  });

  if (hasConflict && CONFIG.adminEmail) {
    GmailApp.sendEmail(
      CONFIG.adminEmail,
      '[QLTN] Lịch lấy vân tay bị trùng',
      `Phòng ${room} đã đăng ký trùng khung giờ ${slotLabel} ngày ${formatDate(appointmentDate)}.`
    );
  }

  if (CONFIG.n8nWebhook) {
    postToN8n({
      house: CONFIG.houseName,
      room: room,
      date: appointmentDate ? appointmentDate.toISOString() : '',
      slotLabel: slotLabel,
      start: slotMeta.start,
      end: slotMeta.end,
      fullName: fullName,
      email: email,
      phone: phone,
      note: note,
      status: status,
      timestamp: timestamp.toISOString()
    });
  }
}

function sendInviteEmail(payload, prefillUrl) {
  const subject = `[Plumeria] Mời đăng ký lịch lấy vân tay - Phòng ${payload.room}`;
  const body = [
    `Xin chào ${payload.fullName || 'anh/chị'},`,
    '',
    'Vui lòng chọn lịch lấy vân tay tại Plumeria theo đường dẫn sau:',
    prefillUrl,
    '',
    'Khung giờ có sẵn: 06-09, 09-12, 12-15, 15-18.',
    '',
    'Trân trọng,',
    'QLTN - Plumeria'
  ].join('\n');

  GmailApp.sendEmail(payload.email, subject, body);
}

function sendConfirmationEmail(payload) {
  if (!payload.email) {
    return;
  }

  const subject = `[Plumeria] Xác nhận lịch lấy vân tay - ${payload.room}`;
  const body = [
    `Xin chào ${payload.fullName || 'anh/chị'},`,
    '',
    'Hệ thống đã ghi nhận lịch lấy vân tay của bạn:',
    `- Phòng: ${payload.room}`,
    `- Thời gian: ${payload.slot} ngày ${formatDate(payload.date)}`,
    `- Trạng thái: ${payload.status}`,
    '',
    'Nếu cần đổi lịch, vui lòng phản hồi email này.',
    '',
    'Trân trọng,',
    'QLTN - Plumeria'
  ].join('\n');

  GmailApp.sendEmail(payload.email, subject, body);
}

function postToN8n(payload) {
  try {
    UrlFetchApp.fetch(CONFIG.n8nWebhook, {
      method: 'post',
      contentType: 'application/json',
      payload: JSON.stringify(payload),
      muteHttpExceptions: true
    });
  } catch (error) {
    console.error('Không thể gửi n8n webhook', error);
  }
}

function detectConflict(sheet, room, date, slotLabel) {
  if (!room || !date || !slotLabel) {
    return false;
  }

  const rows = sheet.getDataRange().getValues();
  return rows.some(function(row, index) {
    if (index === 0) {
      return false;
    }
    const rowRoom = row[2];
    const rowSlot = row[3];
    const rowDate = row[6];

    if (!rowRoom || !rowDate) {
      return false;
    }

    return rowRoom === room &&
      rowSlot === slotLabel &&
      formatDate(rowDate) === formatDate(date);
  });
}

function ensureAppointmentsSheet(ss) {
  let sheet = ss.getSheetByName(CONFIG.appointmentsSheet);
  if (!sheet) {
    sheet = ss.insertSheet(CONFIG.appointmentsSheet);
    sheet.appendRow([
      'timestamp',
      'house',
      'room',
      'slotLabel',
      'slotStart',
      'slotEnd',
      'date',
      'fullName',
      'email',
      'phone',
      'note',
      'status',
      'adminRemark',
      'conflictWith'
    ]);
  }
  return sheet;
}

function getAppointmentsSheet() {
  const ss = SpreadsheetApp.getActiveSpreadsheet();
  return ensureAppointmentsSheet(ss);
}

function getFingerprintForm() {
  const formId = SCRIPT_PROP.getProperty(FORM_ID_KEY);
  if (!formId) {
    throw new Error('Chưa cấu hình FORM_ID (chạy setupPlumeria trước).');
  }

  return FormApp.openById(formId);
}

function getItemByTitle(form, title) {
  const items = form.getItems();
  for (var i = 0; i < items.length; i++) {
    if (items[i].getTitle() === title) {
      return items[i];
    }
  }
  throw new Error('Không tìm thấy câu hỏi: ' + title);
}

function validatePayload(payload) {
  const required = ['room', 'fullName', 'email'];
  required.forEach(function(key) {
    if (!payload[key]) {
      throw new Error('Thiếu trường ' + key);
    }
  });
}

function getFirstValue(value) {
  if (!value) {
    return '';
  }
  return Array.isArray(value) ? value[0] : value;
}

function formatDate(date) {
  if (!date) {
    return '';
  }
  return Utilities.formatDate(new Date(date), Session.getScriptTimeZone(), 'dd/MM/yyyy');
}
