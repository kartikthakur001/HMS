Hospital Management System (HMS)

Introduction to HMS
Definition:
A Hospital Management System (HMS) is an integrated software solution designed to manage various aspects of hospital operations, including patient management, staff management, billing, and inventory control. The primary goal of an HMS is to enhance patient care, improve operational efficiency, and facilitate effective management of hospital resources.

Objectives:
Enhance Patient Care: Provide timely access to patient information and streamline processes.
Improve Operational Efficiency: Automate administrative tasks to reduce manual errors.
Ensure Compliance: Adhere to healthcare regulations and standards.
Facilitate Communication: Improve interactions between healthcare providers and patients.

Key Functions of HMS 
Patient Management: 
The HMS facilitates the registration and management of patient information, including personal details, medical history, and treatment records. This allows for quick access and retrieval of patient data, improving the overall patient experience and care quality

Appointment Scheduling: 
An essential feature of HMS is the ability to manage appointments effectively. Patients can book, modify, or cancel appointments online, which helps reduce no-show rates and optimizes doctors' schedules 

Billing and Insurance Management:
The system automates billing processes, generates invoices, and manages insurance claims. This transparency in billing enhances patient satisfaction and improves revenue cycle management for hospitals

Inventory Management: 
HMS tracks medical supplies and equipment, ensuring that resources are available when needed while minimizing waste. This component is crucial for maintaining operational efficiency  

Staff Management: 
It manages staff information including qualifications, schedules, and payroll. This helps in improving communication among staff members and enhances overall productivity

Benefits of Implementing an HMS
Enhanced Patient Care: By streamlining operations, HMS allows healthcare providers to focus more on patient care rather than administrative tasks.
Operational Efficiency: Automating routine processes reduces errors and saves time, leading to improved workflow within the hospital.
Cost Reduction: Effective management of resources can lead to significant cost savings for healthcare organizations.
Compliance and Risk Management: HMS helps ensure compliance with healthcare regulations and standards, reducing legal risks associated with mismanagement.

Architecture & Tech
The HMS can be designed using a microservices architecture with CQRS Pattern where each service is responsible for a specific functionality:
Each service has its own database to ensure loose coupling and maintain the integrity of the microservices design.
Technology Stack:
Backend Framework: .NET Core Web API
Authentication: JWT (JSON Web Tokens)
Caching: Redis
Database: Cosmos DB
Services in HMS
User Service: 
Manages user authentication and profiles.
Patient Service: 
Handles patient registration and records.
Doctor Service: 
Manages doctor schedules and profiles.
Billing Service: 
Processes billing and payments.
Inventory Service: 
Tracks medical supplies.

Microservices Communication
Services can communicate through:
1. Synchronous Communication: 
 Services call each other directly and wait for a response. This is common in scenarios where immediate data retrieval is necessary.
2. Asynchronous Communication: 
Services communicate through message queues or event-driven architectures, allowing them to operate independently without waiting for responses.

Common Communication Scenarios 
User Authentication:
When: During user login or registration.
How: The UserService calls the AuthService to validate user credentials.
Patient Management:
When: When a new patient registers or updates their information.
How: The PatientService communicates with the BillingService to ensure that billing information is updated alongside patient records.
Appointment Scheduling:
When: When patients book, reschedule, or cancel appointments.
How: The AppointmentService interacts with both the PatientService and the DoctorService to check availability and update schedules accordingly.
Inventory Management:
When: When medical supplies are running low or need restocking.
How: The InventoryService communicates with the BillingService to ensure that costs are accounted for when supplies are ordered.

Implementation Approaches
A. Using Dependency Injection
In a .NET Core application, services can be injected into one another using Dependency Injection (DI). 
B. Using HTTP Clients for Microservices
If services are hosted separately (e.g., in a microservices architecture), they can communicate over HTTP:
C. Event-Driven Communication 
Using message brokers (RabbitMQ) allows services to communicate asynchronously:
When: For events like patient discharge or inventory depletion.
How: The PatientService publishes an event that the BillingService listens to, triggering billing processes without direct calls.

Future Trends in Hospital Management Systems
The landscape of hospital management is evolving due to technological advancements. Key trends include:
Telemedicine Integration: Expanding remote consultation capabilities enhances access to healthcare services.
Personalized Medicine: Tailoring treatment plans based on individual patient data is becoming more prevalent.
Lean Management Practices: Implementing methodologies like Six Sigma to improve operational efficiency is gaining traction in hospitals.

Conclusion  
Implementing a Hospital Management System using microservices architecture in .NET Core provides flexibility, scalability, and maintainability. By following structured implementation steps and ensuring effective service communication, healthcare facilities can enhance operational efficiency and improve patient care outcomes. This document outlines the essential components of an HMS project along with its architecture, objectives, features, communication strategies, and implementation steps. It serves as a comprehensive guide for developing an effective Hospital Management System tailored to meet the needs of healthcare providers.








## Running locally

### JWT signing key

The JWT signing key is no longer stored in `appsettings.json`. The Mono host (and the Authentication service it loads) reads it from configuration key `Jwt:Key` and fails at startup if it is missing.

For local development, store it in .NET user secrets:

```bash
cd HMS/HMS/Src/Services/Mono
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
```

In any other environment, set the environment variable `Jwt__Key` (for example from Azure Key Vault or a pipeline secret). Use at least 32 bytes of random data, since HMAC-SHA256 needs a 256-bit key.

> The key that used to be in `appsettings.json` is still in this repository's git history, so treat it as exposed and never reuse it.

### Running one service on its own

Mono runs all four services in one process and is what the demo deploys. Each service can also run alone from `HMS/HMS/Src/Hosts`:

