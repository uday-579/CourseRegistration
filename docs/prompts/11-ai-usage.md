# Prompt 11: Reconcile AI Usage Record

- Date/time: 12-22-2026 00:10 AM
- Tool/model: Claude Sonnet 5.5 medium
- Commit: 

## Prompt

````text
```text
Finalize docs/AI-USAGE.md. Use these sources only: my existing table rows, docs/prompts/, and git log. Do not invent prompts, responses, tool names, reviews or verification results.

Required sections:
1. Purpose of AI assistance. 2. AI tools used (only those I name: <list your tools and model names>). 3. Prompts used (link to docs/prompts/). 4. Relevant response summaries. 5. Suggestions accepted. 6. Suggestions edited. 7. Suggestions rejected. 8. Reasons for each decision. 9. Files or design decisions affected. 10. How each AI-assisted change was verified.

Keep the table: | Activity | Prompt or AI suggestion | Decision | Reason | Files affected | Verification |

Where my notes lack a decision, reason or verification for a step, write "TODO: developer decision" and list these at the end. Do not fill them in. Leave the final section "What AI contributed versus what I changed or rejected" as a heading with a TODO for me to write in my own words. No credentials or unnecessary sensitive data.
```
````

## Follow-up 1

````text
Answers to your open items. Change only docs/AI-USAGE.md and docs/prompts/08-code-review.md.

1. Model versions: Prompts 1–7, 9, 10 and 11 used Claude Sonnet 5.5 (medium effort). Prompt 8 (independent review) used GitHub Copilot, model "Fusion standard". Correct every "ChatGPT" mention in docs/AI-USAGE.md to "GitHub Copilot (Fusion standard)". In docs/prompts/08-code-review.md, change only the Tool/model line and the note under it to say GitHub Copilot (Fusion standard) instead of ChatGPT/GPT. Leave the prompt text unchanged.
2. Rejected suggestions are not "none". Record this in section 7: "Prompt 1, first attempt: after I answered the assumption questions, the assistant implemented the full feature before the plan step was finished. I rejected it, discarded all of it, and restarted Prompt 1. Cause: my reply ended with 'then proceed', which it read as approval to build." Remove the TODO there.
3. Replace the Prompt 1 Reason cell with: "Approved the plan, answered 4 open assumptions and the drop/unknown-learner TODO. Restarted the step once because the first attempt built code before planning was approved; that attempt was discarded."
4. Add a row for commit 72c2f81: Activity "Manual change: solution converted from .sln to .slnx", Prompt file "none (manual edit)", Decision "Manual edit by me", Reason "Switched to the newer .slnx solution format supported by the .NET 10 SDK; no AI involvement."
5. Add a short section "Standing instruction" stating that after every step I sent the same record-keeping message (save the prompt file, add a row with TODO decisions, list unrequested changes, suggest a commit message), and that this message is not saved as a follow-up in the prompt files. This is the section docs/prompts/08-code-review.md refers to.
6. Leave the Commit fields in the prompt files as they are. Add one line to section 3 saying it is the source of truth for commit hashes.
7. This step's row will be added by my record-keeping message next.

The docs/prompts/10-design.md change is my own edit; ignore it. Then stop.
````

## Follow-up 2

````text
You're right about 72c2f81. Add the row: Activity "Solution converted from .sln to .slnx", Prompt "first message of this session: 'update .sln to slnx'", Decision "Accepted", Reason "I asked for the newer .slnx format supported by the .NET 10 SDK; the AI deleted the empty .sln and ran dotnet new sln --format slnx. I reviewed and committed it." Remove it from Open items.
````

## Follow-up 3

````text
Edits to docs/AI-USAGE.md only:
1. Section 7: replace the "Cause:" sentence with "Likely cause: my approval message did not explicitly say to stop after planning."
2. Prompt 4 row: Decision "Accepted with edits"; prefix the Reason with "Asked for the deleted temporary checks to be kept as permanent tests. ". Move Prompt 4 from section 5 to section 6, and update section 8.
3. Section 4, Prompt 10: change "my first draft" to "its first draft".
4. Section 1: add the .slnx conversion and Prompt 11 (reconciling this record).
Leave the final section for me. Then stop.
````
