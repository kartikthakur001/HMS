# HMS frontend

React + TypeScript + Vite. One login for patients, doctors and admins; the role in the JWT decides which screens load.

## Run locally

1. Start the API: `dotnet run --project HMS/HMS/Src/Services/Mono --launch-profile http` (listens on http://localhost:5293).
2. In this folder: `npm install`, then `npm run dev`, and open the URL Vite prints.

`npm run dev` forwards `/Auth`, `/Patients`, `/Doctors` and `/Appointments` to the API, so no CORS setup is needed. Point it elsewhere with `HMS_API_URL` (see `.env.example`).

## What is here

- **Login** against `POST /Auth/ValidateUserAsync`, then a redirect to `/patient`, `/doctor` or `/admin` by the token's `role` claim.
- **Patient sign-up** (`/signup`, linked from the login page) posts to `POST /Auth/SignUpPatientAsync`, which creates the patient record and a Patient login together and returns a token, so the new patient lands on `/patient` signed in. Doctors don't sign up; the admin adds them.
- **Route guards** (`src/routes/RequireRole.tsx`) keep each role on its own screens. The API enforces the same rules; the guards are only for the user experience.
- **Admin: Users and roles** lists users (`GET /Auth/UsersAsync`) and starts impersonation (`POST /Auth/{id}/ImpersonateAsync`). While impersonating, a banner shows the time left and an End session button that returns to the admin's own token.
- **Admin: Doctors** lists every doctor with the status of the login linked to it (Active, Removed with its deletion date, No login yet, Deleted). Add doctor creates the record (`POST /Doctors/CreateDoctorRecordAsync`) and, optionally, a login: `POST /Auth/RegistorUserAsync` then `PUT /Auth/{id}/RoleAsync` to make it that doctor's. Remove and Reactivate (`POST /Auth/{id}/DisableAsync` and `EnableAsync`) ask for confirmation first. The deletion date assumes `VITE_ACCOUNT_GRACE_DAYS` matches the API's `AccountRemoval:GraceDays` (both default to 10).
- **Other screens** are placeholders from the approved mockups, each naming the API it will use.

The token is kept in `sessionStorage`: it survives a reload but not a closed tab.

## Tests

`npm test` runs `tests/` with Node's built-in test runner (Node 22.6 or later, no extra packages). CI runs it after lint and build.
