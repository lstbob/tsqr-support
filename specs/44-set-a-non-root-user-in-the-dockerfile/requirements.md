# Requirements

- REQ-1 (ubiquitous): The support image shall run its main process with a user id that is not 0 when started with `docker run` and no `--user` option.
- REQ-2 (event): When the support image starts alone without root, the support service shall answer HTTP 200 on its health endpoint.
- REQ-3 (ubiquitous): The support service shall pass its e2e suite with the non-root image.
