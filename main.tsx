import React from 'react'
import ReactDOM from 'react-dom/client'
import { DirectionProvider, MantineProvider, createTheme } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import '@fontsource/cairo/400.css'
import '@fontsource/cairo/600.css'
import '@fontsource/cairo/700.css'
import '@fontsource/cairo/800.css'
import '@mantine/core/styles.css'
import './styles.css'
import { BookingPage } from './BookingPage'

// Same theme as the full product: teal primary, Cairo, generous radii.
const theme = createTheme({
  primaryColor: 'teal',
  fontFamily: 'Cairo, system-ui, sans-serif',
  headings: { fontFamily: 'Cairo, system-ui, sans-serif', fontWeight: '800' },
  defaultRadius: 'lg',
  components: {
    Button: { defaultProps: { radius: 'xl' } },
    Card: { defaultProps: { radius: 'xl', padding: 'lg' } },
    Paper: { defaultProps: { radius: 'xl' } },
    TextInput: { defaultProps: { radius: 'md' } },
    Badge: { defaultProps: { radius: 'md', variant: 'light' } },
    Tooltip: { defaultProps: { withArrow: true, multiline: true, maw: 260, radius: 'md' } },
  },
})

const queryClient = new QueryClient({ defaultOptions: { queries: { refetchOnWindowFocus: false, retry: 1 } } })

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <DirectionProvider initialDirection="rtl">
      <MantineProvider theme={theme} defaultColorScheme="light">
        <QueryClientProvider client={queryClient}>
          <BookingPage />
        </QueryClientProvider>
      </MantineProvider>
    </DirectionProvider>
  </React.StrictMode>,
)
