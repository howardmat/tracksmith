# TemplateBox is a wrap panel of text boxes and chips

Phase 5 needed a pattern box where tags are atomic chips (Backspace removes a whole chip, a chip is never
edited as text) and everything else is ordinary typed text. Two approaches were compared.

## A. Wrap panel of text boxes and chips (chosen)
The pattern is `text, chip, text, chip, ..., text`; each text part is a borderless `TextBox`, each chip is
a small `Border` with a remove button. The view model owns the parts and always keeps text at both ends and
between chips, so every caret position lies inside some text box.

- Chips are atomic for free: they are not text, so no selection or caret can land inside one.
- Typing, selection, undo, IME and paste inside a text part are the stock `TextBox`, which already pastes plain text.
- The only custom input code is four keys at a text box edge: Backspace and Delete remove the neighbouring
  chip, Left and Right move to the neighbouring text box. It is a few lines in code-behind; the rule itself
  (join the two texts) is in `TemplateEditorViewModel` and unit tested without a UI.
- Weakness: a selection cannot span several parts, so Shift+arrows and mouse drags stop at a chip. Acceptable:
  patterns are short.

## B. One TextBox with chip overlays (rejected)
A single `TextBox` holding placeholder characters, with chip visuals drawn on top at the positions of those
characters.

- Needs exact text measurement for every character and re-layout on every edit, wrap and font change, because
  the overlays must line up with reserved gaps in the text. Avalonia has no API for inline controls inside a `TextBox`.
- Atomic chips would need intercepting caret movement, selection, cut, copy and paste, and IME composition to
  treat the reserved characters as one unit. That is much more custom code, and it is exactly where input bugs live.
- Screen readers would see the placeholder characters instead of the chips.

## Result
Approach A was built and covered by view model tests and Avalonia headless tests. Approach B was assessed from
the control model above and not prototyped, because its costs are structural, not tuning. Revisit only if
cross-chip selection turns out to matter to users.

The control is `Controls/TemplateBox`; `Controls/TemplateEditorView` adds the label and the Insert tag menu
(a `DropDownButton` with a `MenuFlyout`, one item per `TagField`). Both pattern boxes use the same
`TemplateEditorViewModel`.
