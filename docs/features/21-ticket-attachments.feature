Feature: Ticket attachments with size and type limits
  A ticket can carry attachments. The support service accepts only PNG, JPEG, GIF and PDF
  files up to 10 MiB, checks the file's leading bytes against its declared type, and keeps
  the file content in a storage folder outside the container layer.

  Background:
    Given an open ticket

  @unit @REQ-1
  Scenario: A valid PNG file is attached
    When the file "screenshot.png" of type "image/png" with 2048 bytes and PNG leading bytes is attached
    Then the ticket has 1 attachment
    And the attachment has the file name "screenshot.png", the type "image/png" and the size 2048
    And the attachment has a storage key of 32 lowercase hexadecimal characters

  @unit @REQ-1
  Scenario: The declared type is normalised to lower case
    When the file "scan.pdf" of type "APPLICATION/PDF" with 100 bytes and PDF leading bytes is attached
    Then the attachment has the type "application/pdf"

  @unit @REQ-1
  Scenario: Two attachments get different storage keys
    When the file "a.png" of type "image/png" with 10 bytes and PNG leading bytes is attached
    And the file "b.gif" of type "image/gif" with 10 bytes and GIF leading bytes is attached
    Then the ticket has 2 attachments with different storage keys

  @unit @REQ-1 @REQ-2
  Scenario: A file of exactly the size limit is accepted
    When the file "photo.jpg" of type "image/jpeg" with 10485760 bytes and JPEG leading bytes is attached
    Then the ticket has 1 attachment

  @unit @REQ-2 @REQ-10
  Scenario: A file above the size limit is rejected
    When the file "photo.jpg" of type "image/jpeg" with 10485761 bytes and JPEG leading bytes is attached
    Then the attachment is rejected with the error code "Size"
    And the ticket has no attachments

  @unit @REQ-3
  Scenario: An empty file is rejected
    When the file "photo.jpg" of type "image/jpeg" with 0 bytes and JPEG leading bytes is attached
    Then the attachment is rejected with the error code "Size"

  @unit @REQ-4 @REQ-10
  Scenario Outline: A file with a type that is not allowed is rejected
    When the file "<name>" of type "<type>" with 100 bytes and PNG leading bytes is attached
    Then the attachment is rejected with the error code "ContentType"
    And the ticket has no attachments

    Examples:
      | name       | type                     |
      | page.html  | text/html                |
      | setup.exe  | application/x-msdownload |

  @unit @REQ-5
  Scenario: A file whose extension does not match its declared type is rejected
    When the file "invoice.exe" of type "image/png" with 100 bytes and PNG leading bytes is attached
    Then the attachment is rejected with the error code "ContentType"

  @unit @REQ-6 @REQ-10
  Scenario: A file whose leading bytes do not match its declared type is rejected
    When the file "logo.png" of type "image/png" with 100 bytes and executable leading bytes is attached
    Then the attachment is rejected with the error code "Content"
    And the ticket has no attachments

  @unit @REQ-6
  Scenario: A PDF disguised as a PNG is rejected
    When the file "logo.png" of type "image/png" with 100 bytes and PDF leading bytes is attached
    Then the attachment is rejected with the error code "Content"

  @unit @REQ-7
  Scenario Outline: A file with an invalid name is rejected
    When the file "<name>" of type "image/png" with 100 bytes and PNG leading bytes is attached
    Then the attachment is rejected with the error code "FileName"

    Examples:
      | name             |
      |                  |
      | ../secret.png    |
      | folder\\shot.png |
      | ..               |

  @unit @REQ-7
  Scenario: A file name longer than 255 characters is rejected
    When a PNG file with a name of 256 characters is attached
    Then the attachment is rejected with the error code "FileName"

  @unit @REQ-8 @REQ-10
  Scenario: A closed ticket does not accept attachments
    Given the ticket is closed
    When the file "screenshot.png" of type "image/png" with 2048 bytes and PNG leading bytes is attached
    Then the attachment is rejected with the error code "Status"
    And the ticket has no attachments

  @unit @REQ-8
  Scenario: A resolved ticket still accepts attachments
    Given the ticket is resolved
    When the file "screenshot.png" of type "image/png" with 2048 bytes and PNG leading bytes is attached
    Then the ticket has 1 attachment

  @unit @REQ-9
  Scenario: An attachment without an upload time is rejected
    When the file "screenshot.png" of type "image/png" with 2048 bytes and PNG leading bytes is attached with the default upload time
    Then the attachment is rejected with the error code "UploadedAt"

  @unit @REQ-11
  Scenario: Stored content can be read back
    Given an empty attachment storage folder
    When 2048 bytes are saved under a new storage key
    Then reading that storage key returns the same 2048 bytes

  @unit @REQ-12
  Scenario Outline: A malformed storage key is refused
    Given an empty attachment storage folder
    When content is saved under the storage key "<key>"
    Then the storage refuses the key
    And the storage folder and its parent hold no new files

    Examples:
      | key                              |
      | ../../etc/passwd                 |
      | ABC                              |
      | 0123456789ABCDEF0123456789ABCDEF |

  @unit @REQ-13
  Scenario: Oversize content is refused by the storage
    Given an empty attachment storage folder
    When 10485761 bytes are saved under a new storage key
    Then the storage refuses the content
    And the storage folder holds no files

  @unit @REQ-14
  Scenario: Content is never overwritten
    Given an empty attachment storage folder
    And the content "first" is saved under a storage key
    When the content "second" is saved under the same storage key
    Then the storage refuses the save
    And reading that storage key returns "first"

  @unit @REQ-15
  Scenario: Reading a key without a file returns nothing
    Given an empty attachment storage folder
    When a new storage key is read
    Then no content is returned

  @unit @REQ-16
  Scenario: Deleting content removes the file and is idempotent
    Given an empty attachment storage folder
    And content is saved under a storage key
    When that storage key is deleted twice
    Then no error occurs
    And reading that storage key returns no content

  @unit @REQ-17
  Scenario: The storage is registered from configuration
    Given the setting AttachmentStorage:RootPath is a temporary folder
    When the support services are registered
    Then the attachment storage is a file-system storage rooted at that folder

  @unit @REQ-18
  Scenario: A missing storage root stops registration
    Given the setting AttachmentStorage:RootPath is not set
    When the support services are registered
    Then registration fails with an invalid-operation error

  @unit @REQ-19
  Scenario: Attachment files live in a volume outside the container layer
    Given the Dockerfile of the support service
    When I read the runtime stage
    Then the runtime stage declares the volume "/var/lib/tsqr-support/attachments"
    And the runtime stage sets AttachmentStorage__RootPath to "/var/lib/tsqr-support/attachments"
    And the runtime stage sets the user to "$APP_UID" before the entrypoint
