import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { useCallback, useEffect, useState } from 'react'
import { BASE_URL } from '../api/client'
import type { Session } from '../auth/session'

// Mirrors Common/Notifications/NotificationsHub.cs (UserNotification, Path, ClientMethod).
export interface UserNotification {
  id: string
  kind: string
  title: string
  message: string
  appointmentId: string | null
  occurredAtUtc: string
}

const HUB_PATH = '/hubs/notifications'
const CLIENT_METHOD = 'notification'
const MAX_SHOWN = 5

// Connects while the session acts for a patient or doctor record; the server routes notices by those ids,
// so an admin's own session has nothing to receive and doesn't connect.
export function useLiveNotifications(session: Session | null) {
  const [notifications, setNotifications] = useState<UserNotification[]>([])
  const token = session?.token
  const hasRecord = Boolean(session?.patientId ?? session?.doctorId)

  useEffect(() => {
    if (!token || !hasRecord) return

    const connection = new HubConnectionBuilder()
      .withUrl(`${BASE_URL}${HUB_PATH}`, {
        accessTokenFactory: () => token,
        // Tokens travel in a header or query string, never cookies, and the API's CORS policy allows no credentials.
        withCredentials: false,
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connection.on(CLIENT_METHOD, (notification: UserNotification) => {
      // Delivery is at least once: the same event can arrive twice, so drop a repeat id.
      setNotifications((current) =>
        current.some((n) => n.id === notification.id) ? current : [notification, ...current].slice(0, MAX_SHOWN),
      )
    })

    let stopped = false
    connection.start().catch((error: unknown) => {
      // Live notices are a nicety: the pages still show the current status, so a failed connection only logs.
      if (!stopped) console.warn('Live notifications unavailable', error)
    })

    return () => {
      stopped = true
      if (connection.state !== HubConnectionState.Disconnected) void connection.stop()
    }
  }, [token, hasRecord])

  const dismiss = useCallback((id: string) => {
    setNotifications((current) => current.filter((n) => n.id !== id))
  }, [])

  return { notifications, dismiss }
}
