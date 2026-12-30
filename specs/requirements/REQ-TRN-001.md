# REQ-TRN-001: Turn a document into a training

A document says what the rules are. A training teaches employees to follow them. The AI reads the whole
document and works in steps, each with one job: list the key points, plan, write the lessons, write the full
quiz, review.

- **AC-TRN-001.1** The AI gets the PDF file itself, so it can also use tables and pictures.
- **AC-TRN-001.2** Every key point has an exact quote. Code looks for the quote in the document's text and finds
  its page. A key point whose quote is not in the document is not used, and the creator is told.
- **AC-TRN-001.3** The plan is made of objectives: things an employee can do. Key points that are left out are
  listed with the reason.
- **AC-TRN-001.4** Code reports an objective without a practice question or full quiz question, and a question
  about something that is not taught.
- **AC-TRN-001.5** A second AI step compares the training with the key points and reports rules that were
  invented or changed. A person decides what to do about each comment.

The AI may invent people and situations. It may never invent or change a rule, limit, contact or procedure.

## Not built yet

- A standalone quiz without lessons. It will use the same steps without the lesson step.
- Creator approval of the plan before the lessons are written.
- Repeat training. Many trainings return every year, so employees need new situations each time, and a changed
  document must lead to a changed training.
- Word and PowerPoint files, and scanned PDFs, whose text we cannot check.
- Documents too long for one request, such as a 600-page manual.
