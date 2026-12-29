# Free demo deployment

This guide puts HMS online for a demo at no cost. Budget about 15 minutes of clicking. Nothing here is meant for real patient data.

| Part | Where it runs | Free allowance |
| --- | --- | --- |
| React app (`frontend/`) | Cloudflare Pages | Static hosting on `<project>.pages.dev` |
| API (the Mono host) | Azure App Service, **Free F1**, Linux, .NET 10 | 60 CPU minutes a day, 1 GB memory, 165 MB outbound a day |
| Database | Azure Cosmos DB for NoSQL, **free tier** | 1000 RU/s and 25 GB per account |
| Account-status cache | Upstash Redis, free plan | 500K commands a month, 250 MB |

Only the Mono host is deployed. It already contains the Auth, Doctor, Patient and Appointment services, so one app is enough.

## How deploys work

Two workflows run on pushes to `main`, and you can also start them by hand from the Actions tab:

- **Deploy API (demo)** (`.github/workflows/deploy-api.yml`) runs when `HMS/**` changes. It restores, runs the tests, publishes the Mono host, signs in to Azure with OpenID Connect (no stored secret), deploys, then checks the running app (see [Checking a deploy](#checking-a-deploy)).
- **Deploy frontend (demo)** (`.github/workflows/deploy-frontend.yml`) runs when `frontend/**` changes. It lints, builds with `VITE_API_BASE_URL` and uploads `dist/` to Cloudflare Pages.

Each workflow starts with a **Check deploy settings** job. If any variable or secret below is missing, the deploy job is skipped, the run stays green and a notice lists what's missing. Pull requests never deploy. The API workflow carries the demo's four Azure IDs in its own `env:` block, so it needs no repository variables; a variable with the same name overrides each one.

App secrets (JWT key, admin password, Redis password) live only in App Service settings. There is no Cosmos DB key to store: the API signs in to Cosmos DB with the app's managed identity (step 3.7). GitHub holds just the two deploy credentials.

## Before you start

- **Azure subscription.** Signing up asks for a card to verify identity. F1 and the Cosmos free tier don't charge, but anything else you create in the subscription can. If you sign up for the Azure free account, its subscription is disabled after the first 30 days unless you upgrade it to pay-as-you-go. The two free services stay free after the upgrade.
- **Pick one region** for Cosmos DB and App Service, for example Central India. Put Upstash in the nearest AWS region (Mumbai, `ap-south-1`). The account-status cache gives Redis 250 ms per call before falling back to Cosmos, so a far-away Redis makes every request slower.

## Accounts and links

Each link is the provider's own page.

| Provider | Sign up | Free-tier details |
| --- | --- | --- |
| Microsoft Azure (App Service and Cosmos DB) | [Azure account](https://azure.microsoft.com/pricing/purchase-options/azure-account), then the [Azure portal](https://portal.azure.com) | [App Service limits](https://learn.microsoft.com/azure/azure-resource-manager/management/azure-subscription-service-limits#azure-app-service-limits), [Cosmos DB free tier](https://learn.microsoft.com/azure/cosmos-db/free-tier) |
| Upstash (Redis) | [Upstash console](https://console.upstash.com) | [Redis pricing](https://upstash.com/pricing/redis) |
| Cloudflare (Pages) | [Cloudflare sign-up](https://dash.cloudflare.com/sign-up) | [Direct upload from CI](https://developers.cloudflare.com/pages/how-to/use-direct-upload-with-continuous-integration) |

## 1. Cosmos DB (free tier)

1. In the Azure portal, create **Azure Cosmos DB for NoSQL**.
2. On **Basics**: Capacity mode **Provisioned throughput**, **Apply Free Tier Discount**: Apply, and tick **Limit total account throughput**. That limit caps the account at the free 1000 RU/s, so a mistake fails loudly instead of billing you.
3. When it's created, open **Cloud Shell** (Bash) from the portal's top bar. If it asks about storage, pick **No storage account required**, so nothing is billed. Then create the `HMS` database with shared throughput and its four containers, with your names:

   ```bash
   RG=<resource-group>; ACC=<cosmos-account>
   az cosmosdb sql database create -g $RG -a $ACC -n HMS --throughput 1000
   for c in Appointments Doctors Patients Users; do
     az cosmosdb sql container create -g $RG -a $ACC -d HMS -n $c -p /__partitionKey
   done
   ```

   This is a CLI step because Data Explorer's New Database form no longer offers shared throughput.
4. Check in **Data Explorer** that `HMS` shows the four containers.
5. Open **Overview** and copy the **URI** for step 3. You don't need the keys.

The API signs in with a managed identity, and that kind of sign-in can read and write items but can't create databases or containers. So both must exist before the first start; if a container is missing, the app stops at startup and names it. Sharing the database's throughput keeps all four inside the free 1000 RU/s. With container throughput instead, each container needs at least 400 RU/s, and with the account limit on, the third one would fail.

`/__partitionKey` is the path EF Core uses when an entity type sets no partition key, so it has to match exactly.

## 2. Upstash Redis

1. Sign up at Upstash and create a Redis database in the region nearest your Azure region. Keep TLS on.
2. From the database page, copy the endpoint and the password, then build this connection string for step 3:

   ```
   <endpoint>:6379,password=<password>,ssl=True,abortConnect=False
   ```

Each signed-in API request costs about one or two Redis commands, plus the client's keep-alive pings, so 500K a month covers thousands of demo requests a day.

## 3. App Service (Free F1)

1. Create a **Web App**: Publish **Code**, Runtime stack **.NET 10 (LTS)**, Operating system **Linux**, your region, and pricing plan **Free F1**. If F1 isn't offered, try another region.
2. On the **Deployment** tab, leave continuous deployment off (the GitHub workflow deploys). **Basic authentication** can stay **Disable**: the workflow deploys with a Microsoft Entra token, not a publish profile.
3. After it's created, note the app's URL from **Overview** (`https://<something>.azurewebsites.net`, sometimes with a region suffix). You need it for the settings below and for `VITE_API_BASE_URL`.
4. Under **Settings → Environment variables → App settings**, add:

   | Name | Value |
   | --- | --- |
   | `Jwt__Key` | A new random key, for example from `openssl rand -base64 48`. Don't reuse the old key from git history. |
   | `Admin__Email` | Your admin login email |
   | `Admin__Password` | 12 to 128 characters |
   | `CosmosdbSettings__Account` | Cosmos DB URI from step 1 |
   | `CosmosdbSettings__ConnectionMode` | `Gateway` (uses fewer outbound connections; F1 allows 600) |
   | `RedisCacheOptions__Configuration` | Upstash connection string from step 2 |
   | `ClientServiceSettings__Apis__DoctorMicroservice__BaseUrl` | `https://<your-app-url>/Doctors/` |
   | `ClientServiceSettings__Apis__PatientMicroservice__BaseUrl` | `https://<your-app-url>/Patients/` |
   | `Cors__AllowedOrigins__0` | `https://<your-pages-project>.pages.dev` (from step 4, no trailing slash) |
   | `Gmail__Address` | Optional. The Gmail address that sends doctor invites and password resets (see [Doctor invite and password reset emails](#doctor-invite-and-password-reset-emails)) |
   | `Gmail__AppPassword` | Optional. A Google app password for that address |
   | `Invites__FrontendUrl` | Optional. `https://<your-pages-project>.pages.dev`, used for the links in those emails |
   | `EventBus__RabbitMQ__ConnectionString` | Optional. The broker's `amqps://` URL (see [Events and live notifications](#events-and-live-notifications)). Leave it out to use the in-process bus. |

   The two `ClientServiceSettings` URLs matter because the Mono host calls its own Doctors and Patients endpoints over HTTP. Left at their `localhost` defaults, those calls fail.
5. Under **Settings → Configuration → General settings**, set **Startup Command** to `dotnet Mono.dll` and turn **HTTPS Only** and **Web sockets** on. Web sockets is off by default; without it live notifications fall back to slower transports. The Mono host references the other service projects, so the publish folder can hold more than one `.runtimeconfig.json`, and naming the entry point avoids App Service picking the wrong one.
6. Save.
7. Give the app access to Cosmos DB without a key:
   1. Under **Settings → Identity → System assigned**, set **Status** to **On** and save. Copy the **Object (principal) ID**.
   2. In **Cloud Shell** again, run, with your names and that ID:

      ```bash
      az cosmosdb sql role assignment create \
        --resource-group <resource-group> \
        --account-name <cosmos-account> \
        --role-definition-id 00000000-0000-0000-0000-000000000002 \
        --principal-id <object-id> \
        --scope "/"
      ```

   `00000000-0000-0000-0000-000000000002` is the built-in **Cosmos DB Built-in Data Contributor** role: read and write items in every container of that one account. It doesn't include the account keys or any management action. The portal has no screen for this kind of role assignment, which is why it's a CLI command. It can take a few minutes to apply.

   Local development keeps working as before: `appsettings.Development.json` sets the emulator's key, and whenever `CosmosdbSettings:Key` is set the API uses it instead of a managed identity. `appsettings.json` leaves the key empty, so App Service (which runs as Production) signs in with the managed identity. Don't add a `CosmosdbSettings__Key` app setting unless you mean to use the account key.
8. Let GitHub deploy without a secret (OpenID Connect):
   1. Create a **Managed Identity** (user-assigned) in the same resource group, for example `hms-demo-deploy`. It's free.
   2. On it, open **Settings → Federated credentials → Add credential**. Scenario **GitHub Actions deploying Azure resources**, organization `<your GitHub user>`, repository `<repo>`, entity **Branch**, branch `main`. The portal now builds GitHub's immutable subject, `repo:<user>@<userId>/<repo>@<repoId>:ref:refs/heads/main`, so only workflow runs on `main` of that one repo can sign in as it, even if the repo is later renamed. Repos created before July 15, 2026 still send the name-only subject `repo:<user>/<repo>:ref:refs/heads/main` until you opt in to immutable subjects in the repo's Actions settings. If the first deploy fails with `AADSTS700213`, either opt in there or add a second credential with the name-only subject.
   3. On the **web app** (not the resource group), open **Access control (IAM) → Add role assignment**, pick **Website Contributor**, then **Managed identity** and the identity from step 3.8.1. Scoped to the app, it can deploy to and restart that app and nothing else.
   4. From the identity's **Overview**, copy the **Client ID**, and the **Tenant ID** and **Subscription ID** shown on it or on the subscription. None of the three is a secret. For your own Azure, put them in the `env:` block of `deploy-api.yml`, or set them as repository variables, which take precedence.

## Doctor invite and password reset emails

The admin adds a doctor with an email address; the doctor gets a single-use link, valid for 48 hours, to set their own password. Without the three settings above the app still starts, the admin is told that no invite was sent, and "Forgot your password?" answers that reset emails can't be sent.

1. Turn on 2-Step Verification for the sending Google account.
2. Create an app password at `https://myaccount.google.com/apppasswords`. The option is missing for work or school accounts, Advanced Protection, and accounts whose 2-Step Verification uses only security keys.
3. Add `Gmail__Address`, `Gmail__AppPassword` and `Invites__FrontendUrl` to the App Service settings and save. `Gmail__SenderName` is optional (default `HMS`).

Mail goes to `smtp.gmail.com` on port 587 with STARTTLS. Azure blocks port 25, not 587. A personal Gmail account can send to 500 recipients a day, shared by invites and resets. Changing the Google account password revokes the app password.

## 4. Cloudflare Pages

1. Sign up at Cloudflare. Under **Workers & Pages**, create a **Pages** project with **direct upload** (upload any placeholder file to create it), or run `npx wrangler pages project create <project-name> --production-branch=main`. The project name sets the URL: `https://<project-name>.pages.dev`.
2. Under **My Profile → API Tokens**, create a **custom token** with the permission **Account → Cloudflare Pages → Edit**. Copy it.
3. Copy your **Account ID** from the dashboard.

No routing file is needed: when Pages finds no `404.html`, it serves `index.html` for unknown paths, so links like `/admin/users` work on reload.

## 5. GitHub secrets and variables

In the repo, open **Settings → Secrets and variables → Actions**.

**Secrets** (credentials):

| Name | Value |
| --- | --- |
| `CLOUDFLARE_API_TOKEN` | Token from step 4 |

**Variables** (names and public URLs, not secret):

| Name | Value |
| --- | --- |
| `AZURE_WEBAPP_NAME` | Optional: overrides the app name in `deploy-api.yml` |
| `AZURE_CLIENT_ID` | Optional: overrides the deploy identity's client ID (step 3.8) |
| `AZURE_TENANT_ID` | Optional: overrides the Microsoft Entra tenant ID |
| `AZURE_SUBSCRIPTION_ID` | Optional: overrides the Azure subscription ID |
| `CLOUDFLARE_ACCOUNT_ID` | Account ID from step 4 |
| `CLOUDFLARE_PAGES_PROJECT` | Pages project name from step 4 |
| `VITE_API_BASE_URL` | The App Service URL, for example `https://hms-demo.azurewebsites.net` |

## 6. First deploy and check

1. In **Actions**, run **Deploy API (demo)**, then **Deploy frontend (demo)**. The manual Run button appears once these workflows are on `main`.
2. The API run ends with the check described in [Checking a deploy](#checking-a-deploy). The first start checks the containers and can take a minute.
3. Open `https://<project-name>.pages.dev` and sign in with `Admin__Email` and `Admin__Password`.

## Checking a deploy

| Endpoint | Answers | Use it for |
| --- | --- | --- |
| `/health/live` | 200 while the process runs. Calls nothing else. | Is the app up? |
| `/health/ready` | 200, or 503 when Cosmos DB or Redis doesn't answer | An uptime monitor |
| `/health/deploy` | As ready, plus a made-up patient, doctor and appointment stored in Redis and read back | The deploy workflow |

They need no sign-in and return only check names, statuses and the commit the build came from; the errors are in the log. Results are shared for 1 minute, so repeated calls can't use up the free Redis and Cosmos allowances, and a recovery can take up to a minute to show. An uptime monitor that calls more often than the app's idle timeout also keeps it awake, which spends the 60 CPU minutes a day.

After a deploy, `.github/scripts/check-deploy.sh` waits up to about 3 minutes for `/health/deploy` to be healthy **from the commit just deployed**, then checks that sign-in refuses an empty request. Before the deploy, the tests make every screen's reads twice, so a record that can't be read back from the cache stops the deploy.

### Rolling back

The Free tier has no deployment slots, so a failed check leaves the bad build live. Revert the pull request on GitHub and merge the revert: that push runs the tests and deploys again, about 2 to 3 minutes from the merge.

### Finding an error a user reports

An unexpected error answers `500` with a `correlationId`, also in the `X-Correlation-ID` header and in the message on screen. Search the app's **Log stream** for that id. The log stream isn't kept, so look soon after it happens.

## Events and live notifications

The services talk to each other through events: when a doctor cancels an appointment, the Appointment service saves the cancellation and an `AppointmentCancelledIntegrationEvent` in the same Cosmos DB document, a background dispatcher publishes it, and the Patient service pushes a live notice to the patient over SignalR. A patient who cancels notifies the doctor the same way.

| Setting | Effect |
| --- | --- |
| `EventBus__RabbitMQ__ConnectionString` set | Events go through RabbitMQ: durable queue `hms.mono`, failed messages retried once and then kept in `hms.mono.dead`. Any AMQP 0-9-1 broker works, for example a hosted instance such as CloudAMQP; paste its `amqps://` URL. It holds a password, so it belongs in App settings, never in `appsettings.json`. |
| Not set | Events stay in the process (in-memory bus). Fine for local development and this one-instance demo. A notice accepted by the in-memory bus but not yet delivered is lost if the app restarts. |

The API starts either way. With RabbitMQ configured but unreachable, it still starts; events wait in their documents and go out once the broker is back.

**Free tier limits for live notifications**

| Limit | What it means | Confidence |
| --- | --- | --- |
| App Service F1: 5 concurrent WebSocket connections per instance (Linux and Windows) | Each signed-in browser tab of a patient or doctor holds one. Beyond 5, new tabs fall back to slower transports or fail to connect; the appointment pages still show the cancellation on reload. | High (Azure limits page) |
| Step up: Azure SignalR Service Free tier | 20 concurrent connections and 20,000 messages a day, with clients connecting to the service instead of the app. Needs the `Microsoft.Azure.SignalR` package and one line (`AddAzureSignalR()`); not wired in yet. | High for the limits |
| Outbox polling, every 2 seconds while the app is awake | One filtered query per poll, roughly 3 RU each, so about 0.15% of the free 1000 RU/s. Change `EventBus__Outbox__PollInterval` (for example `00:00:05`) to trade notice delay for RU. | RU per query: estimate, not measured |

## What to expect on the free tiers

These figures come from each provider's documentation as of December 2026 unless marked otherwise.

| Limit | What it means for the demo | Confidence |
| --- | --- | --- |
| F1 has no Always On | The app unloads after it sits idle, and the next request waits for a cold start. Expect roughly 15 to 45 seconds. | Behaviour: high. Timing: estimate, not measured |
| F1: 60 CPU minutes a day, 3 per 5 minutes | Over the quota, the app returns HTTP 403 until the quota resets (daily at midnight UTC, 5:30 AM IST). Demo traffic is far below this. | High |
| F1: 165 MB outbound a day | Only API JSON counts, since Cloudflare serves the frontend. The self-calls to `/Doctors` and `/Patients` count too. | High |
| F1: 1 instance, no SLA | Fine for a demo, not for real use. | High |
| Cosmos free tier: 1000 RU/s, 25 GB | Shared by all four containers through the `HMS` database. Heavy bursts get throttled (HTTP 429) rather than billed. | High |
| Upstash free: 500K commands a month | If it runs out, patient, doctor and appointment reads fail: they read Redis first and don't fall back. Only the account-status check falls back to Cosmos. | High (read from the code) |
| Background purge job | On F1 it runs only while the app is awake, so a purge can be late after idle periods. | High |

## When something goes wrong

| Symptom | Likely cause |
| --- | --- |
| API returns 403 everywhere | Free tier CPU or bandwidth quota used up for the day |
| App won't start, log mentions `Jwt__Key` or `CosmosdbSettings` | That app setting is missing; the API checks both at startup |
| App won't start, log says `HMS` is missing containers | Create the ones it names (step 1.3) |
| App starts, but every Cosmos call fails with 403 | The managed identity is off, or its role assignment is missing or still applying (step 3.7) |
| Browser console shows a CORS error | `Cors__AllowedOrigins__0` doesn't exactly match the Pages URL (scheme, no trailing slash) |
| Login works, but doctor or patient pages fail | The `ClientServiceSettings__Apis__*__BaseUrl` settings still point at `localhost` |
| App won't start, log mentions `EventBus:RabbitMQ:ConnectionString` | The value isn't an `amqp://` or `amqps://` URI |
| Cancellations save, but nobody gets a live notice | **Web sockets** is off, or more than 5 tabs are connected (F1 limit). With RabbitMQ, check `hms.mono.dead` in the broker's console for failed handlers |
| Azure sign-in step fails with `AADSTS700213` or "no matching federated identity record" | The run isn't on `main`, the credential's repo or branch doesn't match, or the repo sends the name-only subject while the credential expects the immutable one (see step 3.8) |
| Deploy step fails with 403 | The deploy identity has no **Website Contributor** role on the app, or it's still applying |

The app's **Log stream** in the Azure portal shows startup errors.

## Trade-offs behind these choices

- **App Service F1 over a non-Azure free host.** It keeps the API, Cosmos DB and their network in one Azure region and matches the stack. The cost is cold starts and the daily CPU quota. A paid Basic plan removes both, adds Always On, and needs no code change.
- **OpenID Connect over a publish profile.** A publish profile is a long-lived password that has to be copied into GitHub and needs basic authentication on. OpenID Connect stores nothing: each run gets a token that Azure accepts only from `main` of this repo, and the identity can touch only this one app. The cost is a one-time setup of a managed identity, a federated credential and a role assignment.
- **Shared database throughput.** It keeps all four containers inside the free 1000 RU/s. The cost is that one busy container can slow the others, which doesn't matter at demo scale.
- **Managed identity over the account key.** No Cosmos secret exists in App Service, GitHub or anyone's clipboard, and the access can be removed by deleting one role assignment. The cost is the one-time CLI step and creating the containers by hand, because this sign-in can't create them.
- **Gateway connection mode.** It adds a small amount of latency per Cosmos call compared with Direct mode, in exchange for staying well inside F1's 600 outbound connections.
