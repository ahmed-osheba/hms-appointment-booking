import { Avatar, Badge, Divider, Group, Text } from '@mantine/core'
import { IconBuildingHospital, IconClock } from '@tabler/icons-react'
import { LogoMark } from './Brand'
import { time12Text } from '../lib/format'

/** Slim product header: brand, facility, Riyadh time as last reported by the API, desk user. */
export function Header({ asOf }: { asOf?: string }) {
  return (
    <header className="app-header">
      <Group h="100%" px="xl" justify="space-between" wrap="nowrap" maw={1440} mx="auto">
        <Group gap="md" wrap="nowrap">
          <Group gap={10} wrap="nowrap">
            <LogoMark />
            <div>
              <Text fw={800} size="lg" lh={1.1}>شفاء</Text>
              <Text size="xs" c="dimmed" lh={1.2}>إدارة المنشآت الطبية</Text>
            </div>
          </Group>
          <Divider orientation="vertical" my={14} />
          <Group gap={8} wrap="nowrap">
            <IconBuildingHospital size={18} color="var(--mantine-color-teal-7)" />
            <Text fw={700} size="sm">مجمع الندى الطبي</Text>
            <Badge color="gray" variant="light" size="sm">فرع الياسمين</Badge>
          </Group>
        </Group>
        <Group gap="sm" wrap="nowrap">
          {asOf && (
            <Badge size="lg" variant="light" color="teal" leftSection={<IconClock size={14} />} title="توقيت الرياض">
              الرياض · {time12Text(asOf.slice(11, 16))}
            </Badge>
          )}
          <Group gap={8} wrap="nowrap">
            <Avatar color="teal" radius="xl" size={36}>س</Avatar>
            <div>
              <Text size="sm" fw={700} lh={1.15}>سلمى · الاستقبال</Text>
              <Text size="xs" c="dimmed" lh={1.15}>حجز المواعيد</Text>
            </div>
          </Group>
        </Group>
      </Group>
    </header>
  )
}
