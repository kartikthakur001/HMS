import { useEffect, useState } from 'react'
import { getPatient } from '../api/records'
import type { Coordinates } from '../shared/geo'
import type { PatientOrigin } from './booking'

type Position = { kind: 'asking' } | { kind: 'unavailable' } | { kind: 'found'; coordinates: Coordinates }

export interface PatientOriginState {
  // True while the browser is waiting for the patient to answer its location prompt.
  asking: boolean
  origin: PatientOrigin
}

// Asks the browser for the patient's position when a hospital has map coordinates to compare it with.
// If that is refused, fails or is pointless, falls back to the address saved in their profile.
// The position is used in this page only and is never sent anywhere.
export function usePatientOrigin(
  ready: boolean,
  canUsePosition: boolean,
  patientId: string | null | undefined,
  token: string,
): PatientOriginState {
  const askPosition = ready && canUsePosition && 'geolocation' in navigator
  const [position, setPosition] = useState<Position>({ kind: 'asking' })
  const [address, setAddress] = useState('')

  useEffect(() => {
    if (!askPosition) return
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => setPosition({ kind: 'found', coordinates: { latitude: coords.latitude, longitude: coords.longitude } }),
      () => setPosition({ kind: 'unavailable' }),
      { timeout: 10_000, maximumAge: 5 * 60_000 },
    )
  }, [askPosition])

  const useAddress = ready && (!askPosition || position.kind === 'unavailable')

  useEffect(() => {
    if (!useAddress || !patientId) return
    let cancelled = false
    getPatient(patientId, token)
      .then((record) => !cancelled && setAddress(record.address?.trim() ?? ''))
      // Ordering is a nicety: if the profile can't be read, the list simply stays ordered by name.
      .catch(() => undefined)
    return () => {
      cancelled = true
    }
  }, [useAddress, patientId, token])

  if (askPosition && position.kind === 'found') return { asking: false, origin: { kind: 'position', coordinates: position.coordinates } }
  if (askPosition && position.kind === 'asking') return { asking: true, origin: null }
  return { asking: false, origin: useAddress && address ? { kind: 'address', address } : null }
}
