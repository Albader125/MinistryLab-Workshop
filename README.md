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

The initial data covers six departments and fiscal years 2025 and 2026. All tabs in one running application share the same in-memory data. Use the refresh icon to see changes from another tab. Switching roles or reloading a page preserves changes. **Stop debugging and press F5 again to reset the example data.**

## Project map

The project uses ASP.NET Core Blazor with Interactive Server rendering. No database, credentials, external APIs or additional configuration are required.

| Location inside Workshop | What to explore |
| --- | --- |
| `Program.cs` and `Properties` | Service registrations, HTTP routes and local launch profile |
| `Components/Pages` | Role selection, workspace navigation and form events |
| `Components` and `Components/Layout` | Shared tables, charts, financial cards and branding |
| `Models` | Requests, transactions, budgets and workspace data |
| `Services` | Ledger interface, business rules, workflow operations and CSV export |
| `Data` | Shared in-memory store and initial sample records |
| `Localization` | English and Arabic interface text and date formatting |
| `wwwroot` | Styles, language and dialog helpers, local Inter, Cairo and Font Awesome assets and licenses |

To trace a user action, start in `Portal.razor`, follow the event handler in `Portal.razor.cs` and find its ledger call. The UI depends on `ILedger`. The implementation is selected in `Program.cs`.

