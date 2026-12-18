# Resilience - PatientOnLine
## Why
Retry storm or looping client must not hammer SQL or queue Prescription Critical behind noise. Rate limit protects DB, 429 gives clear retry signal vs timeout/500.
## Realtime scenario
Portal outage, agents retry repeatedly. First 10 triage/min per IP succeed, excess 429, window resets 60s, critical ticket then succeeds without restart.
## Day19 proof local
Burst 15 POST /api/support/triage: 201 x10 (T-1901..T-1910), 429 x5 (T-1911..T-1915). Wait 65s, T-1916 Prescription Critical 95 Rules recovered.
## Trade-off
10/min per IP may throttle shared NAT office. Production tune: per-user/token limit, higher for SupportAgent, alert on 429 surge in AppRequests Q2.
## Related
LLM fallback Day16, observability Q2 auth/429/500 Day18.
