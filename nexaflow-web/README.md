# NexaFlow — Frontend

The React and TypeScript frontend for **NexaFlow**, a full-stack business management platform.

The application provides a responsive interface for customer management, inventory, CRM activities, business tasks, analytics, and an AI assistant.

## Technology Stack

| Technology | Purpose |
|---|---|
| React 19 | User interface |
| TypeScript | Type-safe development |
| Vite 8 | Development server and bundling |
| Tailwind CSS 4 | Styling |
| React Router | Client-side navigation |
| Axios | Backend API communication |
| Lucide React | Icons |
| React Markdown | AI response rendering |
| Vitest | Frontend testing |
| React Testing Library | Component testing |

## Features

- Customer and inventory management
- Customer activity CRM
- Business task management
- Analytics dashboard
- AI Assistant with Markdown rendering
- Dark and light themes
- Responsive navigation and layout
- Resizable AI chat interface
- Route-level lazy loading

## Getting Started

### 1. Install dependencies

From the `nexaflow-web` directory:

```bash
npm install
```

### 2. Start the backend

The frontend requires the NexaFlow ASP.NET Core API.

From the repository root:

```bash
dotnet run --project NexaFlow.API --launch-profile http
```

The backend normally runs at:

`http://localhost:5102`

### 3. Configure API communication

The frontend communicates with the ASP.NET Core API through the shared Axios client in
`src/services/api.ts`. The published repository snapshot may contain development-oriented
configuration; verify the API origin and deployment environment before running it outside
your local machine. Never commit credentials, private API keys, or production connection
details.

## 4. Start the frontend

```bash
npm run dev
```

Vite normally serves the application at:

`http://localhost:5173`

## Available Commands

| Command | Description |
|---|---|
| `npm run dev` | Start the development server |
| `npm run build` | Type-check and build for production |
| `npm run preview` | Preview the production build |
| `npm run lint` | Run ESLint |
| `npm run test` | Run Vitest |
| `npm run test:run` | Run tests once |
| `npm run test:coverage` | Run tests with coverage |

## Application Architecture

The frontend uses reusable React components, TypeScript, shared API services, and modular application features.

Its design emphasizes:

- Reusable interface components
- Consistent styling and design tokens
- Separation of UI and API communication
- Maintainable state and component logic
- Responsive layouts
- Route-level lazy loading

## API Integration

The frontend communicates with NexaFlow's REST API through Axios.

The backend provides endpoints for:

- Customers
- Products and inventory
- Customer activities
- Business tasks
- Analytics
- AI Assistant

Swagger documentation is available when the backend runs in Development:

`http://localhost:5102/swagger/index.html`

## Testing and Code Quality

Run:

```bash
npm run lint
npm run build
npm run test:run
```

The project uses ESLint, TypeScript, and Vitest to support maintainability and automated verification.

The GitHub Actions workflow currently runs frontend lint and production build checks.

## Development Status

This README describes the frontend source currently published in this repository. The public branch is an older snapshot and does not yet include the subsequent Phase 6 authentication, account-security, and workspace-management implementation. Treat the README and source on this branch as a snapshot, not as a complete description of the latest local project. The application is intended for development and portfolio demonstration; production readiness must be assessed against the reconciled, current source and deployment configuration.

## Main Project

See the [NexaFlow repository README](../README.md) for backend setup, database configuration, API documentation, and full project information.
