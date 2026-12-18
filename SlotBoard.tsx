import { Badge, Group, SimpleGrid, Stack, Text, ThemeIcon, Tooltip } from '@mantine/core'
import { IconLock, IconLockOpen, IconMoon, IconSun } from '@tabler/icons-react'
import type { DaySlots, Period, SlotView } from '../lib/api'
import { freeSlotsText, minutesText, time12, time12Text } from '../lib/format'

export function Legend() {
  const items: [string, React.CSSProperties][] = [
    ['متاح', { background: '#f0fdfa', borderColor: '#5eead4' }],
    ['اختيارك', { background: 'linear-gradient(135deg,#14b8a6,#0e7490)', borderColor: 'transparent' }],
    ['محجوز', { background: 'var(--mantine-color-gray-1)', borderColor: 'var(--mantine-color-gray-3)' }],
    ['أُغلق الحجز', { background: 'repeating-linear-gradient(-45deg,#fff7ed,#fff7ed 3px,#ffedd5 3px,#ffedd5 6px)', borderColor: '#fdba74' }],
    ['فات وقته', { background: 'white', borderColor: 'var(--mantine-color-gray-4)', borderStyle: 'dashed' }],
  ]
  return (
    <Group gap={14}>
      {items.map(([label, style]) => (
        <Group key={label} gap={6} wrap="nowrap"><span className="legend-dot" style={style} /><Text size="xs" c="dimmed" fw={600}>{label}</Text></Group>
      ))}
    </Group>
  )
}

function why(slot: SlotView, period: Period, cutoff: number) {
  switch (slot.state) {
    case 'Booked': return 'هذا الموعد محجوز'
    case 'Past': return 'انتهى وقت هذا الموعد'
    case 'Closed': return `أُغلق الحجز الذاتي لهذه الفترة الساعة ${time12Text(period.selfBookingClosesAt)}، أي قبل نهايتها بـ ${minutesText(cutoff)}. يمكن الحجز من مكتب الاستقبال.`
    default: return null
  }
}

function PeriodBlock({ period, cutoff, selected, onSelect }: { period: Period; cutoff: number; selected: string | null; onSelect: (t: string) => void }) {
  const morning = Number(period.start.slice(0, 2)) < 12
  const free = period.slots.filter((s) => s.state === 'Free').length
  return (
    <Stack gap={10}>
      <Group justify="space-between" wrap="nowrap">
        <Group gap={10} wrap="nowrap">
          <ThemeIcon size={34} radius={12} variant="light" color={morning ? 'yellow' : 'indigo'}>
            {morning ? <IconSun size={20} /> : <IconMoon size={19} />}
          </ThemeIcon>
          <div>
            <Text fw={800} size="sm" lh={1.2}>{morning ? 'الفترة الصباحية' : 'الفترة المسائية'}</Text>
            <Text size="xs" c="dimmed" lh={1.2}>{time12Text(period.start)} – {time12Text(period.end)}</Text>
          </div>
        </Group>
        <Group gap={6} wrap="nowrap">
          <Badge color={free ? 'teal' : 'gray'} variant={free ? 'light' : 'outline'}>{freeSlotsText(free)}</Badge>
          {period.isClosedForSelfBooking ? (
            <Tooltip label={`الحجز الذاتي يُغلق قبل نهاية الفترة بـ ${minutesText(cutoff)}. الاستقبال يقدر يحجز بعد هذا الوقت.`}>
              <Badge color="orange" leftSection={<IconLock size={12} />}>أُغلق الحجز {time12Text(period.selfBookingClosesAt)}</Badge>
            </Tooltip>
          ) : (
            <Tooltip label={`آخر وقت للحجز الذاتي في هذه الفترة، قبل نهايتها بـ ${minutesText(cutoff)}`}>
              <Badge color="gray" leftSection={<IconLockOpen size={12} />}>يُغلق الحجز {time12Text(period.selfBookingClosesAt)}</Badge>
            </Tooltip>
          )}
        </Group>
      </Group>
      <SimpleGrid cols={{ base: 4, sm: 6, md: 8, lg: 12 }} spacing={7} verticalSpacing={7}>
        {period.slots.map((s) => {
          const t = time12(s.time)
          const isSel = s.time === selected && s.state === 'Free'
          const reason = why(s, period, cutoff)
          const button = (
            <button type="button" className={`slot ${s.state.toLowerCase()} ${isSel ? 'selected' : ''}`}
              disabled={s.state !== 'Free'} aria-pressed={isSel} aria-label={`${t.time} ${t.period}${reason ? ` — ${reason}` : ''}`}
              onClick={() => onSelect(s.time)}>
              {s.state === 'Closed' && <IconLock size={11} style={{ position: 'absolute', top: 4, insetInlineStart: 5, opacity: 0.7 }} />}
              <span className="ltr">{t.time}</span><small>{t.period}</small>
            </button>
          )
          // Disabled buttons don't fire mouse events, so the tooltip sits on a wrapper.
          return reason ? <Tooltip key={s.time} label={reason}><div>{button}</div></Tooltip> : <div key={s.time}>{button}</div>
        })}
      </SimpleGrid>
    </Stack>
  )
}

export function SlotBoard({ day, selected, onSelect }: { day: DaySlots; selected: string | null; onSelect: (t: string) => void }) {
  return (
    <Stack gap={18}>
      {day.periods.map((p) => <PeriodBlock key={p.start} period={p} cutoff={day.cutoffMinutes} selected={selected} onSelect={onSelect} />)}
    </Stack>
  )
}
