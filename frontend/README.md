# HMS frontend

React + TypeScript + Vite. One login for patients, doctors and admins; the role in the JWT decides which screens load.

## Run locally

1. Set up and start the API as in the [root README](../README.md#running-locally) (listens on http://localhost:5293).
2. In this folder: `npm install`, then `npm run dev`, and open the URL Vite prints.

`npm run dev` forwards `/Auth`, `/Patients`, `/Doctors`, `/Appointments` and `/hubs` to the API, so no CORS setup is needed. Point it elsewhere with `HMS_API_URL` (see `.env.example`).

## What is here

- **Login** against `POST /Auth/ValidateUserAsync`, then a redirect to `/patient`, `/doctor` or `/admin` by the token's `role` claim.
- **Patient sign-up** (`/signup`, linked from the login page) posts to `POST /Auth/SignUpPatientAsync`, which creates the patient record and a Patient login together and returns a token, so the new patient lands on `/patient` signed in. Doctors don't sign up; the admin adds them.
- **Route guards** (`src/routes/RequireRole.tsx`) keep each role on its own screens. The API enforces the same rules; the guards are only for the user experience.
- **Admin: Users and roles** lists users (`GET /Auth/UsersAsync`), disables and re-enables logins, and starts impersonation (`POST /Auth/{id}/ImpersonateAsync`). While impersonating, a banner shows the time left and an End session button that returns to the admin's own token.
- **Set password** (`/set-password`) is where an invited doctor's email link lands.
- **Forgot password** (`/forgot-password`, linked from the login page) asks for a reset link, which lands on `/reset-password`.
- **Change password** (`/patient/password`, `/doctor/password`) keeps this session and ends the others. Any page signs out when the API answers 401 to its token.
- **Patient** screens: Home, Book appointment, My appointments, My profile.
- **Doctor** screens: Today, My patients (with each patient's record), My schedule.
- **Admin** screens: Overview, Doctors, Patients, Appointments, Activity log, Users and roles.
- **Admin: Doctors** adds a doctor record, emails the doctor an invite (`POST /Auth/InviteDoctorAsync`), resends it, sets the hospital location, and removes or reactivates the login after a confirmation. The deletion date shown assumes `VITE_ACCOUNT_GRACE_DAYS` matches the API's `AccountRemoval:GraceDays` (both default to 10).
- **Live notices** for patients and doctors arrive over SignalR (`/hubs/notifications`).

The token is kept in `sessionStorage`: it survives a reload but not a closed tab.

## Tests

`npm test` runs `tests/` with Node's built-in test runner (Node 22.6 or later, no extra packages). CI runs it after lint and build.
