# Hospital Management System (HMS)

A demo web app for booking and managing doctor appointments, with separate screens for patients, doctors and one admin. It is a personal project and is not meant for real patient data.

## What it does

| Who | Screens |
| --- | --- |
| Patient | Sign up, book by specialization (nearest hospital first), see and cancel appointments, edit their profile |
| Doctor | Set a password from an emailed invite, see today's and upcoming appointments, update or cancel them, view their patients, add medical records and prescriptions, manage their schedule |
| Admin | Overview, add and invite doctors, set hospital locations, remove and reactivate logins, view patients and appointments, activity log, impersonate a user |

When a patient or doctor cancels an appointment, the other party gets a live notice. There is no billing or inventory feature.

## Architecture

The API is split into four services: Authentication, Patient, Doctor and Appointment. They run together in one process (the **Mono** host, which the demo deploys) or one per process. They are separate projects, not independent services: all share one Cosmos DB database and read each other's containers.

| Layer | Used |
| --- | --- |
| API | ASP.NET Core on .NET 10, MediatR commands and queries, FluentValidation, AutoMapper, JWT bearer auth, Swagger (Development only) |
| Data | Azure Cosmos DB through EF Core; containers `Appointments`, `Doctors`, `Patients`, `Users` |
| Cache | Redis |
| Messaging | In-process event bus, or RabbitMQ when configured; cancellations go through an outbox |
| Live notices | SignalR at `/hubs/notifications` |
| Email | Gmail SMTP (MailKit) for doctor invites and password resets |
| Web app | React 19, TypeScript, Vite, in [`frontend/`](frontend/README.md) |

| Path | Contents |
| --- | --- |
| `HMS/HMS/Src/Services` | The four services and the Mono host |
| `HMS/HMS/Src/Hosts` | One host per service |
| `HMS/HMS/Src/Hosting` | Startup and request pipeline shared by all hosts |
| `HMS/HMS/Src/Common` | Authorization, events, caching and other shared code |
| `HMS/HMS/Src/Clients` | HTTP clients for calls between services |
| `HMS/HMS/Tests` | .NET tests |
| `docs/DEPLOY.md` | Free-tier demo deployment |

## Running locally

You need:

- .NET 10 SDK
- Node.js 22 (the version CI uses)
- The Azure Cosmos DB emulator on `https://localhost:8081`, with its certificate trusted
- Redis on `localhost:6379`

The database and containers are created at startup. RabbitMQ and Gmail are optional.

**1. Set the secrets.** `Jwt__Key` is an environment variable, so set it in each new terminal that runs the API; the others are stored once. There is one admin, created at startup from these values.

```bash
cd HMS/HMS/Src/Services/Mono
export Jwt__Key="$(openssl rand -base64 48)"
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "<12 to 128 characters>"
dotnet user-secrets set "Admin:Name" "Admin"   # optional
```

**2. Point the API's calls to itself at the `http` profile.** Booking and prescriptions call the API over HTTP, and the default addresses use the `https` port.

```bash
dotnet user-secrets set "ClientServiceSettings:Apis:DoctorMicroservice:BaseUrl" "http://localhost:5293/Doctors/"
dotnet user-secrets set "ClientServiceSettings:Apis:PatientMicroservice:BaseUrl" "http://localhost:5293/Patients/"
```

**3. Start the API**, from the repository root. Swagger is at http://localhost:5293/swagger.

```bash
dotnet run --project HMS/HMS/Src/Services/Mono --launch-profile http
```

**4. Start the web app**, in a second terminal, and open the URL Vite prints.

```bash
cd frontend
npm install
npm run dev
```

The JWT key must be at least 32 bytes, and the app does not start without one. It also refuses to start if the key is written in an `appsettings*.json` file. Outside Development, use environment variables (`Jwt__Key`, `Admin__Email`, `Admin__Password`). If neither admin email nor password is set, no admin is created; if only one is set, the app refuses to start.

