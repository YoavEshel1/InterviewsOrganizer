# Interview Organizer

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 21.1.0.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Companies

When no company is selected, the first company in the list opens automatically.
An explicit company URL takes precedence, and automatic selection is paused while
creating a company. If the company list cannot be loaded, use **Try again**.

## Interviews

Select a position to view and edit its interviews. Adding an interview creates a local draft
with today's date and an OK feeling; it is sent to the server only when saved. Interview
requests use the nested `/api/positions/{positionId}/interviews` API.

The application confirms before deleting interviews or positions and before discarding
unsaved company, position or interview changes. Refreshing or closing the page uses the
browser's native unsaved-changes warning.

## Positions

The company sidebar and selected company's position list share a per-company
`httpResource` owned by `PositionService`. Loading the sidebar requests positions
once per company; selecting that company reuses the same resource. Successful
position writes refresh it, while failed writes leave its current data unchanged.
Fetch failures are displayed with a retry option. The resources are scoped to the
company workspace and are discarded when it is destroyed.

The first position is selected after the list loads when no position is selected.
Automatic selection waits while a position draft is open. On mobile, the list
remains visible until the user opens a position.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
