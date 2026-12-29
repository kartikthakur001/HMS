import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { AuthProvider } from './auth/AuthContext'
import { useAuth } from './auth/useAuth'
import { HOME_BY_ROLE } from './auth/session'
import { AppShell } from './layout/AppShell'
import { AdminActivity } from './pages/AdminActivity'
import { AdminAppointments } from './pages/AdminAppointments'
import { AdminDoctors } from './pages/AdminDoctors'
import { AdminOverview } from './pages/AdminOverview'
import { AdminPatients } from './pages/AdminPatients'
import { AdminUsers } from './pages/AdminUsers'
import { BookAppointment } from './pages/BookAppointment'
import { ChangePassword } from './pages/ChangePassword'
import { DoctorPatients } from './pages/DoctorPatients'
import { DoctorSchedule } from './pages/DoctorSchedule'
import { DoctorToday } from './pages/DoctorToday'
import { ForgotPassword } from './pages/ForgotPassword'
import { Login } from './pages/Login'
import { MyAppointments } from './pages/MyAppointments'
import { MyProfile } from './pages/MyProfile'
import { PatientHome } from './pages/PatientHome'
import { PatientRecordPage } from './pages/PatientRecordPage'
import { SetPassword } from './pages/SetPassword'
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
          <Route path="/set-password" element={<SetPassword link="invite" />} />
          <Route path="/reset-password" element={<SetPassword link="reset" />} />
          <Route path="/forgot-password" element={<ForgotPassword />} />

          <Route element={<RequireRole role="Patient" />}>
            <Route path="/patient" element={<AppShell />}>
              <Route index element={<PatientHome />} />
              <Route path="book" element={<BookAppointment />} />
              <Route path="appointments" element={<MyAppointments />} />
              <Route path="profile" element={<MyProfile />} />
              <Route path="password" element={<ChangePassword />} />
            </Route>
          </Route>

          <Route element={<RequireRole role="Doctor" />}>
            <Route path="/doctor" element={<AppShell />}>
              <Route index element={<DoctorToday />} />
              <Route path="patients" element={<DoctorPatients />} />
              <Route path="patients/:patientId" element={<PatientRecordPage />} />
              <Route path="schedule" element={<DoctorSchedule />} />
              <Route path="password" element={<ChangePassword />} />
            </Route>
          </Route>

          <Route element={<RequireRole role="Admin" />}>
            <Route path="/admin" element={<AppShell />}>
              <Route index element={<AdminOverview />} />
              <Route path="doctors" element={<AdminDoctors />} />
              <Route path="patients" element={<AdminPatients />} />
              <Route path="appointments" element={<AdminAppointments />} />
              <Route path="activity" element={<AdminActivity />} />
              <Route path="users" element={<AdminUsers />} />
            </Route>
          </Route>

          <Route path="*" element={<RootRedirect />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  )
}
