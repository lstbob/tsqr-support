Feature: Ticket access
  Ticket reads require sign-in.

  @e2e @api @REQ-1
  Scenario: A caller who is not signed in cannot list tickets
    Given I am not signed in
    When I send a GET request to "/api/tickets"
    Then the response status is 401

  @e2e @api @REQ-1
  Scenario: A caller who is not signed in cannot read a ticket
    Given I have submitted a ticket with subject "E2E: anonymous read"
    And I am not signed in
    When I send a GET request to the submitted ticket
    Then the response status is 401
