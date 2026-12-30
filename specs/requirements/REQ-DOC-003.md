# REQ-DOC-003: Save chunks and search them in the database

A document is embedded once and saved. Later searches embed only the question.

- **AC-DOC-003.1** A search gives the closest saved chunks first, with the same score as REQ-DOC-002, and with
  their headings, text and page numbers.
- **AC-DOC-003.2** A document with the same name is saved only once for each company. It is saved with all its
  chunks or not at all.
- **AC-DOC-003.3** The model that made the embeddings is saved, and a search uses only embeddings from the
  same model.
- **AC-DOC-003.4** A company can never read, add, change or delete another company's rows. The app checks this,
  and PostgreSQL checks it again.

## Not built yet

- Projects. A search looks through all documents of the company; later it will look through one project.
- Uploading in the app. The ChunkViewer tool saves documents for a sample company.
- Changing or deleting a saved document. The app's database user is not allowed to do either.
- A vector index. Every chunk is compared, which is exact. An index is added when measurements show the need.
