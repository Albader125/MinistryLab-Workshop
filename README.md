# MinistryLab Workshop

A bilingual classroom application for exploring department budgets, requests, approvals, expenditure and reports. All names and transactions are fictional.

## Open and run

1. Open `MinistryLab.Workshop.slnx` in Visual Studio 2026 on Windows with the **ASP.NET and web development** workload and the .NET 10 SDK installed.
2. Press **F5**. The browser opens the local role selector.
3. Choose Employee, Approver or Finance Officer. Use **Switch role** in the sidebar to change workspaces. Use **العربية** or **English** in the header to change language.

The role selector is a classroom simulation. Anyone can select any role. There is no authentication or access protection. Use fictional data only.

## Explore the application

- **Employee** — Maya Nouri submits and tracks requests for Training Services.
- **Approver** — Sami Mansour reviews requests for the same department, records comments and approves or rejects them.
- **Finance Officer** — Leila Rahim reviews department dashboards, records payments, inspects transactions and exports a budget summary as CSV.

The initial data covers six departments and fiscal years 2025 and 2026. All tabs and app restarts share the same SQL data. Use the refresh icon to see changes from another tab. Switching roles or reloading a page preserves changes. Sample rows are seeded only once and are not reset when the app restarts.

## Project map

The project uses ASP.NET Core Blazor with Interactive Server rendering and EF Core 10 with SQL Server. Run `Workshop/Database/schema.sql` once to create the database objects, then configure a reachable SQL Server connection in `ConnectionStrings:MinistryLab`. The checked-in setting targets local SQL Express with Windows authentication. On first start, the app seeds the original sample data if the Department table is empty. `Workshop/Database` contains the schema and ER diagram.

| Location inside Workshop | What to explore |
| --- | --- |
| `Program.cs` and `Properties` | Service registrations, HTTP routes and local launch profile |
| `Components/Pages` | Role selection, workspace navigation and form events |
| `Components` and `Components/Layout` | Shared tables, charts, financial cards and branding |
| `Models` | Requests, transactions, budgets and workspace data |
| `Services` | Ledger interface, business rules, workflow operations and CSV export |
| `Data` | EF Core database context and participant selections |
| `Database` | SQL Server schema, ER diagram and initial sample-data seeder |
| `Localization` | English and Arabic interface text and date formatting |
| `wwwroot` | Styles, language and dialog helpers, local Inter, Cairo and Font Awesome assets and licenses |

To trace a user action, start in `Portal.razor`, follow the event handler in `Portal.razor.cs` and find its ledger call. The UI depends on `ILedger`. The implementation is selected in `Program.cs`.

## REST API

The JSON API is available under `/api/v1`. Run the app with the Development environment and open `http://localhost:5289/swagger` in Chrome to browse the interactive Swagger UI; expand an endpoint, choose **Try it out**, and execute GET or POST calls. The generated OpenAPI document is at `/swagger/v1/swagger.json`. Swagger UI is enabled only in Development. The API uses the same `ILedger` workflows and SQL data as the Blazor UI. The route's role selects one of the same fictional participants shown by `GET /api/v1/participants` (Employee, Approver or Finance); this is a training simulation, **not authentication or access control**. Do not expose it to untrusted users or use real financial data.

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/v1/participants` | List the simulated participants |
| `GET` | `/api/v1/{role}/workspace` | Load the role's workspace snapshot |
| `GET` | `/api/v1/{role}/requests` | List requests visible to that participant |
| `GET` | `/api/v1/{role}/requests/{id}` | Get a visible request |
| `POST` | `/api/v1/Employee/requests` | Submit a request with `{ "budgetId": 1, "draft": { "title": "...", "purpose": "...", "category": "Learning", "amount": 250 } }` |
| `POST` | `/api/v1/Approver/requests/{id}/decisions` | Decide with `{ "outcome": "Approved", "comment": "..." }` or outcome `Rejected` |
| `POST` | `/api/v1/Finance/requests/{id}/payment` | Record payment for an approved request |
| `POST` | `/api/v1/Finance/budget-transfers` | Transfer allocation using `TransferDraft` fields (`year`, `sourceDepartmentId`, `destinationDepartmentId`, `amount`, `reason`) |

Successful request submissions return `201 Created` with a request reference. Decisions, payments and transfers return `204 No Content`; invalid actions return `400`, missing requests return `404`, and permission failures return `403`. For example, call `GET http://localhost:5289/api/v1/Employee/workspace` while the app is running. API requests use JSON and the same database configuration as the web app.

