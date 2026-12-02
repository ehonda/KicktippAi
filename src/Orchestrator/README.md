# Orchestrator

The Orchestrator is a console application that leverages all components to generate predictions, typically for the current match day. It includes Firebase database integration for prediction persistence and analytics.

## Features

- **Match Prediction**: Generate AI-powered predictions using OpenAI models
- **Database Integration**: Store and retrieve predictions using Firebase Firestore
- **Kicktipp Integration**: Automatically place predictions on Kicktipp platform
- **Smart Caching**: Check existing predictions before generating new ones
- **Comprehensive Logging**: Track prediction generation and placement

## Commands

### `matchday`
Generates predictions for the current matchday with database integration.

**Workflow:**
1. Load current matchday matches from Kicktipp
2. Check database for existing predictions
3. Generate new predictions only for matches without existing predictions
4. Save new predictions to database before placing bets
5. Place all predictions (existing + new) on Kicktipp

**Usage:**
```bash
dotnet run -- matchday <model> [options]
```

**Example:**
```bash
dotnet run -- matchday gpt-4o-2024-08-06
dotnet run -- matchday o4-mini --verbose
```

### `bonus`
Generates bonus predictions.

**Usage:**
```bash
dotnet run -- bonus <model> [options]
```

**Example:**
```bash
dotnet run -- bonus gpt-4o-2024-08-06
dotnet run -- bonus o4-mini --verbose
```

## Options

- `<model>`: The OpenAI model to use for prediction (e.g., gpt-4o-2024-08-06, o4-mini)
- `-v, --verbose`: Enable verbose output to show detailed information
- `--with-justification`: Include concise reasoning text for each prediction (incompatible with `--agent` mode)

## Configuration

The application uses environment variables for configuration. Create a `.env` file in the secrets directory or set environment variables directly.

## Environment Variables

The Orchestrator requires the following environment variables to be set:

### Required

- `OPENAI_API_KEY`: Your OpenAI API key
- `KICKTIPP_LOGIN_COOKIE` holds the value of the persistent `login` cookie for the intended Kicktipp account.

### Optional (Firebase Database)

- `FIREBASE_PROJECT_ID`: Your Firebase project ID
- `FIREBASE_SERVICE_ACCOUNT_JSON`: Firebase service account key (JSON content)

**Note:** If Firebase variables are not set, the application will run without database features (predictions won't be saved/retrieved).

### Loading Credentials

Sign in to Kicktipp in your browser and copy the value of its `login` cookie.
Store it in the appropriate secrets file. Renew it when Kicktipp rejects the
session. See the [Actions setup guide](../../.github/SETUP.md#provision-kicktipp-cookies-before-merging) for participant-specific CI secrets.

At startup, the application loads the base `.env` file at
`../KicktippAi.Secrets/src/Orchestrator/.env` when it exists, then loads
Firebase credentials from the existing process environment or
`../KicktippAi.Secrets/src/Orchestrator/firebase.json`.

Ordinary `matchday`, `bonus`, `verify`, and `verify-bonus` commands then look
for `../KicktippAi.Secrets/src/Orchestrator/.env.<posting-community>`. When the
sibling file exists, its `KICKTIPP_LOGIN_COOKIE` replaces
the base value before the Kicktipp client is created. When it is absent, the
already loaded environment remains unchanged. The posting `community` selects
credentials; `community-context` never does. This distinction is required for
an arena command that posts to `ehonda-ai-arena` while reusing `pes-squad`
context.

When multiple participants post to the same community, pass
`--kicktipp-credential-profile <participant-profile>`. The loader then selects
`.env.<posting-community>.<participant-profile>` and validates the profile as a
lowercase path-safe slug. Bundesliga 2026/27 uses:

- `.env.ehonda-ai-arena.gpt-5-6-sol-xhigh`;
- `.env.ehonda-ai-arena.gpt-5-6-sol-high`;
- `.env.ehonda-ai-arena.gpt-5-6-luna-medium`; and
- `.env.ehonda-ai-arena.gpt-5-6-terra-xhigh`.

The option is available on `matchday`, `bonus`, `verify`, `verify-bonus`, and
`collect-context profile`. Omit it for ordinary community profiles such as
`.env.pes-squad`, `.env.schadensfresse`, and `.env.relaxdays-tippt`.

`prepare-community-to-date` similarly uses
`.env.<community-context>` because that command's community context is also its
Kicktipp source. Credential values are never written to logs.

For Bundesliga 2026/27, the base `.env` remains the
`ehonda-dev-buli-2627` development source and `.env.ehonda-ai-arena` is
reserved for the Luna/none validation/challenger participant. It is not reused
for another arena participant. See the
[authoritative community matrix](../../docs/onboarding-bundesliga-2026-27/community-onboarding.md).

**Example `.env` file:**

```env
OPENAI_API_KEY=sk-your-openai-api-key
KICKTIPP_LOGIN_COOKIE='your-login-cookie-value'
FIREBASE_PROJECT_ID=your-firebase-project-id
```

**Example `firebase.json` file:**

```json
{
  "type": "service_account",
  "project_id": "your-firebase-project",
  "private_key_id": "...",
  "private_key": "-----BEGIN PRIVATE KEY-----
...
-----END PRIVATE KEY-----
",
  "client_email": "your-service-account@your-project.iam.gserviceaccount.com",
  "client_id": "...",
  "auth_uri": "https://accounts.google.com/o/oauth2/auth",
  "token_uri": "https://oauth2.googleapis.com/token"
}
```

## Architecture

### Dependencies

- Integration with all existing components (Core, KicktippIntegration, OpenAiIntegration, ContextProviders.Kicktipp)
- Dependency injection setup for all services
- Orchestration logic for prediction generation
