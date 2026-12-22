USE [MinistryLab];
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.BudgetTransfer', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Payment', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.RequestHistory', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Request', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Budget', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Person', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Department', N'U') IS NOT NULL
BEGIN
	;THROW 51000, 'MinistryLab schema objects already exist; refusing to overwrite them.', 1;
END;

BEGIN TRANSACTION;

CREATE TABLE dbo.Department
(
	DepartmentId int IDENTITY(1,1) NOT NULL,
	Name nvarchar(100) NOT NULL,
	CONSTRAINT PK_Department PRIMARY KEY (DepartmentId),
	CONSTRAINT UQ_Department_Name UNIQUE (Name)
);

CREATE TABLE dbo.Person
(
	PersonId int IDENTITY(1,1) NOT NULL,
	DepartmentId int NOT NULL,
	Name nvarchar(150) NOT NULL,
	Role varchar(20) NOT NULL,
	CONSTRAINT PK_Person PRIMARY KEY (PersonId),
	CONSTRAINT FK_Person_Department FOREIGN KEY (DepartmentId)
		REFERENCES dbo.Department (DepartmentId),
	CONSTRAINT CK_Person_Role CHECK (Role IN ('Employee', 'Approver', 'Finance'))
);

CREATE TABLE dbo.Budget
(
	BudgetId int IDENTITY(1,1) NOT NULL,
	DepartmentId int NOT NULL,
	FiscalYear smallint NOT NULL,
	Allocation decimal(11,2) NOT NULL,
	CONSTRAINT PK_Budget PRIMARY KEY (BudgetId),
	CONSTRAINT UQ_Budget_Department_Year UNIQUE (DepartmentId, FiscalYear),
	CONSTRAINT UQ_Budget_Id_Year UNIQUE (BudgetId, FiscalYear),
	CONSTRAINT FK_Budget_Department FOREIGN KEY (DepartmentId)
		REFERENCES dbo.Department (DepartmentId),
	CONSTRAINT CK_Budget_Allocation CHECK (Allocation >= 0)
);

CREATE TABLE dbo.Request
(
	RequestId int IDENTITY(1,1) NOT NULL,
	BudgetId int NOT NULL,
	OwnerPersonId int NOT NULL,
	Title nvarchar(100) NOT NULL,
	Purpose nvarchar(1500) NOT NULL,
	Category varchar(20) NOT NULL,
	Amount decimal(11,2) NOT NULL,
	SubmittedAt datetimeoffset(7) NOT NULL,
	Status varchar(10) NOT NULL CONSTRAINT DF_Request_Status DEFAULT ('Pending'),
	PaidAt datetimeoffset(7) NULL,
	PaidByPersonId int NULL,
	CONSTRAINT PK_Request PRIMARY KEY (RequestId),
	CONSTRAINT FK_Request_Budget FOREIGN KEY (BudgetId)
		REFERENCES dbo.Budget (BudgetId),
	CONSTRAINT FK_Request_Owner FOREIGN KEY (OwnerPersonId)
		REFERENCES dbo.Person (PersonId),
	CONSTRAINT FK_Request_PaidBy FOREIGN KEY (PaidByPersonId)
		REFERENCES dbo.Person (PersonId),
	CONSTRAINT UQ_Request_Id_Budget UNIQUE (RequestId, BudgetId),
	CONSTRAINT CK_Request_Category CHECK (Category IN ('Equipment', 'Learning', 'Operations', 'Software', 'Facilities')),
	CONSTRAINT CK_Request_Amount CHECK (Amount > 0),
	CONSTRAINT CK_Request_Status CHECK (Status IN ('Pending', 'Approved', 'Rejected')),
	CONSTRAINT CK_Request_PaymentAudit CHECK ((PaidAt IS NULL AND PaidByPersonId IS NULL) OR (PaidAt IS NOT NULL AND PaidByPersonId IS NOT NULL))
);

CREATE TABLE dbo.RequestHistory
(
	HistoryId int IDENTITY(1,1) NOT NULL,
	RequestId int NOT NULL,
	ActorPersonId int NOT NULL,
	Status varchar(10) NOT NULL,
	HappenedAt datetimeoffset(7) NOT NULL,
	Comment nvarchar(600) NOT NULL CONSTRAINT DF_RequestHistory_Comment DEFAULT (N''),
	CONSTRAINT PK_RequestHistory PRIMARY KEY (HistoryId),
	CONSTRAINT FK_RequestHistory_Request FOREIGN KEY (RequestId)
		REFERENCES dbo.Request (RequestId),
	CONSTRAINT FK_RequestHistory_Actor FOREIGN KEY (ActorPersonId)
		REFERENCES dbo.Person (PersonId),
	CONSTRAINT CK_RequestHistory_Status CHECK (Status IN ('Pending', 'Approved', 'Rejected'))
);

CREATE TABLE dbo.Payment
(
	PaymentId int IDENTITY(1,1) NOT NULL,
	BudgetId int NOT NULL,
	TransactionDate date NOT NULL,
	Description nvarchar(250) NOT NULL,
	Amount decimal(11,2) NOT NULL,
	RequestId int NULL,
	CONSTRAINT PK_Payment PRIMARY KEY (PaymentId),
	CONSTRAINT FK_Payment_Budget FOREIGN KEY (BudgetId)
		REFERENCES dbo.Budget (BudgetId),
	CONSTRAINT FK_Payment_RequestBudget FOREIGN KEY (RequestId, BudgetId)
		REFERENCES dbo.Request (RequestId, BudgetId),
	CONSTRAINT CK_Payment_Amount CHECK (Amount > 0)
);

CREATE UNIQUE INDEX UX_Payment_RequestId
	ON dbo.Payment (RequestId)
	WHERE RequestId IS NOT NULL;

CREATE TABLE dbo.BudgetTransfer
(
	TransferId int IDENTITY(1,1) NOT NULL,
	FiscalYear smallint NOT NULL,
	SourceBudgetId int NOT NULL,
	DestinationBudgetId int NOT NULL,
	Amount decimal(11,2) NOT NULL,
	Reason nvarchar(500) NOT NULL,
	OccurredAt datetimeoffset(7) NOT NULL,
	CONSTRAINT PK_BudgetTransfer PRIMARY KEY (TransferId),
	CONSTRAINT FK_BudgetTransfer_SourceBudget FOREIGN KEY (SourceBudgetId, FiscalYear)
		REFERENCES dbo.Budget (BudgetId, FiscalYear),
	CONSTRAINT FK_BudgetTransfer_DestinationBudget FOREIGN KEY (DestinationBudgetId, FiscalYear)
		REFERENCES dbo.Budget (BudgetId, FiscalYear),
	CONSTRAINT CK_BudgetTransfer_DifferentBudgets CHECK (SourceBudgetId <> DestinationBudgetId),
	CONSTRAINT CK_BudgetTransfer_Amount CHECK (Amount > 0)
);

CREATE INDEX IX_Request_BudgetStatusSubmitted ON dbo.Request (BudgetId, Status, SubmittedAt DESC);
CREATE INDEX IX_RequestHistory_RequestTime ON dbo.RequestHistory (RequestId, HappenedAt);
CREATE INDEX IX_Payment_BudgetDate ON dbo.Payment (BudgetId, TransactionDate DESC);
CREATE INDEX IX_BudgetTransfer_Year ON dbo.BudgetTransfer (FiscalYear, OccurredAt DESC);

COMMIT TRANSACTION;
