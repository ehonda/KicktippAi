# GitHub Actions Setup Guide

Go to **Settings → Secrets and variables → Actions** in the repository to
configure these shared values.

| Name | GitHub setting | Usage |
| --- | --- | --- |
| `FIREBASE_PROJECT_ID` | Secret | Firebase project |
| `FIREBASE_SERVICE_ACCOUNT_JSON` | Secret | Firebase service account JSON |
| `OPENAI_API_KEY` | Secret | Prediction generation |
| `LANGFUSE_SECRET_KEY` | Secret | Production tracing |
| `LANGFUSE_PUBLIC_KEY` | Variable | Langfuse project |

### Provision Kicktipp cookies before merging

Sign in normally as each Kicktipp participant and complete browser verification.
Open that participant's prediction page to confirm their identity, then copy the
value of the `login` cookie from the browser's storage for `www.kicktipp.de`.
Store the value directly as the corresponding GitHub Actions secret. Use the
value by itself and keep it out of chat, logs, and version control.

The scheduled Bundesliga workflows use these eight secrets:

- `PES_SQUAD_KICKTIPP_LOGIN_COOKIE`
- `SCHADENSFRESSE_KICKTIPP_LOGIN_COOKIE`
- `RELAXDAYS_TIPPT_KICKTIPP_LOGIN_COOKIE`
- `EHONDA_AI_ARENA_GPT_5_6_SOL_XHIGH_KICKTIPP_LOGIN_COOKIE`
- `EHONDA_AI_ARENA_GPT_5_6_SOL_HIGH_KICKTIPP_LOGIN_COOKIE`
- `EHONDA_AI_ARENA_GPT_5_6_LUNA_MEDIUM_KICKTIPP_LOGIN_COOKIE`
- `EHONDA_AI_ARENA_GPT_5_6_TERRA_XHIGH_KICKTIPP_LOGIN_COOKIE`
- `EHONDA_AI_ARENA_GPT_5_6_LUNA_NONE_KICKTIPP_LOGIN_COOKIE`

Other community workflows use the exact secret named in their YAML file.
For local runs, set `KICKTIPP_LOGIN_COOKIE` in the corresponding
[Orchestrator profile](../src/Orchestrator/README.md#loading-credentials).

## Validate and monitor

Confirm each cookie with a read-only GET to the intended community's
`/tippabgabe` page and check that the returned page identifies the expected
participant. Use a fresh HTTP client with only that cookie to test session
reuse. The [pes-squad probe](https://github.com/ehonda/KicktippAi/actions/runs/46836197574)
verified this from a GitHub-hosted runner.

The [Bundesliga production matchday workflow](workflows/buli2627-production-live-matchday.yml)
uses cron `7 2,9 * * *`, which schedules runs at 02:07 and 09:07 UTC. It collects
context before running prediction checks and any needed submissions. Use its
Actions run summary to identify the first failing job and affected participant.
The [workflow guide](workflows/README.md) records the current routing.

If Kicktipp rejects a session, sign in again as the affected participant and
replace that participant's secret. Recheck the page with a read-only GET before
the next scheduled run. Update the corresponding local profile if you use it.
