import type { UserNotification } from './useLiveNotifications'

export function Toasts({ notifications, onDismiss }: Readonly<{ notifications: UserNotification[]; onDismiss: (id: string) => void }>) {
  if (notifications.length === 0) return null
  return (
    <div className="toasts" role="status" aria-live="polite">
      {notifications.map((n) => (
        <div key={n.id} className="toast">
          <div>
            <strong>{n.title}</strong>
            <p>{n.message}</p>
          </div>
          <button type="button" className="toast-close" aria-label="Dismiss" onClick={() => onDismiss(n.id)}>
            ×
          </button>
        </div>
      ))}
    </div>
  )
}
