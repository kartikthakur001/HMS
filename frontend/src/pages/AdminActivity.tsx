import { useCallback } from 'react'
import { listActivity } from '../api/activity'
import { listUsers } from '../api/client'
import { describeAction, describeActor, parseUtc } from '../admin/activity'
import { useAuth } from '../auth/useAuth'
import { Empty, Loaded, PageHead } from '../shared/ui'
import { useLoad } from '../shared/useLoad'

export function AdminActivity() {
  const { session } = useAuth()
  const token = session?.token ?? ''
  const load = useCallback(async () => {
    const [entries, users] = await Promise.all([listActivity(token), listUsers(token)])
    const names = new Map(users.map((user) => [user.id.toLowerCase(), user.name]))
    const nameOf = (id: string) => names.get(id.toLowerCase()) ?? 'a removed user'
    return entries.map((entry) => ({
      id: entry.id,
      when: parseUtc(entry.atUtc).toLocaleString(undefined, { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' }),
      who: describeActor(entry, nameOf),
      what: describeAction(entry, nameOf),
    }))
  }, [token])
  const { state } = useLoad(load, 'Could not load the activity log')

  return (
    <section className="page">
      <PageHead title="Activity log" />
      <p className="muted">Changes you made, directly or while acting as someone. The latest 200.</p>
      <Loaded state={state}>
        {(rows) =>
          rows.length === 0 ? (
            <Empty title="Nothing logged yet." />
          ) : (
            <div className="table-wrap">
              <table className="table table-cards">
                <thead>
                  <tr>
                    <th scope="col">When</th>
                    <th scope="col">Who</th>
                    <th scope="col">What happened</th>
                  </tr>
                </thead>
                <tbody>
                  {rows.map((row) => (
                    <tr key={row.id}>
                      <td className="cell-primary">{row.when}</td>
                      <td data-label="Who">{row.who}</td>
                      <td data-label="What">{row.what}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
        }
      </Loaded>
    </section>
  )
}
