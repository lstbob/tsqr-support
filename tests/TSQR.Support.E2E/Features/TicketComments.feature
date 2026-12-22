@e2e
Feature: Ticket comments
  The submitter and support staff can add comments to a ticket and list them page by page.

  @e2e @api @REQ-1
  Scenario: A comment is added
    Given I have submitted a ticket with subject "E2E: comment ticket"
    When I post the comment "E2E: first comment" to the submitted ticket
    Then the response status is 200

  @e2e @api @REQ-6
  Scenario: A comment is listed
    Given I have submitted a ticket with subject "E2E: listed comment"
    And I have posted the comment "E2E: first comment" to the submitted ticket
    When I send a GET request to the comments of the submitted ticket
    Then the response status is 200
    And the response JSON array has 1 items

  @e2e @api @REQ-3
  Scenario: A blank comment is rejected
    Given I have submitted a ticket with subject "E2E: blank comment"
    When I post the comment "   " to the submitted ticket
    Then the response status is 400

  @e2e @api @REQ-4
  Scenario: A comment over 2000 characters is rejected
    Given I have submitted a ticket with subject "E2E: long comment"
    When I post a comment of 2001 characters to the submitted ticket
    Then the response status is 400

  @e2e @api @REQ-6
  Scenario: Comments are paged
    Given I have submitted a ticket with subject "E2E: paged comments"
    And I have posted 3 comments to the submitted ticket
    When I send a GET request to the comments of the submitted ticket with page 2 and page size 2
    Then the response status is 200
    And the response JSON array has 1 items

  @e2e @api @REQ-8
  Scenario: A caller who is not signed in cannot list comments
    Given I have submitted a ticket with subject "E2E: anonymous comments"
    And I am not signed in
    When I send a GET request to the comments of the submitted ticket
    Then the response status is 401

  @e2e @api @REQ-9
  Scenario: A ticket that does not exist has no comments
    Given I am signed in as the admin
    When I post the comment "Hello" to ticket 999999999
    Then the response status is 404
