Feature: Ticket submission
  A member of the support team or an admin submits a ticket through the gateway.

  @e2e @api @REQ-1
  Scenario: An admin submits a ticket
    Given I am signed in as the admin
    When I send a POST request to "/api/tickets" with body:
      """
      {"subject": "E2E: submit a ticket", "category": 1, "description": "A ticket from the e2e suite.", "priority": 2}
      """
    Then the response status is 200
    And the response JSON has "id"
    And the response JSON "status" is "Open"

  @e2e @api @REQ-2
  Scenario: A ticket without a subject is rejected
    Given I am signed in as the admin
    When I send a POST request to "/api/tickets" with body:
      """
      {"subject": "", "category": 1, "description": "A ticket from the e2e suite.", "priority": 2}
      """
    Then the response status is 400

  @e2e @api @REQ-3
  Scenario: A caller that is not signed in cannot submit a ticket
    Given I am not signed in
    When I send a POST request to "/api/tickets" with body:
      """
      {"subject": "E2E: anonymous ticket", "category": 1, "description": "A ticket from the e2e suite.", "priority": 2}
      """
    Then the response status is 401
