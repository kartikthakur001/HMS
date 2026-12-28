import type { ReactNode } from 'react'
import type { Appointment } from '../api/appointments'
import { formatDateTime } from './format'
import { StatusPill } from './StatusPill'

export interface Column {
  label: string
  value: (appointment: Appointment) => ReactNode
}

// One row per appointment: when, the screen's own columns, the status and whatever actions it offers.
export function AppointmentTable({
  appointments,
  columns,
  actions,
}: Readonly<{ appointments: Appointment[]; columns: Column[]; actions?: (appointment: Appointment) => ReactNode }>) {
  return (
    <div className="table-wrap">
      <table className="table table-cards">
        <thead>
          <tr>
            <th scope="col">When</th>
            {columns.map((column) => (
              <th key={column.label} scope="col">
                {column.label}
              </th>
            ))}
            <th scope="col">Status</th>
            {actions && (
              <th scope="col">
                <span className="sr-only">Actions</span>
              </th>
            )}
          </tr>
        </thead>
        <tbody>
          {appointments.map((appointment) => (
            <tr key={appointment.appointmentID}>
              <td className="cell-primary">
                <span className="strong">{formatDateTime(appointment.appointmentDateTime)}</span>
              </td>
              {columns.map((column) => (
                <td key={column.label} data-label={column.label}>
                  {column.value(appointment)}
                </td>
              ))}
              <td data-label="Status">
                <StatusPill status={appointment.status} />
              </td>
              {actions && (
                <td className="cell-actions">
                  <div className="row-actions">{actions(appointment)}</div>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
