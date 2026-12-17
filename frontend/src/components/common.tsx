import { ReactNode } from 'react'
import { Alert, Button, Center, Loader, Stack, Text, ThemeIcon } from '@mantine/core'
import { IconAlertTriangle, IconInbox, IconRefresh } from '@tabler/icons-react'

export function Loading({ py = 40 }: { py?: number }) {
  return <Center py={py}><Loader color="teal" type="dots" size="lg" /></Center>
}

export function Empty({ text, hint, icon }: { text: string; hint?: string; icon?: ReactNode }) {
  return (
    <Center py={34}>
      <Stack align="center" gap={6}>
        <ThemeIcon size={56} radius="xl" variant="light" color="gray">{icon ?? <IconInbox size={30} />}</ThemeIcon>
        <Text fw={700}>{text}</Text>
        {hint && <Text c="dimmed" size="sm">{hint}</Text>}
      </Stack>
    </Center>
  )
}

export function LoadError({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  return (
    <Alert color="red" variant="light" radius="lg" icon={<IconAlertTriangle />} title="تعذّر تحميل البيانات">
      <Stack gap={8} align="flex-start">
        <Text size="sm">{error instanceof Error ? error.message : 'حدث خطأ غير متوقع'}</Text>
        <Button size="xs" variant="white" color="red" leftSection={<IconRefresh size={14} />} onClick={onRetry}>إعادة المحاولة</Button>
      </Stack>
    </Alert>
  )
}

export function Step({ no, title, right, children }: { no: number; title: string; right?: ReactNode; children: ReactNode }) {
  return (
    <section className="soft-card" style={{ borderRadius: 24, padding: '16px 18px' }}>
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 12, marginBottom: 12, flexWrap: 'wrap' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <span className="step-no">{no}</span>
          <Text fw={800}>{title}</Text>
        </div>
        {right}
      </div>
      {children}
    </section>
  )
}
