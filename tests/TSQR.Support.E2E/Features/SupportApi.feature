@e2e
Feature: Support API through the gateway
  The gateway routes the ticket and incident endpoints to the Support service.
  The seeded admin has a community and the support.manage permission.

  @api @REQ-12
  Scenario: A caller without a token cannot submit a ticket
    Given I am not signed in
    When I send a POST request to "/api/tickets" with body:
      """
      { "subject": "E2E ticket", "category": 1, "description": "E2E ticket description.", "priority": 3 }
      """
    Then the response status is 401

  @api @REQ-6
  Scenario: Support staff create an incident
    Given I am signed in as the admin
    When I send a POST request to "/api/incidents" with body:
      """
      { "occurredOn": "2026-01-01T00:00:00Z", "serviceName": "E2E Service", "durationMinutes": 90, "description": "E2E incident description.", "assignedTeam": "Platform" }
      """
    Then the response status is 200
    And the response JSON has "id"

  @api @REQ-7
  Scenario: The incident list is paginated
    Given I am signed in as the admin
    When I send a GET request to "/api/uptime/incidents?page=1&pageSize=1"
    Then the response status is 200

  @api @REQ-15
  Scenario: The support health check answers through the gateway
    When I send a GET request to "/api/support/health"
    Then the response status is 200
