Feature: Non-root support container
  The support service works when its image runs as a non-root user.

  @e2e @api @REQ-2 @REQ-3
  Scenario: The support service answers its health check as a non-root container
    When I send a GET request to "/api/support/health"
    Then the response status is 200
    And the response JSON "status" is "ok"
