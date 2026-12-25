// A navigable stand-in for a screen from the approved mockups. Each one names the API it will use,
// so the next PRs can fill them in one at a time.
export function Placeholder({ title, summary, api }: Readonly<{ title: string; summary: string; api: string }>) {
  return (
    <section className="page">
      <h1>{title}</h1>
      <div className="card">
        <p>{summary}</p>
        <p className="muted">Coming next. This screen is a placeholder from the approved design.</p>
      </div>
      <p className="api-note">
        <strong>API:</strong> {api}
      </p>
    </section>
  )
}
