# Sign-in accounts

What the app creates at startup, and how to configure it. The code is in `Workshop/Database/IdentitySeeder.cs`.

## Administrator

Created on first startup if no Admin account exists. Both settings are required:

- `Identity:BootstrapAdmin:Email`
- `Identity:BootstrapAdmin:Password`

The administrator manages accounts at `/admin` and is not linked to a staff member, so it has no workspace.

## Staff

In the **Development environment only**, each startup creates one account for every row in `Person` that does not have one. The account is linked to that person and takes their role and department.

- **Email:** `first.last@ministrylab.local`, for example `maya.nouri@ministrylab.local`. If that address is taken, or the name has no Latin letters, it is `staff<PersonId>@ministrylab.local`.
- **Starting password:** shared by everyone with the same role, and read from the settings below. There is no default. If a setting is missing, those accounts are skipped and a warning is logged.

| Role | Password setting |
| --- | --- |
| Employee | `Identity:BootstrapEmployee:Password` |
| Approver | `Identity:BootstrapApprover:Password` |
| Finance | `Identity:BootstrapFinance:Password` |

Everyone, including the administrator, must choose their own password the first time they sign in. Until then only the password page and sign-out are available. This also applies to accounts created at `/admin`.

Existing accounts are never changed by these settings, so editing a setting later does not change anyone's password.

In other environments, create staff accounts at `/admin`.

## Set the passwords

In Visual Studio, right-click the `Workshop` project and choose **Manage User Secrets**, or run this from the repository folder for each setting:

```powershell
dotnet user-secrets set "Identity:BootstrapEmployee:Password" "<your password>" --project Workshop
```

Passwords need at least 12 characters, with uppercase, lowercase, a digit and a symbol. Never commit them.

## Change a password

Sign in and choose **Change password** on the home page or in the workspace sidebar (`/account/password`). The current password is required. Other browsers signed in to the same account are signed out within about 30 minutes.

## Not available yet

An administrator cannot reset a forgotten password or disable an account.
