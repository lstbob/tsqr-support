Feature: Ticket lifecycle
  An admin moves a ticket through Open, InProgress, Resolved and Closed.

  @e2e @api @REQ-9
  Scenario: An admin starts work on an open ticket
    Given I have submitted a ticket with subject "E2E: start work"
    When I change the submitted ticket to status 2
    Then the response status is 200
    When I send a GET request to the submitted ticket
    Then the response JSON "status" is "InProgress"

  @e2e @api @REQ-10
  Scenario: An admin resolves an in-progress ticket
    Given I have submitted a ticket with subject "E2E: resolve"
    And I change the submitted ticket to status 2
    When I change the submitted ticket to status 3
    Then the response status is 200
    When I send a GET request to the submitted ticket
    Then the response JSON "status" is "Resolved"
    And the response JSON "resolvedAt" is not null

  @e2e @api @REQ-11
  Scenario: An admin closes a resolved ticket
    Given I have submitted a ticket with subject "E2E: close"
    And I change the submitted ticket to status 2
    And I change the submitted ticket to status 3
    When I change the submitted ticket to status 4
    Then the response status is 200
    When I send a GET request to the submitted ticket
    Then the response JSON "status" is "Closed"

  @e2e @api @REQ-12
  Scenario: An open ticket cannot skip the in-progress state
    Given I have submitted a ticket with subject "E2E: skip a state"
    When I change the submitted ticket to status 3
    Then the response status is 400
    When I send a GET request to the submitted ticket
    Then the response JSON "status" is "Open"

  @e2e @api @REQ-13
  Scenario: A caller that is not signed in cannot change a ticket
    Given I have submitted a ticket with subject "E2E: anonymous change"
    And I am not signed in
    When I change the submitted ticket to status 2
    Then the response status is 401
