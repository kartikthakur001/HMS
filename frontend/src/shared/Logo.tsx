/** The HMS stethoscope mark. public/favicon.svg is the only copy of the artwork. */
export function Logo({ label = '' }: Readonly<{ label?: string }>) {
  // An empty label marks the image as decorative, for places where "HMS" is already written beside it.
  return <img className="logo" src="/favicon.svg" alt={label} width={28} height={28} />
}
