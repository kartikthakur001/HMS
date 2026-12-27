import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { AuthProvider } from './auth/AuthContext'
import { useAuth } from './auth/useAuth'
import { HOME_BY_ROLE } from './auth/session'
import { AppShell } from './layout/AppShell'
import { AdminUsers } from './pages/AdminUsers'
import { Login } from './pages/Login'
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
              <Route index element={<Placeholder title="Home" summary="Your next appointment, a shortcut to booking and your latest prescription." api="GET /Appointments/GetAllAppointmentsAsync (your own), GET /Patients/{id}/GetPatientDataByIdAsync" />} />
              <Route path="book" element={<Placeholder title="Book an appointment" summary="Pick a doctor, a free slot from their schedule, and a reason for the visit." api="GET /Doctors/GetAllDoctorsAsync, POST /Appointments/FixAppointmentAsync" />} />
              <Route path="appointments" element={<Placeholder title="My appointments" summary="Upcoming and past appointments with their status, and cancel for booked ones." api="GET /Appointments/GetAllAppointmentsAsync, POST /Appointments/{id}/CancelAsync (notifies the doctor live)" />} />
              <Route path="profile" element={<Placeholder title="My profile" summary="Your details, allergies, blood type, latest medical record and prescription." api="GET /Patients/{id}/GetPatientDataByIdAsync, PUT /Patients/UpdatePatientRegistrationAsync" />} />
            </Route>
          </Route>

          <Route element={<RequireRole role="Doctor" />}>
            <Route path="/doctor" element={<AppShell />}>
              <Route index element={<Placeholder title="Today" summary="Today's appointments with status, a link to each patient's record, and cancel for booked ones." api="GET /Appointments/GetAllAppointmentsAsync, PUT /Appointments/UpdateAppointmentAsync, POST /Appointments/{id}/CancelAsync (notifies the patient live)" />} />
              <Route path="patients" element={<Placeholder title="My patients" summary="Patients you care for, each opening their record to add a medical record or prescription." api="GET /Patients/GetAllPatientsDataAsync, PUT /Patients/AddMedicalRecordAsync, PUT /Patients/AddPrescriptionAsync" />} />
              <Route path="schedule" element={<Placeholder title="My schedule" summary="Your slots, which are booked, and add, edit or remove free ones." api="POST /Doctors/AddSchedulesAsync, PUT /Doctors/UpdateSchedulesAsync, DELETE /Doctors/DeleteScheduleAsync" />} />
            </Route>
          </Route>

          <Route element={<RequireRole role="Admin" />}>
            <Route path="/admin" element={<AppShell />}>
              <Route index element={<Placeholder title="Overview" summary="Counts of doctors, patients and today's appointments, and the deletion grace period from app config." api="The three GetAll endpoints" />} />
              <Route path="doctors" element={<Placeholder title="Doctors" summary="All doctors with status. Add a doctor, or remove one (disabled first, deleted after the grace period)." api="GET /Doctors/GetAllDoctorsAsync, POST /Doctors/CreateDoctorRecordAsync, POST /Auth/{id}/DisableAsync, POST /Auth/{id}/EnableAsync" />} />
              <Route path="patients" element={<Placeholder title="Patients" summary="All patients with status, with remove and reactivate." api="GET /Patients/GetAllPatientsDataAsync, POST /Auth/{id}/DisableAsync, POST /Auth/{id}/EnableAsync" />} />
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