Doctor invites and password resets also need `Gmail:Address`, `Gmail:AppPassword` and `Invites:FrontendUrl`; see [docs/DEPLOY.md](docs/DEPLOY.md#doctor-invite-and-password-reset-emails).

## Tests

```bash
dotnet test HMS/HMS/HMS.sln      # API
cd frontend && npm test          # web app
```

The workflow in `.github/workflows/build.yml` builds and tests both on every pull request and push to `main`, lints the web app, and checks that the Mono host publishes.

## Deployment

The demo runs on Cloudflare Pages (web app), Azure App Service F1 (Mono host), Cosmos DB free tier and Upstash Redis. Pushes to `main` can deploy both parts. Follow [docs/DEPLOY.md](docs/DEPLOY.md).

## Booking rules

- A doctor adds working hours. Visits start every 25 minutes inside them.
- A patient picks a 20 or 40 minute visit. A 40 minute one needs the whole time free.
- 5 minutes stay free after every visit, and a visit can't be booked less than 1 hour ahead.
- A patient can hold one booking per doctor per day. Cancelling frees the time.
- A doctor can block part of a day or all of it, and sets the price of each length. Nothing takes payment.
- Times are India time.

## Known limitations

- The sign-in, sign-up and password rate limits are kept in memory, per instance. So are password reset requests waiting to be sent: a restart loses them, and the person has to ask again.
- A live-notice connection opened before a password change stays open until the browser disconnects. It can only receive cancellation notices.
- Appointment lists load every appointment and filter afterwards, with no paging.
- Live notices cover cancellations only. With the in-process bus, an undelivered notice is lost on restart.
- Splitting the services still needs a shared database, path routing and a SignalR backplane or gateway (below).
- The free demo tier sleeps when idle and allows few live connections; see [docs/DEPLOY.md](docs/DEPLOY.md#what-to-expect-on-the-free-tiers).

## Running one service on its own

Mono runs all four services in one process and is what the demo deploys. Each service can also run alone from `HMS/HMS/Src/Hosts`:

| Host | Local port |
| --- | --- |
| `AuthenticationHost` | 5101 |
| `PatientHost` | 5102 |
| `DoctorHost` | 5103 |
| `AppointmentHost` | 5104 |

```bash
cd HMS/HMS/Src/Hosts/PatientHost
export Jwt__Key="<the same key for every host>"
dotnet run
```

Sign-in checks, authorization and the request pipeline come from `Src/Hosting`, shared with Mono. Each host serves only its own endpoints.

What standalone hosts still share, so plan for it before splitting a deployment:

- **One database and one Redis.** Hosts read and write each other's Cosmos containers directly (for example, every host checks account status in the Users container, and booking holds a time on the doctor record). Each host therefore ships all four service assemblies.
- **One JWT key.** Every host needs the same `Jwt__Key`.
- **RabbitMQ.** Outside Development, the Patient, Doctor and Appointment hosts refuse to start without `EventBus:RabbitMQ:ConnectionString`. Each consuming host has its own queue.
- **Service URLs.** The Patient and Appointment hosts need `ClientServiceSettings` to point at the other hosts.
- **Live notifications.** Patient and Doctor hosts each serve their own `/hubs/notifications`, and the frontend connects to one URL. A split deployment needs a gateway or a SignalR backplane, plus routing by path for the API itself.
- **The sign-up rate limit and CORS** are per host.

Don't run the Appointment host next to Mono against the same database: both would publish the same pending events.

## Roles and permissions

Every token carries a `role` claim: `Patient`, `Doctor` or `Admin`. Patient and Doctor logins can also carry `PatientId` or `DoctorId`, the record that login acts for. The admin sets these links.

| Action | Patient | Doctor | Admin |
| --- | --- | --- | --- |
| View doctors | Active doctors | Active doctors | All |
| View patients | Own record | Their patients (any appointment with them) | All |
| View appointments | Own | Own (appointments with them) | All |
| Book an appointment | Own record only, never with a disabled doctor | No | No |
| Change appointment status or details | No | Own | No |
| Cancel or delete an appointment | Own | Own | No |
| Edit own profile | Own patient record | Own doctor record | No |
| Create own patient record | Before being linked | No | No |
| Add medical record or prescription | No | Their patients (prescriptions in their own name) | No |
| Manage schedule | No | Own | No |
| Add a doctor record, invite a doctor, set a hospital location | No | No | Yes |
| Assign roles and link records | No | No | Yes (not their own, never Admin) |
| Disable / re-enable a login | No | No | Yes (never an admin) |
| Impersonate a user | No | No | Yes (never an admin) |

Any endpoint without its own rule still requires a signed-in user.

Every request also checks the token against the account. A token is refused once its account is disabled or deleted, or once its role, linked record or password has changed, without waiting for it to expire. The account state is cached for 30 seconds per user, and the cache entry is dropped whenever the admin changes that account or its password changes, so with one running instance the change applies on the next request. With several instances, the others notice within 30 seconds.

### Admin account

The admin comes from configuration (see Running locally). An existing account with the same email is never promoted, and the API can't grant the Admin role.

### Impersonation

`POST /Auth/{userId}/ImpersonateAsync` (admin only) returns a 15-minute token that acts as that user. It carries an extra `ImpersonatorId` claim with the admin's id. Every write made with it is logged with both ids. Set `Impersonation:AllowWrites` to `false` to make impersonation view-only.

### Disabling and removing accounts

`POST /Auth/{userId}/DisableAsync` stops a doctor or patient login from signing in, and refuses its existing tokens. `POST /Auth/{userId}/EnableAsync` undoes it. While a doctor's login is disabled, that doctor is hidden from doctor search for everyone but the admin and can't be booked. Their existing appointments are left as they are, so re-enabling restores everything. A login that stays disabled for the grace period is purged:

- The login is deleted.
- The linked patient record keeps its clinical data (gender, medical history, allergies, blood type, prescription, medical record). Its name becomes "Removed patient", and its date of birth, phone, email, address and emergency contact are cleared.
- The linked doctor record keeps its specialization and hospital affiliation. Its name becomes "Removed doctor", its licence number and contact info are cleared, and its working hours and blocked time are removed.
- Appointments keep their ids and dates, with the stored names replaced the same way. A purged doctor's appointments that are still in the future are marked `NotBooked`.

| Setting | Default | Meaning |
| --- | --- | --- |
| `AccountRemoval:GraceDays` | 10 | Days a login stays disabled before it's purged. Must be greater than 0. |
| `AccountRemoval:CheckIntervalHours` | 24 | How often the purge job runs. Must be greater than 0. |

The delete endpoints for doctors, patients and users answer 403 for everyone. Permanent removal only happens through the purge.

### Passwords

Passwords are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2 with a random salt). An older account that still holds a plain-text password gets a hash the first time its owner signs in.
A patient or doctor can change their password while signed in (`POST /Auth/ChangePasswordAsync`) or ask for a reset link by email (`POST /Auth/ForgotPasswordAsync`, then `POST /Auth/ResetPasswordAsync`). Either one ends every session of that account; changing it returns a new token, so the current session carries on.

- A reset link works once, for 1 hour. A newer link or a password change cancels it.
- Asking for a link gets the same answer whether or not the email has an account. The lookup and the email happen after the answer.
- Limits: 3 links an hour per email, 20 requests per 15 minutes per address, and 10 password change tries per 15 minutes per user.
- No link is sent to the admin (whose account comes from configuration), a disabled login, or a doctor who hasn't accepted their invite. The log says why.
- An impersonating admin can't change the user's password.

Every admin write, role change, disable, enable, purge and impersonated write is recorded in the application log.
