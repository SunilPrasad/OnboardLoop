# REQ-DOC-002: Search chunks by meaning

A question finds the chunks that are closest in meaning, even when they use different words.

- **AC-DOC-002.1** Every chunk gets an embedding made from its headings and its text.
- **AC-DOC-002.2** A search gives the closest chunks first, each with a score. Embeddings from different
  models are never compared.

The embedding model is `openai/text-embedding-3-small`, used through OpenRouter.

## Not built yet

- Embeddings are not saved. The viewer creates them again for every search. They will be stored in PostgreSQL.
- A search always gives results, even when the document does not contain the answer.
