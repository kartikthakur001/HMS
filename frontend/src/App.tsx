import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { AuthProvider } from './auth/AuthContext'
import { useAuth } from './auth/useAuth'
import { HOME_BY_ROLE } from './auth/session'
import { AppShell } from './layout/AppShell'
import { AdminDoctors } from './pages/AdminDoctors'
import { AdminPatients } from './pages/AdminPatients'
import { AdminUsers } from './pages/AdminUsers'
import { BookAppointment } from './pages/BookAppointment'
import { DoctorSchedule } from './pages/DoctorSchedule'
import { Login } from './pages/Login'
import { MyAppointments } from './pages/MyAppointments'
import { MyProfile } from './pages/MyProfile'
import { PatientHome } from './pages/PatientHome'
import { Placeholder } from './pages/Placeholder'
import { SignUp } from './pages/SignUp'
import { RequireRole } from './routes/RequireRole'

function RootRedirect() {
  const { session } = useAuth()
  return <Navigate to={session ? HOME_BY_ROLE[session.role] : '/login'} replace />
}

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/login" element={<Login />} />
          <Route path="/signup" element={<SignUp />} />

          <Route element={<RequireRole role="Patient" />}>
            <Route path="/patient" element={<AppShell />}>
              <Route index element={<PatientHome />} />
              <Route path="book" element={<BookAppointment />} />
              <Route path="appointments" element={<MyAppointments />} />
              <Route path="profile" element={<MyProfile />} />
            </Route>
          </Route>

          <Route element={<RequireRole role="Doctor" />}>
            <Route path="/doctor" element={<AppShell />}>
              <Route index element={<Placeholder title="Today" summary="Today's appointments with status, a link to each patient's record, and cancel for booked ones." api="GET /Appointments/GetAllAppointmentsAsync, PUT /Appointments/UpdateAppointmentAsync, POST /Appointments/{id}/CancelAsync (notifies the patient live)" />} />
              <Route path="patients" element={<Placeholder title="My patients" summary="Patients you care for, each opening their record to add a medical record or prescription." api="GET /Patients/GetAllPatientsDataAsync, PUT /Patients/AddMedicalRecordAsync, PUT /Patients/AddPrescriptionAsync" />} />
              <Route path="schedule" element={<DoctorSchedule />} />
            </Route>
          </Route>

          <Route element={<RequireRole role="Admin" />}>
            <Route path="/admin" element={<AppShell />}>
              <Route index element={<Placeholder title="Overview" summary="Counts of doctors, patients and today's appointments, and the deletion grace period from app config." api="The three GetAll endpoints" />} />
              <Route path="doctors" element={<AdminDoctors />} />
              <Route path="patients" element={<AdminPatients />} />
              <Route path="appointments" element={<Placeholder title="All appointments" summary="Every appointment across doctors, view only." api="GET /Appointments/GetAllAppointmentsAsync" />} />
              <Route path="activity" element={<Placeholder title="Activity log" summary="Who did what and when, including role changes and impersonation sessions." api="Not built yet: the backend logs these, but has no endpoint to read them" />} />
              <Route path="users" element={<AdminUsers />} />
            </Route>
          </Route>

          <Route path="*" element={<RootRedirect />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  )
}
