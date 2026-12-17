# PatientOnLine API — WCF to .NET 10 Modernization

Legacy WCF/WPF support workflow modernized to a secure, AI-enabled, CI/CD-deployed REST API on Azure.

## Problem
Manual triage, no auth, no persistence proof, manual zip deploys, no regression protection for clinical routing rules.

## Architecture
- .NET 10 REST API (PatientOnLine.Api) + xUnit evals (PatientOnLine.Api.Tests)
- JWT auth, SupportAgent role, rate limiting 10/min, validation
- EF Core + Azure SQL (PatientOnLineDb, serverless auto-pause)
- Rule-based triage + RAG runbook search (data-sync, prescription, login) with fallback
- Application Insights structured logging
- GitHub Actions: push -> eval tests (10 golden cases) -> publish -> Azure deploy
- Azure: rg-learn-500 centralindia, App Service F1 Free, cost Dec 2026 INR 72.27

## Proof
- GET /health -> Healthy, version per day (v2.2-Day15)
- POST /api/support/triage: 401 no token, 403 Viewer, 200 SupportAgent
- Persistence: POST T-1202 Critical Prescription -> GET round-trip on Azure SQL
- RAG: GET /api/support/runbooks/search?q=not+syncing -> Data Sync Runbook
- Evals: 10/10 golden cases gate every deploy

## Safety
RequiresHumanApproval always true. Prescription = Critical, L3 + Clinical, do NOT auto-correct. AI suggestion only, IEC 62304 note in every triage result.

## Run Locally
dotnet run --project PatientOnLine.Api
dotnet test PatientOnLine.slnx

## Deploy
Push to feature/migrate-to-rest. GitHub Actions runs evals, publishes linux-x64, deploys to patientonline-learn-500. Stop app after demo to save cost.

