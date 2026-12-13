# Business Esbjerg Holiday

A holiday management system for Business Esbjerg. Employees can request holiday and check their balance in hours. The accountant approves or declines requests, and approved holidays appear in a shared calendar.

| Application | Link |
|---|---|
| Client | https://business-esbjerg-holiday.fly.dev |
| API (Swagger) | https://business-esbjerg-holiday-api.fly.dev/swagger |

Login credentials for all three roles are provided on WISEflow.

## How it works

Each employee has a weekly work schedule. Changes take effect on a Monday, and previous schedules are kept for historical calculations. When the schedule changes, the remaining holiday hours are recalculated to preserve the number of holiday days.

Employees earn holiday in two separate accounts (weeks 1-5 and week 6). Holiday is requested in whole days and calculated in hours based on the employee's schedule. Weekends and days off are excluded.

Pending requests reserve the required hours. The accountant reviews the requests and any warnings before approving or declining them. Cancellations also require approval.

The API calculates balances when requested, allowing employees to check their balance today or up to two years ahead.

### Holiday rules

- A full-time employee earns holiday based on an average of 7.4 hours per day (37 / 5). A day off costs the actual working hours of that day, usually 7.5 hours from Monday to Thursday and 7 hours on Friday.
- Employees can borrow up to one week of holiday from weeks 1-5. The balance must be zero or positive on 31 August. Week 6 does not allow debt.
- The accountant sees a warning when an employee requests fewer than five working days from weeks 1-5. The request can still be approved.
- Holiday transfers are disabled by default. If enabled by the owner, employees can request to transfer up to one week from weeks 1-5.

## Current state

The application is deployed and supports holiday requests, approvals, cancellations, transfers, balance calculations and a shared calendar.

### Known bugs and limits

- Approved holidays are not checked again when an employee's work schedule changes. This can result in a negative balance on 31 August.
- Holiday requests that cross into September may skip the balance check for the preceding 31 August.
- Employees cannot withdraw pending requests.
- User accounts cannot be edited or deleted. Only work schedules and employment end dates can be updated.
- Setting an employment end date does not automatically disable login.
- The Holiday rules page can display new earning rates before they take effect. Calculations use the rates from 1 September for weeks 1-5 and 1 January for week 6.

## Security and authorization

The application uses role-based authorization. All authenticated users can view the shared calendar and days off.

| Role | Permissions |
|---|---|
| Employee | View personal balances and requests, request holiday, cancellations and transfers. |
| Accountant | Approve or decline requests, view all employee balances, view users and manage work schedules. |
| Owner | Create users, set employment end dates, manage work schedules, holiday rules and days off. |

The system allows one owner and one accountant. The accountant uses a separate employee account for personal holiday requests.

### Authentication

- Passwords are hashed using Argon2id with a unique random salt.
- Users receive a JWT valid for one hour after login.
- The API checks the user's identity and role before granting access.
- Production secrets are stored using Fly.io secrets.

## Testing

The project used Test-Driven Development (TDD) for the holiday rules and Test Last (TL) for the API and frontend.

The project contains 23 automated tests.

| Type | Tests | Coverage |
|---|---|---|
| Unit (xUnit) | 10 | Holiday calculations, balances, debt, warnings and transfers |
| Integration (xUnit) | 10 | Authentication, authorization, users, schedules, requests and settings |
| E2E (Playwright) | 3 | Application startup, incorrect login and the holiday request and approval process |

Integration tests use a separate PostgreSQL database. E2E tests run in Chromium, Firefox and WebKit, with the full holiday approval process tested in Chromium only.

GitHub Actions runs the tests on every push to main and every pull request targeting main.

## Development process

GitHub Projects was used to manage tasks on a Kanban board with three stages: Backlog, In Progress and Done.

Each issue had a separate branch and a linked pull request. As this was an individual project, each pull request was reviewed by the developer, with a review comment added before merging.

The main branch was protected, requiring all three GitHub Actions checks (Backend, Frontend and E2E) to pass before merging.

### Halfway through the project (03/12/2026)

7 out of 16 issues were completed, with login and authorization in progress.

![Kanban board halfway](images/board-halfway.png)

### End of the project

![Final Kanban board](images/board-end.png)

## Sustainability

The deployed login page was tested using Lighthouse in Chrome on 12/12/2026.

