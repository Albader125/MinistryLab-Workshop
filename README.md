# MinistryLab Workshop

A bilingual classroom application for exploring department budgets, requests, approvals, expenditure and reports. All names and transactions are fictional.

## Open and run

1. Open `MinistryLab.Workshop.slnx` in Visual Studio 2026 on Windows with the **ASP.NET and web development** workload and the .NET 10 SDK installed.
2. Configure the bootstrap administrator credentials as described below, then press **F5** and sign in.
3. Open the **Administration** page and provision accounts for existing staff. Each account inherits its existing department and role. Staff can then sign in to their authorized workspace. Use **العربية** or **English** in the header to change language.

ASP.NET Core Identity authenticates users and authorizes Employee, Approver, Finance and Admin roles. No public registration is available. The application adds Identity tables and an account-to-Person foreign key; existing department, budget, request and payment records are preserved. Use fictional data only.

### Bootstrap the first administrator

Before the first run, right-click the `Workshop` project in Visual Studio's Solution Explorer, choose **Manage User Secrets**, and add these keys to the user-secrets JSON with your own values:

```json
{
  "Identity": {
    "BootstrapAdmin": {
      "Email": "your-admin@example.test",
      "Password": "replace-with-a-unique-strong-password"
    }
  }
}
```

Use a unique password with at least 12 characters, including uppercase, lowercase, a digit and a symbol. These settings are used only when no Admin account exists. After the first successful startup, the administrator can provision staff accounts at `/admin`; remove the bootstrap password from user secrets afterward. Keep credentials out of source control.

## Explore the application

- **Employee** — Maya Nouri submits and tracks requests for Training Services.
- **Approver** — Sami Mansour reviews requests for the same department, records comments and approves or rejects them.
- **Finance Officer** — Leila Rahim reviews department dashboards, records payments, inspects transactions and exports a budget summary as CSV.

The initial data covers six departments and fiscal years 2025 and 2026. All tabs and app restarts share the same SQL data. Use the refresh icon to see changes from another tab. Signing in as another authorized account or reloading a page preserves changes. Sample rows are seeded only once and are not reset when the app restarts.

## Project map

The project uses ASP.NET Core Blazor with Interactive Server rendering, ASP.NET Core Identity and EF Core 10 with SQL Server. Run `Workshop/Database/schema.sql` once to create the original workshop database objects, then configure a reachable SQL Server connection in `ConnectionStrings:MinistryLab`. The checked-in setting targets local SQL Express with Windows authentication. The app seeds the original sample data if the Department table is empty, then applies the additive Identity migration and seeds the Identity roles. The migration adds `AspNet*` tables and an optional unique link from an Identity account to an existing `Person`; it does not alter existing workshop tables or records. `Workshop/Database` contains the original schema, ER diagram and account initialization details.

| Location inside Workshop | What to explore |
| --- | --- |
| `Program.cs` and `Properties` | Identity and service registrations, HTTP routes and local launch profile |
| `Components/Pages` | Login landing page, Admin-only account provisioning, workspace navigation and form events |
| `Components` and `Components/Layout` | Shared tables, charts, financial cards and branding |
| `Models` | Requests, transactions, budgets and workspace data |
| `Services` | Ledger interface, business rules, workflow operations and CSV export |
| `Data` | Existing workshop context and additive Identity context/account-to-person mapping |
| `Database` | SQL Server schema, ER diagram and initial sample-data seeder |
| `Localization` | English and Arabic interface text and date formatting |
| `wwwroot` | Styles, language and dialog helpers, local Inter, Cairo and Font Awesome assets and licenses |

To trace a user action, start in `Portal.razor`, follow the event handler in `Portal.razor.cs` and find its ledger call. The UI depends on `ILedger`. The implementation is selected in `Program.cs`.

## Release a change

1. Commit to the `staging` branch and push. GitHub Actions builds the app and publishes it to the staging site, which has its own database.
2. Test the change on the staging site.
3. Open a pull request from `staging` to `main` and merge it once you approve. `main` accepts only pull requests whose staging deployment succeeded.
4. Swap the `staging` slot into production in Azure to update the live site. Merging alone does not change it.

## REST API

The JSON API is available under `/api/v1` and uses the signed-in Identity account and the same `ILedger` workflows as the Blazor UI. Sign in through the app first. In Development, open `http://localhost:5289/swagger` in Chrome, expand an endpoint, select **Try it out**, and execute requests. The generated OpenAPI document is at `/swagger/v1/swagger.json`; Swagger UI is enabled only in Development. API roles are taken from the authenticated account, never from a caller-selected URL.

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/v1/me` | Return the signed-in staff member |
| `GET` | `/api/v1/workspace` | Load the signed-in participant's workspace |
| `GET` | `/api/v1/requests` | List requests visible to the signed-in participant |
| `GET` | `/api/v1/requests/{id}` | Get a visible request |
| `POST` | `/api/v1/requests` | Employee submits `{ "budgetId": 1, "draft": { "title": "...", "purpose": "...", "category": "Learning", "amount": 250 } }` |
| `POST` | `/api/v1/requests/{id}/decisions` | Approver decides with `{ "outcome": "Approved", "comment": "..." }` or outcome `Rejected` |
| `POST` | `/api/v1/requests/{id}/payment` | Finance records payment for an approved request |
| `POST` | `/api/v1/budget-transfers` | Finance transfers allocation using `TransferDraft` fields (`year`, `sourceDepartmentId`, `destinationDepartmentId`, `amount`, `reason`) |

All endpoints require authentication; write endpoints also require the matching role. Submissions return `201 Created`, decisions, payments and transfers return `204 No Content`; invalid actions return `400`, missing requests return `404`, unauthenticated callers return `401`, and insufficient roles return `403`. For example, call `GET http://localhost:5289/api/v1/workspace` after signing in.

