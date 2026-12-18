import { useEffect, useState } from 'react'
import { Alert, Avatar, Badge, Button, Divider, Group, Stack, Text, TextInput, ThemeIcon } from '@mantine/core'
import { useMutation } from '@tanstack/react-query'
import { IconAlertTriangle, IconCalendarEvent, IconCheck, IconClock, IconDeviceMobile, IconInfoCircle, IconPlus, IconUser } from '@tabler/icons-react'
import { api, ApiError, type Clinic, type Confirmation, type Doctor } from '../lib/api'
import { initials, longDate, minutesText, money, normalizeMobile, time12Text } from '../lib/format'

type Props = {
  clinic: Clinic | null; doctor: Doctor | null; date: string | null; time: string | null; slotMinutes: number
  onBooked: () => void; onSlotLost: () => void; onReset: () => void
}

function Row({ icon, label, value }: { icon: React.ReactNode; label: string; value: React.ReactNode }) {
  return (
    <Group justify="space-between" wrap="nowrap" gap="sm">
      <Group gap={8} wrap="nowrap">{icon}<Text size="sm" c="dimmed">{label}</Text></Group>
      <Text component="div" size="sm" fw={700} ta="end">{value}</Text>
    </Group>
  )
}

/** Side panel: summary of the chosen slot, the patient's name + Saudi mobile, then the confirmation card. */
export function BookingPanel({ clinic, doctor, date, time, slotMinutes, onBooked, onSlotLost, onReset }: Props) {
  const [name, setName] = useState('')
  const [mobile, setMobile] = useState('')
  const [touched, setTouched] = useState(false)
  const [done, setDone] = useState<Confirmation | null>(null)

  const book = useMutation({
    mutationFn: api.book,
    onSuccess: (r) => { setDone(r); onBooked() },
    onError: (e) => { if (e instanceof ApiError && e.status === 409 && e.fields.time) onSlotLost() },
  })

  // Picking another slot starts a fresh booking: drop the old confirmation / error.
  useEffect(() => {
    if (!time) return
    if (done) { setDone(null); setName(''); setMobile(''); setTouched(false) }
    book.reset()
  }, [time, doctor?.id, date])

  const nameError = name.trim().length < 3 ? 'اكتب اسم المريض (3 أحرف على الأقل)' : null
  const mobileError = !mobile.trim() ? 'اكتب رقم الجوال' : normalizeMobile(mobile) ? null : 'رقم الجوال غير صحيح، اكتبه بصيغة 05xxxxxxxx'
  const ready = !!(doctor && date && time)

  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    setTouched(true)
    if (!ready || nameError || mobileError) return
    book.mutate({ doctorId: doctor.id, date, time, patientName: name.trim(), mobile: normalizeMobile(mobile)! })
  }

  const again = () => { setDone(null); setName(''); setMobile(''); setTouched(false); book.reset(); onReset() }

  if (done) {
    return (
      <Stack gap="md">
        <div className="success-hero">
          <Stack gap={6} style={{ position: 'relative', zIndex: 1 }}>
            <ThemeIcon size={48} radius="xl" color="white" variant="white"><IconCheck size={28} color="var(--mantine-color-teal-7)" /></ThemeIcon>
            <Text fw={800} size="xl" mt={4}>تم تأكيد الحجز</Text>
            <Text size="sm" opacity={0.85}>رقم الحجز</Text>
            <Text fw={800} fz={28} lh={1} className="ltr" style={{ letterSpacing: 1 }}>{done.number}</Text>
          </Stack>
        </div>
        <Stack gap={10} px={4}>
          <Row icon={<IconUser size={16} />} label="المريض" value={done.patientName} />
          <Row icon={<IconDeviceMobile size={16} />} label="الجوال" value={<span className="ltr">{done.mobile}</span>} />
          <Divider />
          <Row icon={<IconCalendarEvent size={16} />} label="الطبيب" value={done.doctorName} />
          <Row icon={<IconCalendarEvent size={16} />} label="العيادة" value={done.clinicName} />
          <Row icon={<IconCalendarEvent size={16} />} label="اليوم" value={longDate(done.date)} />
          <Row icon={<IconClock size={16} />} label="الوقت" value={`${time12Text(done.time)} – ${time12Text(done.endTime)}`} />
          <Row icon={<IconInfoCircle size={16} />} label="رسوم الكشف" value={money(done.fee)} />
        </Stack>
        <Text size="xs" c="dimmed">يُرجى الحضور قبل الموعد بـ 10 دقائق مع إثبات الهوية.</Text>
        <Button size="md" variant="light" leftSection={<IconPlus size={18} />} onClick={again}>حجز موعد آخر</Button>
      </Stack>
    )
  }

  return (
    <form onSubmit={submit} noValidate>
      <Stack gap="md">
        <Group gap={12} wrap="nowrap">
          <Avatar size={48} radius={16} variant={doctor ? 'gradient' : 'light'} color="gray" gradient={{ from: clinic?.color ?? 'teal', to: 'cyan.7', deg: 135 }}>
            {doctor ? <Text fw={800} c="white">{initials(doctor.name)}</Text> : <IconUser size={22} />}
          </Avatar>
          <div style={{ minWidth: 0 }}>
            <Text fw={800} truncate>{doctor?.name ?? 'لم يتم اختيار طبيب'}</Text>
            <Text size="sm" c="dimmed" truncate>{clinic?.name ?? 'اختر العيادة والطبيب'}</Text>
          </div>
        </Group>

        <div style={{ background: '#f8fafc', borderRadius: 16, padding: '12px 14px', border: '1px solid #eef2f7' }}>
          <Stack gap={8}>
            <Row icon={<IconCalendarEvent size={16} />} label="اليوم" value={date ? longDate(date) : '—'} />
            <Row icon={<IconClock size={16} />} label="الوقت" value={time ? <Badge size="lg" variant="filled">{time12Text(time)}</Badge> : <Text size="sm" c="dimmed">اختر وقتًا من الجدول</Text>} />
            <Row icon={<IconInfoCircle size={16} />} label="مدة الكشف · الرسوم" value={doctor ? `${minutesText(slotMinutes || doctor.slotMinutes)} · ${money(doctor.fee)}` : '—'} />
          </Stack>
        </div>

        <TextInput label="اسم المريض" placeholder="الاسم كما في الهوية" leftSection={<IconUser size={17} />} size="md"
          value={name} onChange={(e) => setName(e.currentTarget.value)} maxLength={80}
          error={touched && nameError} />
        <TextInput label="رقم الجوال" placeholder="05xxxxxxxx" leftSection={<IconDeviceMobile size={17} />} size="md" dir="ltr" inputMode="tel"
          value={mobile} onChange={(e) => setMobile(e.currentTarget.value)} maxLength={16}
          description="يُسمح بحجز قادم واحد مع نفس الطبيب لكل رقم"
          error={touched && mobileError} />

        {book.error && (
          <Alert color={book.error instanceof ApiError && book.error.status === 409 ? 'orange' : 'red'} radius="lg" icon={<IconAlertTriangle />}>
            <Text size="sm">{book.error.message}</Text>
          </Alert>
        )}

        <Button type="submit" size="lg" disabled={!ready} loading={book.isPending} leftSection={<IconCheck size={20} />}
          variant="gradient" gradient={{ from: 'teal', to: 'cyan.7', deg: 135 }}>
          {ready ? `تأكيد الحجز · ${time12Text(time)}` : 'اختر وقتًا للمتابعة'}
        </Button>
      </Stack>
    </form>
  )
}
