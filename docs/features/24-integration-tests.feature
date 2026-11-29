Feature: Support service integration tests against a real database
  The Support service runs in memory against a PostgreSQL 16 container.
  The init scripts from tsqr-deploy create the schema.
  Each scenario uses its own community, so the seed data does not change the results.

  Background:
    Given the support database was created from the tsqr-deploy support init scripts

  @unit @REQ-1 @REQ-2 @REQ-14
  Scenario: The integration tests run only in the integration gate
    Given the integration test project TSQR.Support.IntegrationTests is in the solution
    When the unit gate runs with the filter that excludes "Integration"
    Then no integration test runs

  @unit @REQ-3
  Scenario: The fixture fails clearly when the init scripts are missing
    Given TSQR_DEPLOY_INFRA_DIR is not set and no tsqr-deploy folder is next to the repository
    When the integration fixture looks for the support init scripts
    Then the fixture fails with a message that names the searched folders

  @unit @REQ-13
  Scenario: The support init scripts can run again
    When the support init scripts run a second time
    Then every script completes without an error

  @unit @REQ-4
  Scenario: A member submits a ticket
    Given a member of community C with an e-mail address
    When the member submits a ticket with a subject, a category, a description and the priority High
    Then the ticket is stored in community C with the status Open
    And the ticket shows the submitted fields, the member's e-mail address and the member's identity

  @unit @REQ-5
  Scenario: The ticket list is paginated and scoped to the community
    Given three tickets were submitted in community C
    When a member of community C lists the tickets with page 1 and page size 2
    Then the two newest tickets are returned
    And page 2 returns the oldest ticket
    And a member of another community gets no tickets

  @unit @REQ-8
  Scenario: Support staff move a ticket to in progress
    Given an open ticket in community C
    When support staff of community C move the ticket to InProgress and assign it to "Agent One"
    Then the ticket has the status InProgress and the assignee "Agent One"

  @unit @REQ-6
  Scenario: Support staff create an incident
    Given support staff of community C
    When the staff create an incident for a service with a duration of 90 minutes and the team "Platform"
    Then the incident is stored in community C with the status Investigating and every submitted field

  @unit @REQ-7
  Scenario: The incident list is paginated by occurred-on date
    Given incidents in community C that occurred on 2026-01-01, 2026-01-02 and 2026-01-03
    When support staff of community C list the incidents with page 1 and page size 2
    Then the incidents of 2026-01-03 and 2026-01-02 are returned
    And page 2 returns the incident of 2026-01-01

  @unit @REQ-9
  Scenario: A stale incident version causes a conflict
    Given an investigating incident in community C
    And another request changes the incident after the escalation loads it
    When support staff of community C escalate the incident
    Then the response is a conflict with a problem body for the entity Incidents
    And the incident is still Investigating

  @unit @REQ-10
  Scenario: Support staff without a community claim cannot create an incident
    Given a signed token with the support.manage permission and no community claim
    When the caller creates an incident
    Then the response is forbidden

  @unit @REQ-10
  Scenario: A user without a community claim cannot submit a ticket
    Given a signed token without a community claim
    When the caller submits a ticket
    Then the response is forbidden

  @unit @REQ-11
  Scenario: A member without the support.manage permission cannot create an incident
    Given a member of community C without the support.manage permission
    When the member creates an incident
    Then the response is forbidden

  @unit @REQ-12
  Scenario: A caller without a valid token cannot submit a ticket
    Given a caller with no token or with a token signed by an unknown key
    When the caller submits a ticket
    Then the response is unauthorized
