# MediCare User Manual - Malak-owned scope

## 1. Development setup

1. Use the .NET 8 SDK and SQL Server LocalDB (or the team's configured SQL Server instance).
2. From `src/MediCare.Web`, copy `appsettings.Development.template.json` to `appsettings.Development.json`.
3. Check the `ConnectionStrings:Default` value in `appsettings.json`. Do not commit passwords, API keys, or the local Development file.
4. Run the Web project in the `Development` environment. With `Database:MigrateOnStart=true`, the application applies the existing `InitialCreate` migration. With `Database:SeedDemoData=true`, the seeder creates the development roles and demo accounts/data if the database is empty.
5. Keep `UseFakeDoctorProfile=true` until Leqaa's database-backed `IDoctorProfileService` is integrated. The account and patient services can be enabled independently with their own `UseFake...` feature flags.

## 2. Development demo accounts

All seeded accounts use `Demo@12345` in the local Development database only:

| Role | Email | Notes |
|---|---|---|
| Admin | `admin@medicare.local` | Admin dashboard access |
| Approved Doctor | `salma.hassan@medicare.local` | Doctor login allowed when Leqaa's profile service reports Approved |
| Patient | `ahmed@example.com` | Patient dashboard and profile |
| Pending Doctor | `karim.zaki@medicare.local` | Login must be denied while status is Pending |

The Fake account mode has its own separate credentials documented in `FAKE-DEMO-GUIDE.md`. Do not confuse Fake credentials with Identity demo credentials.

## 3. Patient workflow

1. Open **Sign Up**, choose **Patient**, and enter name, email, international phone (`+20...`), password, date of birth, gender (optional), blood type, and allergies.
2. The server validates the submitted values, creates an Identity user, assigns the Patient role, creates a `PatientProfile`, and creates default notification preferences.
3. Sign in. The user is routed to the Patient Dashboard.
4. Open **My Profile** to view or update full name, phone, date of birth, gender, blood type, allergies, and medical history. The same page has a **Notification preferences** card (in-app, email, SMS, appointment reminders); all four are on by default.
5. Open **Notifications** to filter the inbox, display unread items, mark one or all as read, and update in-app/email/SMS/reminder preferences.
6. The patient portal is read-only for medical records; it does not create or edit medical records.

## 4. Doctor workflow

1. Open **Sign Up**, choose **Doctor**, and provide name, email, international phone, password, specialization, city, consultation fee, and license number.
2. The Identity user receives the Doctor role. The application requests a `Pending` DoctorProfile through `IDoctorProfileService`.
3. The registration page confirms that approval is required.
4. A doctor with Pending, Rejected, or Suspended status must not sign in. Only Approved doctors may enter the Doctor Dashboard.
5. Until Leqaa's EF-backed DoctorProfile service is merged and selected, newly registered doctor profiles are in the development Fake store and are not durable after application restart.

## 5. Admin workflow

1. Sign in using the Admin demo account.
2. Open the Admin Dashboard.
3. Review pending doctor applications and approve or reject them using the available admin actions.
4. Patient access actions must be protected by Admin authorization and service-level checks.
5. Doctor status persistence remains dependent on Leqaa's database-backed DoctorProfile service until integrated.

## 6. Notifications

- `INotificationFactory` creates notification payloads for appointment and prescription events.
- `INotificationService.PublishAsync` saves the inbox item first, then attempts delivery according to saved preferences.
- A delivery failure is logged and must not cause the feature that published the notification to fail.
- If a user turns **Appointment reminders** off, `AppointmentReminder` notifications are skipped entirely (no inbox item, push, SMS or email). All other notification types follow the In-app / Email / SMS switches.
- Notification text and the inbox show **Cairo (clinic) time**; the database stores UTC.
- Each notification carries a link: appointments open `/Appointments/Details/{id}`, prescriptions open the printable page `/Prescriptions/Print/{id}`.
- Email uses the SendGrid adapter when an API key and verified sender are configured; otherwise the development log sender is registered.
- SMS uses the Twilio adapter when Account SID, Auth Token, and E.164 From Number are configured; otherwise the development log sender is registered.
- Realtime delivery remains a log adapter until Mohamed's SignalR Hub / `IRealtimeNotifier` is integrated.

### Optional local provider configuration

Use .NET User Secrets. Never paste API credentials into tracked JSON files:

```bash
dotnet user-secrets init --project src/MediCare.Web
dotnet user-secrets set "Notifications:SendGrid:ApiKey" "<SENDGRID_API_KEY>" --project src/MediCare.Web
dotnet user-secrets set "Notifications:SendGrid:FromEmail" "<VERIFIED_SENDER_EMAIL>" --project src/MediCare.Web
dotnet user-secrets set "Notifications:Twilio:AccountSid" "<TWILIO_ACCOUNT_SID>" --project src/MediCare.Web
dotnet user-secrets set "Notifications:Twilio:AuthToken" "<TWILIO_AUTH_TOKEN>" --project src/MediCare.Web
dotnet user-secrets set "Notifications:Twilio:FromNumber" "+<TWILIO_NUMBER>" --project src/MediCare.Web
```

## 7. Validation and security notes

- Phone numbers must be international E.164 numbers, for example `+201001234567`.
- Passwords in Identity must satisfy the configured policy: 8+ characters, uppercase, lowercase, digit, and non-alphanumeric character.
- Profile fields are validated on the server: gender must be Female/Male/Other, blood type one of A+, A-, B+, B-, AB+, AB-, O+, O-, birth date not in the future, allergies up to 500 characters, medical history up to 4000 characters.
- Deactivating a patient (Admin) rotates the user's security stamp; an already signed-in session is rejected within about one minute.
- Mutating MVC actions must use anti-forgery validation and appropriate role authorization.
- Patient profile access is resolved from the signed-in user's ID; users cannot choose another patient's ID to edit another profile.
- Keep the Development Fake Role Switcher only for development testing. It must not replace an authenticated Identity principal.
- The production environment must not seed development demo accounts.

## 8. Current integration boundary

The account and patient EF services, database-backed notification inbox/preferences, NotificationFactory, SendGrid and Twilio adapters are Malak-owned. Doctor profile persistence/status transitions are supplied by Leqaa. Booking/appointment services and SignalR Hub are supplied by Mohamed. Shared layout bell/Toast and the authorization helper are coordinated with Natalie. Other feature flags may continue to select Fake services while team integration is in progress.

## 9. Test commands

From the solution root:

```bash
dotnet restore MediCare.sln
dotnet build MediCare.sln --no-restore
dotnet test MediCare.sln --no-build
```

The unit tests use SQLite in-memory databases and a captured HTTP handler; they do not send real SMS or email and do not require provider credentials.
