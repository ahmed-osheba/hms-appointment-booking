const DAYS = ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت']
const MONTHS = ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر']

/** Dates travel as yyyy-MM-dd (Riyadh calendar day); parse them without any time-zone shift. */
const parts = (iso: string) => iso.split('-').map(Number) as [number, number, number]
const weekday = (iso: string) => { const [y, m, d] = parts(iso); return new Date(Date.UTC(y, m - 1, d)).getUTCDay() }

export const dayName = (iso: string) => DAYS[weekday(iso)]
export const dayNumber = (iso: string) => parts(iso)[2]
export const monthName = (iso: string) => MONTHS[parts(iso)[1] - 1]
export const longDate = (iso: string) => `${dayName(iso)} ${dayNumber(iso)} ${monthName(iso)} ${parts(iso)[0]}`
export const shortDate = (iso: string) => `${dayName(iso)} ${dayNumber(iso)} ${monthName(iso)}`
export const weekdayNames = (days: number[]) => {
  // Show consecutive runs as a range: [0,1,2,3,4] → «الأحد – الخميس».
  const sorted = [...days].sort((a, b) => a - b)
  const consecutive = sorted.every((d, i) => i === 0 || d === sorted[i - 1] + 1)
  return consecutive && sorted.length > 2 ? `${DAYS[sorted[0]]} – ${DAYS[sorted[sorted.length - 1]]}` : sorted.map((d) => DAYS[d]).join('، ')
}

/** 24h "17:20" → { time: "5:20", period: "م" } — patients read 12-hour times. */
export function time12(hhmm: string) {
  const [h, m] = hhmm.split(':').map(Number)
  const hour = h % 12 === 0 ? 12 : h % 12
  return { time: `${hour}:${String(m).padStart(2, '0')}`, period: h < 12 ? 'ص' : 'م' }
}
export const time12Text = (hhmm: string) => { const t = time12(hhmm); return `${t.time} ${t.period}` }

export const money = (n: number) => `${n.toLocaleString('en-US')} ر.س`

export const initials = (name: string) =>
  name.replace(/^د\.\s*/, '').split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w.replace(/^ال/, '')[0]).join(' ')

/** Same rule as the API: 05xxxxxxxx, also +966 / 00966 / Arabic-Indic digits. Returns the 05 form or null. */
export function normalizeMobile(input: string): string | null {
  let d = input.replace(/[٠-٩]/g, (c) => String(c.charCodeAt(0) - 0x0660)).replace(/[\s-]/g, '')
  if (d.startsWith('+')) d = d.slice(1)
  if (d.startsWith('00')) d = d.slice(2)
  if (d.startsWith('966')) d = '0' + d.slice(3)
  else if (d.length === 9 && d.startsWith('5')) d = '0' + d
  return /^05\d{8}$/.test(d) ? d : null
}

/** Arabic counted nouns: 1 دقيقة · 2 دقيقتان · 3–10 دقائق · 11+ دقيقة. */
export const minutesText = (n: number) => (n === 1 ? 'دقيقة' : n === 2 ? 'دقيقتان' : n <= 10 ? `${n} دقائق` : `${n} دقيقة`)
export const freeSlotsText = (n: number) =>
  n === 0 ? 'لا مواعيد متاحة' : n === 1 ? 'موعد متاح' : n === 2 ? 'موعدان متاحان' : n <= 10 ? `${n} مواعيد متاحة` : `${n} موعدًا متاحًا`
