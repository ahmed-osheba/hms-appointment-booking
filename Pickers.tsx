import { Avatar, Badge, Group, SimpleGrid, Stack, Text, ThemeIcon } from '@mantine/core'
import { IconBabyCarriage, IconCalendarTime, IconCash, IconDental, IconHeartbeat, IconHourglassHigh, IconStethoscope } from '@tabler/icons-react'
import type { Clinic, Doctor } from '../lib/api'
import { initials, minutesText, money, time12Text, weekdayNames, shortDate } from '../lib/format'

const ICONS: Record<string, typeof IconHeartbeat> = { heartbeat: IconHeartbeat, baby: IconBabyCarriage, dental: IconDental }

const doctorsCount = (n: number) => (n === 1 ? 'طبيب واحد' : n === 2 ? 'طبيبان' : `${n} أطباء`)

export function ClinicPicker({ clinics, value, onChange }: { clinics: Clinic[]; value: string | null; onChange: (id: string) => void }) {
  return (
    <Group gap={10} wrap="nowrap">
      {clinics.map((c) => {
        const Icon = ICONS[c.icon] ?? IconStethoscope
        return (
          <button key={c.id} type="button" className="pick" data-active={c.id === value} onClick={() => onChange(c.id)}
            style={{ padding: '8px 14px 8px 18px', width: 'auto' }}>
            <Group gap={10} wrap="nowrap">
              <ThemeIcon size={38} radius={13} variant={c.id === value ? 'gradient' : 'light'} color={c.color}
                gradient={{ from: c.color, to: `${c.color}.4`, deg: 135 }}>
                <Icon size={22} />
              </ThemeIcon>
              <div>
                <Text fw={800} size="sm" lh={1.2}>{c.name}</Text>
                <Text size="xs" c="dimmed" lh={1.2}>{doctorsCount(c.doctors.length)}</Text>
              </div>
            </Group>
          </button>
        )
      })}
    </Group>
  )
}

function nextLabel(d: Doctor, today: string) {
  if (!d.nextAvailable) return null
  const { date, time } = d.nextAvailable
  const day = date === today ? 'اليوم' : shortDate(date)
  return `${day} · ${time12Text(time)}`
}

export function DoctorPicker({ doctors, color, today, value, onChange }:
  { doctors: Doctor[]; color: string; today: string; value: string | null; onChange: (d: Doctor) => void }) {
  return (
    <SimpleGrid cols={{ base: 1, sm: 2 }} spacing={12}>
      {doctors.map((d) => {
        const next = nextLabel(d, today)
        return (
          <button key={d.id} type="button" className="pick" data-active={d.id === value} onClick={() => onChange(d)} style={{ padding: 14 }}>
            <Group gap={14} wrap="nowrap" align="flex-start">
              <Avatar size={58} radius={20} variant="gradient" gradient={{ from: color, to: 'cyan.7', deg: 135 }}>
                <Text fw={800} size="lg" c="white">{initials(d.name)}</Text>
              </Avatar>
              <Stack gap={4} style={{ flex: 1, minWidth: 0 }}>
                <Group gap={6} wrap="nowrap" justify="space-between">
                  <Text fw={800} truncate>{d.name}</Text>
                  <Badge color={color} size="sm" style={{ flexShrink: 0 }}>{d.title}</Badge>
                </Group>
                <Text size="sm" c="dimmed" truncate>{d.specialty}</Text>
                <Group gap={12} mt={2} wrap="nowrap">
                  <Group gap={4} wrap="nowrap"><IconCash size={15} color="var(--mantine-color-teal-7)" /><Text size="xs" fw={700}>{money(d.fee)}</Text></Group>
                  <Group gap={4} wrap="nowrap"><IconHourglassHigh size={15} color="var(--mantine-color-gray-6)" /><Text size="xs">{minutesText(d.slotMinutes)}</Text></Group>
                  <Group gap={4} wrap="nowrap" style={{ minWidth: 0 }}>
                    <IconCalendarTime size={15} color="var(--mantine-color-gray-6)" />
                    <Text size="xs" truncate>{weekdayNames(d.workDays)}</Text>
                  </Group>
                </Group>
                <Badge mt={4} size="md" variant={next ? 'light' : 'outline'} color={next ? 'teal' : 'gray'} style={{ alignSelf: 'flex-start' }}>
                  {next ? `أقرب موعد متاح: ${next}` : 'لا توجد مواعيد متاحة خلال 14 يومًا'}
                </Badge>
              </Stack>
            </Group>
          </button>
        )
      })}
    </SimpleGrid>
  )
}
