import type { ReactNode } from 'react'
import type { LoadState } from './useLoad'

export function PageHead({ title, notice, children }: Readonly<{ title: string; notice?: string | null; children?: ReactNode }>) {
  return (
    <div className="page-head">
      <h1>{title}</h1>
      {notice && <output className="notice">{notice}</output>}
      {children}
    </div>
  )
}

export function ErrorText({ message }: Readonly<{ message: string | null }>) {
  if (!message) return null
  return (
    <p className="error" role="alert">
      {message}
    </p>
  )
}

// Shows the loading or error line, and the children only once the data is there.
export function Loaded<T>({ state, children }: Readonly<{ state: LoadState<T>; children: (data: T) => ReactNode }>) {
  if (state.kind === 'loading') return <p className="muted">Loading…</p>
  if (state.kind === 'error') return <ErrorText message={state.message} />
  return children(state.data)
}

export function Empty({ title, hint }: Readonly<{ title: string; hint?: string }>) {
  return (
    <div className="card">
      <p>{title}</p>
      {hint && <p className="muted">{hint}</p>}
    </div>
  )
}

export function Confirm({
  question,
  detail,
  confirmLabel,
  busy,
  onConfirm,
  onCancel,
}: Readonly<{ question: string; detail: string; confirmLabel: string; busy: boolean; onConfirm: () => void; onCancel: () => void }>) {
  return (
    <div className="confirm confirm-danger" role="alertdialog" aria-label="Confirm change">
      <span>
        <strong>{question}</strong> {detail}
      </span>
      <div className="confirm-actions">
        <button type="button" className="btn btn-outline" onClick={onCancel} disabled={busy}>
          Keep as is
        </button>
        <button type="button" className="btn btn-danger" onClick={onConfirm} disabled={busy}>
          {confirmLabel}
        </button>
      </div>
    </div>
  )
}
