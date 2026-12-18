# Paving Service Request and Job Management System

A homeowner requests paving work, the office sets a date and estimate, and the assigned crew reports progress. This Dynamic Web Development project uses ASP.NET Core MVC on .NET 8, Razor views, ASP.NET Core Identity and Entity Framework Core with SQLite. Staff can check the forecast for a scheduled job through Open-Meteo.

## Run locally

Use fictional data. The classroom sign-ins are shared. The first package restore needs internet access.

1. Extract the entire ZIP or clone this repository. Install the .NET 8 SDK and Visual Studio 2022 with the **ASP.NET and web development** workload.
2. Open `PavingServiceManagement.sln` and let NuGet restore the dependencies.
3. Select the **http** launch profile and press **Ctrl+F5**. Open [the local home page](http://localhost:5034) if it does not appear automatically.

Alternatively, run these commands from the folder containing the project file with the .NET 8 SDK installed.

```sh
dotnet restore PavingServiceManagement.sln
dotnet run --project PavingServiceManagement.csproj --launch-profile http
```

On first launch, the app creates `App_Data/paving.db` and local sign-in keys. Later launches reuse that folder. No separate database server, manual SQL or API key is required. Use a fresh folder for this version. The app initializes a new database with `EnsureCreatedAsync` and has no migration path for old schemas.

## Try the different roles

All three local **Development** accounts use the demo password `Paving123!`. Public registration creates a customer account. Sign out between roles.

| Access | Account | What to try |
| --- | --- | --- |
| Guest | Signed out | Request a service and keep the reference number. The office receives the request. |
| Customer | `customer@example.com` | Submit a request while signed in. Filter personal requests, edit or cancel a new request, and check a scheduled date, price and progress. |
| Administrator | `admin@example.com` | Review all requests, delete an eligible duplicate after confirmation, schedule a job, assign an employee or edit a schedule. |
| Employee | `employee@example.com` | Open an assigned job, check the forecast, update progress and add internal notes. |

**Quick walkthrough.** Create a guest request called “Demo Duplicate” and a separate signed-in customer request for “Jordan Lee” at `12 Sample Lane, New York, NY 10001`. Use `202-555-0147` and `customer@example.com` for fictional contact information. Edit Jordan's request, then use the administrator account to delete the guest duplicate and schedule Jordan's job for tomorrow. Select the employee, enter `2500` and choose **Save job**. Sign in as the employee to update progress. Return as the customer to see the status without the crew's private notes.

## Where to look

| Component | Responsibility |
| --- | --- |
| `Program.cs`, `Data/` | Register services and routes, configure Identity, create tables and initialize roles. |
| `Models/` | Separate editable form fields from saved request and job data. |
| `Controllers/RequestsController.cs` | Validate, create, read, edit and delete requests. Check ownership and status on the server. |
| `Controllers/JobsController.cs` | Assign work, limit employee access, load forecasts and save job and request progress together. |
| `Views/`, `wwwroot/css/site.css` | Render Razor forms and role-specific pages. At 780 px or less, record rows become labeled cards. |
| `Services/WeatherService.cs` | Look up a US ZIP code, request the forecast, parse JSON and cache successful results for 15 minutes. |

### Data and weather

A request can have one job. Cancellation keeps the record. Permanent deletion requires an administrator and a new or cancelled request with no job. A guest's contact email does not grant account access. Employee access is scoped to assigned jobs.

Job details use a trailing five-digit US ZIP code or the value entered in **Forecast ZIP code**. The [Open-Meteo geocoding API](https://open-meteo.com/en/docs/geocoding-api) receives the ZIP. The [forecast API](https://open-meteo.com/en/docs) receives coordinates. Staff see daily lows, highs and precipitation probability for up to seven days, with the matching work date highlighted. If the service is offline, staff can still update jobs. Weather data by [Open-Meteo](https://open-meteo.com/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Location data by GeoNames.

## Review and setup notes

- [Functional checks](VERIFICATION.md) cover CRUD, authorization, persistence, weather and responsive layout.
- [Hosting configuration](HOSTING.md) describes an optional single-instance setup. The included launch URL runs on the local computer.
- The `docs/` folder preserves the earlier Part II proposal and wireframes. The current application and run instructions are described here.

This course demo stores the latest job notes and update information. It does not send estimates by email, process payments or maintain a full change history. Before business use, review dependencies, backups, account recovery, privacy, abuse prevention and the weather provider's commercial terms.
