Feature: Ticket comments
  The submitter of a ticket and support staff with support.manage can add comments to the ticket
  and read them page by page. Nobody else can see or add comments.

  @unit @REQ-1
  Scenario: The submitter adds a comment to their ticket
    Given a ticket submitted by member Alice
    When Alice adds the comment "  Any news on this?  "
    Then the comment is accepted
    And the ticket holds the comment "Any news on this?" written by Alice

  @unit @REQ-1
  Scenario: Support staff add a comment to a ticket they did not submit
    Given a ticket submitted by member Alice
    When a support staff member adds the comment "We are looking into it"
    Then the comment is accepted

  @unit @REQ-2
  Scenario: A member who is not the submitter cannot comment
    Given a ticket submitted by member Alice
    When member Bob who is not staff adds the comment "Me too"
    Then the comment is rejected
    And the ticket holds no new comment

  @unit @REQ-3
  Scenario: An empty comment is rejected
    Given a ticket submitted by member Alice
    When Alice adds an empty comment
    Then the comment is rejected
    And the ticket holds no new comment

  @unit @REQ-3
  Scenario: A comment made only of spaces is rejected
    Given a ticket submitted by member Alice
    When Alice adds a comment of 3 spaces
    Then the comment is rejected
    And the ticket holds no new comment

  @unit @REQ-4
  Scenario: A comment of exactly 2000 characters is accepted
    Given a ticket submitted by member Alice
    When Alice adds a comment of 2000 characters
    Then the comment is accepted

  @unit @REQ-4
  Scenario: A comment of 2001 characters is rejected
    Given a ticket submitted by member Alice
    When Alice adds a comment of 2001 characters
    Then the comment is rejected
    And the ticket holds no new comment

  @unit @REQ-5
  Scenario: A closed ticket takes no comments
    Given a closed ticket submitted by member Alice
    When Alice adds the comment "One more thing"
    Then the comment is rejected

  @unit @REQ-11
  Scenario: Adding a comment does not change the ticket
    Given an in-progress ticket submitted by member Alice and assigned to "Backend Team"
    When Alice adds the comment "Any news on this?"
    Then the ticket is still in progress, assigned to "Backend Team" and has no resolution time