| Host | Local port |
| --- | --- |
| `AuthenticationHost` | 5101 |
| `PatientHost` | 5102 |
| `DoctorHost` | 5103 |
| `AppointmentHost` | 5104 |

```bash
cd HMS/HMS/Src/Hosts/PatientHost
dotnet user-secrets set "Jwt:Key" "<the same key for every host>"
dotnet run
```

Sign-in checks, authorization and the request pipeline come from `Src/Hosting`, shared with Mono. Each host serves only its own endpoints.

What standalone hosts still share, so plan for it before splitting a deployment:

- **One database and one Redis.** Hosts read and write each other's Cosmos containers directly (for example, every host checks account status in the Users container, and booking holds a slot on the doctor record). Each host therefore ships all four service assemblies.
- **One JWT key.** Every host needs the same `Jwt:Key`.
- **RabbitMQ.** Outside Development, the Patient, Doctor and Appointment hosts refuse to start without `EventBus:RabbitMQ:ConnectionString`. Each consuming host has its own queue.
- **Service URLs.** The Patient and Appointment hosts need `ClientServiceSettings` to point at the other hosts.
- **Live notifications.** Patient and Doctor hosts each serve their own `/hubs/notifications`, and the frontend connects to one URL. A split deployment needs a gateway or a SignalR backplane, plus routing by path for the API itself.
- **The sign-up rate limit and CORS** are per host.

Don't run the Appointment host next to Mono against the same database: both would publish the same pending events.

### Demo deployment

To put HMS online for free (Cloudflare Pages, Azure App Service F1, Cosmos DB free tier, Upstash Redis), follow [docs/DEPLOY.md](docs/DEPLOY.md).

### CI

The workflow in `.github/workflows/build.yml` restores, builds and tests `HMS/HMS/HMS.sln` on .NET 10 for every pull request and push to `main`, and checks that the Mono host publishes.

## Roles and permissions

Every token carries a `role` claim: `Patient`, `Doctor` or `Admin`. Patient and Doctor logins can also carry `PatientId` or `DoctorId`, the record that login acts for. The admin sets these links.

| Action | Patient | Doctor | Admin |
| --- | --- | --- | --- |
| View doctors | Active doctors | Active doctors | All |
| View patients | Own record | Their patients (any appointment with them) | All |
| View appointments | Own | Own (appointments with them) | All |
| Book an appointment | Own record only, never with a disabled doctor | No | No |
| Change appointment status or details | No | Own | No |
| Cancel an appointment | Own | Own | No |
| Edit own profile | Own patient record | Own doctor record | No |
| Create own patient record | Before being linked | No | No |
| Add medical record or prescription | No | Their patients (prescriptions in their own name) | No |
| Manage schedule | No | Own | No |
| Add a doctor record | No | No | Yes |
| Assign roles and link records | No | No | Yes (not their own, never Admin) |
| Disable / re-enable a login | No | No | Yes (never an admin) |
| Impersonate a user | No | No | Yes (never an admin) |

Any endpoint without its own rule still requires a signed-in user.

Every request also checks the token against the account. A token is refused once its account is disabled or deleted, or once its role or linked record has changed, without waiting for it to expire. The account state is cached for 30 seconds per user, and the cache entry is dropped whenever the admin changes that account, so with one running instance the change applies on the next request. With several instances, the others notice within 30 seconds. Tokens issued before this change carry no role and are refused, so everyone signs in once more.

### Admin account

There is one admin, created at startup from configuration. Nothing is hardcoded. For local development:

```bash
cd HMS/HMS/Src/Services/Mono
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "<12 to 128 characters>"
dotnet user-secrets set "Admin:Name" "Kartik"   # optional
```

Elsewhere, use the environment variables `Admin__Email`, `Admin__Password` and `Admin__Name`. If neither email nor password is set, no admin is created. If only one is set, the app refuses to start. An existing account with the same email is never promoted, and the API can't grant the Admin role.

### Impersonation

`POST /Auth/{userId}/ImpersonateAsync` (admin only) returns a 15-minute token that acts as that user. It carries an extra `ImpersonatorId` claim with the admin's id. Every write made with it is logged with both ids. Set `Impersonation:AllowWrites` to `false` to make impersonation view-only.

### Disabling and removing accounts

`POST /Auth/{userId}/DisableAsync` stops a doctor or patient login from signing in, and refuses its existing tokens. `POST /Auth/{userId}/EnableAsync` undoes it. While a doctor's login is disabled, that doctor is hidden from doctor search for everyone but the admin and can't be booked. Their existing appointments are left as they are, so re-enabling restores everything. A login that stays disabled for the grace period is purged:

- The login is deleted.
- The linked patient record keeps its clinical data (gender, medical history, allergies, blood type, prescription, medical record). Its name becomes "Removed patient", and its date of birth, phone, email, address and emergency contact are cleared.
- The linked doctor record keeps its specialization and hospital affiliation. Its name becomes "Removed doctor", its licence number and contact info are cleared, and its schedule slots are removed.
- Appointments keep their ids and dates, with the stored names replaced the same way. A purged doctor's appointments that are still in the future are marked `NotBooked`.

| Setting | Default | Meaning |
| --- | --- | --- |
| `AccountRemoval:GraceDays` | 10 | Days a login stays disabled before it's purged. Must be greater than 0. |
| `AccountRemoval:CheckIntervalHours` | 24 | How often the purge job runs. Must be greater than 0. |

The delete endpoints for doctors, patients and users answer 403 for everyone. Permanent removal only happens through the purge.

### Passwords

Passwords are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2 with a random salt). Accounts created before this change still hold a plain-text password. Each one is replaced with a hash the first time its owner signs in. Every admin write, role change, disable, enable, purge and impersonated write is recorded in the application log.
