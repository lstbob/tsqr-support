Feature: Incidents
  An admin reports, escalates and resolves incidents. Callers read them in the uptime list.

  @e2e @api @REQ-16
  Scenario: A reported incident is listed
    Given I have reported an incident for the service "E2E Service A"
    When I send a GET request to "/api/uptime/incidents"
    Then the response status is 200
    And the response JSON array contains the reported incident
    And the listed reported incident has "status" equal to "Investigating"

  @e2e @api @REQ-17
  Scenario: An admin escalates and resolves an incident
    Given I have reported an incident for the service "E2E Service B"
    When I escalate the reported incident
    Then the response status is 200
    When I resolve the reported incident
    Then the response status is 200
    When I send a GET request to "/api/uptime/incidents"
    Then the listed reported incident has "status" equal to "Resolved"

  @e2e @api @REQ-18
  Scenario: An incident cannot be escalated twice
    Given I have reported an incident for the service "E2E Service C"
    When I escalate the reported incident
    Then the response status is 200
    When I escalate the reported incident
    Then the response status is 400

  @e2e @api @REQ-19
  Scenario: A caller that is not signed in cannot report an incident
    Given I am not signed in
    When I send a POST request to "/api/incidents" with body:
      """
      {"serviceName": "E2E Service D", "durationMinutes": 15, "description": "An incident from the e2e suite.", "assignedTeam": "E2E Support Team"}
      """
    Then the response status is 401

  @e2e @api @REQ-20
  Scenario: The page size limits the incident list
    Given I have reported an incident for the service "E2E Service E"
    And I have reported an incident for the service "E2E Service F"
    When I send a GET request to "/api/uptime/incidents?page=1&pageSize=1"
    Then the response status is 200
    And the response JSON array has 1 items
