# REQ-DOC-001: Split a PDF into chunks

A PDF is turned into short chunks that can be searched by meaning. Each chunk can be traced back to the
page it came from.

- **AC-DOC-001.1** Headings and paragraphs are read in order, with their page numbers. Text clearly larger
  than the body text is a heading.
- **AC-DOC-001.2** Page headers and footers that repeat through the document are left out.
- **AC-DOC-001.3** A chunk never mixes text from two sections.
- **AC-DOC-001.4** A section longer than 400 words is split into chunks of about 300 words, never more than
  400, cutting between paragraphs first and between sentences second.
- **AC-DOC-001.5** When a section is split, the next chunk repeats about 40 words from the one before.
- **AC-DOC-001.6** Every chunk carries its headings, from the outermost to the closest, and its page numbers.
- **AC-DOC-001.7** A PDF without text, such as a scan, gives no chunks.

## Known limits

- Headings that are bold but the same size as the body text are read as paragraphs.
- A small label printed above a heading is added to the section before it. In Medicare & You, this happens
  with "Preventive service".
- Contact lists and indexes give many very short chunks.

The sizes are starting values. They will be adjusted after testing search with real questions.