### Before

![Lighthouse before](images/lighthouse-before.png)

### Improvements

- Added a `<main>` element to improve accessibility.
- Added a meta description to improve SEO.
- Fixed the `robots.txt` response.

### After

![Lighthouse after](images/lighthouse-after.png)

| Category | Before | After |
|---|---|---|
| Performance | 100 | 100 |
| Accessibility | 97 | 100 |
| Best Practices | 100 | 100 |
| SEO | 83 | 100 |

### Resource usage

- Both applications automatically suspend when inactive.
- The client, API and database are hosted in Frankfurt to reduce network latency.
- The login page requires five requests and transfers approximately 123 KiB.

## Deployment

The client and API run as separate Docker containers on Fly.io. The PostgreSQL database is hosted on Render.

| Component | Hosting | Technology |
|---|---|---|
| Client | Fly.io | React and Bun |
| API | Fly.io | .NET 10 Web API |
| Database | Render | PostgreSQL 17 |

GitHub Actions automatically deploys both applications when all checks pass after a push to the main branch. Pull requests run the same checks without deploying.

Deployment tokens are stored in GitHub Secrets.

## Local setup

### Requirements

- .NET 10 SDK
- Bun
- Docker
- Node.js 20 or newer (E2E tests)

Start each terminal from the repository root.

### Database

```
docker compose up -d db
```

PostgreSQL automatically loads `schema.sql` on first startup.

### Backend

Replace the placeholders with a random JWT secret of at least 32 characters and an owner password.

```
cd server/Api
dotnet user-secrets set "DB" "Host=localhost;Port=5432;Database=holiday;Username=postgres;Password=postgres"
dotnet user-secrets set "JwtSecret" "<jwt-secret>"
dotnet user-secrets set "OwnerEmail" "owner@businessesbjerg.com"
dotnet user-secrets set "OwnerPassword" "<owner-password>"
dotnet run --launch-profile http
```

Swagger: http://localhost:5252/swagger

### Frontend

Open a second terminal and run:

```
cd client
bun install
bun run dev
```

Client: http://localhost:3000

### Unit and integration tests

Integration tests reset the test database before each test class.

```
docker compose up -d --wait test-db
dotnet test server/Holiday.slnx
```

### E2E tests

Stop the running API first. The following commands reset the test database and delete its existing test data.

```
docker compose rm -sfv test-db
docker compose up -d --wait test-db
dotnet run --project server/Api --launch-profile e2e
```

In a second terminal:

```
cd tests/E2ETests
npm ci
npx playwright install
npx playwright test
```

## Tech stack

| Component | Technologies |
|---|---|
| Frontend | React 19, TypeScript, React Router, Bun |
| Backend | C#, .NET 10 Web API, NSwag (Swagger) |
| Database | PostgreSQL 17, Linq2DB |
| Authentication | JWT, Argon2id |
| Testing | xUnit, WebApplicationFactory, Playwright |
| Deployment | Docker, GitHub Actions, Fly.io, Render |

The TypeScript API client is generated from Swagger using `swagger-typescript-api`. Database classes are generated using Linq2DB.

All IDs are GUIDs, and data validation is performed on the server.

## Further work

- Recheck approved holidays when an employee's work schedule changes.
- Display the correct effective date for new holiday earning rates.
- Allow employees to withdraw pending requests and the owner to edit user details.
- Allow employers to cancel approved holidays and record the reason.
- Support sick leave before or during holidays and parental leave.
- Allow holiday transfers from week 6.
- Add predefined holiday rules and recurring days off.
- Reduce the amount of JavaScript loaded on the login page.

## Use of AI

- AI was used to understand Danish holiday legislation, holiday calculations and the differences between weeks 1-5 and week 6.

- AI also assisted with terminal commands, configuration and deployment steps for Fly.io and Render.

- During the final review, AI helped identify potential bugs and missing requirements, as well as brainstorm possible improvements. Each suggestion was reviewed before deciding whether to implement it.

- AI helped draft and proofread parts of `README.md` and check it against the exam requirements.

## References

- Anthropic. (2026). Claude (claude-opus-5-5) [Large language model]. https://claude.ai
- OpenAI. (2026). ChatGPT (GPT-6.2 Astra) [Large language model]. https://chatgpt.com