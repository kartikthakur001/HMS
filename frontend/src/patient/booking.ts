import { specializationLabel } from '../admin/doctors.ts'
import { distanceKm, hospitalLocation, matchAddress, type AddressMatch, type Coordinates, type HospitalAddress } from '../shared/geo.ts'

export interface ListedDoctor extends HospitalAddress {
  name: string
  specialization: string
  hospitalLatitude?: number | null
  hospitalLongitude?: number | null
}

// What the order is based on: the patient's position, else their saved address, else nothing.
export type PatientOrigin = { kind: 'position'; coordinates: Coordinates } | { kind: 'address'; address: string } | null

export interface ListedEntry<T> {
  doctor: T
  distanceKm: number | null
  addressMatch: AddressMatch | null
}

export interface SpecializationGroup<T> {
  label: string
  doctors: ListedEntry<T>[]
}

const ADDRESS_RANK: Record<AddressMatch, number> = { pin: 0, 'pin-area': 1, city: 2 }

function listEntry<T extends ListedDoctor>(doctor: T, origin: PatientOrigin): ListedEntry<T> {
  const hospital = hospitalLocation(doctor)
  return {
    doctor,
    distanceKm: origin?.kind === 'position' && hospital ? distanceKm(origin.coordinates, hospital) : null,
    addressMatch: origin?.kind === 'address' ? matchAddress(origin.address, doctor) : null,
  }
}

// Lower is nearer. Doctors with nothing to compare rank after all the others.
function rank({ distanceKm, addressMatch }: ListedEntry<unknown>): number {
  if (distanceKm !== null) return distanceKm
  return addressMatch ? ADDRESS_RANK[addressMatch] : Number.MAX_VALUE
}

// Groups are alphabetical. Inside a group the nearest hospital comes first, ties by name.
export function groupBySpecialization<T extends ListedDoctor>(doctors: T[], origin: PatientOrigin): SpecializationGroup<T>[] {
  const listed = doctors.map((doctor) => listEntry(doctor, origin))
  listed.sort((a, b) => rank(a) - rank(b) || a.doctor.name.localeCompare(b.doctor.name))

  const groups = new Map<string, ListedEntry<T>[]>()
  for (const entry of listed) {
    const label = specializationLabel(entry.doctor.specialization)
    const group = groups.get(label)
    if (group) group.push(entry)
    else groups.set(label, [entry])
  }
  return [...groups]
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([label, members]) => ({ label, doctors: members }))
}
