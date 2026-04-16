# Bruno — PRTracker API

Open this folder (`bruno/prtracker-api`) as a Bruno collection.

## Local environment

1. Copy repo root [`.env.example`](../.env.example) → `.env` and [`.env.secrets.example`](../.env.secrets.example) → `.env.secrets`.
2. In Bruno **Local** environment, set `devPassword` to the same value as `DevSeed__UserPassword` in `.env.secrets` (do not commit real values).
3. Ensure `baseUrl` matches your API (default `http://localhost:5000`).

## Run smoke tests (CLI)

From this directory, with [Bruno CLI](https://docs.usebruno.com/) installed:

```bash
bru run --env Local --tags smoke --env-var devPassword=YOUR_LOCAL_DEV_PASSWORD
```

Or set `devPassword` in `environments/Local.bru` locally (file is committed with placeholder only).

## Notes

- Mutating requests require the `X-CSRF` header when session cookies are present. The `dev-login` request stores `csrf` from `Set-Cookie` via a post-response script for subsequent requests.
- `workspaces/unauthorized-list` expects **401** and is ordered **before** `dev-login` in the default sequence.
