import type { UserNotification } from './useLiveNotifications'

export function Toasts({ notifications, onDismiss }: Readonly<{ notifications: UserNotification[]; onDismiss: (id: string) => void }>) {
  if (notifications.length === 0) return null
  return (
    // <output> may only hold phrasing content, so the parts of a toast are spans.
    <output className="toasts" aria-live="polite">
      {notifications.map((n) => (
        <span key={n.id} className="toast">
          <span>
            <strong>{n.title}</strong>
            <span className="toast-message">{n.message}</span>
          </span>
          <button type="button" className="toast-close" aria-label="Dismiss" onClick={() => onDismiss(n.id)}>
            ×
          </button>
        </span>
      ))}
    </output>
  )
}
