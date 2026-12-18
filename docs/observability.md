# Observability - PatientOnLine
Workspace: log-learn-500 (44d77742-6684-4798-8a12-a67ed1475acb)
Note: Workspace-based App Insights. Query AppTraces/AppRequests, NOT classic traces/requests. Wrong table = false empty dashboard.
Wait 2-3 min after triage before stopping app, telemetry buffers flush periodically.

## Q1 Why: Is surge Data Sync, Prescription, or LLM Fallback? Owner decision.
AppTraces | where TimeGenerated > ago(7d) | where Message contains 'TriageSource=' | parse Message with * 'TriageSource=' Source ' TicketId=' TicketId ' Category=' Category | summarize Count=count() by Category, Source

## Q2 Why: Auth attack, expired tokens, rate limit, or server errors?
AppRequests | where TimeGenerated > ago(7d) | where ResultCode in ('401','403','429','500') | summarize Count=count() by Name, ResultCode

## Q3 Why: Triage latency p95, SQL wake-up vs real degradation?
AppTraces | where TimeGenerated > ago(7d) | where Message contains 'DurationMs=' | parse Message with * 'DurationMs=' DurationMs:int ' ' * | summarize AvgMs=avg(DurationMs), P95Ms=percentile(DurationMs,95), MaxMs=max(DurationMs), Count=count()

## Realtime scenario
2 AM portal-empty spike: Q1 Data Sync/Llm surge = device sync issue L3. Q1 Fallback surge = LLM down. Q2 401 surge = auth/security. Q3 p95 spike = SQL/performance.
Day18 proof: Q1 Data Sync/Llm=1, Q2 none, Q3 Avg625ms P95 728ms.
