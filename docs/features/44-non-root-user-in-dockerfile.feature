Feature: Non-root user in the support image
  The support image runs its main process as the built-in app user, not as root.

  @unit @REQ-1
  Scenario: The runtime stage sets a non-root user before the entrypoint
    Given the Dockerfile of the support service
    When I read the runtime stage
    Then the runtime stage sets the user to "$APP_UID" before the entrypoint
    And the runtime stage does not set the user to root or to 0

  @unit @REQ-1
  Scenario: The build stage has no user instruction
    Given the Dockerfile of the support service
    When I read the build stage
    Then the build stage has no user instruction
