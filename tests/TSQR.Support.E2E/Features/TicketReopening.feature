Feature: Ticket reopening
  Support staff move a resolved ticket back to InProgress.

  @e2e @api @REQ-4
  Scenario: An admin reopens a resolved ticket
    Given I have submitted a ticket with subject "E2E: reopen"
    And I change the submitted ticket to status 2
    And I change the submitted ticket to status 3
    When I change the submitted ticket to status 2
    Then the response status is 200
    When I send a GET request to the submitted ticket
    Then the response JSON "status" is "InProgress"
    And the response JSON "resolvedAt" is "null"
