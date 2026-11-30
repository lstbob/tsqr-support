# Requirements

- REQ-1 (ubiquitous): The Support service solution shall contain the integration test project TSQR.Support.IntegrationTests.
- REQ-2 (event): When the integration test fixture starts, the Support service shall run in memory through WebApplicationFactory against a PostgreSQL 16 Testcontainers database that the '*-support*.sql' init scripts from tsqr-deploy/infra created.
- REQ-3 (unwanted): If the support init scripts are not in TSQR_DEPLOY_INFRA_DIR or in ../tsqr-deploy/infra, then the Support service integration fixture shall fail with a message that names the searched folders.
- REQ-4 (event): When a member with a valid community_id claim submits a ticket, the Support service shall store the ticket in that community with every submitted field, the submitter sub and the status Open.
- REQ-5 (event): When a caller lists tickets with page and pageSize, the Support service shall return only the tickets of the caller's community, newest first, with at most pageSize items.
- REQ-6 (event): When a caller with support.manage creates an incident, the Support service shall store the incident in the caller's community with the status Investigating.
- REQ-7 (event): When a caller lists incidents with page and pageSize, the Support service shall return only the incidents of the caller's community, ordered by occurred-on date descending, with at most pageSize items.
- REQ-8 (event): When a caller with support.manage moves a ticket to InProgress with an assignee, the Support service shall store the new status and the assignee.
- REQ-9 (unwanted): If the incident row changed after the command loaded it, then the Support service shall return HTTP 409 with a problem body that names the entity Incidents and keep the stored row unchanged.
- REQ-10 (unwanted): If an authenticated token has no valid community_id claim, then the Support service shall return HTTP 403 on every endpoint that is not anonymous.
- REQ-11 (unwanted): If a token with a valid community_id claim does not have the support.manage permission, then the Support service shall return HTTP 403 on the incident commands.
- REQ-12 (unwanted): If a request to a protected endpoint has no token or a token signed by an unknown key, then the Support service shall return HTTP 401.
- REQ-13 (event): When the support init scripts run a second time on the same database, the Support service integration fixture shall complete without an error.
- REQ-14 (ubiquitous): The Support service shall give every test in TSQR.Support.IntegrationTests a fully qualified name that contains 'Integration'.
- REQ-15 (event): When a caller sends GET /api/support/health through the gateway, the Support service shall return HTTP 200.
