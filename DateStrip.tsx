import { Text, Tooltip } from '@mantine/core'
import type { Day } from '../lib/api'
import { dayName, dayNumber, monthName, longDate } from '../lib/format'

/** The next 14 days (Riyadh calendar), with what is still free on each one. */
export function DateStrip({ days, today, value, onChange }: { days: Day[]; today: string; value: string | null; onChange: (date: string) => void }) {
  return (
    <div style={{ display: 'grid', gridTemplateColumns: `repeat(${days.length}, minmax(0, 1fr))`, gap: 6 }}>
      {days.map((d) => {
        const active = d.date === value
        const status = !d.isWorkingDay ? { text: 'إجازة', color: 'gray.5' } : d.freeSlots === 0 ? { text: 'مكتمل', color: 'red.6' } : { text: `${d.freeSlots} متاح`, color: 'teal.7' }
        return (
          <Tooltip key={d.date} label={`${longDate(d.date)} — ${d.isWorkingDay ? `متاح ${d.freeSlots} من ${d.totalSlots}` : 'الطبيب لا يعمل في هذا اليوم'}`}>
            <button type="button" className="day" data-active={active} data-today={d.date === today} disabled={!d.isWorkingDay} onClick={() => onChange(d.date)}>
              <Text size="11px" fw={700} opacity={0.85} lh={1.3}>{d.date === today ? 'اليوم' : dayName(d.date)}</Text>
              <Text fw={800} fz={20} lh={1.15}>{dayNumber(d.date)}</Text>
              <Text size="10px" opacity={0.7} lh={1.3}>{monthName(d.date)}</Text>
              <Text size="10px" fw={700} mt={3} lh={1.2} c={active ? 'white' : status.color}>{status.text}</Text>
            </button>
          </Tooltip>
        )
      })}
    </div>
  )
}
