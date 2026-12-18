export type SlotState = 'Free' | 'Booked' | 'Closed' | 'Past'
export type NextSlot = { date: string; time: string }
export type Doctor = {
  id: string; clinicId: string; name: string; title: string; specialty: string; fee: number; slotMinutes: number
  workDays: number[]; shifts: string[]; nextAvailable: NextSlot | null
}
export type Clinic = { id: string; name: string; icon: string; color: string; doctors: Doctor[] }
export type Lookups = { today: string; clinics: Clinic[] }
export type Day = { date: string; isWorkingDay: boolean; freeSlots: number; totalSlots: number }
export type SlotView = { time: string; end: string; state: SlotState }
export type Period = { start: string; end: string; selfBookingClosesAt: string; isClosedForSelfBooking: boolean; slots: SlotView[] }
export type DaySlots = { doctorId: string; date: string; isWorkingDay: boolean; slotMinutes: number; cutoffMinutes: number; asOf: string; periods: Period[] }
export type BookRequest = { doctorId: string; date: string; time: string; patientName: string; mobile: string }
export type Confirmation = {
  id: string; number: string; clinicName: string; doctorName: string; date: string; time: string; endTime: string
  patientName: string; mobile: string; fee: number
}

/** Error carrying the server's Arabic message (RFC 7807 problem details) and HTTP status. */
export class ApiError extends Error {
  constructor(message: string, public status: number, public fields: Record<string, string[]> = {}) { super(message) }
}

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  let res: Response
  try {
    res = await fetch(url, { ...init, headers: { 'Content-Type': 'application/json', ...init?.headers } })
  } catch {
    throw new ApiError('تعذّر الاتصال بالخادم، تأكد من تشغيله ثم حاول مرة أخرى', 0)
  }
  if (res.ok) return res.json() as Promise<T>
  const p = await res.json().catch(() => ({}))
  // Field keys come back as the C# names (Mobile) — normalise to camelCase for the form.
  const fields: Record<string, string[]> = Object.fromEntries(
    Object.entries((p.errors ?? {}) as Record<string, string[]>).map(([k, v]) => [k.charAt(0).toLowerCase() + k.slice(1), v]),
  )
  const first = Object.values(fields)[0]?.[0]
  throw new ApiError(first ?? p.title ?? 'تعذّر تنفيذ الطلب، حاول مرة أخرى', res.status, fields)
}

export const api = {
  lookups: () => request<Lookups>('/api/booking/clinics'),
  days: (doctorId: string) => request<Day[]>(`/api/booking/doctors/${doctorId}/days`),
  slots: (doctorId: string, date: string) => request<DaySlots>(`/api/booking/doctors/${doctorId}/slots?date=${date}`),
  book: (body: BookRequest) => request<Confirmation>('/api/booking/appointments', { method: 'POST', body: JSON.stringify(body) }),
}
