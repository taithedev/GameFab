# GameFab — 0.1.0 development preview

Independent Unity game backend using Node.js and Neon PostgreSQL. Not a drop-in PlayFab replacement.

## Start
1. Use the dedicated GameFab Neon project (or create a database and execute db/schema.sql).
2. Set DATABASE_URL to the pooled SSL connection string, RESEND_API_KEY to a transactional email key, EMAIL_FROM to a verified sender, PUBLIC_URL to your HTTPS dashboard origin.
3. Run npm install, npm run check, npm start. Open http://localhost:3000 for local development. Deploy the Dockerfile to a Node host and configure zuzify.lol DNS there. No credentials belong in Git or Unity.
4. In Unity Package Manager add package from Git URL: https://github.com/taithedev/GameFab.git?path=/unity/com.zuzify.gamefab

## Features
Email verification, developer UUID, studio and title memberships, emailed expiring invitations, title dashboard, currency and permanent cosmetics catalog, atomic purchases, player sessions and restricted versioned CloudScript actions. CloudScript supports echo, grantCurrencyOnce and grantItemOnce; no arbitrary JavaScript or PlayFab compatibility. Device secrets must be kept private; use platform secure storage. No recovery or platform identity verification in this preview.

## Production gates
Do not migrate live players until auth, migration/reconciliation, data retention, rate limiting across instances, abuse prevention, backups, session cleanup, email delivery, Unity builds, load testing and tenant isolation have been independently validated. The single-process rate limiter is for development. No production SLA or capacity claim. No player data has been imported. A full PlayFab import and account linking flow is not implemented. Restrict public enrollment for a private beta. Use separate staging credentials and avoid storing real player PII until privacy review.
