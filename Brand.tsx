/** The product's logo mark: white cross on the teal gradient with the gold dot. */
export function LogoMark({ size = 38 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 512 512" aria-hidden="true">
      <defs>
        <linearGradient id="shifa-g" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0" stopColor="#14b8a6" />
          <stop offset="1" stopColor="#0b5e7a" />
        </linearGradient>
      </defs>
      <rect width="512" height="512" rx="120" fill="url(#shifa-g)" />
      <path d="M216 112h80v104h104v80H296v104h-80V296H112v-80h104z" fill="#fff" />
      <circle cx="380" cy="380" r="46" fill="#fbbf24" />
    </svg>
  )
}
