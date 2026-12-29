import type { Role } from '../auth/session'

export interface NavItem {
  to: string
  label: string
}

export const NAV_BY_ROLE: Record<Role, NavItem[]> = {
  Patient: [
    { to: '/patient', label: 'Home' },
    { to: '/patient/book', label: 'Book appointment' },
    { to: '/patient/appointments', label: 'My appointments' },
    { to: '/patient/profile', label: 'My profile' },
    { to: '/patient/password', label: 'Change password' },
  ],
  Doctor: [
    { to: '/doctor', label: 'Today' },
    { to: '/doctor/patients', label: 'My patients' },
    { to: '/doctor/schedule', label: 'My schedule' },
    { to: '/doctor/password', label: 'Change password' },
  ],
  Admin: [
    { to: '/admin', label: 'Overview' },
    { to: '/admin/doctors', label: 'Doctors' },
    { to: '/admin/patients', label: 'Patients' },
    { to: '/admin/appointments', label: 'Appointments' },
    { to: '/admin/activity', label: 'Activity log' },
    { to: '/admin/users', label: 'Users and roles' },
  ],
}
