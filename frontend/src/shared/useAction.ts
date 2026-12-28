import { useState } from 'react'
import { messageOf } from './useLoad'

// One change at a time: tracks the busy flag, the success notice and the error, then refreshes the screen's data.
export function useAction(reload: () => Promise<void>) {
  const [busy, setBusy] = useState(false)
  const [notice, setNotice] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  const run = async (work: () => Promise<string>): Promise<boolean> => {
    if (busy) return false
    setBusy(true)
    setNotice(null)
    setError(null)
    let succeeded = false
    try {
      setNotice(await work())
      succeeded = true
    } catch (err) {
      setError(messageOf(err, 'Something went wrong. Try again.'))
    }
    try {
      await reload()
    } catch (err) {
      setError(messageOf(err, 'Could not refresh the page'))
    }
    setBusy(false)
    return succeeded
  }

  const clear = () => {
    setNotice(null)
    setError(null)
  }

  return { busy, notice, error, run, clear }
}
