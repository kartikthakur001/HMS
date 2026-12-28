export interface Coordinates {
  latitude: number
  longitude: number
}

const EARTH_RADIUS_KM = 6371

// Straight-line (great-circle) distance, not road distance.
export function distanceKm(from: Coordinates, to: Coordinates): number {
  const radians = (degrees: number) => (degrees * Math.PI) / 180
  const latitude = radians(to.latitude - from.latitude)
  const longitude = radians(to.longitude - from.longitude)
  const a =
    Math.sin(latitude / 2) ** 2 +
    Math.cos(radians(from.latitude)) * Math.cos(radians(to.latitude)) * Math.sin(longitude / 2) ** 2
  return 2 * EARTH_RADIUS_KM * Math.asin(Math.sqrt(a))
}

export function hospitalLocation(doctor: { hospitalLatitude?: number | null; hospitalLongitude?: number | null }): Coordinates | null {
  const { hospitalLatitude: latitude, hospitalLongitude: longitude } = doctor
  return latitude == null || longitude == null ? null : { latitude, longitude }
}

export function formatDistance(km: number): string {
  if (km < 1) return 'under 1 km away'
  return `${km < 10 ? km.toFixed(1) : Math.round(km)} km away`
}

// Reads the "latitude, longitude" text that map sites copy. Returns null if it isn't a valid pair.
export function parseCoordinates(text: string): Coordinates | null {
  const parts = text.split(',').map((part) => part.trim())
  if (parts.length !== 2 || parts.some((part) => part === '')) return null
  const [latitude, longitude] = parts.map(Number)
  const inRange = Math.abs(latitude) <= 90 && Math.abs(longitude) <= 180
  return inRange ? { latitude, longitude } : null
}

export interface HospitalAddress {
  hospitalCity?: string | null
  hospitalPinCode?: string | null
}

export type AddressMatch = 'pin' | 'pin-area' | 'city'

// A rough stand-in for distance when the patient's position is unknown: the same PIN code, then the same
// PIN area (first three digits), then the hospital's city named in the address. null means no match.
export function matchAddress(address: string, hospital: HospitalAddress): AddressMatch | null {
  const pin = /(?<!\d)\d{3}\s?\d{3}(?!\d)/.exec(address)?.[0].replace(/\s/, '')
  if (pin && hospital.hospitalPinCode) {
    if (pin === hospital.hospitalPinCode) return 'pin'
    if (pin.slice(0, 3) === hospital.hospitalPinCode.slice(0, 3)) return 'pin-area'
  }
  const words = (text: string) => ` ${text.toLowerCase().split(/[^\p{L}\p{N}]+/u).filter(Boolean).join(' ')} `
  const city = hospital.hospitalCity ? words(hospital.hospitalCity) : ''
  return city.trim() && words(address).includes(city) ? 'city' : null
}
