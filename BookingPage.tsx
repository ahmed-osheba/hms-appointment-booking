import { useEffect, useMemo, useState } from 'react'
import { Badge, Group, Stack, Text, ThemeIcon, Title } from '@mantine/core'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { IconCalendarOff, IconCalendarPlus, IconRefresh, IconUserSearch } from '@tabler/icons-react'
import { api, type Doctor } from './lib/api'
import { longDate, time12Text } from './lib/format'
import { Header } from './components/Header'
import { ClinicPicker, DoctorPicker } from './components/Pickers'
import { DateStrip } from './components/DateStrip'
import { Legend, SlotBoard } from './components/SlotBoard'
import { BookingPanel } from './components/BookingPanel'
import { Empty, LoadError, Loading, Step } from './components/common'

/** «حجز موعد» — clinic → doctor → day → time slot → patient details → confirmation. */
export function BookingPage() {
  const qc = useQueryClient()
  const [clinicId, setClinicId] = useState<string | null>(null)
  const [doctorId, setDoctorId] = useState<string | null>(null)
  const [date, setDate] = useState<string | null>(null)
  const [time, setTime] = useState<string | null>(null)

  const lookups = useQuery({ queryKey: ['lookups'], queryFn: api.lookups })
  const clinic = useMemo(() => lookups.data?.clinics.find((c) => c.id === clinicId) ?? null, [lookups.data, clinicId])
  const doctor = clinic?.doctors.find((d) => d.id === doctorId) ?? null
  const today = lookups.data?.today ?? ''

  const days = useQuery({ queryKey: ['days', doctorId], queryFn: () => api.days(doctorId!), enabled: !!doctorId })
  const slots = useQuery({
    queryKey: ['slots', doctorId, date],
    queryFn: () => api.slots(doctorId!, date!),
    enabled: !!doctorId && !!date,
    refetchInterval: 60_000, // past and closed slots change with the clock
  })

  const pickDoctor = (d: Doctor) => {
    setDoctorId(d.id)
    setDate(d.nextAvailable?.date ?? today)   // jump straight to the first day that has room
    setTime(null)
  }

  // Open on the first clinic and its first doctor so the screen is never blank.
  useEffect(() => {
    const first = lookups.data?.clinics[0]
    if (first && !clinicId) {
      setClinicId(first.id)
      if (first.doctors[0]) pickDoctor(first.doctors[0])
    }
  }, [lookups.data])

  // A selected slot that is no longer free (refetch, someone else booked it) is dropped.
  useEffect(() => {
    if (time && slots.data && !slots.data.periods.some((p) => p.slots.some((s) => s.time === time && s.state === 'Free'))) setTime(null)
  }, [slots.data, time])

  const refreshAvailability = () => {
    qc.invalidateQueries({ queryKey: ['slots', doctorId] })
    qc.invalidateQueries({ queryKey: ['days', doctorId] })
    qc.invalidateQueries({ queryKey: ['lookups'] })
  }

  return (
    <div className="page-bg">
      <Header asOf={slots.data?.asOf} />
      <main style={{ maxWidth: 1440, margin: '0 auto', padding: '20px 28px 40px' }}>
        <Group justify="space-between" mb={18} wrap="wrap" gap="md">
          <Group gap="sm" wrap="nowrap">
            <ThemeIcon size={48} radius="xl" variant="gradient" gradient={{ from: 'teal', to: 'cyan', deg: 135 }}>
              <IconCalendarPlus size={26} />
            </ThemeIcon>
            <div>
              <Title order={2} fz={26} lh={1.2}>حجز موعد</Title>
              <Text c="dimmed" size="sm">اختر العيادة ثم الطبيب واليوم والوقت المناسب</Text>
            </div>
          </Group>
          {lookups.data && (
            <ClinicPicker clinics={lookups.data.clinics} value={clinicId}
              onChange={(id) => {
                setClinicId(id)
                const first = lookups.data.clinics.find((c) => c.id === id)?.doctors[0]
                if (first) pickDoctor(first); else { setDoctorId(null); setDate(null); setTime(null) }
              }} />
          )}
        </Group>

        {lookups.isPending ? <Loading py={120} /> : lookups.isError ? <LoadError error={lookups.error} onRetry={() => lookups.refetch()} /> : (
          <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) 370px', gap: 18, alignItems: 'start' }}>
            <Stack gap={14}>
              <Step no={1} title="الطبيب" right={clinic && <Badge color={clinic.color} size="lg">{clinic.name}</Badge>}>
                {clinic && clinic.doctors.length > 0
                  ? <DoctorPicker doctors={clinic.doctors} color={clinic.color} today={today} value={doctorId} onChange={pickDoctor} />
                  : <Empty text="لا يوجد أطباء في هذه العيادة" icon={<IconUserSearch size={30} />} />}
              </Step>

              <Step no={2} title="اليوم" right={date && <Text size="sm" c="dimmed" fw={600}>{longDate(date)}</Text>}>
                {!doctorId ? <Empty text="اختر الطبيب أولًا" />
                  : days.isPending ? <Loading py={24} />
                  : days.isError ? <LoadError error={days.error} onRetry={() => days.refetch()} />
                  : <DateStrip days={days.data} today={today} value={date} onChange={(d) => { setDate(d); setTime(null) }} />}
              </Step>

              <Step no={3} title="الوقت" right={<Legend />}>
                {!doctorId || !date ? <Empty text="اختر الطبيب واليوم لعرض المواعيد" />
                  : slots.isPending ? <Loading py={48} />
                  : slots.isError ? <LoadError error={slots.error} onRetry={() => slots.refetch()} />
                  : !slots.data.isWorkingDay ? <Empty text="الطبيب لا يعمل في هذا اليوم" hint="اختر يومًا آخر من الشريط بالأعلى" icon={<IconCalendarOff size={30} />} />
                  : (
                    <Stack gap={12}>
                      <SlotBoard day={slots.data} selected={time} onSelect={setTime} />
                      <Group gap={6} justify="flex-end">
                        <IconRefresh size={13} color="var(--mantine-color-gray-5)" />
                        <Text size="xs" c="dimmed">تتحدث المواعيد تلقائيًا كل دقيقة · آخر تحديث {time12Text(slots.data.asOf.slice(11, 16))}</Text>
                      </Group>
                    </Stack>
                  )}
              </Step>
            </Stack>

            <aside className="soft-card" style={{ borderRadius: 24, padding: 20, position: 'sticky', top: 84 }}>
              <Group gap={10} mb="md">
                <span className="step-no">4</span>
                <Text fw={800}>بيانات المريض والتأكيد</Text>
              </Group>
              <BookingPanel clinic={clinic} doctor={doctor} date={date} time={time} slotMinutes={slots.data?.slotMinutes ?? 0}
                onBooked={refreshAvailability} onSlotLost={() => { setTime(null); refreshAvailability() }}
                onReset={() => setTime(null)} />
            </aside>
          </div>
        )}
      </main>
    </div>
  )
}
