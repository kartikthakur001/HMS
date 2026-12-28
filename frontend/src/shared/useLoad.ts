import { useCallback, useEffect, useState } from 'react'

export type LoadState<T> = { kind: 'loading' } | { kind: 'error'; message: string } | { kind: 'ready'; data: T }

export function messageOf(err: unknown, fallback: string): string {
  return err instanceof Error && err.message ? err.message : fallback
}

// Loads once per `load` function, so callers wrap it in useCallback. `reload` reads again without
// flashing the loading state.
export function useLoad<T>(load: () => Promise<T>, fallback: string) {
  const [state, setState] = useState<LoadState<T>>({ kind: 'loading' })

  useEffect(() => {
    let cancelled = false
    load()
      .then((data) => !cancelled && setState({ kind: 'ready', data }))
      .catch((err: unknown) => !cancelled && setState({ kind: 'error', message: messageOf(err, fallback) }))
    return () => {
      cancelled = true
    }
  }, [load, fallback])

  const reload = useCallback(async () => {
    setState({ kind: 'ready', data: await load() })
  }, [load])

  return { state, reload }
}
