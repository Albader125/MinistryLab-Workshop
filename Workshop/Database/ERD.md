# MinistryLab relational model

The diagram maps the in-memory domain records in `Models/WorkshopModels.cs` and operations in `Services/InMemoryLedger.cs` to normalized SQL tables. `Department` and `Person` are reference entities; the remaining tables hold budgets, requests, request history, payments, and reallocations.

```mermaid
erDiagram
	DEPARTMENT ||--o{ PERSON : has
	DEPARTMENT ||--o{ BUDGET : receives
	PERSON ||--o{ REQUEST : submits
	BUDGET ||--o{ REQUEST : funds
	REQUEST ||--|{ REQUEST_HISTORY : records
	PERSON ||--o{ REQUEST_HISTORY : performs
	PERSON o|--o{ REQUEST : "records payment by"
	BUDGET ||--o{ PAYMENT : records
	REQUEST o|--o| PAYMENT : "may be settled by"
	BUDGET ||--o{ BUDGET_TRANSFER : "source budget"
	BUDGET ||--o{ BUDGET_TRANSFER : "destination budget"

	DEPARTMENT {
		int DepartmentId PK
		nvarchar Name UK
	}
	PERSON {
		int PersonId PK
		int DepartmentId FK
		nvarchar Name
		varchar Role
	}
	BUDGET {
		int BudgetId PK
		int DepartmentId FK
		smallint FiscalYear
		decimal Allocation
	}
	REQUEST {
		int RequestId PK
		int BudgetId FK
		int OwnerPersonId FK
		nvarchar Title
		nvarchar Purpose
		varchar Category
		decimal Amount
		datetimeoffset SubmittedAt
		varchar Status
		datetimeoffset PaidAt
		int PaidByPersonId FK
	}
	REQUEST_HISTORY {
		int HistoryId PK
		int RequestId FK
		int ActorPersonId FK
		varchar Status
		datetimeoffset HappenedAt
		nvarchar Comment
	}
	PAYMENT {
		int PaymentId PK
		int BudgetId FK
		date TransactionDate
		nvarchar Description
		decimal Amount
		int RequestId FK
	}
	BUDGET_TRANSFER {
		int TransferId PK
		smallint FiscalYear
		int SourceBudgetId FK
		int DestinationBudgetId FK
		decimal Amount
		nvarchar Reason
		datetimeoffset OccurredAt
	}
```

## Relationship notes

- Each department can have multiple people and fiscal-year budgets. A department can have no more than one budget for a given year.
- A request belongs to one budget and has one submitting person. Its status changes are stored as ordered `RequestHistory` rows, each attributed to a person.
- Payments belong to a budget. A payment may be a historical transaction (`RequestId` is null) or settle one request; a filtered unique index limits a request to one payment.
- A transfer references source and destination budgets for the same fiscal year. It cannot transfer to the same budget.
- Request payment audit fields preserve the app's `PaidAt` and `PaidBy` fields. `PaidAt` and `PaidByPersonId` must either both be set or both be null.
- SQL definition: [`schema.sql`](schema.sql).

The web app uses EF Core 10 with SQL Server and persists workflow changes to MinistryLab. On startup, it inserts the original classroom sample records only when the Department table is empty; it does not overwrite existing data. ASP.NET Core Identity is stored in separate `AspNet*` tables created by the Identity migration. A unique nullable `AspNetUsers.PersonId` foreign key links each staff login to an existing `Person`, preserving that person's department and role without modifying the existing workshop records. The bootstrap Admin account is the only account that is not linked to a `Person`.
