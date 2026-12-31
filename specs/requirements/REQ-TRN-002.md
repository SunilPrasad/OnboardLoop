# REQ-TRN-002: Turn a lesson into a storyboard

An animated lesson is a short story with drawings, a narrator, words on screen and one question. The AI first
writes the storyboard. A person approves it before money is spent on pictures and voice.

- **AC-TRN-002.1** The AI turns one approved lesson into 7 to 11 scenes. Each scene is a picture, a written
  message, speech or a question.
- **AC-TRN-002.2** Code checks the storyboard: lengths, exactly one question in the middle, only known
  characters, and labels and highlights that match words in the scene.
- **AC-TRN-002.3** When code finds mistakes, the AI gets one chance to correct them. Mistakes that are left are
  shown to the creator.
- **AC-TRN-002.4** A second AI step compares the storyboard with the key points of the lesson.

Words on screen are always drawn by code, because AI drawings get text wrong.

## Not built yet

- Making the pictures and the voice, and the player that shows any storyboard.
- Approving and editing a storyboard in the app.
